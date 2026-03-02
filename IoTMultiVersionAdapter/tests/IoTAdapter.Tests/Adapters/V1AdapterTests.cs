using IoTAdapter.Adapters.V1;
using IoTAdapter.Domain.Enums;
using IoTAdapter.Proto.V1;
using FluentAssertions;
using Xunit;

namespace IoTAdapter.Tests.Adapters;

public class V1AdapterTests
{
    private readonly V1TelemetryAdapter _adapter = new();

    [Fact]
    public void Adapt_Should_Map_DeviceId()
    {
        var source = CreateV1Message();
        var result = _adapter.Adapt(source);
        result.DeviceId.Should().Be("device-001");
    }

    [Fact]
    public void Adapt_Should_Map_Temperature_And_Humidity_To_SensorReadings()
    {
        var source = CreateV1Message(temperature: 23.5, humidity: 65.0);
        var result = _adapter.Adapt(source);

        result.SensorReadings.Should().HaveCount(2);
        result.SensorReadings.Should().Contain(r =>
            r.Type == SensorType.Temperature && r.Value == 23.5 && r.Unit == "°C");
        result.SensorReadings.Should().Contain(r =>
            r.Type == SensorType.Humidity && r.Value == 65.0 && r.Unit == "%");
    }

    [Fact]
    public void Adapt_Should_Map_BatteryLevel_To_BatteryPercentage()
    {
        var source = CreateV1Message(batteryLevel: 87.5);
        var result = _adapter.Adapt(source);
        result.BatteryPercentage.Should().Be(87.5m);
    }

    [Theory]
    [InlineData("online", DeviceStatus.Online)]
    [InlineData("offline", DeviceStatus.Offline)]
    [InlineData("error", DeviceStatus.Error)]
    [InlineData("ONLINE", DeviceStatus.Online)]
    [InlineData("unknown_status", DeviceStatus.Unknown)]
    [InlineData("", DeviceStatus.Unknown)]
    public void Adapt_Should_Map_Status_String_To_Enum(string status, DeviceStatus expected)
    {
        var source = CreateV1Message(status: status);
        var result = _adapter.Adapt(source);
        result.Status.Should().Be(expected);
    }

    [Fact]
    public void Adapt_Should_Map_Timestamp()
    {
        var epochMs = DateTimeOffset.Parse("2025-06-15T10:30:00Z").ToUnixTimeMilliseconds();
        var source = CreateV1Message(timestamp: epochMs);
        var result = _adapter.Adapt(source);
        result.Timestamp.Should().Be(DateTimeOffset.Parse("2025-06-15T10:30:00Z"));
    }

    [Fact]
    public void Adapt_Should_Leave_V2_Fields_Null()
    {
        var result = _adapter.Adapt(CreateV1Message());

        result.Location.Should().BeNull();
        result.Metadata.Should().BeNull();
        result.ConnectionProtocol.Should().BeNull();
    }

    [Fact]
    public void Adapt_Should_Tag_With_V1_VersionInfo()
    {
        var result = _adapter.Adapt(CreateV1Message());

        result.SourceVersion.ProtocolVersion.Should().Be("1.0");
        result.SourceVersion.AdapterName.Should().Be(nameof(V1TelemetryAdapter));
    }

    [Fact]
    public void Adapt_Should_Report_Correct_ProtocolVersion()
    {
        _adapter.ProtocolVersion.Should().Be("1.0");
    }

    [Fact]
    public void CanHandle_Should_Match_V1_Version()
    {
        _adapter.CanHandle("1.0").Should().BeTrue();
        _adapter.CanHandle("2.0").Should().BeFalse();
    }

    [Fact]
    public void Adapt_Object_Should_Throw_For_Wrong_Type()
    {
        var action = () => ((Adapters.IProtocolAdapter)_adapter).Adapt("not a message");
        action.Should().Throw<ArgumentException>();
    }

    private static DeviceTelemetryV1Message CreateV1Message(
        string deviceId = "device-001",
        double temperature = 22.0,
        double humidity = 55.0,
        double batteryLevel = 80.0,
        string status = "online",
        long? timestamp = null)
    {
        return new DeviceTelemetryV1Message
        {
            DeviceId = deviceId,
            Temperature = temperature,
            Humidity = humidity,
            BatteryLevel = batteryLevel,
            Status = status,
            Timestamp = timestamp ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
    }
}
