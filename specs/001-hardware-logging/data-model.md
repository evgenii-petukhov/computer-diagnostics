# Data Model: Hardware Logging

## Reading

```csharp
public sealed record Reading(string Name, float? Value, string Unit);   // null -> n/a
```

## Settings

`appsettings.json`:

```json
{
  "Sampling": {
    "IntervalSeconds": 15
  },
  "Diagnostics": {
    "RetainedFileCount": 2,
    "LogDirectory": null,
    "Indicators": {
      "Cpu": { "Utilization": true, "Frequency": true, "Voltage": true, "Temperature": true },
      "Memory": { "Temperature": true },
      "Ssd": { "Activity": true, "ResponseTime": true, "Temperature": true },
      "IntegratedGpu": { "Temperature": true },
      "DedicatedGpu": { "Temperature": true, "HotSpotTemperature": true },
      "PreviousBsod": true
    }
  }
}
```

Bound with the options pattern. A missing key keeps the class default.

```csharp
public sealed class SamplingOptions
{
    public const string SectionName = "Sampling";

    public int IntervalSeconds { get; set; } = 15;
}

public sealed class DiagnosticsOptions
{
    public const string SectionName = "Diagnostics";

    public int RetainedFileCount { get; set; } = 2;
    public string? LogDirectory { get; set; }          // null -> %ProgramData%\ComputerDiagnostics\logs
    public IndicatorOptions Indicators { get; set; } = new();
}

public sealed class IndicatorOptions
{
    public CpuIndicators Cpu { get; set; } = new();
    public MemoryIndicators Memory { get; set; } = new();
    public SsdIndicators Ssd { get; set; } = new();
    public GpuIndicators IntegratedGpu { get; set; } = new();
    public DedicatedGpuIndicators DedicatedGpu { get; set; } = new();
    public bool PreviousBsod { get; set; } = true;
}

public sealed class CpuIndicators
{
    public bool Utilization { get; set; } = true;
    public bool Frequency { get; set; } = true;
    public bool Voltage { get; set; } = true;
    public bool Temperature { get; set; } = true;
}
// MemoryIndicators, SsdIndicators and GpuIndicators follow the same pattern.
// DedicatedGpuIndicators extends GpuIndicators with HotSpotTemperature.
```

## Validation rules

| Setting | Rule |
|---------|------|
| `SamplingOptions.IntervalSeconds` | 1 to 3600 |
| `DiagnosticsOptions.RetainedFileCount` | 1 to 168 |
| `DiagnosticsOptions.LogDirectory` | null, or a fully qualified path |
| `DiagnosticsOptions.Indicators` and all nested objects | not null |
| Every indicator switch | `true` or `false` |
| Any section | no unknown keys |
| Section names | only `Sampling` and `Diagnostics` |
| Settings files | valid JSON (comments and trailing commas allowed) |
