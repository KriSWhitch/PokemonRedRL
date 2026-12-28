# ADR-0006: Bounded Emulator Transport and Evidence Protocol

**ID:** ADR-0006
**Date:** 2026-10-30
**Status:** Accepted
**Supersedes:** None
**Superseded by:** None
**Complements:** [ADR-0005](ADR-0005-visual-policy-ram-progress-boundary.md), [ADR-0003](ADR-0003-vision-frame-pipeline.md)
**Story:** [S10](../stories/archive/S10-protocol-contract-test.md)
**Decision approval:** 2026-10-30 - user approved the presented S10 plan, transport/evidence architecture and creation of its ADR. Actual loaded-ROM verification, read definitions and game-transition evidence remain unresolved.

## Context and Constraints

S22 needs verified environment evidence without exposing RAM to the visual/history actor. S10 must distinguish a bounded successful exchange from correct game semantics. Existing Lua/C# behavior is evidence of integration points, not a requirement to preserve parser defaults, unreliable reads or unbounded I/O.

The host-attached mGBA bridge, .NET 10, existing LuaSocket/lunajson and System.Text.Json remain. No production package, new emulator, learner, datastore migration or live/gameplay operation is authorized by this decision. Preserve saves, ROMs, models, replay, backups and runtime SQLite. Tests/live commands remain below five minutes each.

## Invariants and Seed Facts

### Invariants

- One serial owner and one request in flight per connection; no unbounded command/response backlog.
- Every operation has a finite total deadline and byte limits, including failures and reconnect attempts.
- A possibly executed action is not automatically resent. Acknowledgement is not action completion or proof of visible progress.
- Wire/schema validity does not establish ROM/read-map correctness. Missing, invalid, unsupported or unverified evidence cannot masquerade as legitimate zero/false achievement data.
- RAM remains environment-side. New progress DTOs/interfaces do not become actor, history, replay-observation or privileged critic inputs.
- Reconnect/source-session changes do not mean a new logical playthrough and do not clear S22's achievement ledger.
- Existing S9 capture/ownership/platform guards remain; this record does not enable learning or create a memory fallback.

### Seed Facts

- `SocketProtocol` appends one newline, reads until a newline suffix, ignores zero-byte EOF and has no response-size bound. `ConnectionManager` uses blocking connect and does not apply the declared 5,000 ms `TimeoutMs` to the inspected I/O path.
- Lua calls `enqueueButtonPress` before replying `OK`. The queue uses emulator-frame timing; the reply precedes completion of the queued press/release.
- Lua discards partial `receive('*l')` data on timeout and ignores the partial-send result. Both framing directions need bounded retained state.
- ControlPanel's `EmulatorPingProbe` expects `pong` in one read. `NetworkConfigFactory` also reads once and calls `EndConnect` after its connect wait even when that wait times out. These are additional consumers of the same transport contract, not reasons to redesign the UI or port-selection policy.
- Lua accepts eight buttons including Start/Select; the legacy ActionExecutor maps six. S11 owns the future policy action vocabulary and observation/action settling cadence.
- The inspected `get_state` is legacy, contains snake_case keys and unreliable fields, and carries no verified ROM/read-map provenance. Neither JSON parsing nor an all-zero early-game readout verifies badge/story/completion semantics.

## Decision

### Ownership, Bounds and Failure

Use a scoped asynchronous transport owner in Core, shared by that agent's button and environment-evidence consumers. Retain the existing ConnectionManager/SocketProtocol ownership boundary rather than creating another socket stack. Management probes reuse the bounded framing/deadline behavior with short-lived independent connections; they do not borrow an active agent's mutable connection.

The default whole-operation deadline is 5,000 ms. It starts at the caller boundary and includes ownership admission, connection attempts/retry delays, write and complete response read. Caller cancellation or a shorter explicit probe timeout wins. No per-read or retry resets the original deadline. Preserve a documented shorter connect cap where needed within the same total budget, not an unconditional blocking EndConnect after its timeout.

