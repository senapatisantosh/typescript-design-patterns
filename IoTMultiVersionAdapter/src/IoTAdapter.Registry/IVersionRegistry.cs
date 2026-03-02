using IoTAdapter.Adapters;
using IoTAdapter.Domain.Models;

namespace IoTAdapter.Registry;

/// <summary>
/// Central registry for managing protocol version lifecycles and adapter resolution.
/// Interface Segregation: consumers only see what they need.
/// </summary>
public interface IVersionRegistry
{
    void Register(IProtocolAdapter adapter);
    void Deprecate(string version);
    void Decommission(string version);
    void Reactivate(string version);

    IProtocolAdapter ResolveAdapter(string version);
    DeviceTelemetry AdaptMessage(string version, object message);

    VersionDescriptor? GetDescriptor(string version);
    IReadOnlyList<VersionDescriptor> GetActiveVersions();
    IReadOnlyList<VersionDescriptor> GetAllVersions();
    bool IsVersionActive(string version);
}
