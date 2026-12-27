using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Baken.Api.Security;
using Baken.Domain.Organisations;
using Baken.Infrastructure.Messaging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.Azurite;
using Testcontainers.MsSql;

namespace Baken.Api.Tests;

/// <summary>
/// Runs the API in memory against a real SQL Server and storage emulator in throwaway containers. The ledger
/// and row-level security only exist in SQL Server, so an in-memory database would prove nothing.
/// </summary>
public sealed class BakenApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private readonly AzuriteContainer _storage = new AzuriteBuilder("mcr.microsoft.com/azure-storage/azurite:latest")
        .WithCommand("--skipApiVersionCheck")
        .Build();

    public string SqlConnectionString => _sql.GetConnectionString().Replace("Database=master", "Database=Baken");

    public Task InitializeAsync() => Task.WhenAll(_sql.StartAsync(), _storage.StartAsync());

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Task.WhenAll(_sql.DisposeAsync().AsTask(), _storage.DisposeAsync().AsTask());
    }

    /// <summary>A client signed in as <paramref name="role"/> of the company <paramref name="tenantId"/>.</summary>
    public HttpClient SignIn(Guid tenantId, string role = Roles.Officer)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(DemoAuthenticationHandler.TenantHeader, tenantId.ToString());
        client.DefaultRequestHeaders.Add(DemoAuthenticationHandler.RoleHeader, role);
        return client;
    }

    /// <summary>The compliance officer of a brand-new company whose profile is filled in.</summary>
    public async Task<(HttpClient Officer, Guid TenantId)> CreateCompanyAsync()
    {
        var tenantId = Guid.NewGuid();
        var officer = SignIn(tenantId);
        var profile = new OrganisationProfile(
            "Brouwerij De Test", "0403.170.701", EntityCategory.Important, false, 2_000_000m, "security@test.example", Language.Dutch);

        (await officer.PutAsJsonAsync("/api/organisation", profile, Json)).EnsureSuccessStatusCode();
        return (officer, tenantId);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("ConnectionStrings:Baken", SqlConnectionString);
        builder.UseSetting("ConnectionStrings:Storage", _storage.GetConnectionString());

        // Messages stay in the outbox, where the tests can look at them.
        builder.ConfigureTestServices(services =>
            services.Remove(services.Single(service => service.ImplementationType == typeof(OutboxDispatcher))));
    }
}

/// <summary>Shares one set of containers between all API tests; every test uses its own tenant.</summary>
[CollectionDefinition(Name)]
public sealed class SharedApi : ICollectionFixture<BakenApi>
{
    public const string Name = "Baken API";
}
