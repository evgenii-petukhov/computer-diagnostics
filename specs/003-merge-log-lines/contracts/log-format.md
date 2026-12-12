# Contract: Log Format

Replaces the sample lines of [002](../../002-pawnio-sensors/contracts/log-format.md). Timestamps,
number formats and the startup report are unchanged. Values are illustrative.

```
2026-12-12 08:56:39.183 +01:00 [INF] CPU  maxTemp=42C maxVoltage=1.26V maxFreq=4308MHz maxLoad=9.7%
2026-12-12 08:56:39.184 +01:00 [INF] MEM  load=47.4%
2026-12-12 08:56:39.186 +01:00 [INF] SSD  temp=40C activity=0.0% responseTime=0.19ms
2026-12-12 08:56:39.320 +01:00 [INF] dGPU temp=43C hotSpot=47C
```

Without PawnIO, the `CPU` line is instead:

```
2026-12-12 08:00:04.547 +01:00 [INF] CPU  tempZone=47C load=2.4% freqAvg=1530MHz voltage=n/a
```
