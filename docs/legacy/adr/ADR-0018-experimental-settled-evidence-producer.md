# ADR-0018: Experimental Settled-Action Evidence Producer

**ID:** ADR-0018
**Date:** 2026-12-30
**Status:** Accepted for experimental development only
**Scope:** E5, S29
**Decision authority:** Agent decision under standing Automated delegation; ID reserved by the coordinator.
**Complements:** [ADR-0006](ADR-0006-bounded-emulator-evidence-protocol.md), [ADR-0007](ADR-0007-native-environment-sampler.md), [ADR-0014](ADR-0014-progress-observation-identity.md)

## Context and invariants

The v1 action response confirms enqueue, not release or observation after release. The native sampler defaults to `lifecycle_unverified`, and historical bootstrap source and the attestor-pinned executable are absent from checked S29 locations. The committed S23 host source at `695746055ffda13c31ab370b649e97208d15ec9a` and pinned mGBA source expose an owner-thread request path after `runLoop` returns. This is a candidate for investigation, not evidence that the S23 host, its script environment, state loading or the native sampler is qualified.

- Preserve v1 bytes, semantics and trusted pins; do not attach candidate facts to production rewards or terminal labels.
- Actual loaded image, producer, process, connection epoch and logical playthrough must be attributable independently of peer-provided identifiers.
- Press, release and an observation after release must be ordered within one bounded action and owner session. An enqueue acknowledgement, matching IDs or adjacent sequence alone proves none of them.
- Reset, load, rewind, reconnect, failed/partial execution, missing identity, unbounded operations and unknown mutation coverage fail closed. No automatic replay of uncertain actions.
- Retain the five-second total operation deadline and existing command/response size bounds. A timeout does not imply a native operation was preempted; an owned process may need bounded teardown and must not be reused after uncertainty.
- A new binary, hash or successful fixture is not authorization for runtime evidence, rewards or termination.

## Decision

Develop an explicitly versioned S29 experimental producer and a matching consumer separately from v1. The candidate must start from reproducibly identified upstream and project-controlled sources, build inputs and toolchain; record the actual resulting artifact hashes only after building. Refer to S23 and S16 as source material, not as evidence attestation or permission to change their work.

Investigate a host-owned, paused `mCoreThreadRunFunction` path with no arbitrary scripts, exposed mutation or implicit State restore during a qualified session. A candidate action must bind a unique request to actual owner-thread key press, bounded frame advancement, key release, subsequent advancement and one later owner-thread sample. Invalid or uncertain ordering, changed session, partial execution, lost response or unavailable sample must refuse the outcome and invalidate continuity. A finite result store and one action in flight prevent reuse and unbounded retention. The design must document and test how frame advancement is observed rather than assuming one `runFrame` call advances one frame.

Keep the experimental consumer isolated from the progress reward/termination evaluator. Even syntactically valid candidate responses are diagnostic only until independent evidence establishes binary and input provenance, process/connection/producer binding, complete permitted lifecycle and mutation coverage, safe sampling, exact action/sample correlation, guest playthrough identity and the actual game transitions specified by S29. At that later point a separate reviewed admission decision and explicit configuration pin are required; do not predeclare trust.

## Alternatives

- Reuse v1 ACK and a later sample: rejected by the demonstrated sample-before-release counterexample.
- Clear the sampler's lifecycle flag based on fixture results: rejected because direct mutation, guest lifecycle and callback atomicity remain unverified.
- Wait only for the historical SDL bootstrap: unnecessarily excludes a separately reproducible candidate, but recovering it would not itself prove lifecycle.
- Treat the S23 host or a host-generated GUID as attestation: rejected; the host was built for session startup and frame delivery, not S29 qualification.

## Verification and migration

First test a diagnostic-only producer/consumer with real owner-thread ordering, press/release, no-frame-progress, malformed or mismatched IDs, replay, timeout, reset/load/reconnect and process teardown. Keep unsupported responses explicit and enforce bounded storage and size limits. Reproduce the build from pinned, audited inputs and record both successful and failed checks. Protect all original ROMs, saves, States and models using isolated copies. Independently witness real badge, starter and post-credits transitions and execute the complete S29 reward, recovery and policy-isolation matrix before considering admission. Until then all production configurations remain `DisabledZero` and nonterminal.
