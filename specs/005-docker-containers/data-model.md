# Data Model: Running Docker Containers

## Setting

Added to `Diagnostics:Indicators`; the others are unchanged.

| Key | Type | Default | Effect |
|-----|------|---------|--------|
| `DockerContainers` | bool | `true` | The `DOCK` line |

An installed `appsettings.json` without the key stays valid and gets the default.

## Readings of the `DOCK` line

| Name | Value |
|------|-------|
| `count` | Number of running containers |
| `names` | `name(image)` entries, sorted ignoring case, joined by `\|` |

Both values are `n/a` if the list cannot be obtained.
