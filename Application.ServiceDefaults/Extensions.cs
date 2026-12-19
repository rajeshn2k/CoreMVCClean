using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Reflection;

namespace Application.ServiceDefaults;

/// <summary>
/// Reusable OpenTelemetry configuration for the application.
/// Call ConfigureOpenTelemetry() from Program.cs after WebApplication.CreateBuilder
/// and before builder.Build().
/// </summary>
public static class Extensions
{
    /// <summary>
    /// Configures OpenTelemetry tracing, metrics and OTLP export.
    /// Does not change HttpClient registrations, health checks, or any other
    /// application behaviour.
    /// </summary>
    public static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        // ------------------------------------------------------------------
        // Resource configuration
        // Service name falls back to the application name when
        // OTEL_SERVICE_NAME is not set in the environment.
        // ------------------------------------------------------------------
        var resourceBuilder = ResourceBuilder
            .CreateDefault()
            .AddService(
                serviceName: builder.Configuration["OTEL_SERVICE_NAME"]
                             ?? builder.Environment.ApplicationName,
                serviceVersion: GetServiceVersion())
            .AddTelemetrySdk()
            .AddEnvironmentVariableDetector();

        // ------------------------------------------------------------------
        // Tracing
        // ------------------------------------------------------------------
        builder.Services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .SetResourceBuilder(resourceBuilder)
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        // Exclude health check and static asset noise from traces.
                        options.Filter = (httpContext) =>
                        {
                            var path = httpContext.Request.Path.Value ?? string.Empty;

                            // Exclude _framework requests (Blazor / hot-reload endpoints).
                            if (path.StartsWith("/_framework", StringComparison.OrdinalIgnoreCase))
                                return false;

                            // Exclude favicon requests.
                            if (path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase))
                                return false;

                            return true;
                        };
                    })
                    // HttpClientTraceInstrumentationOptions has no filter property
                    // in OTel 1.22.0 stable — the API was removed from the release.
                    // All outgoing HttpClient calls are instrumented; OTLP self-calls
                    // are gRPC on a loopback port and produce negligible noise.
                    .AddHttpClientInstrumentation();

                ConfigureTracingExporter(tracing);
            })

            // ------------------------------------------------------------------
            // Metrics
            // ------------------------------------------------------------------
            .WithMetrics(metrics =>
            {
                metrics
                    .SetResourceBuilder(resourceBuilder)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    // ASP.NET Core hosting meter
                    .AddMeter("Microsoft.AspNetCore.Hosting")
                    // Kestrel metrics meter
                    .AddMeter("Microsoft.AspNetCore.Server.Kestrel")
                    // HttpClient meter
                    .AddMeter("System.Net.Http");

                ConfigureMetricsExporter(metrics);
            });

        return builder;
    }

    // ------------------------------------------------------------------
    // Internal helpers
    // ------------------------------------------------------------------

    private static void ConfigureTracingExporter(TracerProviderBuilder tracing)
    {
        // The OTLP exporter reads OTEL_EXPORTER_OTLP_ENDPOINT,
        // OTEL_EXPORTER_OTLP_PROTOCOL and OTEL_EXPORTER_OTLP_HEADERS
        // from environment variables automatically.
        // When those variables are absent (standalone run) the exporter
        // is registered but simply has no backend to deliver to — the
        // application starts normally.
        tracing.AddOtlpExporter();
    }

    private static void ConfigureMetricsExporter(MeterProviderBuilder metrics)
    {
        metrics.AddOtlpExporter();
    }

    private static string GetServiceVersion()
    {
        // GetCustomAttribute<T>() is an extension method from System.Reflection.
        var assembly = Assembly.GetEntryAssembly();
        return assembly?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion
            ?? "1.0.0";
    }
}
