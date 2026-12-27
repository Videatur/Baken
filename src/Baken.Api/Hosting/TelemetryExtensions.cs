using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Baken.Api.Hosting;

/// <summary>
/// OpenTelemetry for logs, traces and metrics: to the Aspire dashboard in docker compose,
/// to Application Insights in Azure.
/// </summary>
public static class TelemetryExtensions
{
    public static IHostApplicationBuilder AddTelemetry(this IHostApplicationBuilder builder)
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var openTelemetry = builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation())
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options => options.Filter = IsNotHealthProbe)
                .AddHttpClientInstrumentation());

        if (HasSetting(builder, "OTEL_EXPORTER_OTLP_ENDPOINT"))
        {
            openTelemetry.UseOtlpExporter();
        }

        if (HasSetting(builder, "APPLICATIONINSIGHTS_CONNECTION_STRING"))
        {
            openTelemetry.UseAzureMonitor();
        }

        return builder;
    }

    /// <summary>Health probes run every few seconds and would drown the real traffic.</summary>
    private static bool IsNotHealthProbe(HttpContext context) => !context.Request.Path.StartsWithSegments("/health");

    private static bool HasSetting(IHostApplicationBuilder builder, string key) =>
        !string.IsNullOrWhiteSpace(builder.Configuration[key]);
}
