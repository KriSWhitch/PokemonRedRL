# ADR-0015: Headless Container Transport

**ID:** ADR-0015
**Date:** 2026-12-30
**Status:** Accepted; bounded transport verified
**Story:** [S16](../stories/archive/S16-headless-mgba-docker.md)
**Decision authority:** Agent decision under standing Automated delegation and
the coordinator's S16 assignment, not human review.
**Complements:** [ADR-0006](ADR-0006-bounded-emulator-evidence-protocol.md),
[ADR-0013](ADR-0013-windowless-managed-emulator-host.md)

## Context and invariants

S16 evaluates Linux mGBA without Qt or SDL and TCP connectivity. The committed
upstream submodule points to `c65e8a3d4666b0ea68a01578232452f31b185332`.
That source includes a headless frontend with an optional Lua script context,
but its compatibility with this project's bridge is not established by source
inspection alone. The bridge binds loopback and has Windows-relative module paths.
Changing it risks the independently managed Windows runtime and its pinned
inputs. Existing progress evidence is not qualified, and the visual learner
rejects Linux.

## Decision

Build the upstream headless frontend with scripting enabled, GUI frontends
disabled and recorded source/build identity. Retain the canonical bridge
unchanged; supply platform-appropriate Lua modules and forward an isolated
container-network listener to the bridge's loopback listener. Do not publish
the forwarding port to the host by default. Launch only reviewed bridge code
and run the emulator against isolated working data. Fail explicitly when inputs,
the native process, script loading, or the forwarding path are unavailable.

The existing Compose deployment remains available; any headless integration is
opt-in and must not itself start an additional learner. Verify with the actual
managed transport without training. The Agent supplies an explicit bounded
probe mode that runs before Redis and learner initialization, reports the
evidence outcome and exits without claiming eligibility. Report Compose configuration, runtime
connectivity and the Windows-only visual frame/learning boundary separately.
Do not treat this frontend as the S23 owner-thread/restore contract or as S29
progress qualification.

## Alternatives

- Edit the shared bridge to bind all interfaces: expands the Windows/S23
  contract and its reviewed script identity; a local forwarder avoids it.
- Use SDL or Qt: violates the registered no-GUI scope.
- Reuse the S23 host: Windows-specific, independently changing and outside S16.
- P/Invoke or a new visual frame transport: belongs to other work, not a TCP
  bridge smoke.

## Consequences

The forwarder must have bounded lifecycle and a private network boundary; TCP
exposure is not authentication. Build, script compatibility, source identity,
license obligations, failure handling and real client exchange remain explicit
verification gates. The bounded build and transport checks recorded in S16
passed; distribution obligations and the separately identified runtime and
training limitations remain open. Upstream State restoration is not certified; original data
must never be writable by the test. The decision does not claim a full visual
training stack.
