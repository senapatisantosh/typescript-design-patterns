using System.Reflection;
using IoTAdapter.SchemaDrift.Models;

namespace IoTAdapter.SchemaDrift;

/// <summary>
/// Reflection-based schema drift detector.
/// Compares proto-generated message types to identify structural changes.
///
/// Detects:
/// - Added fields (present in new, absent in old)
/// - Removed fields (present in old, absent in new)
/// - Type changes (same-name field with different type)
/// - Structural changes (flat ↔ nested, scalar ↔ collection)
/// </summary>
public sealed class SchemaDriftDetector : ISchemaDriftDetector
{
    private readonly IReadOnlyDictionary<string, string> _knownRenames;

    /// <param name="knownRenames">
    /// Known field renames between versions (old name → new name).
    /// Without this hint, renames appear as an add + remove.
    /// </param>
    public SchemaDriftDetector(IReadOnlyDictionary<string, string>? knownRenames = null)
    {
        _knownRenames = knownRenames ?? new Dictionary<string, string>();
    }

    public DriftReport Compare<TBase, TCompare>(string baseVersion, string compareVersion)
        => Compare(typeof(TBase), typeof(TCompare), baseVersion, compareVersion);

    public DriftReport Compare(Type baseType, Type compareType, string baseVersion, string compareVersion)
    {
        var baseProps = GetPropertyMap(baseType);
        var compareProps = GetPropertyMap(compareType);
        var changes = new List<FieldChange>();

        var matchedBase = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var matchedCompare = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Detect renames (using known rename map)
        foreach (var (oldName, newName) in _knownRenames)
        {
            if (baseProps.ContainsKey(oldName) && compareProps.ContainsKey(newName))
            {
                matchedBase.Add(oldName);
                matchedCompare.Add(newName);

                var baseProp = baseProps[oldName];
                var compareProp = compareProps[newName];

                changes.Add(new FieldChange
                {
                    ChangeType = ChangeType.FieldRenamed,
                    Description = $"Field '{oldName}' renamed to '{newName}'",
                    SourceFields = [oldName],
                    TargetFields = [newName],
                    IsBreaking = true
                });

                // Also check if the type changed during rename
                if (!AreTypesCompatible(baseProp.PropertyType, compareProp.PropertyType))
                {
                    changes.Add(new FieldChange
                    {
                        ChangeType = ChangeType.TypeChanged,
                        Description = $"Field '{oldName}' (now '{newName}') changed type from " +
                                      $"'{FormatType(baseProp.PropertyType)}' to '{FormatType(compareProp.PropertyType)}'",
                        SourceFields = [oldName],
                        TargetFields = [newName],
                        OldType = FormatType(baseProp.PropertyType),
                        NewType = FormatType(compareProp.PropertyType),
                        IsBreaking = true
                    });
                }
            }
        }

        // 2. Detect matching fields (same name) with possible type changes
        foreach (var (name, baseProp) in baseProps)
        {
            if (matchedBase.Contains(name)) continue;

            if (compareProps.TryGetValue(name, out var compareProp))
            {
                matchedBase.Add(name);
                matchedCompare.Add(name);

                if (!AreTypesCompatible(baseProp.PropertyType, compareProp.PropertyType))
                {
                    var isNested = !baseProp.PropertyType.IsPrimitive &&
                                   baseProp.PropertyType != typeof(string) &&
                                   compareProp.PropertyType.IsClass &&
                                   compareProp.PropertyType != typeof(string);

                    changes.Add(new FieldChange
                    {
                        ChangeType = isNested ? ChangeType.FieldNested : ChangeType.TypeChanged,
                        Description = $"Field '{name}' type changed from " +
                                      $"'{FormatType(baseProp.PropertyType)}' to '{FormatType(compareProp.PropertyType)}'",
                        SourceFields = [name],
                        TargetFields = [name],
                        OldType = FormatType(baseProp.PropertyType),
                        NewType = FormatType(compareProp.PropertyType),
                        IsBreaking = true
                    });
                }
            }
        }

        // 3. Removed fields (in base but not in compare, and not renamed)
        foreach (var (name, prop) in baseProps)
        {
            if (matchedBase.Contains(name)) continue;

            changes.Add(new FieldChange
            {
                ChangeType = ChangeType.FieldRemoved,
                Description = $"Field '{name}' ({FormatType(prop.PropertyType)}) removed in {compareVersion}",
                SourceFields = [name],
                TargetFields = [],
                OldType = FormatType(prop.PropertyType),
                IsBreaking = true
            });
        }

        // 4. Added fields (in compare but not in base, and not renamed)
        foreach (var (name, prop) in compareProps)
        {
            if (matchedCompare.Contains(name)) continue;

            changes.Add(new FieldChange
            {
                ChangeType = ChangeType.FieldAdded,
                Description = $"Field '{name}' ({FormatType(prop.PropertyType)}) added in {compareVersion}",
                SourceFields = [],
                TargetFields = [name],
                NewType = FormatType(prop.PropertyType),
                IsBreaking = false
            });
        }

        return new DriftReport
        {
            BaseVersion = baseVersion,
            CompareVersion = compareVersion,
            GeneratedAt = DateTimeOffset.UtcNow,
            Changes = changes
        };
    }

    private static Dictionary<string, PropertyInfo> GetPropertyMap(Type type)
        => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .ToDictionary(p => p.Name, p => p, StringComparer.OrdinalIgnoreCase);

    private static bool AreTypesCompatible(Type a, Type b)
    {
        if (a == b) return true;

        // Handle nullable vs non-nullable
        var aUnderlying = Nullable.GetUnderlyingType(a) ?? a;
        var bUnderlying = Nullable.GetUnderlyingType(b) ?? b;
        return aUnderlying == bUnderlying;
    }

    private static string FormatType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying != null)
            return $"{underlying.Name}?";

        if (type.IsGenericType)
        {
            var generic = type.GetGenericTypeDefinition().Name;
            var args = string.Join(", ", type.GetGenericArguments().Select(FormatType));
            return $"{generic.Split('`')[0]}<{args}>";
        }

        return type.Name;
    }
}
