namespace IoTAdapter.Domain.Enums;

/// <summary>
/// Connection protocols used by IoT devices.
/// V1: Not present (defaults to Unknown)
/// V2: Explicit connection_protocol field
/// </summary>
public enum ConnectionProtocol
{
    Unknown = 0,
    Mqtt = 1,
    Coap = 2,
    Http = 3,
    WebSocket = 4,
    Amqp = 5
}
