namespace IoTAdapter.SchemaDrift.Models;

/// <summary>
/// Describes a single schema change between two protocol versions.
/// </summary>
public sealed record FieldChange
{
    public required ChangeType ChangeType { get; init; }
    public required string Description { get; init; }

    /// <summary>Source field(s) in the old version. Empty for additions.</summary>
    public IReadOnlyList<string> SourceFields { get; init; } = [];

    /// <summary>Target field(s) in the new version. Empty for removals.</summary>
    public IReadOnlyList<string> TargetFields { get; init; } = [];

    /// <summary>Type in the old version (for TypeChanged).</summary>
    public string? OldType { get; init; }

    /// <summary>Type in the new version (for TypeChanged).</summary>
    public string? NewType { get; init; }

    /// <summary>Whether this change is considered breaking.</summary>
    public bool IsBreaking { get; init; }
}
