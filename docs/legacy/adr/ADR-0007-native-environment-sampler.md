# ADR-0007: Opt-in Native Environment Sampler

**ID:** ADR-0007
**Date:** 2026-10-31
**Status:** Accepted
**Supersedes:** None
**Superseded by:** None
**Complements:** [ADR-0006](ADR-0006-bounded-emulator-evidence-protocol.md), [ADR-0005](ADR-0005-visual-policy-ram-progress-boundary.md), [ADR-0003](ADR-0003-vision-frame-pipeline.md)
**Story:** [S10](../stories/archive/S10-protocol-contract-test.md)
**Decision approval:** 2026-10-31 - the user explicitly approved the presented native sampler, ADR creation and limited isolated-build prototype. Acceptance of this design is not runtime verification or approval of a completion predicate.

## Artifact Location Addendum (2026-10-31)

At the user's request, the two S10 TEMP experiment roots are fully preserved in ignored project-local runs/s10-native/archive/reference and archive/lua, with complete SHA-256 inventories. [tools/s10-native](../../../tools/s10-native/README.md) retains canonical reusable inputs/launchers; a separate D: work tree reproduces unified 15+11 and image-only 12+11, while relocated Lua passes 58/58. Historical TEMP/source/binary identities below describe archived evidence, not active paths or fresh binary hashes. See [S10 storage evidence](../stories/archive/S10-protocol-contract-test.md#project-local-experiment-storage-2026-10-31) for identities and cleanup outcome. Ignored archives require disk backups; no commit/publication, official submodule change, production package or acceptance waiver is introduced. Requested cleanup is limited to the two exactly verified former roots.

### Native Byte-Write Evidence (2026-11-01)

