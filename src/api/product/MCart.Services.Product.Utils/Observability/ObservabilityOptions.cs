using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.Product.Utils.Observability
{
    public sealed class ObservabilityOptions
    {
        // The key in appsettings.json
        public const string SectionName = "Observability";

        public string ServiceName { get; init; } = "MCart-Unknown-Service";
        public string OtlpEndpoint { get; init; } = "http://localhost:4317";

        // Industrial standard: Add flags to enable/disable pillars without code changes
        public bool ExportTraces { get; init; } = true;
        public bool ExportMetrics { get; init; } = true;
        public bool ExportLogs { get; init; } = true;

        // Standard tags for multi-tenant environments
        public string Team { get; init; } = "MCart-Core-Team";
        public string Version { get; init; } = "1.0.0";
    }
}
