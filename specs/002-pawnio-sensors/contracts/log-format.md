# Contract: Log Format

Extends [001](../../001-hardware-logging/contracts/log-format.md). Values are illustrative.

```
2026-12-12 08:07:04.552 +01:00 [INF] CPU  tempZone=47C load=3.0% freqAvg=1904MHz voltage=n/a
2026-12-12 08:07:04.554 +01:00 [INF] CPU+ maxTemp=56C maxVoltage=0.98V maxFreq=4389MHz maxLoad=9.2%
2026-12-12 08:07:04.555 +01:00 [INF] MEM  temp=n/a
2026-12-12 08:07:04.556 +01:00 [INF] MEM+ load=48.9% temp=n/a
2026-12-12 08:07:04.557 +01:00 [INF] SSD  activity=0.6% responseTime=0.34ms temp=n/a
2026-12-12 08:07:04.558 +01:00 [INF] SSD+ temp=44C
2026-12-12 08:07:04.658 +01:00 [INF] dGPU temp=41C hotSpot=45C
```

There is no `iGPU` line any more. The startup report gains one line: `PawnIO: 2.2.0` or `PawnIO: not installed`.
