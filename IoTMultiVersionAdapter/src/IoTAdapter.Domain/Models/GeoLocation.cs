namespace IoTAdapter.Domain.Models;

/// <summary>
/// Geographic location of a device.
/// V1: Not available
/// V2: Introduced as geo_location (lat, lng)
/// </summary>
public sealed record GeoLocation
{
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public double? Altitude { get; init; }
}