The [S10 follow-up](../stories/archive/S10-protocol-contract-test.md#native-byte-write-invalidation-2026-11-01) replaces two proven direct-write counterexamples with guarded busWrite8/rawWrite8 entry invalidation after RED. Unified 17+11 and image-only 12+11 pass, including ordering/isolation/saturation; fresh preparation from the pinned archive plus current patches is verified. This is explicitly registered fixture instrumentation, not a production ABI, a whole-operation lock or complete mutation/guest coverage. Wider/alias/cheat/thread/publication and semantic gates above remain open. Exact hashes/transcripts and preserved earlier artifacts are in S10; official source/fork/pin/Git lifecycle remain unchanged.

### Native Wide-Write Evidence (2026-11-01)

The [S10 follow-up](../stories/archive/S10-protocol-contract-test.md#native-wide-write-invalidation-2026-11-01) adds guarded bus/raw 16/32-bit entry dispatch to the existing observer after RED. Unified 21+11 and image-only 12+11 pass; four actual-WRAM cases verify one epoch/notification before any byte changes. This extends the fixture wrappers, not lower-level/cheat/alias coverage, arbitrary ROM/segment support, thread safety or semantic eligibility. Current and preserved historical identities are in S10; this decision and its production/transition gates remain unchanged.

### Native WRAM Alias Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-wram-alias-refusal-2026-11-01) proves retained WRAM pointers bypass epochs even across recapture. Provisional guarded notification before return now invalidates and sticks fixture refusal through reset/reload until deinit. RED/GREEN 23+11, image-only 12+11, full unchanged output and owner isolation pass. This conservative experiment does not decide final eligibility, alias leases or thread ownership; other mutable blocks/cheats/CPU/adoption remain unsupported. Production/schema/guest/transition gates and this decision remain unchanged.

### Native ROM Copy and Alias Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-rom-copy-and-alias-refusal-2026-11-01) proves retained ROM aliases change independent active hashes without epochs. Opt-in exact-capacity copying now avoids issuing an alias for sampling/length inspection; the caller must supply a valid non-overlapping owned destination. Public ROM exposure provisionally sticks refusal through reset/reload until deinit, separately from WRAM. Native 27+11 and image-only 12+11 pass after RED, including capacity/digest/immutability, unchanged output and fresh-attachment isolation. This does not approve a production ABI, alias leases, eligibility or thread/deadline policy. Other blocks/cheat/CPU/adoption and production/schema/guest/transition gates remain open; this decision is unchanged.

### Native Memory Block Exposure Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-memory-block-alias-refusal-2026-11-01) extends provisional refusal to VRAM/SRAM/OAM/HRAM via one guarded observer with block ID. Native 36+11 and image-only 12+11 pass after VRAM RED: actual first-byte mutations, unchanged output, one notification/epoch, reset/reload persistence, fresh-owner isolation and unknown-ID non-exposure are verified. All six memory-block getter returns are covered, not other pointer APIs/cheat/CPU/adoption or thread ownership. This experiment does not approve final ABI/eligibility/deadline policy; production/schema/guest/transition gates and this decision remain unchanged.

### Native CPU Execution Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-cpu-execution-barrier-2026-11-01) proves HRAM CPU stores bypass write wrappers. Opt-in step/runLoop/runFrame begin/end dispatch now holds fixture executionDepth through exit, advancing epoch only at outer entry. Native 44+11 and image-only 12+11 pass after RED, including real stores, unchanged output, post-return capture, nested-step balance and owner isolation. RunLoop may return at an already-due event; fixture warmup observes that boundary before baseline rather than changing emulator semantics. This is not thread locking, complete low-level/cheat/register coverage, final ABI/deadline/eligibility or guest semantics. Production/schema/transition gates and this decision remain unchanged.

### Native Register Write Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-register-write-barrier-2026-11-01) proves direct mCore register writes bypass prior notifications. The original entry point now brackets unchanged private register-assignment semantics with the existing execution observer. Fixture depth blocks capture through exit and advances only the outer epoch, conservatively including rejected attempts. Native 79+11 and image-only 12+11 pass after actual write RED: 14 name/mask cases, three rejections, entry/exit values, unchanged output, post-return capture, owner isolation and read-only behavior are checked. Balanced context fixes strict replay without relaxing verification. Direct CPU/register-field/cheat/other pointer/adoption/thread paths and production/schema/guest/transition/deadline gates remain open; this decision and production eligibility policy are unchanged.

### Native Direct CPU Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-direct-cpu-barrier-2026-11-01) proves direct SM83Tick stores bypass mCore callbacks. Opt-in complete Tick/Run begin/end dispatch now shares the fixture owner's execution depth, with separate CPU notification counts and one outer epoch. Native 83+11 and image-only 12+11 pass after RED: standalone epochs, unchanged output through every exit, immutable RAM, post-return capture, owner isolation and existing nested/register cases remain verified. Strict replay adds sm83.c as the fifth controlling comparison. Unbound CPUs are not adopted or made eligible; register-field/reset/IRQ/component/cheat/internal-memory/other pointer/thread paths and production/schema/guest/transition/deadline gates remain open. This decision and production eligibility policy are unchanged.

### Native CPU IRQ Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-cpu-irq-barrier-2026-11-01) proves SM83RaiseIRQ changes irqPending without prior dispatch. Opt-in begin/end now shares the existing CPU owner depth while leaving request semantics unchanged. Native 89+11 and image-only 12+11 pass after RED for fresh, repeated and nested requests, full unchanged output, pre/post flags, one outer epoch, post-return capture and owner isolation. Repeated requests conservatively invalidate the fixture; this is not production policy or proof of interrupt servicing/guest achievement. CPU field/reset/component/cheat/internal-memory/other pointer/adoption/thread paths and production/schema/guest/transition/deadline gates remain open; this decision is unchanged.

### Native Coordinated Reset Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-coordinated-cpu-reset-barrier-2026-11-01) proves actual CPU/board reset precedes missing capture barriers. Complete SM83Reset and mCore reset dispatch now share depth; fixture reset counting remains, but epoch advances only outside active depth. Native 95+11 and image-only 12+11 pass after RED for direct/mCore/repeated reset, real board callback capture refusal, balanced pairs, one outer epoch, fresh actual RAM and owner isolation. Five-source strict replay is unchanged in scope. Direct GBReset/CPU field/component/cheat/internal-memory/other pointer/adoption/thread paths and production/schema/guest/transition/deadline gates remain open; native reset does not prove guest Init/New Game/completion semantics. This decision is unchanged.

### Native Direct Board Reset Evidence (2026-11-01)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-direct-board-reset-barrier-2026-11-01) proves direct GBReset changes actual board/PC while bypassing CPU/mCore reset entry. Complete guarded board dispatch now uses the same nullable CPU observer and owner depth. Native 99+11 and image-only 12+11 pass after RED for direct/repeated calls, unchanged capture output inside the original active-region callback and through exit, one outer epoch, fresh actual RAM and owner isolation. CPU/mCore reset regression includes nested board pairs without a second epoch or altered reset counting. Five-source strict replay remains in scope. Direct CPU/register fields, components/cheats/internal-memory/other pointers, adoption/thread ownership and production/schema/guest/transition/deadline gates remain open. Native reset is not guest Init/New Game/completion proof; this decision is unchanged.

## Context and Constraints

The official local mGBA source at c65e8a3d4666b0ea68a01578232452f31b185332 exposes SHA-1/MD5, but its GB checksum function prefers romVf over the active image. An extracted-function probe passed seven source-selection checks with recording hash stubs: changing the active image did not change that selection; fileless non-pristine SHA-1 used an empty buffer; CRC32 returned stored data. This is source/control-flow evidence, not execution of mGBA or a cryptographic backend. The old 0.10.5 snapshot remains historical evidence for that one image.

The retained source tree's build cache reports version 0.11.0 with unknown commit provenance. Do not equate that cache with a reproducible build of the selected source. Native integration needs a fresh attributable build and isolated ROM/State/battery-save copies. No original data, existing user session, learner, UI or Linux Agent changes are authorized by this decision.

## Invariants and Seed Facts

- The actor and its history/replay receive images and permitted own-interaction history only. Native RAM remains environment-side and cannot self-certify semantics.
- Preserve ADR-0006's single owner, one request in flight, original 5,000 ms total deadline and 1,024/65,536-byte LF-inclusive limits. No automatic action resend or new-budget cleanup.
- A local file hash or current mGBA checksum is not a hash of the actual active cartridge bytes. Unknown patch/cheat/overlay behavior stays unsupported.
- A source generation belongs outside serialized game state. Restoring a savestate cannot restore an old generation or establish a new logical playthrough.
- ROM/RAM association at capture is distinct from screen/RAM atomicity, progress freshness, guest-game lifecycle, completion semantics and durable save completion.

## Decision

### Capture and Hash Ownership

Implement an opt-in Windows native environment sampler on a reproducibly pinned mGBA build. In a verified core-owned execution boundary, validate the supported ROM geometry, copy the actual complete cartridge image and selected raw RAM bytes into one owned bounded capture, and compute SHA-256 from that copy using Windows CNG. Never call the existing backing-file checksum as loaded-image proof. Initially bound the image to the supported 1,048,576-byte Red reference; unknown size/platform/image capabilities fail closed before copying.

At most one image copy/capture is retained per sampler. Native temporary data, CNG handles and buffers have explicit cleanup on success/failure; bytes from failed/expired captures cannot be reused as a later result. The host compares the digest and source/build/read-map metadata against its independent supported definitions. The exact wire schema and field eligibility require review before bridge integration; this decision does not freeze invented native/Lua APIs.

### Lifecycle and Publication

Carry attributable source identity, a non-serialized generation and sample ordering. Establish and test the actual mutation/observation boundary for core/image replacement, reset, state load including failed/partial loads, rewind and supported patch/write paths. Mutation invalidates eligibility before uncertain work, not only after a successful notification. Retained capture and invalidated sessions cannot silently become current again. Unknown hook coverage is Unsupported; a new token or frame counter alone is insufficient.

Guest Init/New Game/main-menu battery-save autoload are separate ROM-specific paths, not automatically covered by emulator reset hooks. Resolve their impact and Q2's selected completion stage with independent references and actual transitions. A raw positive or 0-to-1 post-credits candidate never proves fresh completion by itself. S22 still owns unpaid baselines and once-per-logical-playthrough accounting.

### Transport, Deadline and Deployment

Return a single compact correlated environment response, not the full ROM or 64 separately budgeted chunks. Preserve the existing transport owner and deadline; acquisition, copying, hashing, validation and response publication share the original operation budget. Shorter caller limits win. Check elapsed time/cancellation at stage boundaries and reject late results; do not claim forced preemption inside allocation/native/CNG calls or paused emulator callbacks. Measure latency on the actual build before acceptance.

The native feature is opt-in. Unsupported hosts retain existing diagnostic/action behavior but do not downgrade to unverified progress. Keep Windows CNG dependencies on the emulator side, not in the cross-platform Agent or WPF-independent frame contracts. A native sampler does not implement S23 managed startup, S24 embedding, S16 headless Docker or S17 P/Invoke. Review MPL-2.0 and third-party distribution obligations before shipping modified binaries.

### Limited Prototype and Verification Gates

First verify an isolated CNG/capture prototype with an independent host SHA-256 oracle: pristine reference image, deliberately changed active-image bytes with an unchanged backing file, immutable copied RAM/image after source mutation, unsupported geometry, deadline/cancellation and cleanup. Controlled native fixtures test mechanics, not actual mGBA association, lifecycle delivery or ROM semantics.

Then build a minimal attributable emulator/core target and verify actual core capture, reset/load/rewind/image-change failure behavior and native/Lua integration. Do not promote prototype fixtures into live transition evidence. Retain all S10 CAP-1 through CAP-6 and T1-T9 gates, including real badge/event/completion transitions and required review. No prototype pass enables training or exposes new progress facts to S22.

## Alternatives Considered

- Upgrade and use emu checksum: smaller integration, but the inspected implementation hashes the backing file or an empty buffer in relevant branches. It does not prove active-image content.
- Lua image snapshot plus 64 chunks: retains the existing ABI, but needs one immutable 1 MiB image, compound ownership/deadline across all chunks/hash/release and verified lifecycle association. Keep as historical unapproved fallback, not the selected path.
- Add only Lua reset/session tokens: does not establish state-load/rewind/guest lifecycle coverage or actual-image identity.
- Replace the bridge with direct C# core hosting: adds platform, lifetime and UI work outside the bounded S10 need; retain TCP/Lua and native opt-in capture.

## Consequences, Risks and Migration

Native maintenance and a reproducible Windows build become explicit costs. The main risks are incomplete mutation coverage, hidden patched/cheated execution semantics, memory/copy/hash latency and falsely equating captured bytes with newly earned achievements. Unsupported behavior stays unavailable rather than becoming false/zero progress.

This complements existing ADRs; it supersedes none and does not erase their historical evidence. No new production .NET package, datastore migration, replay reuse, UI workflow or Git lifecycle operation is introduced. Record prototype and actual-core results separately; the selected design remains unverified until its stated checks run.

## Limited Prototype Evidence (2026-10-31)

The explicitly approved first prototype passed 11 Windows CNG fixture checks. A fresh pinned-source GB-only static core linked into a Windows test executable then passed those 11 plus six actual cartridge/bus-RAM/patch/native-state/reset checks. The core's backing-file SHA-1 remained unchanged after active ROM mutation while CNG over the captured active bytes matched an independently mutated host hash. Build/source/artifact identities, commands and reproduced harness repairs are recorded in [S10](../stories/archive/S10-protocol-contract-test.md#actual-core-prototype-checkpoint-2026-10-31).

This verifies the limited single-threaded experiment, not the complete decision. RAM writes, generation/support flags and clock are controlled by the harness. No automatic lifecycle observer, Qt/Lua ownership test, wire handler, guest transition or eligible achievement is implemented. Remaining gates above still apply; no existing user session or original save/State was used.

### Native Load Observer Follow-up

A subsequent test-only patch in the extracted TEMP source instruments _GBCoreLoadState before GBDeserialize. The unmodified-core test first failed specifically on missing rejected-load invalidation; with the hook, six load-observer checks and 11 CNG fixtures passed. Native callback delivery invalidates a retained sample on rejected/successful/repeated loads, observes RAM before restore and advances the test-owned external generation without wraparound. The observer is explicitly attached/detached by a single-core, non-running harness; no production ABI or automatic full-session support is selected. Exact source/patch/build/binary hashes, reproduction, the repaired CRLF patch failure and retained baseline identities are in the [S10 follow-up](../stories/archive/S10-protocol-contract-test.md#native-load-observer-checkpoint-2026-10-31).

This does not verify partial-load mutations, other deserialization paths, rewind/reset/image changes, guest lifecycle, Qt/Lua delivery or thread safety. Successful deserialization does not itself reauthorize evidence. The official submodule and parent gitlink remain unchanged, and full S10 acceptance remains open.

### Native Reset Observer Follow-up

A subsequent reset-only TEMP probe first failed with registration but no _GBCoreReset dispatch. With entry dispatch, six reset-observer checks plus 11 CNG fixtures passed; the rebuilt loadState regression also passed six plus 11. The reset callback observes a controlled CPU PC before reset changes it, invalidates retained capture, advances/saturates the external generation and detaches cleanly. Native State restore does not restore this reset-sidecar generation, but the separate reset probe is not a unified load/reset policy. No guest instructions or frames were executed.

The current source is byte-compared with the pinned archive plus retained patches without overwriting edits. [S10](../stories/archive/S10-protocol-contract-test.md#native-reset-observer-checkpoint-2026-10-31) records RED/GREEN, hashes, rebuilt versus historical artifacts and guarded reproduction. Per-core lifetime, actual rewind, alternative/partial mutations, guest semantics, concurrency and Qt/Lua/bridge remain open. No production API, submodule/fork change or progress eligibility is delivered.

### Per-Core and Actual Rewind Follow-up

The next TEMP target routes both hooks to one two-slot test registry. After a specific RED with load unwired, ten per-core/rewind checks plus 11 CNG fixtures passed: owner isolation, shared reset/load generation, actual synchronous rewind, rejected State, attachment reuse rejection and exhaustion. No source hook changes were needed. The corrupted rewind State demonstrates that mCoreRewindRestore can return true while the named loader rejects its load; the epoch remains invalidated, not reauthorized by that return. Named-load savedata/RTC processing after rejection was also observed, without certifying particular side-effect values.

[S10](../stories/archive/S10-protocol-contract-test.md#native-per-core-and-rewind-checkpoint-2026-10-31) records exact identities and non-overwriting comparisons of core/rewind/serialize source. Binding/support/writes/clock remain fixtures, detach/rebind is manual, and matchesEpoch is not production eligibility. Early extraction failures, partial side effects, automatic lifetime/image changes, guest behavior, threads and Qt/Lua/bridge remain open; a unified test counter does not close the decision's full verification gates.

### Named-Load Boundary Follow-up

The existing TEMP harness now passes 14 native checks plus 11 CNG fixtures after RED on early extraction rejection bypassing the native load hook. A guarded named-loader entry/exit callback invalidates before extraction and stays active through extra-state processing; nested native loads do not advance the test epoch twice. A corrupted State returns false yet its actual native savedataRestore changes controlled SRAM from 0x99 to 0x42. Successful named load and real synchronous rewind with both hooks confirm paired exits, unchanged other-core attribution and sticky invalidation, not automatic eligibility.

[S10](../stories/archive/S10-protocol-contract-test.md#native-named-load-boundary-checkpoint-2026-10-31) records the rebuilt/current versus baseline hashes and strict no-fuzz patch reproduction. Only extracted TEMP serialize.c is additionally patched; the official submodule and selected source revision remain unchanged. Manual binding, support/writes/rearming and non-threaded observers remain fixtures. Other partial mutations, allocation failure, automatic lifetime/image/guest paths and thread-owned Qt/Lua/bridge delivery still require verification; the decision's production and semantic gates are unchanged.

### Automatic Core/Image Lifetime Follow-up

A new TEMP harness passes 12 lifetime checks plus 11 CNG fixtures after RED without native dispatch. Guarded successful-init binding, pre-load/unload/deinit invalidation and paired load result cover missing images, owner isolation, registry capacity, NULL rejection retaining old native bytes, changed-image replacement, destructive replacement map failure, automatic deinit and actual allocator address reuse with a fresh attachment. Exhaustion remains unsupported across reload. The previous 14 reset/load/rewind checks plus 11 fixtures pass in a separate combined-source regression executable; prior binaries are preserved.

[S10](../stories/archive/S10-protocol-contract-test.md#native-automatic-coreimage-lifetime-checkpoint-2026-10-31) retains current/historical identities and strict four-path source comparisons. Image lifetime and reset/named-load registries are still separate test models; image-ready is not RAM/progress-ready. Unify attribution and verify remaining mutations, guest paths, threads and native/Lua delivery before production eligibility. No official submodule/fork/pin, wire/completion choice or full acceptance gate changes.

### Unified Attribution Follow-up

The TEMP unified target now routes all existing image/reset/native/named callbacks to one automatically bound test registry. After a specific RED with reset unwired, 15 checks plus 11 CNG fixtures pass: shared external epoch and owner isolation, direct/early/rejected State invalidation, capture refusal during actual post-rejection SRAM restoration, once-only nested named/rewind advancement, image failure/reload, actual attachment reuse and exhaustion. A successful image load before first completed test-owned reset cannot emit unavailable RAM as zero. The image-only shared-helper regression passes 12 plus 11 in a separate binary; earlier executables are preserved.

[S10](../stories/archive/S10-protocol-contract-test.md#native-unified-attribution-checkpoint-2026-10-31) retains current/historical hashes and strict four-path source comparison; native patches are unchanged. Readiness remains test-owned, and entry-only reset/native invalidation is not a whole-operation lock. Remaining mutations, concurrency, guest paths, native/Lua publication and semantic eligibility still require verification. One fixture registry does not select a production ABI/schema or close any full acceptance gate.

## Fork and Submodule Maintenance Direction (2026-10-31)

The user requested that the discussed repository arrangement be retained for future implementation. This records the intended maintenance workflow, not creation of a fork, selection of an account/URL/branch, permission to publish, or verification of the sampler.

### Current State and Intended Layout

- The parent repository's [.gitmodules](../../../.gitmodules) declares external/mgba with https://github.com/mgba-emu/mgba.git, the official upstream. The inspected local source revision is c65e8a3d4666b0ea68a01578232452f31b185332; the TEMP prototype did not modify that checkout or deliver fork changes.
- When production native integration requires project-owned changes, maintain them in a separate mGBA fork under the user's GitHub account and retain external/mgba as the parent project's Git submodule. Prefer unmodified upstream where it satisfies the verified contract; do not create a fork solely to rename an unchanged dependency.
- In the fork checkout, origin is intended to identify the user's fork and upstream the official repository. Confirm actual remotes before any operation; these names are a future convention, not a description of today's local configuration. Configure upstream independently in each clone; .gitmodules does not distribute that additional remote.
- The parent stores a submodule commit (gitlink), not a copy of the fork's source or an automatically following branch. Version .gitmodules with the selected fork URL and pin an exact tested commit. A fork branch moving on GitHub must not silently update the parent dependency.

### Change and Update Sequence

1. Before initial setup, confirm the account, fork URL, visibility and integration branch with the user, and obtain approval for the concrete repository/remote/branch/publication operations. Do not silently repoint an existing checkout, switch a worktree, or carry unrelated changes into the fork.
2. Make and verify mGBA changes in the fork repository, retaining source revision, build configuration/toolchain, binary identity, tests and relevant MPL-2.0/dependency notices. Fork commits and parent-project commits are separate operations requiring their applicable approvals. Never include copied ROMs, saves/State, model/replay data or generated build caches in the fork.
3. Before sharing a parent revision, ensure its tested submodule commit is available from the configured fork URL to intended consumers; a local-only commit is not reproducible for another clone. Update and review the parent gitlink, .gitmodules when necessary, and relevant build/evidence documentation together. Publish either repository only with explicit approval; this note grants none.
4. Fresh consumers initialize recursively, for example with git clone --recurse-submodules. Existing clones synchronize changed submodule URLs and initialize/update to the parent-pinned revision. Inspect and preserve local submodule changes first; never use force/reset/cleanup to make an update succeed. Do not use an automatic remote-tip update as the reproducible build procedure.

Keep the fork's integration changes small and review official upstream updates explicitly. A merge/rebase or upstream version bump requires renewed build and affected native/Lua/transport/lifecycle checks before changing the parent's pin; no background update or automatic upstream promotion is implied. Generated binaries and runtime evidence are distinct from source commits, and a pinned source revision alone does not identify a tested binary. This arrangement does not close Q1/Q2, authorize training or change any S10 acceptance gate.

## Native Evidence Producer Checkpoint (2026-12-27)

The accepted design now has an isolated, reproducible patch against the pinned mGBA source. The patched core exposes an owner-thread capture that hashes the active image with CNG SHA-256, reads the selected map and emits source/generation/sequence attribution; lifecycle and covered mutation hooks invalidate it, and exhaustion/unsupported conditions fail closed. The native regression passes 146 unified checks plus 11 CNG fixtures and 12 lifetime checks plus 11 fixtures. A scripting-enabled build compiles the C adapter with `USE_LUA=OFF`; actual Lua runtime invocation, frontend behavior, complete alias/mutation coverage, concurrency and real game transitions remain unverified. The corresponding bridge/managed tests and exact limits are in the [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-progress-evidence-bridge-checkpoint-2026-12-27). ADR-0007 remains an accepted design, not a claim that the sampler is production-eligible or S10 is complete.

The subsequent [Lua-enabled headless probe](../stories/archive/S10-protocol-contract-test.md#lua-enabled-frontend-adapter-probe-2026-12-27) exercised the actual native method and verified invalid-map and lifecycle refusals. It did not establish owner-thread eligibility, the real bridge/managed exchange or semantic transitions; the preceding compile-only limitation is historical.

The [lifecycle boundary follow-up](../stories/archive/S10-protocol-contract-test.md#fail-closed-lifecycle-boundary-follow-up) applies this decision's fail-closed requirement: lifecycle coverage defaults unverified, direct reset/State-load capture is excluded in controlled fixtures, and named load is sticky unsupported. The isolated managed/Lua/native path returns unsupported without test-only authorization; no callback atomicity or production eligibility is established.

The [direct ROM unload follow-up](../stories/archive/S10-protocol-contract-test.md#direct-rom-unload-follow-up) prevents a controlled direct unload/reload from silently reviving the same source; removal of a loaded image is sticky unsupported. Initial empty unload remains possible, and complete initial-load/concurrency coverage and reauthorization remain unverified.

The [contended capture follow-up](../stories/archive/S10-protocol-contract-test.md#contended-capture-boundary) removes a blocking evidence-mutex wait from the Windows prototype by refusing a busy capture. It does not establish a hard real-time deadline, complete concurrency safety or production eligibility.

The [reentrant capture follow-up](../stories/archive/S10-protocol-contract-test.md#reentrant-capture-boundary) separately rejects same-thread nested captures, which Windows critical sections otherwise admit. It does not establish protection against reentrant mutations or complete lifecycle safety.

## Delegated Capture Contract Decision (2026-12-27)

The delegated S10 decision selects one compact native capture rather than Lua image chunks. On the emulation owner thread, the selected producer must verify the core/image/lifecycle state, hash the actual active ROM bytes with CNG SHA-256, read the versioned RAM map, and publish the image identity, facts, source ID, generation and sequence as one correlated evidence response. This removes multi-request image ownership from the wire path; it does not claim that the existing test-only observer is production-safe or that all mutation/alias paths are covered.

Only the exact supported Red image, source/read-map identity and tested producer build may return `valid`. A response during mutation, without owner-thread attribution, after an unobserved pointer escape, with unsupported ROM contents, or after counter exhaustion must fail closed. Capture and mutation hooks must share per-core owner state; no unsynchronized global fixture registry is accepted as production implementation. Save-load, rewind, reset, ROM patch, cheat, mapper and external-memory paths require tests on the selected build. The accepted native design and all semantic, concurrency, live-runtime and review gates remain in force.