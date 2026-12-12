# Data Model: Missing Readings

`Reading` is unchanged. New switches under `Diagnostics:Indicators`, all `true` by default, in the
options classes and `appsettings.json`:

| Switch | Reading |
|--------|---------|
| `Cpu:CoreTemperature` | `CPU+ maxTemp` |
| `Cpu:CoreVoltage` | `CPU+ maxVoltage` |
| `Cpu:CoreClock` | `CPU+ maxFreq` |
| `Cpu:CoreLoad` | `CPU+ maxLoad` |
| `Memory:Utilization` | `MEM+ load` |
| `Memory:ModuleTemperature` | `MEM+ temp` |
| `Ssd:DriveTemperature` | `SSD+ temp` |

`IntegratedGpu:Temperature` no longer does anything. It is removed from the repository's
`appsettings.json` but still accepted in a settings file.

The other existing switches keep controlling only the existing fields. An installed `appsettings.json`
without the new keys gets the defaults.
