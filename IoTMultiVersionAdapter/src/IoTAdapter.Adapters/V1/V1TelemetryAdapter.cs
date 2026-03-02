using IoTAdapter.Domain.Enums;
using IoTAdapter.Domain.Models;
using IoTAdapter.Proto.V1;

namespace IoTAdapter.Adapters.V1;

/// <summary>
/// Maps V1 proto messages to the wide domain model.
///
/// V1 specifics:
/// - Flat temperature/humidity → SensorReading collection
/// - String status → DeviceStatus enum
/// - No location, metadata, or connection protocol (left null in domain)
/// </summary>
public sealed class V1TelemetryAdapter : ProtocolAdapterBase<DeviceTelemetryV1Message>
{
    public override string ProtocolVersion => Proto.ProtoVersionMap.V1;
    public override string AdapterName => nameof(V1TelemetryAdapter);

    protected override DeviceTelemetry MapToDomain(DeviceTelemetryV1Message source)
    {
        return new DeviceTelemetry
        {
            DeviceId = source.DeviceId,
            SensorReadings = MapSensorReadings(source),
            BatteryPercentage = (decimal)source.BatteryLevel,
            Status = MapStatus(source.Status),
            Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(source.Timestamp),
            // V1 does not have these fields — left as null/default
            Location = null,
            Metadata = null,
            ConnectionProtocol = null,
            SourceVersion = CreateVersionInfo()
        };
    }

    private static List<SensorReading> MapSensorReadings(DeviceTelemetryV1Message source)
    {
        return
        [
            new SensorReading
            {
                Type = SensorType.Temperature,
                Value = source.Temperature,
                Unit = "°C"
            },
            new SensorReading
            {
                Type = SensorType.Humidity,
                Value = source.Humidity,
                Unit = "%"
            }
        ];
    }

    private static DeviceStatus MapStatus(string status)
    {
        return status?.ToLowerInvariant() switch
        {
            "online" => DeviceStatus.Online,
            "offline" => DeviceStatus.Offline,
            "error" => DeviceStatus.Error,
            _ => DeviceStatus.Unknown
        };
    }
}