Maximum command line is 1,024 bytes; maximum response line is 65,536 bytes, including the LF terminator. Validate/count bytes before decoding or growing retained buffers. Commands cannot inject extra lines. Use explicit UTF-8/JSON decoding and newline framing, not a single TCP Read or arbitrary Trim as a protocol validator. A JSON string uses escaped newlines, not raw line breaks on the wire.

EOF, timeout, malformed framing, unexpected response/correlation, cancellation during uncertain I/O or size-limit failure invalidates the connection and disposes its buffers/stream/socket. Never leave a partial/late response for the next command. Coalesced data cannot be silently concatenated into one response or queued as a future acknowledgement. A later call may reconnect with a new source session, not replay the failed action.

### Versioned Action and Progress Exchange

Add an opt-in v1 JSON-line exchange for new action/progress consumers. Requests and responses carry an explicit version and matching `request_id`; command kind and payload are explicit. Validate response version, request identity, expected kind and field schema before accepting an outcome. A request ID correlates an exchange; it is not an exactly-once execution guarantee across disconnects.

Retain legacy `ping`/`pong` for management and `get_state` for unverified diagnostics. Distinguish JSON requests from legacy text commands without changing their meanings. Unsupported v1 is an explicit unsupported-protocol outcome: never silently substitute get_state as verified progress or downgrade an uncertain action to a legacy retry. Legacy DTO parsing fixes do not promote its fields to trusted achievements.

Both C# and Lua change together. Lua retains bounded partial receive/send state and offsets across existing frame callbacks, with at most one pending response and no pipelined backlog. Reject malformed/oversized input and retire failed clients without dropping a response suffix into another exchange. Existing frame callbacks still advance the input queue; wall-clock network deadlines do not imply that emulation advanced or a queued action settled.

### Action Outcomes

| Outcome | Meaning |
|---|---|
| `NotSent` | Failure/cancellation before any command write could start; no request was submitted by this operation. |
| `Rejected` | A valid correlated response explicitly confirms rejection before enqueue/execution. |
| `Accepted` | A valid correlated response confirms enqueue/acceptance only; not press/release completion, a settled observation or game progress. |
| `Unknown` | Write may have begun, but no trustworthy correlated acceptance/rejection was obtained. No automatic resend. |

Expose these outcomes instead of ignoring acknowledgement content. Matching rejection must not be emitted after enqueue. An exception during write is conservatively Unknown unless non-submission is proven. Preserve bounded failure details for diagnostics, without turning transport failure into game completion. S11 owns recovery/observation policy and must not infer that the action was undone.

### Separate Environment Evidence

Use a distinct versioned progress DTO and environment-facing interface instead of extending the actor's observation with legacy GameStateResponse values. Keep wire data models in DAL, parsing in the existing serialization boundary and source/semantic eligibility in Core; do not introduce a Core/Utils/DAL dependency cycle. Actor-facing button control and environment-facing progress access are separate contracts even when they share the scoped transport owner.

Use explicit wire-name binding and presence/type/range checks. Required values are not defaulted on absence; valid zero/false remains representable. Separate transport/schema errors, unavailable data, unsupported ROM/read-map, invalid evidence and duplicate/stale/discontinuous source observations. Audit legacy DTO consumers before changing their nullability or required-field behavior.

Progress metadata includes bridge/schema/read-map identity, attributable source session, sample ordering and emulator-frame metadata where verified. Host receipt time and request IDs are diagnostics/correlation, not proof of emulator-frame freshness. Equal/changed frame counters do not alone certify useful advancement or new playthroughs. Screen capture and RAM remain non-atomic.

A local ROM file hash or configured expected version does not prove which ROM is actually loaded. Confirm the runtime identity with a verified mechanism and independent ROM-specific references before a field becomes eligible progress evidence. Unknown identity or unverified addresses/predicates remain unsupported, never valid zero/false. Exact identity acquisition and read-map/catalog definitions remain gated inputs, not invented API calls or guessed memory addresses.

