using IoTAdapter.Domain.Contracts;
using IoTAdapter.Domain.Enums;

namespace IoTAdapter.Domain.Models;

/// <summary>
/// Wide domain model for device telemetry — the canonical representation
/// that all protocol versions map into.
///
/// Design principles:
/// - Nullable properties for version-specific fields (won't break when absent)
/// - Collection types default to empty (not null)
/// - Enums include Unknown/catch-all values for forward compatibility
/// - Immutable record type prevents accidental mutation post-mapping
///
/// Version coverage:
/// V1: DeviceId, SensorReadings (from flat fields), BatteryPercentage, Status, Timestamp
/// V2: All V1 fields + Location, Metadata, ConnectionProtocol
/// </summary>
public sealed record DeviceTelemetry : IVersionedEntity
{
    // --- Core identity (all versions) ---
    public required string DeviceId { get; init; }

    // --- Sensor data (all versions, shape differs) ---
    public IReadOnlyList<SensorReading> SensorReadings { get; init; } = [];

    // --- Power info (all versions, nesting differs) ---
    public decimal? BatteryPercentage { get; init; }

    // --- Device state (all versions, type differs) ---
    public DeviceStatus Status { get; init; } = DeviceStatus.Unknown;

    // --- Temporal (all versions, field name differs) ---
    public DateTimeOffset Timestamp { get; init; }

    // --- Geo (V2+) ---
    public GeoLocation? Location { get; init; }

    // --- Extended metadata (V2+) ---
    public DeviceMetadata? Metadata { get; init; }

    // --- Connection info (V2+) ---
    public ConnectionProtocol? ConnectionProtocol { get; init; }

    // --- Provenance ---
    public required VersionInfo SourceVersion { get; init; }
}
