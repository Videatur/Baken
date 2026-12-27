using System.Net;
using System.Net.Http.Json;
using Baken.Api.Features.Actions;
using Baken.Api.Features.Assessments;
using Baken.Api.Features.Audit;
using Baken.Api.Features.Suppliers;
using Baken.Domain.Assessments;
using Baken.Domain.Suppliers;

namespace Baken.Api.Tests;

[Collection(SharedApi.Name)]
public class ComplianceApiTests(BakenApi api)
{
    private static readonly byte[] Pdf = "%PDF-1.7 backup report"u8.ToArray();

    [Fact]
    public async Task An_assessment_is_scored_completed_and_turned_into_actions()
    {
        var (officer, _) = await api.CreateCompanyAsync();
        await officer.PostAsync("/api/assessments", null);
        foreach (var control in CyFunCatalogue.Basic2025.Controls)
        {
            var level = control.Code == "PR.DS-11.1" ? 1 : 3;
            await AnswerAsync(officer, control.Code, level);
        }

        (await officer.PostAsync("/api/assessments/current/complete", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var assessment = await officer.GetFromJsonAsync<AssessmentResponse>("/api/assessments/current", BakenApi.Json);
        assessment!.Passes.ShouldBeFalse();
        assessment.CompletedAt.ShouldNotBeNull();

        await officer.PostAsync("/api/actions/from-gaps", null);
        await officer.PostAsync("/api/actions/from-gaps", null); // a second click adds nothing
        var actions = await officer.GetFromJsonAsync<ActionEndpoints.ActionResponse[]>("/api/actions", BakenApi.Json);
        actions!.Single().ControlCode.ShouldBe("PR.DS-11.1");
    }

    /// <summary>Saves dozens of rows at once: that once made EF Core use a MERGE, which the audit ledger refuses.</summary>
    [Fact]
    public async Task Every_gap_gets_an_action_when_nothing_is_in_place_yet()
    {
        var (officer, _) = await api.CreateCompanyAsync();
        await officer.PostAsync("/api/assessments", null);
        foreach (var control in CyFunCatalogue.Basic2025.Controls)
        {
            await AnswerAsync(officer, control.Code, level: 1);
        }

        (await officer.PostAsync("/api/actions/from-gaps", null)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var actions = await officer.GetFromJsonAsync<ActionEndpoints.ActionResponse[]>("/api/actions", BakenApi.Json);
        actions!.Length.ShouldBe(CyFunCatalogue.Basic2025.Controls.Count());
    }

    [Fact]
    public async Task Evidence_comes_back_unchanged_and_as_an_attachment()
    {
        var (officer, _) = await api.CreateCompanyAsync();

        var upload = await UploadAsync(officer, "backup.pdf", Pdf);
        upload.StatusCode.ShouldBe(HttpStatusCode.Created);

        var download = await officer.GetAsync(upload.Headers.Location);
        (await download.Content.ReadAsByteArrayAsync()).ShouldBe(Pdf);
        download.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("attachment");
    }

    [Fact]
    public async Task Evidence_of_another_company_is_not_found()
    {
        var (first, _) = await api.CreateCompanyAsync();
        var (second, _) = await api.CreateCompanyAsync();
        var upload = await UploadAsync(first, "backup.pdf", Pdf);

        (await second.GetAsync(upload.Headers.Location)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_disguised_executable_is_refused()
    {
        var (officer, _) = await api.CreateCompanyAsync();

        (await UploadAsync(officer, "backup.pdf", "MZ..."u8.ToArray())).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_supplier_answers_once_with_its_secret_link()
    {
        var (officer, tenantId) = await api.CreateCompanyAsync();
        var token = await InviteSupplierAsync(officer);
        var supplier = OpenLink(token);
        var url = $"/api/questionnaires/{tenantId}";

        (await supplier.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await AnswerQuestionnaireAsync(supplier, url)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await AnswerQuestionnaireAsync(supplier, url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var listed = await officer.GetFromJsonAsync<SupplierEndpoints.SupplierResponse[]>("/api/suppliers", BakenApi.Json);
        listed!.Single().Risk.ShouldBe(RiskLevel.Low);

        var trail = await officer.GetFromJsonAsync<AuditEndpoints.PageResponse>("/api/audit", BakenApi.Json);
        trail!.Entries[0].UserName.ShouldBe("Jan Janssens (supplier)");
        trail.Entries.ShouldAllBe(entry => !entry.Changes.ToString().Contains("TokenHash"));
    }

    [Fact]
    public async Task A_new_link_replaces_the_old_one_and_only_works_for_its_own_company()
    {
        var (officer, tenantId) = await api.CreateCompanyAsync();
        var oldToken = await InviteSupplierAsync(officer);
        var supplierId = (await officer.GetFromJsonAsync<SupplierEndpoints.SupplierResponse[]>("/api/suppliers", BakenApi.Json))!.Single().Id;
        var newToken = await InviteAsync(officer, supplierId);

        (await OpenLink(oldToken).GetAsync($"/api/questionnaires/{tenantId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await OpenLink(newToken).GetAsync($"/api/questionnaires/{Guid.NewGuid()}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await OpenLink(newToken).GetAsync($"/api/questionnaires/{tenantId}")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_audit_report_is_a_pdf()
    {
        var (officer, _) = await api.CreateCompanyAsync();
        await IncidentApiTests.RegisterAsync(officer);
        await officer.PostAsync("/api/assessments", null);

        var response = await officer.GetAsync("/api/reports/audit");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsByteArrayAsync()).AsSpan(0, 5).SequenceEqual("%PDF-"u8).ShouldBeTrue();
    }

    private static async Task AnswerAsync(HttpClient client, string code, int level) =>
        (await client.PutAsJsonAsync(
            $"/api/assessments/current/answers/{code}", new AnswerControl.Request(true, level, level, null), BakenApi.Json))
        .EnsureSuccessStatusCode();

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, string fileName, byte[] content)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("PR.DS-11.1"), "controlCode" },
            { new ByteArrayContent(content), "file", fileName },
        };
        return client.PostAsync("/api/evidence", form);
    }

    private static async Task<string> InviteSupplierAsync(HttpClient officer)
    {
        var supplier = new SupplierEndpoints.RegisterRequest("NetPartner", "Managed firewall", "info@netpartner.example", Criticality.High);
        var created = await officer.PostAsJsonAsync("/api/suppliers", supplier, BakenApi.Json);
        return await InviteAsync(officer, Guid.Parse(created.Headers.Location!.ToString().Split('/')[^1]));
    }

    /// <summary>Returns the secret part of the new link.</summary>
    private static async Task<string> InviteAsync(HttpClient officer, Guid supplierId)
    {
        var response = await officer.PostAsync($"/api/suppliers/{supplierId}/invitations", null);
        var invitation = await response.Content.ReadFromJsonAsync<SupplierEndpoints.InvitationResponse>(BakenApi.Json);
        return invitation!.Url.Split('/')[^1];
    }

    private HttpClient OpenLink(string token)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(QuestionnaireEndpoints.TokenHeader, token);
        return client;
    }

    private static Task<HttpResponseMessage> AnswerQuestionnaireAsync(HttpClient supplier, string url)
    {
        var answers = SecurityQuestions.All.ToDictionary(question => question.Code, _ => SupplierAnswer.Yes);
        return supplier.PostAsJsonAsync(url, new QuestionnaireEndpoints.AnswerRequest(answers, "Jan Janssens", null), BakenApi.Json);
    }
}
