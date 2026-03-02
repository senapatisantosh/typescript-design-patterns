using IoTAdapter.CodeGen;
using IoTAdapter.Domain.Models;
using IoTAdapter.Proto.V1;
using IoTAdapter.Proto.V2;
using FluentAssertions;
using Xunit;

namespace IoTAdapter.Tests.CodeGen;

public class AdapterCodeGeneratorTests
{
    private readonly AdapterCodeGenerator _generator = new();

    [Fact]
    public void GenerateAdapterStub_Should_Produce_Valid_Class_Structure()
    {
        var code = _generator.GenerateAdapterStub(
            typeof(DeviceTelemetryV2Message), "2.0", "IoTAdapter.Adapters.V2");

        code.Should().Contain("class V20TelemetryAdapter");
        code.Should().Contain("ProtocolAdapterBase<DeviceTelemetryV2Message>");
        code.Should().Contain("\"2.0\"");
        code.Should().Contain("MapToDomain");
    }

    [Fact]
    public void GenerateAdapterStub_Should_List_Source_Properties()
    {
        var code = _generator.GenerateAdapterStub(
            typeof(DeviceTelemetryV1Message), "1.0", "IoTAdapter.Adapters.V1");

        code.Should().Contain("source.DeviceId");
        code.Should().Contain("source.Temperature");
        code.Should().Contain("source.Humidity");
        code.Should().Contain("source.BatteryLevel");
        code.Should().Contain("source.Status");
        code.Should().Contain("source.Timestamp");
    }

    [Fact]
    public void GenerateDomainWidening_Should_Detect_New_Fields()
    {
        // V2 has fields not in domain model like ConnectionProtocol (as the proto enum type)
        var code = _generator.GenerateDomainWidening(
            typeof(DeviceTelemetry), typeof(DeviceTelemetryV2Message), "IoTAdapter.Domain.Models");

        // Should suggest fields that exist in V2 proto but not in the domain model
        code.Should().NotBeEmpty();
    }

    [Fact]
    public void GenerateDriftTestStub_Should_Produce_Test_Class()
    {
        var code = _generator.GenerateDriftTestStub(
            "1.0", "2.0",
            typeof(DeviceTelemetryV1Message),
            typeof(DeviceTelemetryV2Message));

        code.Should().Contain("DriftTest_1_0_to_2_0");
        code.Should().Contain("[Fact]");
        code.Should().Contain("SchemaDriftDetector");
        code.Should().Contain("Assert.NotNull(report)");
    }
}
