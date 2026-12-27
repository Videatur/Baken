using System.Text.Json.Serialization;
using Baken.Api.Features.Actions;
using Baken.Api.Features.Assessments;
using Baken.Api.Features.Audit;
using Baken.Api.Features.Automation;
using Baken.Api.Features.Dashboard;
using Baken.Api.Features.Incidents;
using Baken.Api.Features.Organisations;
using Baken.Api.Features.Reports;
using Baken.Api.Features.Suppliers;
using Baken.Api.Hosting;
using Baken.Api.Security;
using Baken.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddTelemetry();
builder.AddCallerAuthentication();
builder.AddInfrastructure();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<KnownExceptionHandler>();
builder.Services.AddCallerRateLimiting();
builder.Services.AddOpenApi();
builder.Services.AddScoped<IncidentChange>();
builder.Services.AddScoped<SupplierOverview>();
builder.Services.AddSingleton<QuestionnaireLinks>();

// Enums travel by name ("Ransomware"), which is also what the frontend works with.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// In Azure the frontend has its own address (Static Web Apps). Locally nginx or Vite passes the calls on, so nothing is needed.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Content-Disposition")));

// The API runs behind exactly one proxy (App Service or nginx), which passes on the caller's address for the rate limiter.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSecurityHeaders();
app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();

var api = app.MapGroup("/api");
api.MapOrganisation();
api.MapDashboard();
api.MapIncidents();
api.MapAssessments();
api.MapActions();
api.MapSuppliers();
api.MapQuestionnaires();
api.MapReports();
api.MapAudit();
app.MapAutomation();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
    await app.PrepareLocalEnvironmentAsync();
}

await app.RunAsync();

/// <summary>Visible to the API tests, which start the whole application in memory.</summary>
public partial class Program;
