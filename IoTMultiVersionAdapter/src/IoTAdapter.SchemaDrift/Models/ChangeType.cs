namespace IoTAdapter.SchemaDrift.Models;

/// <summary>
/// Types of schema changes detected between protocol versions.
/// </summary>
public enum ChangeType
{
    FieldAdded,
    FieldRemoved,
    FieldRenamed,
    TypeChanged,
    FieldMerged,         // Multiple fields merged into one (e.g., temp + humidity → sensor_readings)
    FieldSplit,          // One field split into multiple
    FieldNested,         // Flat field moved into a nested message
    FieldFlattened,      // Nested field moved to flat
    EnumValueAdded,
    EnumValueRemoved,
    EnumValueRenamed
}
