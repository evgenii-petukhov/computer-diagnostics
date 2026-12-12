# Contract: Log Format

Adds one line to [003](../../003-merge-log-lines/contracts/log-format.md), after `dGPU`. The names
are illustrative.

```
2026-12-12 08:56:39.183 +01:00 [INF] CPU  maxTemp=42C maxVoltage=1.26V maxFreq=4308MHz maxLoad=9.7%
2026-12-12 08:56:39.184 +01:00 [INF] MEM  load=47.4%
2026-12-12 08:56:39.186 +01:00 [INF] SSD  temp=40C activity=0.0% responseTime=0.19ms
2026-12-12 08:56:39.320 +01:00 [INF] dGPU temp=43C hotSpot=47C
2026-12-12 08:56:39.325 +01:00 [INF] PROC count=9 names=chrome.exe*3|explorer.exe|My Tool.exe|svchost.exe*3|System
```

If the list cannot be read:

```
2026-12-12 08:56:39.325 +01:00 [INF] PROC count=n/a names=n/a
```

The startup entry `Sensors found:` now ends with `PROC count`.
