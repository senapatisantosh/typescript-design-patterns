namespace IoTAdapter.Registry;

/// <summary>
/// Describes a registered protocol version and its current lifecycle status.
/// </summary>
public sealed record VersionDescriptor
{
    public required string Version { get; init; }
    public required VersionStatus Status { get; init; }
    public required Type MessageType { get; init; }
    public required string AdapterName { get; init; }
    public DateTimeOffset RegisteredAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeprecatedAt { get; init; }
    public DateTimeOffset? DecommissionedAt { get; init; }
}
