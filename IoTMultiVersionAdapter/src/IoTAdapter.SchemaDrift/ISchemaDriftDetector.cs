using IoTAdapter.SchemaDrift.Models;

namespace IoTAdapter.SchemaDrift;

/// <summary>
/// Detects schema differences between two protocol versions using reflection.
/// </summary>
public interface ISchemaDriftDetector
{
    DriftReport Compare(Type baseType, Type compareType, string baseVersion, string compareVersion);
    DriftReport Compare<TBase, TCompare>(string baseVersion, string compareVersion);
}
