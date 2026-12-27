using System.Net;
using System.Net.Http.Json;
using Baken.Api.Features.Incidents;
using Baken.Api.Security;
using Baken.Contracts;
using Baken.Domain.Incidents;

namespace Baken.Api.Tests;

[Collection(SharedApi.Name)]
public class IncidentApiTests(BakenApi api)
{
    [Fact]
    public async Task An_incident_goes_from_registration_to_the_first_report()
    {
        var (officer, _) = await api.CreateCompanyAsync();
        var incident = await RegisterAsync(officer);
        incident.Reference.ShouldBe($"INC-{DateTime.UtcNow.Year}-0001");

        var impact = new ImpactFacts { UnavailableMinutes = 90, UsersAffectedPercent = 40 };
        await officer.PutAsJsonAsync($"/api/incidents/{incident.Id}/impact", impact, BakenApi.Json);
        await DeclareSignificantAsync(officer, incident.Id);
        await ReportAsync(officer, incident.Id, ReportStage.EarlyWarning);

        var details = await GetAsync(officer, incident.Id);
        details.CriteriaMet.ShouldBe([SignificanceCriterion.ServiceUnavailable]);
        details.Milestones[0].Status.ShouldBe(MilestoneStatus.Submitted);
        details.Summary.NextDeadline!.Stage.ShouldBe(ReportStage.IncidentNotification);
        details.Reports.Single().SubmittedBy.ShouldBe("An Peeters");
    }

    [Fact]
    public async Task Numbers_stay_unique_when_incidents_are_registered_at_the_same_time()
    {
        var (officer, _) = await api.CreateCompanyAsync();

        var incidents = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => RegisterAsync(officer)));

        incidents.Select(incident => incident.Reference).Distinct().Count().ShouldBe(8);
    }

    [Fact]
    public async Task The_same_report_can_only_be_recorded_once_even_simultaneously()
    {
        var (officer, _) = await api.CreateCompanyAsync();
        var incident = await RegisterAsync(officer);
        await DeclareSignificantAsync(officer, incident.Id);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ReportAsync(officer, incident.Id, ReportStage.EarlyWarning)));

        responses.Count(response => response.StatusCode == HttpStatusCode.NoContent).ShouldBe(1);
        responses.ShouldAllBe(response => (int)response.StatusCode < 500);
    }

    [Fact]
    public async Task A_broken_rule_comes_back_as_a_readable_message()
    {
        var (officer, _) = await api.CreateCompanyAsync();
        var incident = await RegisterAsync(officer);

        var response = await ReportAsync(officer, incident.Id, ReportStage.EarlyWarning);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Only a significant incident is reported");
    }

    [Fact]
    public async Task The_reminder_workflow_gets_one_reminder_after_the_other()
    {
        var (officer, tenantId) = await api.CreateCompanyAsync();
        var incident = await RegisterAsync(officer);
        await DeclareSignificantAsync(officer, incident.Id);
        var workflow = api.SignIn(Guid.NewGuid(), Roles.Automation);
        var url = $"/automation/tenants/{tenantId}/incidents/{incident.Id}";

        var first = await NextReminderAsync(workflow, url);
        first.Kind.ShouldBe("Started");
        first.Recipient.ShouldBe("security@test.example");

        (await workflow.PostAsJsonAsync($"{url}/reminders", new ReminderSent(first.Stage, first.Kind))).EnsureSuccessStatusCode();

        var second = await NextReminderAsync(workflow, url);
        second.Kind.ShouldBe("Halfway");
        (await GetAsync(officer, incident.Id)).Reminders.Count.ShouldBe(1);
    }

    private static async Task<NextReminder> NextReminderAsync(HttpClient workflow, string url)
    {
        var state = await workflow.GetFromJsonAsync<ReminderState>($"{url}/next-reminder", BakenApi.Json);
        return state!.Next.ShouldNotBeNull();
    }

    internal static async Task<IncidentSummary> RegisterAsync(HttpClient client)
    {
        var details = new IncidentDetails(
            "Files encrypted", "Shared drive shows .locked files", IncidentCategory.Ransomware, "File server", DateTimeOffset.UtcNow.AddHours(-2));
        var response = await client.PostAsJsonAsync("/api/incidents", details, BakenApi.Json);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<IncidentSummary>(BakenApi.Json))!;
    }

    private static async Task DeclareSignificantAsync(HttpClient client, Guid id)
    {
        var request = new DecideSignificance.Request(true, DateTimeOffset.UtcNow.AddHours(-1), "Production is down");
        (await client.PutAsJsonAsync($"/api/incidents/{id}/significance", request, BakenApi.Json)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private static Task<HttpResponseMessage> ReportAsync(HttpClient client, Guid id, ReportStage stage) =>
        client.PostAsJsonAsync(
            $"/api/incidents/{id}/reports", new ReportSubmission(stage, DateTimeOffset.UtcNow.AddMinutes(-1), "CCB-1", "Text"), BakenApi.Json);

    private static async Task<IncidentDetailsResponse> GetAsync(HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<IncidentDetailsResponse>($"/api/incidents/{id}", BakenApi.Json))!;
}
