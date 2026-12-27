using Azure.Communication.Email;
using Azure.Core;
using Azure.Identity;
using Azure.Monitor.OpenTelemetry.Exporter;
using Baken.Functions;
using Baken.Functions.Email;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.Services.AddSingleton<TokenCredential>(new DefaultAzureCredential());
ConfigureTelemetry(builder);
AddApiClient(builder);
AddEmailSender(builder);

await builder.Build().RunAsync();

static void ConfigureTelemetry(FunctionsApplicationBuilder builder)
{
    var openTelemetry = builder.Services.AddOpenTelemetry().UseFunctionsWorkerDefaults();
    if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
    {
        openTelemetry.UseAzureMonitorExporter();
    }
}

static void AddApiClient(FunctionsApplicationBuilder builder)
{
    var baseAddress = builder.Configuration["BakenApi:BaseAddress"]
        ?? throw new InvalidOperationException("BakenApi:BaseAddress is missing.");
    var client = builder.Services.AddHttpClient<BakenApiClient>(http => http.BaseAddress = new Uri(baseAddress));

    if (builder.Configuration.GetValue<bool>("BakenApi:DemoMode"))
    {
        builder.Services.AddTransient<DemoRoleHandler>();
        client.AddHttpMessageHandler<DemoRoleHandler>();
    }
    else
    {
        builder.Services.AddTransient<ManagedIdentityTokenHandler>();
        client.AddHttpMessageHandler<ManagedIdentityTokenHandler>();
    }

    client.AddStandardResilienceHandler();
}

static void AddEmailSender(FunctionsApplicationBuilder builder)
{
    if (builder.Configuration["Email:Endpoint"] is not { Length: > 0 } endpoint)
    {
        builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
        return;
    }

    builder.Services.AddSingleton(services => new EmailClient(new Uri(endpoint), services.GetRequiredService<TokenCredential>()));
    builder.Services.AddSingleton<IEmailSender, AzureEmailSender>();
}
