using IoTAdapter.Proto.V1;
using IoTAdapter.Proto.V2;
using IoTAdapter.SchemaDrift;
using IoTAdapter.SchemaDrift.Models;
using FluentAssertions;
using Xunit;

namespace IoTAdapter.Tests.SchemaDrift;

public class SchemaDriftDetectorTests
{
    [Fact]
    public void Compare_Should_Detect_Added_Fields()
    {
        var detector = new SchemaDriftDetector();
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        report.Additions.Should().NotBeEmpty();
        report.Additions.Should().Contain(c =>
            c.TargetFields.Any(f => f.Equals("FirmwareVersion", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void Compare_Should_Detect_Removed_Fields()
    {
        var detector = new SchemaDriftDetector();
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        report.Removals.Should().NotBeEmpty();
        // V1 has Temperature, Humidity, BatteryLevel, Status — all removed/replaced in V2
        report.Removals.Should().Contain(c =>
            c.SourceFields.Any(f => f.Equals("Temperature", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void Compare_Should_Detect_Renames_When_Configured()
    {
        var renames = new Dictionary<string, string>
        {
            ["DeviceId"] = "DeviceUuid",
            ["Timestamp"] = "RecordedAt"
        };

        var detector = new SchemaDriftDetector(renames);
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        report.Renames.Should().HaveCount(2);
        report.Renames.Should().Contain(c =>
            c.SourceFields.Contains("DeviceId") && c.TargetFields.Contains("DeviceUuid"));
        report.Renames.Should().Contain(c =>
            c.SourceFields.Contains("Timestamp") && c.TargetFields.Contains("RecordedAt"));
    }

    [Fact]
    public void Compare_Should_Detect_Type_Changes_On_Renamed_Fields()
    {
        var renames = new Dictionary<string, string>
        {
            ["Timestamp"] = "RecordedAt"
        };

        var detector = new SchemaDriftDetector(renames);
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        // Timestamp (long) → RecordedAt (long) — same type, no TypeChanged expected
        report.TypeChanges.Should().NotContain(c =>
            c.SourceFields.Contains("Timestamp") && c.TargetFields.Contains("RecordedAt"));
    }

    [Fact]
    public void Compare_Should_Mark_Removals_As_Breaking()
    {
        var detector = new SchemaDriftDetector();
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        report.HasBreakingChanges.Should().BeTrue();
        report.Removals.Should().OnlyContain(c => c.IsBreaking);
    }

    [Fact]
    public void Compare_Should_Mark_Additions_As_NonBreaking()
    {
        var detector = new SchemaDriftDetector();
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        report.Additions.Should().OnlyContain(c => !c.IsBreaking);
    }

    [Fact]
    public void Compare_Should_Generate_Summary_Report()
    {
        var detector = new SchemaDriftDetector();
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        var summary = report.ToSummary();
        summary.Should().Contain("1.0");
        summary.Should().Contain("2.0");
        summary.Should().Contain("breaking");
    }

    [Fact]
    public void Compare_Identical_Types_Should_Report_No_Changes()
    {
        var detector = new SchemaDriftDetector();
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV1Message>("1.0", "1.0");

        report.TotalChanges.Should().Be(0);
        report.HasBreakingChanges.Should().BeFalse();
    }

    [Fact]
    public void Report_Should_Track_Correct_Versions()
    {
        var detector = new SchemaDriftDetector();
        var report = detector.Compare<DeviceTelemetryV1Message, DeviceTelemetryV2Message>("1.0", "2.0");

        report.BaseVersion.Should().Be("1.0");
        report.CompareVersion.Should().Be("2.0");
        report.GeneratedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
    }
}
