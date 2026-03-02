using System.Reflection;
using System.Text;

namespace IoTAdapter.CodeGen;

/// <summary>
/// Generates C# adapter scaffolding from proto-generated message types.
/// Produces compilable stubs that developers fill in with mapping logic.
///
/// Usage:
///   var gen = new AdapterCodeGenerator();
///   string code = gen.GenerateAdapterStub(typeof(DeviceTelemetryV3Message), "3.0", "IoTAdapter.Adapters.V3");
///   File.WriteAllText("V3TelemetryAdapter.cs", code);
/// </summary>
public sealed class AdapterCodeGenerator : ICodeGenerator
{
    public string GenerateAdapterStub(Type protoMessageType, string version, string targetNamespace)
    {
        var className = $"V{version.Replace(".", "")}TelemetryAdapter";
        var props = protoMessageType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        var sb = new StringBuilder();
        sb.AppendLine("using IoTAdapter.Domain.Enums;");
        sb.AppendLine("using IoTAdapter.Domain.Models;");
        sb.AppendLine($"using {protoMessageType.Namespace};");
        sb.AppendLine();
        sb.AppendLine($"namespace {targetNamespace};");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {className} : ProtocolAdapterBase<{protoMessageType.Name}>");
        sb.AppendLine("{");
        sb.AppendLine($"    public override string ProtocolVersion => \"{version}\";");
        sb.AppendLine($"    public override string AdapterName => nameof({className});");
        sb.AppendLine();
        sb.AppendLine($"    protected override DeviceTelemetry MapToDomain({protoMessageType.Name} source)");
        sb.AppendLine("    {");
        sb.AppendLine("        return new DeviceTelemetry");
        sb.AppendLine("        {");
        sb.AppendLine("            // TODO: Map each proto field to the domain model.");
        sb.AppendLine("            // Available source fields:");

        foreach (var prop in props)
        {
            sb.AppendLine($"            //   source.{prop.Name} ({FormatType(prop.PropertyType)})");
        }

        sb.AppendLine();
        sb.AppendLine("            DeviceId = string.Empty, // TODO: map identity field");
        sb.AppendLine("            SensorReadings = [],     // TODO: map sensor data");
        sb.AppendLine("            SourceVersion = CreateVersionInfo()");
        sb.AppendLine("        };");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }

    public string GenerateDomainWidening(Type existingDomainType, Type newProtoType, string targetNamespace)
    {
        var domainProps = existingDomainType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newProps = newProtoType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => !domainProps.Contains(p.Name))
            .ToList();

        if (newProps.Count == 0)
            return "// No new fields detected that require domain widening.";

        var sb = new StringBuilder();
        sb.AppendLine("// Suggested domain model additions for new proto fields:");
        sb.AppendLine("// Add these properties to DeviceTelemetry.cs");
        sb.AppendLine();

        foreach (var prop in newProps)
        {
            var domainType = MapToDomainType(prop.PropertyType);
            sb.AppendLine($"    /// <summary>New in protocol version. Maps from {newProtoType.Name}.{prop.Name}</summary>");
            sb.AppendLine($"    public {domainType}? {prop.Name} {{ get; init; }}");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    public string GenerateDriftTestStub(string baseVersion, string compareVersion, Type baseType, Type compareType)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using IoTAdapter.SchemaDrift;");
        sb.AppendLine("using Xunit;");
        sb.AppendLine();
        sb.AppendLine($"// Auto-generated drift test for {baseVersion} → {compareVersion}");
        sb.AppendLine($"public class DriftTest_{baseVersion.Replace(".", "_")}_to_{compareVersion.Replace(".", "_")}");
        sb.AppendLine("{");
        sb.AppendLine("    [Fact]");
        sb.AppendLine("    public void Drift_Should_Match_Expected_Changes()");
        sb.AppendLine("    {");
        sb.AppendLine("        var detector = new SchemaDriftDetector();");
        sb.AppendLine($"        var report = detector.Compare<{baseType.Name}, {compareType.Name}>(\"{baseVersion}\", \"{compareVersion}\");");
        sb.AppendLine();
        sb.AppendLine("        // TODO: Assert expected changes");
        sb.AppendLine("        Assert.NotNull(report);");
        sb.AppendLine("        Assert.True(report.TotalChanges > 0, \"Expected schema drift between versions\");");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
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

    private static string MapToDomainType(Type protoType)
    {
        if (protoType == typeof(string)) return "string";
        if (protoType == typeof(int) || protoType == typeof(long)) return "long";
        if (protoType == typeof(double) || protoType == typeof(float)) return "decimal";
        if (protoType == typeof(bool)) return "bool";
        if (protoType.IsEnum) return protoType.Name;

        if (protoType.IsGenericType && protoType.GetGenericTypeDefinition() == typeof(List<>))
        {
            var inner = MapToDomainType(protoType.GetGenericArguments()[0]);
            return $"IReadOnlyList<{inner}>";
        }

        return protoType.Name;
    }
}
