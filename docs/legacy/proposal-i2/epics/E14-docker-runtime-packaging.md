# Epic E14: Docker Runtime Packaging

**ID:** E14
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e14-docker-runtime-packaging` (not created)

## Intent

Make the headless emulator/trainer runtime easy to start, observe and stop through a reproducible Docker Compose setup while leaving the desktop UI native to the host.

## Success signal

On a clean supported host, `docker compose up` builds/starts healthy runtime dependencies and the worker; health, logs, bounded stop, persistent checkpoint/replay volumes and documented host-UI attachment work without a GUI/display stack or ROM/save included in the image.

## Boundaries

- Keep UI and training/emulator worker in separate failure/resource boundaries.
- Document host ports, configuration, resource requirements, data retention and safe shutdown; preserve training data on normal `down`.
- Redis is optional unless E13 measurements justify it.
- Do not claim a GUI launches from Compose unless a separately supported host-native launcher is deliberately designed.
- Depends on E9-E13.
