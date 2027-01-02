# ADR-0013: Windowless Managed Emulator Host

**ID:** ADR-0013
**Date:** 2026-12-29
**Status:** Accepted; implemented and verified locally by S23 (no S29 evidence qualification)
**Story:** [S23](../stories/archive/S23-managed-emulator-sessions.md)
**Decision authority:** Agent decision under standing Automated delegation.
**Complements:** [ADR-0003](ADR-0003-vision-frame-pipeline.md),
[ADR-0007](ADR-0007-native-environment-sampler.md)

## Context and invariants

S23 requires owned Windows sessions, selected ROM/State/scripts without file
dialogs or separate emulator windows, isolated writable data, a visual-agent
frame source, and explicit failure. Existing Vision captures an HWND; the
upstream SDL renderer opens a window, and upstream headless execution is not
the required verified owner-thread host. Historical binaries are not a
reproducible product build. None of these facts qualifies S29 evidence.

The pinned upstream source is `c65e8a3d4666b0ea68a01578232452f31b185332`.
Its `mCoreThread` attaches the script context on the core thread, invokes
`startCallback` **before** reset, and exposes `mCoreThreadRunFunction`.
Its headless frontend ignores the result of `mCoreLoadStateNamed`; SDL also
ignores it. In `src/core/serialize.c`, that function may apply extra state
after `loadState` reports failure, and savedata-restore failure only logs a
warning. PNG State parsing also ignores the `gbAs` decompression result and
byte count. A simple return check is therefore not a complete restore contract.

## Decision

Pursue a project-owned Windows host built reproducibly from pinned upstream,
without SDL/Qt windows, with one owned process and one core owner thread per
slot. Its startup must hold the core at a verified post-reset barrier: load
the isolated battery save first, then deserialize an optional selected State
from the same verified immutable byte snapshot, fail and destroy the process
on any uncertain or partial load, and only then load permitted script bytes
and dependencies on their verified execution boundary. State format and
embedded savedata behavior must be explicitly supported and checked; do not
assume the upstream return value validates every side effect.

ControlPanel owns slot lifetimes, starts no learner automatically and treats
startup as unavailable until the host proves its actual inputs, script
execution, port ownership and frame source. Use private isolated directories,
working copies, bounded stage deadlines and process handles bound to identity.
The host provides bounded owned framebuffer snapshots to an `IFrameProvider`
adapter; validate pixel format, dimensions, sequence, lifetime, session
identity and disconnection before a frame can reach the policy. Exact IPC and
OS access-control details remain implementation decisions subject to tests;
metadata or a self-reported PID alone is not process/peer attestation.

Allowed scripts and dependencies must be identified by verified bytes and
their write behavior restricted to the isolated workspace. A hash is not a
sandbox: reject unreviewed scripts or dependencies rather than assume that
arbitrary Lua cannot modify originals. Paths, aliases and reparse points must
not permit writable sidecars or cleanup outside the owned workspace.
Independent S29 evidence attestation and `lifecycle_unverified` remain intact.

## Alternatives

- Upstream SDL/Qt with automation: a separate window violates S23, and the
  reviewed paths do not prove selected scripts and State were loaded.
- Existing upstream headless executable: lacks this owner-thread, byte identity,
  isolated lifecycle and frame contract; useful only as source material.
- Reuse PrintWindow with a hidden emulator: no verified windowless frame
  contract and hidden-window behavior does not prove zero-window operation.
- In-process P/Invoke: expands the host/UI failure domain and is a distinct
  later S17 exploration, not required for this process-based story.

## Consequences and verification

The project owns native build provenance, distribution-license review, IPC,
frame synchronization, lifecycle and teardown. No specific build, protocol or
test outcome is asserted here. Exercise actual one/two-slot processes and
frames, restore errors and side effects, script identity and replacement,
aliases/sidecars, occupied ports, peer/process replacement, cancellation,
timeouts and cleanup; retain original-input hashes and zero-window evidence.
If these cannot be demonstrated, do not claim S23 ready or start visual agents.

## Implementation outcome (2026-12-29)

- Commands stay on the bridge's loopback TCP port. Frames use an inherited
  anonymous pipe from the host, republished to agents on a per-slot named pipe.
- A job object ties host lifetime to ControlPanel.
- `BUILD_LTO` is off because link-time optimization broke mGBA script bindings.
- The host manifest sets the UTF-8 code page so Lua modules load from non-ASCII
  paths (Windows 10 1903 or later).
- Exactly one script, the reviewed bridge with its pinned dependencies, is
  allowed; this is an allowlist, not a sandbox for arbitrary Lua.

Verification and remaining limits are recorded in the
[S23 acceptance review](../stories/archive/S23-managed-emulator-sessions.md#acceptance-review-2026-12-29).
