namespace IoTAdapter.Domain.Enums;

/// <summary>
/// Wide enum covering all device states across all protocol versions.
/// V1: online/offline/error (string-based, mapped here)
/// V2: ACTIVE/INACTIVE/MAINTENANCE/ERROR (enum-based)
/// </summary>
public enum DeviceStatus
{
    Unknown = 0,
    Online = 1,       // V1: "online"  → V2: ACTIVE
    Offline = 2,      // V1: "offline" → V2: INACTIVE
    Error = 3,        // V1: "error"   → V2: ERROR
    Maintenance = 4,  // V2 only: MAINTENANCE
    Degraded = 5      // Reserved for future versions
}
