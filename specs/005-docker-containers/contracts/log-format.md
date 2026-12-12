# Contract: Log Format

Adds one line to [004](../../004-process-list/contracts/log-format.md), after `PROC`. The names are
illustrative.

```
2026-12-12 08:56:39.325 +01:00 [INF] PROC count=9 names=chrome.exe*3|explorer.exe|My Tool.exe|svchost.exe*3|System
2026-12-12 08:56:39.352 +01:00 [INF] DOCK count=2 names=cache(redis:7)|web(nginx:latest)
```

No container running:

```
2026-12-12 08:56:39.352 +01:00 [INF] DOCK count=0 names=
```

The list cannot be obtained:

```
2026-12-12 08:56:39.352 +01:00 [INF] DOCK count=n/a names=n/a
```

The startup entry `Sensors found:` also names `DOCK count` when it can be obtained.
