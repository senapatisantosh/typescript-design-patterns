using IoTAdapter.Adapters.V1;
using IoTAdapter.Adapters.V2;
using IoTAdapter.Proto.V1;
using IoTAdapter.Proto.V2;
using IoTAdapter.Registry;
using FluentAssertions;
using Xunit;

namespace IoTAdapter.Tests.Registry;

public class VersionRegistryTests
{
    private readonly VersionRegistry _registry = new();
    private readonly V1TelemetryAdapter _v1Adapter = new();
    private readonly V2TelemetryAdapter _v2Adapter = new();

    [Fact]
    public void Register_Should_Add_Version()
    {
        _registry.Register(_v1Adapter);

        _registry.IsVersionActive("1.0").Should().BeTrue();
        _registry.GetAllVersions().Should().HaveCount(1);
    }

    [Fact]
    public void Register_Should_Support_Multiple_Versions()
    {
        _registry.Register(_v1Adapter);
        _registry.Register(_v2Adapter);

        _registry.GetActiveVersions().Should().HaveCount(2);
    }

    [Fact]
    public void Register_Should_Throw_For_Duplicate_Version()
    {
        _registry.Register(_v1Adapter);

        var action = () => _registry.Register(new V1TelemetryAdapter());
        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ResolveAdapter_Should_Return_Correct_Adapter()
    {
        _registry.Register(_v1Adapter);
        _registry.Register(_v2Adapter);

        var adapter = _registry.ResolveAdapter("1.0");
        adapter.ProtocolVersion.Should().Be("1.0");
    }

    [Fact]
    public void ResolveAdapter_Should_Throw_For_Unknown_Version()
    {
        var action = () => _registry.ResolveAdapter("99.0");
        action.Should().Throw<KeyNotFoundException>();
    }

    [Fact]
    public void Deprecate_Should_Still_Allow_Resolution()
    {
        _registry.Register(_v1Adapter);
        _registry.Deprecate("1.0");

        var descriptor = _registry.GetDescriptor("1.0");
        descriptor!.Status.Should().Be(VersionStatus.Deprecated);

        // Deprecated but still functional
        var adapter = _registry.ResolveAdapter("1.0");
        adapter.Should().NotBeNull();
    }

    [Fact]
    public void Decommission_Should_Block_Resolution()
    {
        _registry.Register(_v1Adapter);
        _registry.Decommission("1.0");

        var action = () => _registry.ResolveAdapter("1.0");
        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*decommissioned*");
    }

    [Fact]
    public void Decommission_Should_Remove_From_Active_List()
    {
        _registry.Register(_v1Adapter);
        _registry.Register(_v2Adapter);
        _registry.Decommission("1.0");

        _registry.GetActiveVersions().Should().HaveCount(1);
        _registry.GetActiveVersions()[0].Version.Should().Be("2.0");
        _registry.IsVersionActive("1.0").Should().BeFalse();
    }

    [Fact]
    public void Reactivate_Should_Restore_Deprecated_Version()
    {
        _registry.Register(_v1Adapter);
        _registry.Deprecate("1.0");
        _registry.Reactivate("1.0");

        _registry.IsVersionActive("1.0").Should().BeTrue();
    }

    [Fact]
    public void Reactivate_Should_Restore_Decommissioned_Version()
    {
        _registry.Register(_v1Adapter);
        _registry.Decommission("1.0");
        _registry.Reactivate("1.0");

        _registry.IsVersionActive("1.0").Should().BeTrue();
        _registry.ResolveAdapter("1.0").Should().NotBeNull();
    }

    [Fact]
    public void AdaptMessage_Should_Route_To_Correct_Adapter()
    {
        _registry.Register(_v1Adapter);
        _registry.Register(_v2Adapter);

        var v1Message = new DeviceTelemetryV1Message
        {
            DeviceId = "dev-v1",
            Temperature = 20.0,
            Humidity = 50.0,
            BatteryLevel = 80.0,
            Status = "online",
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var result = _registry.AdaptMessage("1.0", v1Message);
        result.DeviceId.Should().Be("dev-v1");
        result.SourceVersion.ProtocolVersion.Should().Be("1.0");
    }

    [Fact]
    public void AdaptMessage_V2_Should_Route_To_V2_Adapter()
    {
        _registry.Register(_v1Adapter);
        _registry.Register(_v2Adapter);

        var v2Message = new DeviceTelemetryV2Message
        {
            DeviceUuid = "uuid-v2",
            DeviceState = DeviceStateV2.DeviceStateActive,
            RecordedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            FirmwareVersion = "2.0.0",
            ConnectionProtocol = ConnectionProtocolV2.ConnectionProtocolMqtt
        };

        var result = _registry.AdaptMessage("2.0", v2Message);
        result.DeviceId.Should().Be("uuid-v2");
        result.SourceVersion.ProtocolVersion.Should().Be("2.0");
    }

    [Fact]
    public void GetDescriptor_Should_Return_Null_For_Unknown()
    {
        _registry.GetDescriptor("99.0").Should().BeNull();
    }

    [Fact]
    public void GetAllVersions_Should_Include_All_Statuses()
    {
        _registry.Register(_v1Adapter);
        _registry.Register(_v2Adapter);
        _registry.Decommission("1.0");

        var all = _registry.GetAllVersions();
        all.Should().HaveCount(2);
        all.Should().Contain(v => v.Version == "1.0" && v.Status == VersionStatus.Decommissioned);
        all.Should().Contain(v => v.Version == "2.0" && v.Status == VersionStatus.Active);
    }
}
