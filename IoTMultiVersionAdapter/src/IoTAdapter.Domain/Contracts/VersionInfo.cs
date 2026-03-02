namespace IoTAdapter.Domain.Contracts;

/// <summary>
/// Tracks the provenance of a domain entity — which protocol version and adapter produced it.
/// </summary>
public sealed record VersionInfo
{
    public required string ProtocolVersion { get; init; }
    public required string AdapterName { get; init; }
    public DateTimeOffset AdaptedAt { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyList<string> UnmappedFields { get; init; } = [];

    public static VersionInfo Create(string version, string adapter, IEnumerable<string>? unmappedFields = null)
        => new()
        {
            ProtocolVersion = version,
            AdapterName = adapter,
            UnmappedFields = unmappedFields?.ToList() ?? []
        };
}
