namespace IoTAdapter.Domain.Contracts;

/// <summary>
/// Marks a domain entity as version-aware.
/// Every domain model carries provenance info about which protocol version produced it.
/// </summary>
public interface IVersionedEntity
{
    VersionInfo SourceVersion { get; }
}
