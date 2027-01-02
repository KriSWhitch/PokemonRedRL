# Epic E8: Scale and Storage

**ID:** E8
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned; architecture gate required
**Branch:** `epic/e8-scale-and-storage` (not created)

## Intent

Establish sustainable training throughput and choose replay/telemetry/checkpoint storage for measured workloads rather than retaining distributed infrastructure by default.

## Success signal

A predeclared workload reports updates/sec, frames/sec, memory, storage bytes, retention/eviction, fairness and failure/recovery across declared workers; the chosen backend meets its budget and provides reproducible checkpoint/replay recovery.

## Boundaries

- Begin with one worker and a simple local baseline; scale only after vertical-slice evidence.
- Compare Redis replay/Streams against local files or an embedded database for actual multi-worker consistency and retention needs.
- Preserve exact replay/model version semantics and memory/sequence ownership; do not use stale embeddings as an unmeasured shortcut.
- Record failed, skipped and unsupported GPU/native measurements as such.
- Depends on E5 and E6.