Validate eight separate badge identities and a distinct completion predicate using independent definitions and real before/after evidence for the supported ROM. S10 supplies supported raw facts; S22 owns selected milestone policy, weights, unpaid initial baselines and once-per-logical-playthrough accounting. Missing required transition evidence blocks S10 acceptance; mock masks or JSON fixtures cannot substitute for it.

### Verification and Delivery

Map implementation verification to S10 T1-T9: finite deadline/byte boundaries, fragmented/coalesced traffic, EOF/partial-send/cancellation cleanup, wrong/missing correlation, uncertain actions without resend, legacy ping compatibility, explicit JSON presence and environment-only evidence. Include the factory and ControlPanel ping consumers in framing/deadline regressions. Reuse Vision.Tests unless another test project is separately justified.

Actual loaded-ROM identity, independent read definitions, each required badge/event/completion transition and a coordinated real-bridge smoke remain separate evidence gates. Neither this ADR nor a loopback test satisfies them. Live commands/actions/checkpoint restores require separate permission. Required risk-based verification review precedes build; documented approval is not an implementation or training result.

## Alternatives Considered

- Add more fields to get_state and its actor-adjacent DTO: smaller initial diff, but preserves ambiguity about presence, provenance and policy access. Keep it diagnostic; introduce the separated evidence contract.
- Per-read timeout and one-read ping: simpler but slow partial traffic can exceed the total budget, TCP fragments can be rejected incorrectly and blocking connect can outlive its wait. Use a single absolute deadline and line bound.
- Retry every lost button acknowledgement: hides network faults but may execute an action twice. Report Unknown and leave recovery to the caller.
- Rely only on serial legacy replies without request IDs: cannot reliably distinguish a delayed/duplicate same-shaped acknowledgement. Correlate v1 action/progress replies explicitly.
- Binary framing/new serialization package: unnecessary dependency and producer migration for this bounded local protocol. Retain JSON/text lines with explicit validation.
- Ban RAM or add OCR to verify milestones: contradicts the approved environment-evaluation boundary or adds unrelated recognition complexity. Validate permitted RAM independently.

## Consequences, Risks and Migration

This adds v1 DTOs/handlers and a coordinated migration path, not a new learner. New consumers opt into the validated protocol; old replay/models are neither reused automatically nor migrated. Existing management text commands remain usable; tested legacy behavior does not imply semantic trust.

Five seconds can expire while mGBA is paused or unable to service callbacks. Report an infrastructure failure, not completion, and measure real cadence before S11 integration. Shared transport reuse must preserve each probe's caller timeout and cleanup. This work does not fix unrelated discovery range arithmetic or redesign ControlPanel.

The decision complements ADR-0005 and ADR-0003, superseding neither. RAM identity/read definitions, exact supported event/completion fields and required live evidence remain open gates. New tests, source code and gameplay have not been executed by recording this architecture. Archive, commit, push, merge and further branch operations are not authorized here.

## Approved Runtime Scope Amendment (2026-10-31)

The user permitted live access, a project-owned mGBA build/fork where useful, and the presented work-structure correction. This amendment supersedes the original fixed host-attached/no-live permission constraints above, not the transport/evidence decision or its recorded seed facts. mGBA 0.10.5 is a historical tested baseline, not a permanent product requirement.

- Prefer a suitable upstream build; minimal frontend/core lifecycle integration is permitted when it makes S10's attribution boundary simpler and verifiable. Pin source revision/build identity and exercise the actual selected binary, Lua/native APIs and restore/rewind/image-change paths. Record applicable MPL-2.0 and third-party obligations before distributing a modified build.
- Live diagnostics and bounded verification use a recorded target and isolated working-copy ROM/State/battery-save inputs for startup/mutation. Preserve originals and existing user sessions; training, destructive overwrite and datastore migration are not authorized. Keep the existing per-command limits and clean up only resources created by the check.
- Native lifecycle hooks are an available design option, not proof of exhaustive coverage. Guest-game initialization/save autoload, image-to-RAM association, independent transitions and completion-stage selection remain separate gates. The concrete proof/lifecycle design and revised detailed S10 plan still require approval before implementation.
- Retain one owner, one original 5,000 ms total deadline, 1,024/65,536-byte LF-inclusive bounds, explicit action outcomes, no automatic resend, and the visual-policy/environment-RAM separation. No new wire command or atomic screen/RAM guarantee is introduced by this amendment.
- Managed ControlPanel sessions and embedded interactive views are follow-on E3 scope. They do not require headless Docker or direct in-process/P/Invoke hosting, do not reopen S3/S9, and do not become S10/I1 core acceptance gates. A changed capture/render path needs its own integration decision and verification; old PrintWindow results do not prove it works.

