using IoTAdapter.Adapters.V1;
using IoTAdapter.Adapters.V2;
using IoTAdapter.Domain.Enums;
using IoTAdapter.Proto.V1;
using IoTAdapter.Proto.V2;
using IoTAdapter.Registry;
using IoTAdapter.SchemaDrift;
using IoTAdapter.CodeGen;
using FluentAssertions;
using Xunit;

namespace IoTAdapter.Tests.Integration;

/// <summary>
/// End-to-end tests demonstrating the full multi-version pipeline:
/// Register adapters → Receive messages → Route to correct adapter → Get unified domain model
/// </summary>
public class MultiVersionIntegrationTests
{
    [Fact]
    public void Full_Pipeline_Should_Handle_Both_Versions_Simultaneously()
    {
        // Arrange: set up registry with both versions
        var registry = new VersionRegistry();
        registry.Register(new V1TelemetryAdapter());
        registry.Register(new V2TelemetryAdapter());

        var v1Message = new DeviceTelemetryV1Message
        {
            DeviceId = "sensor-floor-3",
            Temperature = 21.5,
            Humidity = 45.0,
            BatteryLevel = 72.0,
            Status = "online",
            Timestamp = DateTimeOffset.Parse("2025-03-01T08:00:00Z").ToUnixTimeMilliseconds()
        };

        var v2Message = new DeviceTelemetryV2Message
        {
            DeviceUuid = "uuid-sensor-floor-5",
            SensorReadings =
            [
                new SensorReadingV2Message
                {
                    SensorType = SensorTypeV2.SensorTypeTemperature,
                    Value = 23.0,
                    Unit = "celsius",
                    ReadAt = DateTimeOffset.Parse("2025-07-15T14:00:00Z").ToUnixTimeMilliseconds()
                }
            ],
            PowerInfo = new PowerInfoV2Message { BatteryPercentage = 95.0 },
            DeviceState = DeviceStateV2.DeviceStateActive,
            RecordedAt = DateTimeOffset.Parse("2025-07-15T14:00:00Z").ToUnixTimeMilliseconds(),
            FirmwareVersion = "2.1.0",
            GeoLocation = new GeoLocationV2Message { Latitude = 37.7749, Longitude = -122.4194 },
            ConnectionProtocol = ConnectionProtocolV2.ConnectionProtocolMqtt
        };

        // Act: both messages go through the same registry
        var domainV1 = registry.AdaptMessage("1.0", v1Message);
        var domainV2 = registry.AdaptMessage("2.0", v2Message);

        // Assert: both produce valid domain models with correct provenance
        domainV1.DeviceId.Should().Be("sensor-floor-3");
        domainV1.Status.Should().Be(DeviceStatus.Online);
        domainV1.SensorReadings.Should().HaveCount(2); // temp + humidity from flat fields
        domainV1.Location.Should().BeNull(); // V1 doesn't have location
        domainV1.SourceVersion.ProtocolVersion.Should().Be("1.0");

        domainV2.DeviceId.Should().Be("uuid-sensor-floor-5");
        domainV2.Status.Should().Be(DeviceStatus.Online);
        domainV2.SensorReadings.Should().HaveCount(1);
        domainV2.Location.Should().NotBeNull();
        domainV2.Location!.Latitude.Should().Be(37.7749);
        domainV2.Metadata!.FirmwareVersion.Should().Be("2.1.0");
        domainV2.ConnectionProtocol.Should().Be(ConnectionProtocol.Mqtt);
        domainV2.SourceVersion.ProtocolVersion.Should().Be("2.0");
    }

    [Fact]
    public void Decommission_V1_Should_Block_V1_But_Allow_V2()
    {
        var registry = new VersionRegistry();
        registry.Register(new V1TelemetryAdapter());
        registry.Register(new V2TelemetryAdapter());

        // Decommission V1
        registry.Decommission("1.0");

        // V1 messages should be rejected
        var v1Message = new DeviceTelemetryV1Message
        {
            DeviceId = "old-device",
            Temperature = 20.0,
            Humidity = 50.0,
            BatteryLevel = 80.0,
            Status = "online",
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var v1Action = () => registry.AdaptMessage("1.0", v1Message);
        v1Action.Should().Throw<InvalidOperationException>();

        // V2 messages should still work
        var v2Message = new DeviceTelemetryV2Message
        {
            DeviceUuid = "new-device",
            DeviceState = DeviceStateV2.DeviceStateActive,
            RecordedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            FirmwareVersion = "2.0.0",
            ConnectionProtocol = ConnectionProtocolV2.ConnectionProtocolHttp
        };

        var result = registry.AdaptMessage("2.0", v2Message);
        result.DeviceId.Should().Be("new-device");
    }

    [Fact]
    public void Schema_Drift_Should_Detect_All_V1_To_V2_Changes()
    {
        var renames = new Dictionary<string, string>
        {
            ["DeviceId"] = "DeviceUuid",
            ["Timestamp"] = "RecordedAt"
        };

        var detector = new SchemaDriftDetector(renames);
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        // Should detect the known renames
        report.Renames.Should().HaveCount(2);

        // Should detect removed fields (Temperature, Humidity, BatteryLevel, Status)
        report.Removals.Should().NotBeEmpty();

        // Should detect added fields (SensorReadings, PowerInfo, GeoLocation, etc.)
        report.Additions.Should().NotBeEmpty();

        // Overall should have breaking changes
        report.HasBreakingChanges.Should().BeTrue();
        report.BreakingChanges.Should().BeGreaterThan(0);
    }

    [Fact]
    public void CodeGen_Should_Produce_Adapter_Stub_For_New_Version()
    {
        var generator = new AdapterCodeGenerator();

        var code = generator.GenerateAdapterStub(
            typeof(DeviceTelemetryV2Message),
            "2.0",
            "IoTAdapter.Adapters.V2");

        // Generated code should be a valid starting point
        code.Should().Contain("class");
        code.Should().Contain("MapToDomain");
        code.Should().Contain("DeviceUuid");
        code.Should().Contain("SensorReadings");
    }

    [Fact]
    public void Version_Lifecycle_Full_Journey()
    {
        var registry = new VersionRegistry();
        registry.Register(new V1TelemetryAdapter());
        registry.Register(new V2TelemetryAdapter());

        // Both active
        registry.GetActiveVersions().Should().HaveCount(2);

        // Deprecate V1 (still functional, but flagged)
        registry.Deprecate("1.0");
        registry.GetDescriptor("1.0")!.Status.Should().Be(VersionStatus.Deprecated);
        registry.GetActiveVersions().Should().HaveCount(1);

        // V1 still works when deprecated
        var v1Msg = new DeviceTelemetryV1Message
        {
            DeviceId = "d1", Temperature = 20, Humidity = 50,
            BatteryLevel = 80, Status = "online",
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        var result = registry.AdaptMessage("1.0", v1Msg);
        result.Should().NotBeNull();

        // Decommission V1 (no longer functional)
        registry.Decommission("1.0");
        registry.GetDescriptor("1.0")!.Status.Should().Be(VersionStatus.Decommissioned);

        var action = () => registry.AdaptMessage("1.0", v1Msg);
        action.Should().Throw<InvalidOperationException>();

        // Reactivate V1 if needed (rollback)
        registry.Reactivate("1.0");
        registry.IsVersionActive("1.0").Should().BeTrue();
        registry.AdaptMessage("1.0", v1Msg).Should().NotBeNull();
    }
}
