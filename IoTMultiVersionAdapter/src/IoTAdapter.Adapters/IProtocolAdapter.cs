using IoTAdapter.Domain.Models;

namespace IoTAdapter.Adapters;

/// <summary>
/// Non-generic adapter interface for runtime dispatch.
/// The registry uses this to store adapters of different source types in a single collection.
/// </summary>
public interface IProtocolAdapter
{
    string ProtocolVersion { get; }
    string AdapterName { get; }
    bool CanHandle(string version);
    DeviceTelemetry Adapt(object source);
}

/// <summary>
/// Strongly-typed adapter interface.
/// Each protocol version implements this with its specific proto-generated message type.
///
/// Open/Closed Principle: New versions = new adapter class, zero changes to existing code.
/// Liskov Substitution: All adapters are interchangeable through the interface.
/// </summary>
public interface IProtocolAdapter<in TSource> : IProtocolAdapter
{
    DeviceTelemetry Adapt(TSource source);
}
