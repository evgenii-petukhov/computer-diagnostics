# Contract: BSOD Log

`bsod.log`, in the log folder, oldest crash first. Lines starting with `===` belong to the BSOD log;
all others are copied unchanged from the hourly log. Values are illustrative.

```
=== BSOD 0x000000D1 | recorded 2026-12-14 21:07:40 +01:00 | restarted 2026-12-14 21:07:12 +01:00 | id 2026-12-14T20:07:12Z ===
=== Last 2 minutes logged before the crash ===
2026-12-14 21:04:45.002 +01:00 [INF] CPU  maxTemp=71C maxVoltage=1.21V maxFreq=4208MHz maxLoad=88.0%
...
2026-12-14 21:06:45.320 +01:00 [INF] DOCK count=0 names=
=== END ===
```

A crash without lines:

```
=== BSOD 0x00000116 | recorded 2026-12-09 10:38:20 +01:00 | restarted 2026-12-09 10:37:35 +01:00 | id 2026-12-09T09:37:35Z ===
=== No log lines from before this crash ===
=== END ===
```

- Entries are separated by one empty line.
- `id` is the boot time in UTC.

The hourly log gets one line for each entry added:

```
2026-12-14 21:07:41.000 +01:00 [INF] BSOD log: added stop code 0x000000D1, 48 lines
```

A failure is logged as `BSOD log: the hourly logs could not be read` or
`BSOD log: could not be updated`, with the exception.
