namespace IoTAdapter.Domain.Models;

/// <summary>
/// Extended device metadata. Widened to accommodate fields from any version.
/// </summary>
public sealed record DeviceMetadata
{
    public string? FirmwareVersion { get; init; }
    public string? HardwareRevision { get; init; }
    public string? Manufacturer { get; init; }
    public IReadOnlyDictionary<string, string> Tags { get; init; } = new Dictionary<string, string>();
}
