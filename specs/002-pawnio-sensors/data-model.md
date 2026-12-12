# Data Model: Missing Readings

`Reading` is unchanged. There is one switch per quantity under `Diagnostics:Indicators`, `true` by
default, in the options classes and `appsettings.json`:

| Switch | Fields |
|--------|--------|
| `Cpu:Temperature` | `CPU tempZone`, `CPU+ maxTemp` |
| `Cpu:Voltage` | `CPU voltage`, `CPU+ maxVoltage` |
| `Cpu:Frequency` | `CPU freqAvg`, `CPU+ maxFreq` |
| `Cpu:Utilization` | `CPU load`, `CPU+ maxLoad` |
| `Memory:Temperature` | `MEM temp`, `MEM+ temp` |
| `Memory:Utilization` (new) | `MEM+ load` |
| `Ssd:Temperature` | `SSD temp`, `SSD+ temp` |

`Memory:Utilization` is the only new key; an installed `appsettings.json` without it gets the
default. The `IntegratedGpu` section is removed, so it is now an unknown section.
