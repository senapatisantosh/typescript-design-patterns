using IoTAdapter.Adapters.V2;
using IoTAdapter.Domain.Enums;
using IoTAdapter.Proto.V2;
using FluentAssertions;
using Xunit;

namespace IoTAdapter.Tests.Adapters;

public class V2AdapterTests
{
    private readonly V2TelemetryAdapter _adapter = new();

    [Fact]
    public void Adapt_Should_Map_DeviceUuid_To_DeviceId()
    {
        var source = CreateV2Message(uuid: "uuid-abc-123");
        var result = _adapter.Adapt(source);
        result.DeviceId.Should().Be("uuid-abc-123");
    }

    [Fact]
    public void Adapt_Should_Map_SensorReadings_Collection()
    {
        var source = CreateV2Message(sensorReadings:
        [
            new SensorReadingV2Message
            {
                SensorType = SensorTypeV2.SensorTypeTemperature,
                Value = 25.5,
                Unit = "celsius",
                ReadAt = 1718444400000
            },
            new SensorReadingV2Message
            {
                SensorType = SensorTypeV2.SensorTypeHumidity,
                Value = 70.0,
                Unit = "percent"
            }
        ]);

        var result = _adapter.Adapt(source);

        result.SensorReadings.Should().HaveCount(2);
        result.SensorReadings[0].Type.Should().Be(SensorType.Temperature);
        result.SensorReadings[0].Value.Should().Be(25.5);
        result.SensorReadings[1].Type.Should().Be(SensorType.Humidity);
    }

    [Fact]
    public void Adapt_Should_Map_PowerInfo_To_BatteryPercentage()
    {
        var source = CreateV2Message(batteryPct: 92.5);
        var result = _adapter.Adapt(source);
        result.BatteryPercentage.Should().Be(92.5m);
    }

    [Fact]
    public void Adapt_Should_Handle_Null_PowerInfo()
    {
        var source = CreateV2Message(includePowerInfo: false);
        var result = _adapter.Adapt(source);
        result.BatteryPercentage.Should().BeNull();
    }

    [Theory]
    [InlineData(DeviceStateV2.DeviceStateActive, DeviceStatus.Online)]
    [InlineData(DeviceStateV2.DeviceStateInactive, DeviceStatus.Offline)]
    [InlineData(DeviceStateV2.DeviceStateMaintenance, DeviceStatus.Maintenance)]
    [InlineData(DeviceStateV2.DeviceStateError, DeviceStatus.Error)]
    [InlineData(DeviceStateV2.DeviceStateUnknown, DeviceStatus.Unknown)]
    public void Adapt_Should_Map_DeviceState_To_DeviceStatus(DeviceStateV2 state, DeviceStatus expected)
    {
        var source = CreateV2Message(state: state);
        var result = _adapter.Adapt(source);
        result.Status.Should().Be(expected);
    }

    [Fact]
    public void Adapt_Should_Map_RecordedAt_To_Timestamp()
    {
        var epochMs = DateTimeOffset.Parse("2025-07-20T14:00:00Z").ToUnixTimeMilliseconds();
        var source = CreateV2Message(recordedAt: epochMs);
        var result = _adapter.Adapt(source);
        result.Timestamp.Should().Be(DateTimeOffset.Parse("2025-07-20T14:00:00Z"));
    }

    [Fact]
    public void Adapt_Should_Map_GeoLocation()
    {
        var source = CreateV2Message(lat: 40.7128, lng: -74.0060, alt: 10.0);
        var result = _adapter.Adapt(source);

        result.Location.Should().NotBeNull();
        result.Location!.Latitude.Should().Be(40.7128);
        result.Location.Longitude.Should().Be(-74.0060);
        result.Location.Altitude.Should().Be(10.0);
    }

    [Fact]
    public void Adapt_Should_Handle_Null_GeoLocation()
    {
        var source = CreateV2Message(includeLocation: false);
        var result = _adapter.Adapt(source);
        result.Location.Should().BeNull();
    }

    [Fact]
    public void Adapt_Should_Map_FirmwareVersion_To_Metadata()
    {
        var source = CreateV2Message(firmware: "2.1.0-rc3");
        var result = _adapter.Adapt(source);

        result.Metadata.Should().NotBeNull();
        result.Metadata!.FirmwareVersion.Should().Be("2.1.0-rc3");
    }

    [Theory]
    [InlineData(ConnectionProtocolV2.ConnectionProtocolMqtt, ConnectionProtocol.Mqtt)]
    [InlineData(ConnectionProtocolV2.ConnectionProtocolCoap, ConnectionProtocol.Coap)]
    [InlineData(ConnectionProtocolV2.ConnectionProtocolHttp, ConnectionProtocol.Http)]
    public void Adapt_Should_Map_ConnectionProtocol(ConnectionProtocolV2 proto, ConnectionProtocol expected)
    {
        var source = CreateV2Message(protocol: proto);
        var result = _adapter.Adapt(source);
        result.ConnectionProtocol.Should().Be(expected);
    }

    [Fact]
    public void Adapt_Should_Tag_With_V2_VersionInfo()
    {
        var result = _adapter.Adapt(CreateV2Message());

        result.SourceVersion.ProtocolVersion.Should().Be("2.0");
        result.SourceVersion.AdapterName.Should().Be(nameof(V2TelemetryAdapter));
    }

    [Fact]
    public void CanHandle_Should_Match_V2_Version()
    {
        _adapter.CanHandle("2.0").Should().BeTrue();
        _adapter.CanHandle("1.0").Should().BeFalse();
    }

    private static DeviceTelemetryV2Message CreateV2Message(
        string uuid = "uuid-default",
        List<SensorReadingV2Message>? sensorReadings = null,
        double batteryPct = 80.0,
        bool includePowerInfo = true,
        DeviceStateV2 state = DeviceStateV2.DeviceStateActive,
        long? recordedAt = null,
        string firmware = "1.0.0",
        double lat = 0, double lng = 0, double alt = 0,
        bool includeLocation = true,
        ConnectionProtocolV2 protocol = ConnectionProtocolV2.ConnectionProtocolMqtt)
    {
        return new DeviceTelemetryV2Message
        {
            DeviceUuid = uuid,
            SensorReadings = sensorReadings ?? [],
            PowerInfo = includePowerInfo ? new PowerInfoV2Message { BatteryPercentage = batteryPct } : null,
            DeviceState = state,
            RecordedAt = recordedAt ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            FirmwareVersion = firmware,
            GeoLocation = includeLocation ? new GeoLocationV2Message { Latitude = lat, Longitude = lng, Altitude = alt } : null,
            ConnectionProtocol = protocol
        };
    }
}
