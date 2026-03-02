using IoTAdapter.Domain.Contracts;
using IoTAdapter.Domain.Models;

namespace IoTAdapter.Adapters;

/// <summary>
/// Base class for all protocol adapters — DRY principle.
/// Handles common concerns: version tagging, validation, unmapped field tracking.
/// Subclasses only implement the version-specific mapping logic.
/// </summary>
public abstract class ProtocolAdapterBase<TSource> : IProtocolAdapter<TSource>
{
    public abstract string ProtocolVersion { get; }
    public abstract string AdapterName { get; }

    public bool CanHandle(string version)
        => string.Equals(version, ProtocolVersion, StringComparison.OrdinalIgnoreCase);

    public DeviceTelemetry Adapt(object source)
    {
        if (source is not TSource typed)
            throw new ArgumentException(
                $"Adapter '{AdapterName}' expects {typeof(TSource).Name} but received {source.GetType().Name}.");

        return Adapt(typed);
    }

    public DeviceTelemetry Adapt(TSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = MapToDomain(source);
        Validate(result);
        return result;
    }

    /// <summary>
    /// Version-specific mapping logic. Each adapter overrides this.
    /// </summary>
    protected abstract DeviceTelemetry MapToDomain(TSource source);

    /// <summary>
    /// Override to add version-specific validation rules.
    /// </summary>
    protected virtual void Validate(DeviceTelemetry result)
    {
        if (string.IsNullOrWhiteSpace(result.DeviceId))
            throw new InvalidOperationException($"[{AdapterName}] DeviceId must not be empty after mapping.");
    }

    /// <summary>
    /// Helper to build VersionInfo consistently across all adapters.
    /// </summary>
    protected VersionInfo CreateVersionInfo(IEnumerable<string>? unmappedFields = null)
        => VersionInfo.Create(ProtocolVersion, AdapterName, unmappedFields);
}
