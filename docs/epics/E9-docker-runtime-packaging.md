# Epic E9: Docker Runtime Packaging

**ID:** E9
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned; architecture gate required
**Branch:** `epic/e9-docker-runtime-packaging` (not created)

## Intent

Make the headless emulator/trainer runtime easy to start, observe and stop through a reproducible Docker Compose setup while leaving the desktop UI native to the host.

## Success signal

On a clean supported host, `docker compose up` builds and starts healthy runtime services; health, logs, bounded shutdown, persistent checkpoint/replay volumes and documented host-UI attachment work without GUI/display services or ROM/save files in the image.

## Boundaries

- Keep UI and training/emulator worker in separate failure/resource boundaries.
- Document host ports, configuration, requirements, retention and safe shutdown; normal `down` preserves training state.
- Redis is optional unless E8 measurements justify it.
- Do not claim Compose launches a GUI unless a separately supported host-native launcher is designed.
- Depends on E4–E8.
