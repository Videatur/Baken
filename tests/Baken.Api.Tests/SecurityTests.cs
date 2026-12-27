using System.Net;
using System.Net.Http.Json;
using Azure.Storage.Blobs;
using Baken.Api.Features.Audit;
using Baken.Api.Features.Incidents;
using Baken.Api.Security;
using Baken.Infrastructure.Auditing;
using Baken.Infrastructure.Storage;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace Baken.Api.Tests;

/// <summary>The promises the product makes: tenants are separated, roles are enforced and history can't be rewritten.</summary>
[Collection(SharedApi.Name)]
public class SecurityTests(BakenApi api)
{
    [Fact]
    public async Task A_company_never_sees_the_incidents_of_another()
    {
        var (first, _) = await api.CreateCompanyAsync();
        var (second, _) = await api.CreateCompanyAsync();
        var incident = await IncidentApiTests.RegisterAsync(first);

        (await second.GetFromJsonAsync<IncidentSummary[]>("/api/incidents", BakenApi.Json)).ShouldBeEmpty();
        (await second.GetAsync($"/api/incidents/{incident.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_database_hides_rows_even_from_raw_sql()
    {
        var (officer, tenantId) = await api.CreateCompanyAsync();
        await IncidentApiTests.RegisterAsync(officer);

        (await QueryAsync("SELECT COUNT(*) FROM Incidents")).ShouldBe(0);
        (await QueryAsync($"EXEC sp_set_session_context N'TenantId', '{tenantId}'; SELECT COUNT(*) FROM Incidents")).ShouldBe(1);
        (await QueryAsync($"EXEC sp_set_session_context N'TenantId', '{Guid.NewGuid()}'; SELECT COUNT(*) FROM Incidents")).ShouldBe(0);
    }

    [Fact]
    public async Task Every_table_with_a_tenant_is_covered_by_the_security_policy()
    {
        using var client = api.CreateClient(); // starts the API, which creates the database

        var unprotected = await QueryAsync("""
            SELECT COUNT(*)
            FROM sys.columns c JOIN sys.tables t ON t.object_id = c.object_id
            WHERE c.name = 'TenantId'
              AND 2 > (SELECT COUNT(*) FROM sys.security_predicates p WHERE p.target_object_id = t.object_id)
            """);

        unprotected.ShouldBe(0);
    }

    [Theory]
    [InlineData(Roles.Auditor, "/api/incidents", HttpStatusCode.OK)]
    [InlineData(Roles.Auditor, "/api/audit", HttpStatusCode.OK)]
    [InlineData(Roles.Responder, "/api/audit", HttpStatusCode.Forbidden)]
    [InlineData(Roles.Automation, "/api/incidents", HttpStatusCode.Forbidden)]
    public async Task Reading_depends_on_the_role(string role, string url, HttpStatusCode expected) =>
        (await api.SignIn(Guid.NewGuid(), role).GetAsync(url)).StatusCode.ShouldBe(expected);

    [Fact]
    public async Task An_auditor_changes_nothing()
    {
        var auditor = api.SignIn(Guid.NewGuid(), Roles.Auditor);

        (await auditor.PostAsJsonAsync("/api/incidents", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await auditor.PutAsJsonAsync("/api/organisation", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task People_cannot_use_the_automation_endpoints() =>
        (await api.SignIn(Guid.NewGuid()).PostAsync("/automation/ledger-digests", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    [Fact]
    public async Task Every_change_is_in_the_audit_trail_with_its_author()
    {
        var (officer, _) = await api.CreateCompanyAsync();
        var incident = await IncidentApiTests.RegisterAsync(officer);

        var page = await officer.GetFromJsonAsync<AuditEndpoints.PageResponse>($"/api/audit?entityId={incident.Id}", BakenApi.Json);

        var entry = page!.Entries.ShouldHaveSingleItem();
        entry.Action.ShouldBe(AuditAction.Created);
        entry.UserName.ShouldBe("An Peeters");
        entry.Changes.GetProperty("Title").GetProperty("New").GetString().ShouldBe("Files encrypted");
    }

    [Theory]
    [InlineData("UPDATE AuditTrail SET UserName = 'Nobody'")]
    [InlineData("DELETE FROM AuditTrail")]
    public async Task Not_even_an_administrator_can_rewrite_the_audit_trail(string sql)
    {
        var (_, tenantId) = await api.CreateCompanyAsync();

        var exception = await Should.ThrowAsync<SqlException>(() =>
            QueryAsync($"EXEC sp_set_session_context N'TenantId', '{tenantId}'; {sql}; SELECT 0"));

        exception.Message.ShouldContain("append only", Case.Insensitive);
    }

    [Fact]
    public async Task The_ledger_verifies_against_the_saved_digests()
    {
        var (officer, _) = await api.CreateCompanyAsync();
        await SaveDigestAsync();
        await IncidentApiTests.RegisterAsync(officer);

        var result = await VerifyAsync(officer);

        result.Problem.ShouldBeNull();
        result.IsIntact.ShouldBeTrue();
        result.DigestsChecked.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task A_database_that_no_longer_matches_its_digest_is_reported()
    {
        // Rewriting the database files is hard to stage. Changing the saved digest gives the same mismatch.
        var (officer, _) = await api.CreateCompanyAsync();
        await SaveDigestAsync();
        var store = api.Services.GetRequiredService<DigestStore>();
        var genuine = (await store.LoadLatestAsync(1, CancellationToken.None)).Single();
        var forgedAt = DateTimeOffset.UtcNow.AddDays(1);
        var hashStart = genuine.Json.IndexOf("0x", StringComparison.Ordinal);
        await store.SaveAsync(genuine.Json.Remove(hashStart + 2, 8).Insert(hashStart + 2, "00000000"), forgedAt, CancellationToken.None);

        var result = await VerifyAsync(officer);

        result.IsIntact.ShouldBeFalse();
        result.Problem.ShouldNotBeNull().ShouldContain("does not match");
        await DeleteDigestsAsync();
    }

    private async Task SaveDigestAsync() =>
        (await api.SignIn(Guid.NewGuid(), Roles.Automation).PostAsync("/automation/ledger-digests", null)).EnsureSuccessStatusCode();

    private static async Task<LedgerVerification> VerifyAsync(HttpClient client)
    {
        var response = await client.PostAsync("/api/audit/verify", null);
        return (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<LedgerVerification>(BakenApi.Json))!;
    }

    /// <summary>The containers are shared, so a forged digest has to be gone before the next test.</summary>
    private async Task DeleteDigestsAsync()
    {
        var container = api.Services.GetRequiredService<BlobServiceClient>().GetBlobContainerClient(DigestStore.ContainerName);
        await foreach (var blob in container.GetBlobsAsync())
        {
            await container.DeleteBlobAsync(blob.Name);
        }
    }

    /// <summary>Runs SQL as the administrator, outside the application, and returns the first value.</summary>
    private async Task<int> QueryAsync(string sql)
    {
        await using var connection = new SqlConnection(api.SqlConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return (int)(await command.ExecuteScalarAsync())!;
    }
}
