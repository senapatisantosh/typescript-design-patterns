namespace IoTAdapter.Domain.Enums;

/// <summary>
/// Wide enum for sensor types across all protocol versions.
/// V1: Implicit (temperature, humidity as flat fields)
/// V2: Explicit sensor_type in SensorReading message
/// </summary>
public enum SensorType
{
    Unknown = 0,
    Temperature = 1,
    Humidity = 2,
    Pressure = 3,
    Light = 4,
    Motion = 5,
    Gas = 6,
    Vibration = 7
}
