namespace IoTAdapter.SchemaDrift.Models;

/// <summary>
/// Complete report of schema drift between two protocol versions.
/// </summary>
public sealed record DriftReport
{
    public required string BaseVersion { get; init; }
    public required string CompareVersion { get; init; }
    public required DateTimeOffset GeneratedAt { get; init; }
    public required IReadOnlyList<FieldChange> Changes { get; init; }

    public int TotalChanges => Changes.Count;
    public int BreakingChanges => Changes.Count(c => c.IsBreaking);
    public bool HasBreakingChanges => Changes.Any(c => c.IsBreaking);

    public IReadOnlyList<FieldChange> Additions
        => Changes.Where(c => c.ChangeType == ChangeType.FieldAdded).ToList();

    public IReadOnlyList<FieldChange> Removals
        => Changes.Where(c => c.ChangeType == ChangeType.FieldRemoved).ToList();

    public IReadOnlyList<FieldChange> Renames
        => Changes.Where(c => c.ChangeType == ChangeType.FieldRenamed).ToList();

    public IReadOnlyList<FieldChange> TypeChanges
        => Changes.Where(c => c.ChangeType == ChangeType.TypeChanged).ToList();

    public string ToSummary()
    {
        var lines = new List<string>
        {
            $"Schema Drift Report: {BaseVersion} → {CompareVersion}",
            $"Generated: {GeneratedAt:O}",
            $"Total changes: {TotalChanges} ({BreakingChanges} breaking)",
            ""
        };

        foreach (var change in Changes)
        {
            var breaking = change.IsBreaking ? " [BREAKING]" : "";
            lines.Add($"  [{change.ChangeType}]{breaking} {change.Description}");
        }

        return string.Join(Environment.NewLine, lines);
    }
}
