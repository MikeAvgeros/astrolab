using System.Diagnostics.CodeAnalysis;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace AstroLab.Api.Extensions;

/// <summary>
/// Configures the full OpenTelemetry pipeline: logs, traces and metrics, all exported over OTLP.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class OpenTelemetryExtensions
{
    extension(WebApplicationBuilder builder)
    {
        internal void ConfigureOpenTelemetry()
        {
            builder.Logging.AddOpenTelemetry(options =>
            {
                options.IncludeScopes = true;
                options.IncludeFormattedMessage = true;
                options.SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(Constants.ApplicationName));
            });

            builder.Services.AddOpenTelemetry()
                .WithMetrics(options =>
                {
                    options.AddRuntimeInstrumentation()
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(Constants.ApplicationName))
                        .AddMeter(
                            "Microsoft.AspNetCore.Hosting",
                            "Microsoft.AspNetCore.Server.Kestrel",
                            "System.Net.Http",
                            // Retries, timeouts and circuit-breaker state changes for the archive and catalogue clients.
                            "Polly",
                            Constants.ApplicationName);
                })
                .WithTracing(options =>
                {
                    // AddHttpClientInstrumentation also propagates traceparent to the archives and
                    // catalogues, so one trace spans a request and its outbound calls.
                    options.AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddSource(Constants.ApplicationName)
                        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(Constants.ApplicationName));
                });

            builder.AddOpenTelemetryExporters();
        }

        private void AddOpenTelemetryExporters()
        {
            // The default gRPC endpoint is http://localhost:4317 and the default HTTP endpoint is
            // http://localhost:4318. Set OTEL_EXPORTER_OTLP_ENDPOINT to change it.
            // https://opentelemetry.io/docs/languages/sdk-configuration/otlp-exporter/#endpoint-configuration
            builder.Services.Configure<OpenTelemetryLoggerOptions>(logs => logs.AddOtlpExporter());
            builder.Services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddOtlpExporter());
            builder.Services.ConfigureOpenTelemetryTracerProvider(traces => traces.AddOtlpExporter());
        }
    }
}
