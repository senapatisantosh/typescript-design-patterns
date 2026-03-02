using IoTAdapter.Domain.Enums;
using IoTAdapter.Domain.Models;
using IoTAdapter.Proto.V2;

namespace IoTAdapter.Adapters.V2;

/// <summary>
/// Maps V2 proto messages to the wide domain model.
///
/// V2 specifics:
/// - device_uuid → DeviceId (rename)
/// - sensor_readings array → SensorReading collection (direct map)
/// - power_info.battery_percentage → BatteryPercentage (flatten nested)
/// - device_state enum → DeviceStatus enum (enum-to-enum)
/// - recorded_at → Timestamp (rename)
/// - New fields: firmware_version, geo_location, connection_protocol
/// </summary>
public sealed class V2TelemetryAdapter : ProtocolAdapterBase<DeviceTelemetryV2Message>
{
    public override string ProtocolVersion => Proto.ProtoVersionMap.V2;
    public override string AdapterName => nameof(V2TelemetryAdapter);

    protected override DeviceTelemetry MapToDomain(DeviceTelemetryV2Message source)
    {
        return new DeviceTelemetry
        {
            DeviceId = source.DeviceUuid,
            SensorReadings = MapSensorReadings(source.SensorReadings),
            BatteryPercentage = source.PowerInfo is not null
                ? (decimal)source.PowerInfo.BatteryPercentage
                : null,
            Status = MapDeviceState(source.DeviceState),
            Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(source.RecordedAt),
            Location = MapLocation(source.GeoLocation),
            Metadata = new DeviceMetadata
            {
                FirmwareVersion = NullIfEmpty(source.FirmwareVersion)
            },
            ConnectionProtocol = MapConnectionProtocol(source.ConnectionProtocol),
            SourceVersion = CreateVersionInfo()
        };
    }

    private static List<SensorReading> MapSensorReadings(List<SensorReadingV2Message> readings)
    {
        return readings.Select(r => new SensorReading
        {
            Type = MapSensorType(r.SensorType),
            Value = r.Value,
            Unit = NullIfEmpty(r.Unit),
            ReadAt = r.ReadAt > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(r.ReadAt)
                : null
        }).ToList();
    }

    private static SensorType MapSensorType(SensorTypeV2 sensorType) => sensorType switch
    {
        SensorTypeV2.SensorTypeTemperature => SensorType.Temperature,
        SensorTypeV2.SensorTypeHumidity => SensorType.Humidity,
        SensorTypeV2.SensorTypePressure => SensorType.Pressure,
        SensorTypeV2.SensorTypeLight => SensorType.Light,
        SensorTypeV2.SensorTypeMotion => SensorType.Motion,
        _ => SensorType.Unknown
    };

    private static DeviceStatus MapDeviceState(DeviceStateV2 state) => state switch
    {
        DeviceStateV2.DeviceStateActive => DeviceStatus.Online,
        DeviceStateV2.DeviceStateInactive => DeviceStatus.Offline,
        DeviceStateV2.DeviceStateMaintenance => DeviceStatus.Maintenance,
        DeviceStateV2.DeviceStateError => DeviceStatus.Error,
        _ => DeviceStatus.Unknown
    };

    private static GeoLocation? MapLocation(GeoLocationV2Message? location)
    {
        if (location is null)
            return null;

        return new GeoLocation
        {
            Latitude = location.Latitude,
            Longitude = location.Longitude,
            Altitude = location.Altitude != 0 ? location.Altitude : null
        };
    }

    private static ConnectionProtocol? MapConnectionProtocol(ConnectionProtocolV2 protocol) => protocol switch
    {
        ConnectionProtocolV2.ConnectionProtocolMqtt => Domain.Enums.ConnectionProtocol.Mqtt,
        ConnectionProtocolV2.ConnectionProtocolCoap => Domain.Enums.ConnectionProtocol.Coap,
        ConnectionProtocolV2.ConnectionProtocolHttp => Domain.Enums.ConnectionProtocol.Http,
        ConnectionProtocolV2.ConnectionProtocolUnknown => null,
        _ => null
    };

    private static string? NullIfEmpty(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value;
}
