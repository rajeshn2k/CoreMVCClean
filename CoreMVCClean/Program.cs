using Application.ServiceDefaults;
using Serilog;
using Serilog.Sinks.OpenTelemetry;

namespace Core.MVC.Clean
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // --------------------------------------------------
            // OpenTelemetry – tracing and metrics
            // Must be called before builder.Build().
            // Reads OTEL_* environment variables for endpoint and
            // protocol configuration.  When no OTLP endpoint is
            // configured the application starts normally without
            // any telemetry backend connection.
            // --------------------------------------------------
            builder.ConfigureOpenTelemetry();

            // --------------------------------------------------
            // Configure Serilog
            // The existing Console and File sinks are preserved
            // through ReadFrom.Configuration().
            // The OpenTelemetry sink is added here so that
            // structured log events are also forwarded to the
            // OTLP endpoint (Aspire Dashboard in development).
            // Using the Serilog sink (not the OTel ILogger bridge)
            // avoids duplicate log exports.
            // --------------------------------------------------
            builder.Host.UseSerilog((context, services, configuration) =>
            {
                // Determine OTLP endpoint from environment
                // (set automatically by Aspire AppHost, or manually
                // via OTEL_EXPORTER_OTLP_ENDPOINT).
                var otlpEndpoint =
                    context.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]
                    ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");

                configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext();

                // Only add the OTel sink when an endpoint is configured.
                // This ensures the application starts cleanly in standalone
                // mode without a running OTLP backend.
                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    // Normalise: Serilog.Sinks.OpenTelemetry expects a
                    // base URI without a signal-specific path.
                    // Aspire injects the signal path (e.g. /v1/logs) in
                    // OTEL_EXPORTER_OTLP_ENDPOINT when using gRPC.
                    // Strip any trailing /v1/logs if present so the
                    // sink can append its own path.
                    var logsEndpoint = otlpEndpoint.TrimEnd('/')
                        .Replace("/v1/logs", string.Empty, StringComparison.OrdinalIgnoreCase)
                        .Replace("/v1/traces", string.Empty, StringComparison.OrdinalIgnoreCase)
                        .Replace("/v1/metrics", string.Empty, StringComparison.OrdinalIgnoreCase);

                    // Determine protocol: default to gRPC when Aspire is
                    // orchestrating (port 18889 is the Aspire gRPC OTLP port).
                    var protocolRaw =
                        context.Configuration["OTEL_EXPORTER_OTLP_PROTOCOL"]
                        ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_PROTOCOL")
                        ?? string.Empty;

                    var protocol = protocolRaw.Equals("http/protobuf", StringComparison.OrdinalIgnoreCase)
                        ? OtlpProtocol.HttpProtobuf
                        : OtlpProtocol.Grpc;

                    configuration.WriteTo.OpenTelemetry(options =>
                    {
                        options.Endpoint = logsEndpoint;
                        options.Protocol = protocol;

                        // Resource attributes for log correlation.
                        options.ResourceAttributes = new Dictionary<string, object>
                        {
                            ["service.name"] =
                                context.Configuration["OTEL_SERVICE_NAME"]
                                ?? context.HostingEnvironment.ApplicationName
                        };
                    });
                }
            });

            // --------------------------------------------------
            // Add services to the container.
            // --------------------------------------------------
            builder.Services.AddControllersWithViews();

            // --------------------------------------------------
            // Dependency Injection - Application Services
            // --------------------------------------------------

            builder.Services.AddApplicationServices(builder.Configuration);

            var app = builder.Build();

            // --------------------------------------------------
            // CRITICAL: Place this at the very top of the pipeline 
            // so it can catch exceptions thrown by any middleware or controllers below it.
            // --------------------------------------------------

            app.UseMiddleware<CorrelationIdMiddleware>();

            // Serilog request logging
            app.UseCustomSerilogRequestLogging();

            //DON'T DO THIS as GlobalExceptionHandler handles error and redirection
            //app.UseExceptionHandler("/Home/Error");

            app.UseMiddleware<GlobalExceptionHandler>();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                // --------------------------------------------------
                //Stands for HTTP Strict Transport Security.
                //It tells web browsers that your site should only be accessed via HTTPS, forcing secure connections
                // --------------------------------------------------
                app.UseHsts();
            }

            //app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
