# Epic E13: Scale and Storage

**ID:** E13
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e13-scale-and-storage` (not created)

## Intent

Establish sustainable training throughput and choose replay/telemetry/checkpoint storage for measured actual workload, rather than retaining distributed infrastructure by default.

## Success signal

A predeclared workload reports updates/sec, frames/sec, memory, storage bytes, retention/eviction, fairness and failure/recovery across declared workers; the chosen backend meets its budget and provides reproducible checkpoint/replay recovery.

## Boundaries

- Begin with one worker and a simple local baseline; scale only after vertical-slice evidence.
- Compare Redis Streams/replay against local files or an embedded database for the actual multi-worker consistency and retention requirements.
- Preserve exact replay/model version semantics and memory/sequence ownership; do not use stale embeddings as an unmeasured shortcut.
- Record failed, skipped and unsupported GPU/native measurements as such.
- Depends on E10 and E11.
