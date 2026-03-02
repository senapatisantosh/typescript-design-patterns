using IoTAdapter.Adapters;
using IoTAdapter.Adapters.V1;
using IoTAdapter.Adapters.V2;
using IoTAdapter.CodeGen;
using IoTAdapter.SchemaDrift;
using Microsoft.Extensions.DependencyInjection;

namespace IoTAdapter.Registry;

/// <summary>
/// DI registration for all IoT adapter services.
/// Shows how to wire up multi-version support in a real distributed system.
///
/// Usage in Program.cs / Startup.cs:
///   services.AddIoTAdapters();
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIoTAdapters(this IServiceCollection services)
    {
        // Register the version registry as a singleton (thread-safe)
        services.AddSingleton<IVersionRegistry>(sp =>
        {
            var registry = new VersionRegistry();

            // Register all active protocol adapters
            foreach (var adapter in sp.GetServices<IProtocolAdapter>())
            {
                registry.Register(adapter);
            }

            return registry;
        });

        // Register individual adapters — add new versions here
        services.AddSingleton<IProtocolAdapter, V1TelemetryAdapter>();
        services.AddSingleton<IProtocolAdapter, V2TelemetryAdapter>();
        // services.AddSingleton<IProtocolAdapter, V3TelemetryAdapter>(); // Future

        // Register cross-cutting services
        services.AddSingleton<ISchemaDriftDetector, SchemaDriftDetector>();
        services.AddSingleton<ICodeGenerator, AdapterCodeGenerator>();

        return services;
    }

    /// <summary>
    /// Decommissions a version during startup (e.g., from config).
    /// </summary>
    public static IServiceCollection DecommissionVersion(
        this IServiceCollection services, string version)
    {
        services.AddSingleton<IVersionDecommission>(new VersionDecommission(version));
        return services;
    }
}

public interface IVersionDecommission
{
    string Version { get; }
}

internal sealed record VersionDecommission(string Version) : IVersionDecommission;