The amendment records permission and scope, not a built fork, live test result or eligible progress catalog. See [S10](../stories/archive/S10-protocol-contract-test.md#approved-course-correction-2026-10-31) and [E3](../epics/E3-emulator-integration-runtime.md) for the revised execution boundary and follow-on acceptance envelopes.

## Delegated Evidence Contract Decision (2026-12-27)

Under the user's instruction to continue S10 and make the remaining decisions independently, select a single correlated `kind: "evidence"` request and one compact response. The request payload carries `schema: "mgba.progress-evidence.v1"` and read-map ID `pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1`. It requests one native owner-thread capture; do not use begin/chunk/release or renew the five-second operation deadline.

A `valid` payload requires exact schema and read-map IDs, selected producer build identity, a 32-character lowercase hexadecimal source ID, positive non-wrapping generation and sequence numbers, actual loaded-image size 1,048,576, and SHA-256 `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B`. Its exact raw-fact set is `badges_mask` (unsigned byte), `hof_team_count` (unsigned byte), and Boolean `event_got_starter`, `event_got_pokedex`, `event_beat_champion_rival`, and `post_credits_return`. Frame/timestamp fields are omitted because their freshness semantics are not established. `unavailable` and `unsupported` responses carry an explicit reason and no facts; malformed/missing/extra/duplicate fields, wrong types, range errors, identity mismatch, stale ordering or request-correlation mismatch fail closed. Stale/duplicate/discontinuous classifications are host-derived, not producer claims.

The native capture must hash the active ROM bytes with Windows CNG SHA-256 and sample the selected RAM facts in one owner-thread operation. It binds the sample to a per-core random source ID and an observed lifecycle generation. The host must compare the returned image/read-map/build identity with the exact supported catalog before exposing facts. A source or generation boundary resets transition continuity; it is not a new logical playthrough. A patched or different ROM, unknown lifecycle/alias state, unavailable owner thread, overflow, or failed hash is unsupported/unavailable, never a zero-filled success. This fixes the contract, not its implementation or T4-T9 evidence.

Select `EVENT_GOT_STARTER` as the one required story transition for S10. Select **post-credits return** as the completion stage, represented only by the candidate `wElite4Flags` bit 0 at `0xD734` after independent transition verification. Do not expose a general `is_complete` or claim durable main-save completion: the source audit demonstrates that save/load, title initialization and New Game can restore or clear the marker independently of a newly completed run. An already-true first sample is a baseline, not a new event. All eight badge identities remain separate required transitions.

## Offline Implementation Checkpoint (2026-12-27)

The actual Lua bridge now accepts the correlated evidence request, validates the bounded response and preserves the native JSON payload text so 64-bit counters are not rounded by Lua. The managed evidence client/strict schema and a .NET-to-production-script stdio round-trip are implemented. The managed suite passes 126/126 with no skips when the retained Lua executable is configured; the standalone actual-script suite passes 70/70. These are offline tests with controlled emulator/socket/clock dependencies, not live LuaSocket or game-semantics evidence. The native C adapter compiled in an `ENABLE_SCRIPTING=ON`, `USE_LUA=OFF` profile only; its invocation by a real mGBA Lua runtime remains unverified. See the [S10 bridge checkpoint](../stories/archive/S10-protocol-contract-test.md#native-progress-evidence-bridge-checkpoint-2026-12-27); no acceptance gate or semantic decision is changed.