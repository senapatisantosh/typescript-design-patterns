namespace IoTAdapter.CodeGen;

/// <summary>
/// Interface for generating C# code artifacts from proto schemas and drift reports.
/// </summary>
public interface ICodeGenerator
{
    string GenerateAdapterStub(Type protoMessageType, string version, string targetNamespace);
    string GenerateDomainWidening(Type existingDomainType, Type newProtoType, string targetNamespace);
    string GenerateDriftTestStub(string baseVersion, string compareVersion, Type baseType, Type compareType);
}
