# Feature Specification: Running Docker Containers

**Feature Branch**: `005-docker-containers`

**Created**: 2026-12-12

**Status**: Implemented

**Input**: User description: "In addition to the information which is already logged, I want to log all
running Docker containers and Linux instances (in WSL). The format should be easy to analize after
BSOD occurs." The owner then dropped the Linux instances: "Let's skip logging Linux instances."

This adds to [004-process-list](../004-process-list/spec.md). The existing lines are unchanged, but
`PROC` is no longer the last line of a sample.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See which containers were running before a crash (Priority: P1)

After a BSOD, the owner sees which Docker containers were running in the last samples before it.

**Independent Test**: Start a container and check that it appears in the next sample.

**Acceptance Scenarios**:

1. **Given** Docker is running two containers, **When** a sample is taken, **Then** one `DOCK` line
   lists both, each with its image.
2. **Given** Docker is running without containers, **When** a sample is taken, **Then** the line says
   `count=0`.
3. **Given** Docker is not running, **When** a sample is taken, **Then** the line says `n/a`.
4. **Given** the switch is off, **When** a sample is taken, **Then** there is no `DOCK` line and Docker
   is not queried.

### Edge Cases

- Querying must not start Docker.
- Docker may hang, especially on a machine that is about to crash. The query is abandoned after a time
  limit, the line says `n/a`, and sampling continues.
- A container that starts and stops between two samples is not seen.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: After `PROC`, each sample MUST have one line:
  `DOCK count=<number> names=<list>`. With no container running it is `count=0 names=`.
- **FR-002**: The list MUST cover every running container of the Docker engine that Windows programs
  talk to by default, as `name(image)`.
- **FR-003**: Entries MUST be separated by `|` and sorted ignoring case.
- **FR-004**: If the list cannot be obtained (Docker not running, an error or the time limit), the
  line MUST be `DOCK count=n/a names=n/a`.
- **FR-005**: The query MUST be abandoned after 5 seconds.
- **FR-006**: Querying MUST NOT start Docker.
- **FR-007**: `Diagnostics:Indicators:DockerContainers` MUST switch the line on and off, and be on by
  default. When off, Docker MUST NOT be queried. A settings file without it is valid.
- **FR-008**: The line MUST be on disk like the other lines. It is last, so that a slow query does not
  delay the other readings of the same sample.

## Success Criteria *(mandatory)*

- **SC-001**: The line agrees with `docker ps`.
- **SC-002**: A container started by the owner appears in the next sample.

## Assumptions

- The full list is logged in every sample, so that any single line is complete.
- Only running containers are logged, with no resource use, ports or identifiers.
- A Docker engine installed inside a WSL distribution, without Docker Desktop, is not queried.
- WSL distributions are not logged.
