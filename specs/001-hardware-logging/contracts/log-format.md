# Contract: Log Format

Every line is `<timestamp with UTC offset> [<level>] <message>`. Values below are illustrative.

```
2026-12-07 14:03:00.002 +01:00 [INF] === SERVICE STARTED ===
2026-12-07 14:03:00.140 +01:00 [INF] Version 1.0.0. Disabled indicators: none
2026-12-07 14:03:00.410 +01:00 [INF] Sensors found: CPU tempZone, load, freqAvg; SSD activity, responseTime; dGPU temp, hotSpot
2026-12-07 14:03:00.655 +01:00 [INF] Previous BSOD: none found
2026-12-07 14:03:15.120 +01:00 [INF] CPU  tempZone=47C load=12.4% freqAvg=1720MHz voltage=n/a
2026-12-07 14:03:15.138 +01:00 [INF] MEM  temp=n/a
2026-12-07 14:03:15.161 +01:00 [INF] SSD  activity=0.8% responseTime=0.11ms temp=38C
2026-12-07 14:03:15.179 +01:00 [INF] iGPU temp=n/a
2026-12-07 14:03:15.204 +01:00 [INF] dGPU temp=44C hotSpot=48C
```

- `=== SERVICE STARTED ===` is fixed text, used for searching.
- A recorded crash is logged as `Previous BSOD: stop code 0x000000D1, recorded 2026-12-01 09:15:02 +01:00`.
  A failed lookup is logged as `Previous BSOD: the event log could not be read`.
- Unavailable values are `n/a`. Switched-off indicators are left out.
- Numbers use `.` as the decimal separator.
- The CPU line lists the temperature first, then load, average frequency and voltage.
