using System.Collections.Concurrent;
using IoTAdapter.Adapters;
using IoTAdapter.Domain.Models;

namespace IoTAdapter.Registry;

/// <summary>
/// Thread-safe version registry managing protocol adapter lifecycles.
///
/// Supports:
/// - Register new versions with their adapters
/// - Deprecate versions (still functional, logs warnings)
/// - Decommission versions (adapter removed, messages rejected)
/// - Reactivate previously deprecated versions
///
/// Adding a new version: Register(new V3Adapter())
/// Removing a version: Decommission("3.0") → adapter is removed
/// </summary>
public sealed class VersionRegistry : IVersionRegistry
{
    private readonly ConcurrentDictionary<string, RegistrationEntry> _entries = new();

    public void Register(IProtocolAdapter adapter)
    {
        ArgumentNullException.ThrowIfNull(adapter);

        var entry = new RegistrationEntry(adapter, VersionStatus.Active, DateTimeOffset.UtcNow);

        if (!_entries.TryAdd(adapter.ProtocolVersion, entry))
            throw new InvalidOperationException(
                $"Version '{adapter.ProtocolVersion}' is already registered. " +
                "Decommission it first if you want to re-register with a different adapter.");
    }

    public void Deprecate(string version)
    {
        var entry = GetEntryOrThrow(version);
        if (entry.Status == VersionStatus.Decommissioned)
            throw new InvalidOperationException($"Cannot deprecate decommissioned version '{version}'.");

        _entries[version] = entry with
        {
            Status = VersionStatus.Deprecated,
            DeprecatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Decommission(string version)
    {
        var entry = GetEntryOrThrow(version);
        _entries[version] = entry with
        {
            Status = VersionStatus.Decommissioned,
            DecommissionedAt = DateTimeOffset.UtcNow
        };
    }

    public void Reactivate(string version)
    {
        var entry = GetEntryOrThrow(version);
        if (entry.Status == VersionStatus.Active)
            return;

        _entries[version] = entry with
        {
            Status = VersionStatus.Active,
            DeprecatedAt = null,
            DecommissionedAt = null
        };
    }

    public IProtocolAdapter ResolveAdapter(string version)
    {
        var entry = GetEntryOrThrow(version);

        if (entry.Status == VersionStatus.Decommissioned)
            throw new InvalidOperationException(
                $"Version '{version}' has been decommissioned and can no longer process messages.");

        return entry.Adapter;
    }

    public DeviceTelemetry AdaptMessage(string version, object message)
    {
        var adapter = ResolveAdapter(version);
        return adapter.Adapt(message);
    }

    public VersionDescriptor? GetDescriptor(string version)
    {
        if (!_entries.TryGetValue(version, out var entry))
            return null;

        return ToDescriptor(version, entry);
    }

    public IReadOnlyList<VersionDescriptor> GetActiveVersions()
        => _entries
            .Where(kvp => kvp.Value.Status == VersionStatus.Active)
            .Select(kvp => ToDescriptor(kvp.Key, kvp.Value))
            .ToList();

    public IReadOnlyList<VersionDescriptor> GetAllVersions()
        => _entries
            .Select(kvp => ToDescriptor(kvp.Key, kvp.Value))
            .OrderBy(d => d.Version)
            .ToList();

    public bool IsVersionActive(string version)
        => _entries.TryGetValue(version, out var entry) && entry.Status == VersionStatus.Active;

    private RegistrationEntry GetEntryOrThrow(string version)
    {
        if (!_entries.TryGetValue(version, out var entry))
            throw new KeyNotFoundException($"Version '{version}' is not registered.");
        return entry;
    }

    private static VersionDescriptor ToDescriptor(string version, RegistrationEntry entry) => new()
    {
        Version = version,
        Status = entry.Status,
        MessageType = entry.Adapter.GetType().BaseType?.GetGenericArguments().FirstOrDefault()
                      ?? typeof(object),
        AdapterName = entry.Adapter.AdapterName,
        RegisteredAt = entry.RegisteredAt,
        DeprecatedAt = entry.DeprecatedAt,
        DecommissionedAt = entry.DecommissionedAt
    };

    private sealed record RegistrationEntry(
        IProtocolAdapter Adapter,
        VersionStatus Status,
        DateTimeOffset RegisteredAt,
        DateTimeOffset? DeprecatedAt = null,
        DateTimeOffset? DecommissionedAt = null);
}
