using IoTAdapter.Domain.Enums;

namespace IoTAdapter.Domain.Models;

/// <summary>
/// A single sensor reading from a device.
/// V1: Derived from flat temperature/humidity fields
/// V2: Directly from sensor_readings array
/// </summary>
public sealed record SensorReading
{
    public required SensorType Type { get; init; }
    public required double Value { get; init; }
    public string? Unit { get; init; }
    public DateTimeOffset? ReadAt { get; init; }
}
