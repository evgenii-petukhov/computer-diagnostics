# Data Model: Running Process List

## Setting

Added to `Diagnostics:Indicators`; the others are unchanged.

| Key | Type | Default | Effect |
|-----|------|---------|--------|
| `Processes` | bool | `true` | The `PROC` line |

An installed `appsettings.json` without the key stays valid and gets the default.

## Readings of the `PROC` line

| Name | Value |
|------|-------|
| `count` | Number of processes, without the idle pseudo-process |
| `names` | Distinct file names, sorted ignoring case, joined by `\|`; `*N` follows a name used N > 1 times |

`names` is the last field, because file names may contain spaces.
