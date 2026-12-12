# Quickstart: validating Missing Readings

Before updating, delete the `IntegratedGpu` section from
`C:\Program Files\ComputerDiagnostics\appsettings.json` (as administrator), or the new version will
not start. Then run `scripts/publish.ps1`, and `scripts/install.ps1` as administrator.

**Without PawnIO**

1. Check that the `CPU`, `MEM`, `SSD` and `dGPU` lines look as before, that there is no `iGPU`
   line, and that the order is `CPU`, `CPU+`, `MEM`, `MEM+`, `SSD`, `SSD+`, `dGPU`.
2. Check that `SSD+ temp`, `MEM+ load` and `CPU+ maxLoad` have values and the other
   new readings are `n/a`.
3. Check that the startup report says `PawnIO: not installed`.

**With PawnIO**

4. Run `winget install namazso.PawnIO`, then `Restart-Service ComputerDiagnostics`.
5. Check the version in the startup report.
6. Compare `CPU+`, `MEM+` and `SSD+` with HWMonitor at idle and under load.
7. Check that `maxTemp` rises under load while `tempZone` can be compared with it.
8. Switch one indicator off, restart and check that its fields, and no others, are gone.
