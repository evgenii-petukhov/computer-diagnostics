# Research: Running Docker Containers

## How to list the containers

**Decision**: the Docker Engine API, `GET /containers/json`, over the named pipe `docker_engine`. It
returns the running containers only. .NET can do this without new packages.

**Rejected**: running `docker ps`. It starts a process per sample and depends on the CLI, its path and
the user's Docker context.

**Safety**: the service is LocalSystem, and any program can create a pipe with that name while Docker
is stopped. The pipe is therefore opened at the `Identification` impersonation level, so its server
cannot act as the service, and the size of the answer is limited.

**Verified**: the service's account can open the pipe of the installed Docker Desktop.

## Format

`|` as in [004](../004-process-list/research.md). Docker container and image names cannot contain
`|`, spaces or parentheses, so `name(image)` is unambiguous. Container names are unique, so there is
no `*N`.

## Acceptance results (2026-12-12)

- Tests: 88 passed.
- Console run, not elevated, with Docker stopped: `DOCK count=n/a names=n/a`, about 0.1 s after `PROC`.
- Installed service: the owner ran the quickstart checks and they passed. The log had `DOCK` lines
  with containers, with `count=0` and with `n/a`, and no errors or warnings.
