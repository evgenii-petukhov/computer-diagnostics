# Data Model: Permanent BSOD Log

## Settings

New section `Diagnostics:BsodLog`.

| Key | Type | Default | Allowed | Effect |
|-----|------|---------|---------|--------|
| `Enabled` | bool | `true` | | Keeps `bsod.log` |
| `Minutes` | int | `2` | 1 to 60 | How much of the hourly log an entry holds |

An installed `appsettings.json` without the section stays valid and gets the defaults.

## Crash

| Field | Meaning |
|-------|---------|
| `Boot` | Start of the Windows session that followed the crash; identifies the entry |
| `PreviousBoot` | Start of the session that crashed; unknown for the oldest boot in the event log, whose entry then has no lines |
| `StopCode` | For example `0x000000D1` |
| `Recorded` | When Windows logged the crash |

The lines of an entry are those stamped from `PreviousBoot` up to `Boot`, limited to `Minutes` back
from the newest of them.
