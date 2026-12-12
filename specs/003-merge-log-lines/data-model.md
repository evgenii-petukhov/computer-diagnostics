# Data Model: One Line per Component

## Settings (`Diagnostics:Indicators`), all on by default

| Setting | Field | Without PawnIO |
|---------|-------|----------------|
| `Cpu:Temperature` | `CPU maxTemp` | `tempZone` |
| `Cpu:Voltage` | `CPU maxVoltage` | `voltage` (`n/a`) |
| `Cpu:Frequency` | `CPU maxFreq` | `freqAvg` |
| `Cpu:Utilization` | `CPU maxLoad` | `load` |
| `Memory:Utilization` | `MEM load` | same |
| `Ssd:Temperature` | `SSD temp` | same |
| `Ssd:Activity` | `SSD activity` | same |
| `Ssd:ResponseTime` | `SSD responseTime` | same |
| `DedicatedGpu:Temperature` | `dGPU temp` | same |
| `DedicatedGpu:HotSpotTemperature` | `dGPU hotSpot` | same |
| `PreviousBsod` | startup report | same |

Removed: `Memory:Temperature`.
