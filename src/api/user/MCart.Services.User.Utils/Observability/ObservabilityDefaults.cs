using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MCart.Services.User.Utils.Observability
{
    public static class ObservabilityDefaults
    {
        public static IServiceCollection AddObservability(this IServiceCollection services,
                                                               IConfiguration configuration,
                                                               string[] activitySources,
                                                               string[] meterNames)
        {
            // 1. Bind and Register Options
            var options = new ObservabilityOptions();
            configuration.GetSection(ObservabilityOptions.SectionName).Bind(options);

            // Register it in DI so other services can use these settings if needed
            services.Configure<ObservabilityOptions>(configuration.GetSection(ObservabilityOptions.SectionName));

            // 1. Standardized Resource Attributes (The "Identity" of the service)
            var resourceBuilder = ResourceBuilder.CreateDefault()
                                                 .AddService(options.ServiceName)
                                                 .AddAttributes(new Dictionary<string, object>
                                                 {
                                                     ["deployment.environment"] = configuration["ASPNETCORE_ENVIRONMENT"] ?? "Development",
                                                     ["team.owner"] = options.Team,
                                                     ["microservices.version"] = options.Team
                                                 });

            var otlpEndpoint = new Uri(options.OtlpEndpoint);

            var otelBuilder = services.AddOpenTelemetry()
                                      .ConfigureResource(resource => resource.AddService(options.ServiceName));

            // PILLAR 1: TRACING (The Journey)
            if (options.ExportTraces)
            {
                otelBuilder.WithTracing(tracing =>
                {
                    tracing.SetResourceBuilder(resourceBuilder)
                        .AddAspNetCoreInstrumentation(o =>
                        {
                            o.RecordException = true;
                            o.Filter = (httpContext) =>
                            {
                                var path = httpContext.Request.Path.Value;
                                return path != null && !path.Contains("health", StringComparison.OrdinalIgnoreCase);
                            };
                        })
                        .AddHttpClientInstrumentation() // Industry standard for cross-service calls
                        .AddEntityFrameworkCoreInstrumentation(options =>
                        {
                            options.EnrichWithIDbCommand = (activity, command) =>
                            {
                                var stateDisplayName = $"{command.CommandType} main";
                                activity.DisplayName = stateDisplayName;
                                activity.SetTag("db.name", stateDisplayName);
                            };
                        })
                        .AddOtlpExporter(o => o.Endpoint = otlpEndpoint);

                    // Register the dynamic domain sources
                    foreach (var source in activitySources) tracing.AddSource(source);
                });
            }
            
            // PILLAR 2: METRICS (The Scoreboard)
            if (options.ExportMetrics)
            {
                otelBuilder.WithMetrics(metrics =>
                {
                    metrics.SetResourceBuilder(resourceBuilder)
                        .AddAspNetCoreInstrumentation()
                        .AddRuntimeInstrumentation() // CPU, RAM, ThreadPool
                        .AddHttpClientInstrumentation()
                        .AddOtlpExporter(o => o.Endpoint = otlpEndpoint);

                    // Register the dynamic domain meters
                    foreach (var meter in meterNames) metrics.AddMeter(meter);
                });
            }
                   
            // PILLAR 3: LOGGING (Structured Data)
            if (options.ExportLogs)
            {
                otelBuilder.WithLogging(logging =>
                {
                    logging.SetResourceBuilder(resourceBuilder)
                           .AddOtlpExporter(o => o.Endpoint = otlpEndpoint);
                }, options =>
                {
                    options.IncludeFormattedMessage = true;
                    options.IncludeScopes = true;
                    options.ParseStateValues = true;
                });
            }
            
            return services;
        }
    }
}
