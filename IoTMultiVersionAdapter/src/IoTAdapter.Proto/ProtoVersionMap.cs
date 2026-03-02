using System.Collections.Frozen;

namespace IoTAdapter.Proto;

/// <summary>
/// Central mapping of protocol version strings to their proto message types.
/// Used by registry, drift detection, and code generation.
/// </summary>
public static class ProtoVersionMap
{
    public const string V1 = "1.0";
    public const string V2 = "2.0";

    private static readonly FrozenDictionary<string, Type> VersionToMessageType =
        new Dictionary<string, Type>
        {
            [V1] = typeof(V1.DeviceTelemetryV1Message),
            [V2] = typeof(V2.DeviceTelemetryV2Message)
        }.ToFrozenDictionary();

    public static Type? GetMessageType(string version)
        => VersionToMessageType.GetValueOrDefault(version);

    public static IEnumerable<string> SupportedVersions => VersionToMessageType.Keys;
}
