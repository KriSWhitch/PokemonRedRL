# Project Spec — PokemonRedRL

**Last updated:** 2026-12-30
**Active Initiative / next work:** See [Work Items Registry](WORK_ITEMS.md)

> **What this file is.** Project context, technical state, architecture decisions, and risks. The [Work Items Registry](WORK_ITEMS.md) is the sole source of truth for work-item IDs, hierarchy, statuses, dependencies, branch state, and next actions. Do not duplicate its tracking tables here.

---

## Quick Reference

| Artifact | Path | Role |
|---|---|---|
| Project conventions | [`.github/copilot-instructions.md`](../.github/copilot-instructions.md) | Build/run commands, solution layout, BMAD workflow, Spec Law |
| Work Items Registry | [`docs/WORK_ITEMS.md`](WORK_ITEMS.md) | Canonical hierarchy, statuses, dependencies, branch state, and next work |
| BMAD workflow guide | [`docs/BMAD-WORKFLOW.md`](BMAD-WORKFLOW.md) | Start/resume command and end-to-end Copilot process |
| Codebase map | [`docs/CODEBASE_MAP.md`](CODEBASE_MAP.md) | File-by-file component inventory |
| Narrative overview | [`docs/PROJECT_OVERVIEW.md`](PROJECT_OVERVIEW.md) | What/why, design tradeoffs, known gaps |
| BMAD config | [`_bmad/config.toml`](../_bmad/config.toml) | Output folders, active initiative, language |
| BMAD migration | [`docs/BMAD-MIGRATION.md`](BMAD-MIGRATION.md) | Old→new prompt mapping, setup instructions |
| Readme | [`README.md`](../README.md) | Entry point for new contributors |

---

## Work Item IDs and Naming

`docs/WORK_ITEMS.md` is the authoritative registry for ID allocation, legacy aliases, hierarchy, status, dependencies, branch state, and next actions. IDs are project-global, sequential by namespace, stable, and never reused or renumbered. Canonical work records and branches include the ID. Do not maintain a second allocation or status table in this file.

## Decision and Brainstorm Records

| ID | Type | Status | Canonical record | Incorporated decisions/relationships |
|---|---|---|---|---|
| ADR-0001 | ADR | Superseded | [Vision representation](adr/ADR-0001-vision-representation.md) | Historical S7 fusion; superseded by ADR-0005 for visual/history policy input |
| ADR-0002 | ADR | Accepted | [RL algorithm selection](adr/ADR-0002-rl-algorithm-review.md) | S8; cited by I1, E2 |
| ADR-0003 | ADR | Accepted | [Host-local vision frame pipeline](adr/ADR-0003-vision-frame-pipeline.md) | S9; Windows diagnostic capture, scoped frame ownership, Linux memory-only preservation; complements ADR-0001 |
| ADR-0004 | ADR | Superseded | [Learner-independent visual reward contract](adr/ADR-0004-visual-reward-contract.md) | Historical semantic-context reward design; ADR-0005 retains useful component safeguards but replaces the context requirement |
| ADR-0005 | ADR | Accepted | [Visual policy and RAM progress boundary](adr/ADR-0005-visual-policy-ram-progress-boundary.md) | User-approved pixels/own-history actor, environment-side RAM rewards/metrics/termination, optional generic S12; replaces ADR-0001/ADR-0004, complements ADR-0002/ADR-0003 |
| ADR-0006 | ADR | Accepted | [Bounded emulator transport and evidence protocol](adr/ADR-0006-bounded-emulator-evidence-protocol.md) | S10 bounded correlated transport and environment evidence; 2026-10-31 amendment permits selected-build/native lifecycle work and isolated live checks, retaining ROM/read-map and real-transition gates |
| ADR-0007 | ADR | Accepted | [Opt-in native environment sampler](adr/ADR-0007-native-environment-sampler.md) | Approved Windows native actual-image/RAM capture and bounded evidence response; the pinned SDL build lacks a Lua host path, the Qt Lua host cannot configure without Qt SDK artifacts and does not pin script hashes, and process/session attestation plus lifecycle/semantic gates remain open |
| ADR-0008 | ADR | Accepted | [Copilot BMAD skills](adr/ADR-0008-copilot-bmad-skills.md) | S25 retains complete prompt procedures and generates independently usable skills with a repeatable synchronization check |
| ADR-0009 | ADR | Accepted | [Atomic progress reward commits](adr/ADR-0009-atomic-progress-reward-commits.md) | S22 fail-closed evidence/replay boundary and single-command Redis ledger-plus-experience commit |
| ADR-0010 | ADR | Accepted | [Visual temporal DQN and bounded replay](adr/ADR-0010-visual-temporal-dqn-bounded-replay.md) | S11 four-frame/action history, visual Double DQN, isolated versioned replay, measured finite Redis budget, and no RAM fallback |
| ADR-0011 | ADR | Accepted | [Versioned visual training checkpoints](adr/ADR-0011-versioned-visual-training-checkpoints.md) | S13 per-agent atomic checkpoint files, exact model/optimizer/RNG/version identity, and reset/warm-up temporal resume |
| ADR-0010 | ADR | Superseded | [Automated BMAD delivery](adr/ADR-0010-automated-bmad-delivery.md) | Historical S28 item-scoped delegation; superseded by ADR-0012 |
| ADR-0012 | ADR | Accepted | [Continuous autonomous work](adr/ADR-0012-continuous-autonomous-work.md) | S33 extends delegation across project work while retaining evidence, user control and platform boundaries |
| ADR-0013 | ADR | Accepted; implemented and locally verified (S23) | [Windowless managed emulator host](adr/ADR-0013-windowless-managed-emulator-host.md) | S23 owner-thread process, verified input/restore contract, isolated ownership and bounded frame adapter; no S29 evidence qualification implied |
| ADR-0015 | ADR | Accepted; bounded transport verified | [Headless container transport](adr/ADR-0015-headless-container-transport.md) | S16 private TCP forwarding and upstream Linux headless evaluation; no visual learning or progress qualification implied |
| BR-0001 | Brainstorm | Archived — Incorporated | [Epic roadmap review](../_bmad-output/archive/brainstorms/BR-0001-epic-roadmap-review.md) | I1, E1, E2, E4, ADR-0001 |
| BR-0002 | Brainstorm | Archived — Incorporated | [Full architecture review](../_bmad-output/archive/brainstorms/BR-0002-full-architecture-review.md) | I1, E1, E2, E3, E4, ADR-0001, ADR-0002 |

ADR-0003 includes the user-approved 2026-10-30 dependency correction: TorchVision 0.107.0 is required separately for the transforms specified by ADR-0001. This is a narrow exception to the earlier no-new-production-packages assumption, not a change to the vision representation.

Two independent parallel branches allocated `ADR-0010` to different
decisions. Both remain intact; distinguish
[`ADR-0010-visual-temporal-dqn-bounded-replay.md`](adr/ADR-0010-visual-temporal-dqn-bounded-replay.md)
from [`ADR-0010-automated-bmad-delivery.md`](adr/ADR-0010-automated-bmad-delivery.md)
by full filename. See the ID registry in WORK_ITEMS.

ADR-0005 is the current system boundary, approved on 2026-10-30 together with affected planning revisions. ADR-0001/ADR-0004 are superseded in place; their text and completed-story evidence remain historical. ADR-0002's starting learner choice and ADR-0003's capture/ownership guarantees remain current with explicit scope clarifications. The revised S12 settings/test matrix and component architecture were approved 2026-12-27; its bounded novelty implementation is tracked in WORK_ITEMS. ADR-0009 is accepted for S22's fail-closed reward/replay boundary and atomic candidate ledger commits; production reward use remains blocked by S10 qualification. `ADR-0010-visual-temporal-dqn-bounded-replay.md` records S11's accepted visual learner, four-frame/action history, schema isolation, and measured-budget policy; S11 passed acceptance review with Notes for the bounded CPU pilot, including one isolated live wiring smoke. A 2,000,000-byte CPU pilot scenario retained 48 records while ten independent processes trained one batch each; this is not a production replay budget or sustained capacity claim. ADR-0011 records S13's accepted per-agent checkpoint, exact compatibility, and temporal reset contract. Production rewards/termination remain disabled.

- **ADR IDs** use the `ADR-<4-digit-sequence>` namespace. The canonical filename is `ADR-0001-<slug>.md`; the decision date remains metadata in the ADR. ADRs are durable, append-only decisions: when one is replaced, mark it `Superseded`, set `Superseded by: ADR-nnnn`, and link the successor. Do not move or delete superseded ADRs because existing citations must remain stable.
- **Brainstorm IDs** use the `BR-<4-digit-sequence>` namespace. The canonical filename is `BR-0001-<slug>.md`. Keep active/draft artifacts in `[paths].brainstorm_dir`. Once decisions are incorporated into an Initiative, Epic, Story, or ADR—or the ideas are explicitly abandoned—record the disposition and destination, then use `/bmad-archive` to move the brainstorm to `[paths].brainstorm_archive_dir` and update citations. Never delete the brainstorm or treat it as an authoritative decision source after incorporation.

---

## Current State

The BMAD workflow includes a distinct, operation-specifically authorized intermediate hierarchy synchronization route for reviewed, verified committed slices; it preserves open parent acceptance and does not replace closure. See [the procedure](BMAD-WORKFLOW.md#intermediate-hierarchy-synchronization).

### Stack
- **Runtime:** .NET 10.0 (LTS)
- **ML:** TorchSharp 0.107.0 (LibTorch 2.10.0, CUDA 12.8)
- **Vision preprocessing:** TorchVision 0.107.0; S9 host-local capture/preprocessing now feeds the separate S11 visual learner. The bounded one-step live capture/action/update smoke passed; sustained training and deployment capacity remain unverified. S9's Pass with Notes review and user-confirmed deferral of existing MessagePack remediation are recorded in its archived plan; workflow status remains in WORK_ITEMS.md.
- **Redesign authority:** On 2026-10-30 the user clarified that existing training, reward logic, and related behavior are substantially obsolete and are being rebuilt. Existing code is historical evidence, not a compatibility specification; do not preserve old formulas, scales, interfaces, or policy behavior by default. Conflicting accepted ADR requirements must be explicitly reconciled during architecture, without silently changing their history or deleting existing data.
- **Approved target:** The user approved a policy that learns from images and own-action history, with RAM restricted to environment reward, termination and access-separated research metrics. No HP/coordinates/map IDs/event features or privileged critic inputs are implicitly fed into the actor. S11 implements a separate visual/history path; the synthetic environment-perturbation oracle passes, while live source/runtime isolation remains unqualified. S9's two-frame stack is not long-term memory.
- **Approved emulator direction (2026-10-31):** mGBA 0.10.5/manual attachment are historical baselines, not permanent requirements. Prefer a suitable upstream build; a minimal project-owned build/fork/native lifecycle integration is permitted when simpler to verify. Pin actual source/build identity, review MPL-2.0/dependency obligations before distribution and verify native/Lua/restore coverage on that binary. Live diagnostics and bounded S10 checks are authorized; startup/reset/restore/necessary gameplay use isolated instances, separate ports and working-copy ROM/State/battery-save inputs. Preserve originals and existing user sessions; training, destructive overwrite and migration are not authorized. Earlier dated no-live/no-native statements describe their checkpoints, not the current permission boundary.
- **Delegated S10 evidence decisions (2026-12-27):** select the compact correlated `mgba.progress-evidence.v1` capture, active-image CNG SHA-256, pinned Red read-map `pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1`, and `EVENT_GOT_STARTER` as the required story transition. Select post-credits return, not durable save completion, as the completion stage; the candidate `wElite4Flags` bit remains ineligible until real before/after and lifecycle checks pass. The decision and exact failure rules are recorded in [ADR-0006](adr/ADR-0006-bounded-emulator-evidence-protocol.md#delegated-evidence-contract-decision-2026-12-27), [ADR-0007](adr/ADR-0007-native-environment-sampler.md#delegated-capture-contract-decision-2026-12-27) and [S10](stories/archive/S10-protocol-contract-test.md#delegated-evidence-contract-and-q2-decision-2026-12-27); it does not waive native/runtime, transition, build or review gates.
- **Fork/submodule maintenance direction (2026-10-31):** [ADR-0007's maintenance note](adr/ADR-0007-native-environment-sampler.md#fork-and-submodule-maintenance-direction-2026-10-31) retains the intended separate user-owned mGBA fork with external/mgba pinned to a tested commit, origin/upstream conventions, separate fork/parent commits and explicit update/publication gates. Today .gitmodules still names official upstream; no user fork, remote change or production native patch is delivered by this note. Confirm the concrete account/URL/branch and obtain operation-specific approval before setup or publication.
- **Future desktop runtime:** The approved E3 follow-on envelopes cover S23 profile-enabled ControlPanel startup, owned emulator instances and automatic ROM/State/battery-save/Lua bootstrap, then S24 interactive views inside the application. The [S23 plan and review](stories/archive/S23-managed-emulator-sessions.md) delivers the managed startup part on Windows with a project-built windowless GB host ([ADR-0013](adr/ADR-0013-windowless-managed-emulator-host.md)): opt-in profile, verified ROM/State/battery save/reviewed bridge and agent frames over a named pipe. The host bundle is built and installed manually and is not cleared for distribution. S24 interactive views are not delivered by current previews. This is separate from headless Docker/P/Invoke and does not expand I1 core completion. See E3 for acceptance detail and WORK_ITEMS for scope/dependencies/next work.
- **S16 headless evaluation:** The optional Linux Compose overlay builds pinned upstream mGBA without Qt/SDL and keeps the existing bridge on loopback behind a private TCP forwarder. A separate Linux container running the actual Core evidence client received `unsupported_build` from the Compose emulator. This is transport evidence only: Linux visual learning remains guarded, progress is not qualified, and the complete Agent/Redis/emulator stack was not started during this no-training work.
- **Future ControlPanel UX:** S18 now plans a restrained dark WPF refresh, more adaptive layouts, clearer operator status/error hierarchy, and a read-only screenshot grid. It remains a follow-on, not an implementation claim; current run/manual-attach behavior is preserved, and managed startup/interactive embedding remain separately scoped to S23/S24. See E3 and WORK_ITEMS for acceptance and status.
- **Progress objective:** All eight badges and separately verified game completion are the goal. S10 verifies ROM-specific evidence; S22 defines selected story milestones, unpaid initial baselines, one-time achievement accounting, exact bounded rewards and recovery/resume semantics. Post-credits return is the selected completion stage, but its runtime read eligibility and transition are unverified; durable save completion is not claimed. Old Lua party/battle readouts are known unreliable; schema parsing alone is insufficient.
- **Optional novelty:** The [revised S12 plan](stories/archive/S12-vision-aware-reward-shaping.md) is approved; its standalone dHash64 session/evaluator passed acceptance review on 2026-12-27. The authorized 60-second live check completed 240/240 captures with no failures or missed deadlines; it has bounded credits/history and no RAM or game-specific templates. UI changes can earn first bonuses, so semantic anti-farming is not promised. It remains disabled for the initial progress-reward baseline and is not an S11 prerequisite. V1-v3 recognizers, original failures,67-image development fit and five-frame temporal probe remain superseded research in the historical plan section, not production/profile acceptance or a reason to expand the dictionary.
- **Database:** Redis Stack 7.4+ (RediSearch module required)
- **Implementation boundary:** The legacy memory learner remains an explicit separate runtime; S11 adds a visual/history learner with isolated versioned replay and disabled-zero experiences. S12's novelty evaluator remains separate and is not connected to S11 learning. S11 reports candidate-only badges/milestones separately from unverified completion, zero production progress reward, disabled novelty, and learner loss. The synthetic CAP-1 perturbation oracle passes; deployment budget/capacity acceptance and live runtime qualification remain incomplete. Do not remove the enabled-learning guard or silently reuse old replay/model data. Production reward and termination remain disabled.
- **S13 persistence boundary:** The visual trainer persists versioned model/target/Adam/counter/dedicated CPU RNG state in per-agent atomic files under `RedisConfig.CheckpointsDir`; metadata binds S11 contracts and current `DisabledZero`/`NotApplicable` S22 ledger state. Resume fails closed, resets temporal history, and waits for four fresh frames. CPU round-trip and isolation tests pass; reward-enabled resume remains unsupported, and no legacy model/replay migration or production reward enablement is authorized.
- **E2/E5 qualification boundary:** E2's revised outcome is a bounded fail-closed pilot, not verified live rewards. E5 assigns runtime/transition and production reward qualification to S29, rewarded checkpoint/ledger resume to S30, and ten-agent capacity, long-duration native cleanup, applicable GPU measurement and partial-observability comparison to S31. I1's success signals remain unchanged; none of those deferred gates is claimed as passed.
- **S32 replay sampling boundary:** Visual replay sampling holds the existing Redis lock through index selection and record reads and fails if ownership expires. The bounded 10×50 CPU pilot passed twice on the S32 fix; the historical failure's exact interleaving and E2's post-merge integrated rerun remain unverified. This does not qualify live rewards or sustained capacity.
- **Protocol/evidence contract:** The user approved the original [S10 plan](stories/archive/S10-protocol-contract-test.md) and [ADR-0006](adr/ADR-0006-bounded-emulator-evidence-protocol.md) boundary on 2026-10-30: a 5-second total deadline, 1 KiB command/64 KiB response bounds, correlated v1 action/progress exchange, four explicit action outcomes and separate environment evidence. The 2026-12-27 delegated decision settles the compact evidence schema/read-map and completion stage; selected-build lifecycle/proof, image-to-RAM association and real transitions remain gated. Live permission is granted within the protected execution boundary; a basic ping is not bridge repair or badge/completion verification.
- **S10 course correction (2026-12-28):** The user authorized closing all T1-T9 under reduced, explicit contract-verification criteria because available State descriptions and endpoint reads do not establish attributable transitions. State4/State5-labeled scratch reads returned `D356/D72A/D755=00/00/00` and `01/01/C4`; the bridge cannot attest either loaded State, and the samples do not form a continuous transition. The S10 plan maps each T1-T9 to its reduced evidence signal and explicitly deferred original-runtime/semantic gates. The T5 research copies and canonical native-source/provenance hash records are in [the repository research archive](../tools/s10-research/README.md); raw D-run outputs are excluded. The reduced criteria pass the required review with Notes; S10 is **Done at the approved reduced contract scope**. No producer is admitted and no progress reward/termination consumer may use the candidates; production lifecycle/runtime eligibility, actual badge/story/post-credits transitions, playthrough accounting and the live action matrix remain future gates. See the [course-correction record](stories/archive/S10-protocol-contract-test.md#user-approved-course-correction-2026-12-28).
- **S10 historical variants (2026-12-28):** The separate [S26 archive](../historical-archives/s10-20261228/README.md) inventories the old S10 Git tree and retains selected differing text variants without making them active. Its explicit exclusions include sensitive material and raw run outputs; it is not a remote backup of those exclusions and does not change S10's evidence or acceptance status.
- **Lua runtime probe:** An isolated Lua-enabled patched Windows headless frontend executed the native evidence adapter and returned explicit invalid-map and lifecycle refusals. It lacks the required `mCoreThread` owner and did not exercise the production bridge or managed client; eligible capture and actual transitions remain open. Build identity, working-copy protection and probe limits are in [S10](stories/archive/S10-protocol-contract-test.md#lua-enabled-frontend-adapter-probe-2026-12-27).
- **Owner-thread Lua fixture:** A separate controlled `mCoreThread` harness executed two successive valid native captures from actual Lua, with matching selected ROM/source/generation and successive sequences. This is not a supported frontend or full bridge/managed exchange and does not establish lifecycle or game-transition eligibility; see the [S10 probe](stories/archive/S10-protocol-contract-test.md#owner-thread-lua-capture-probe-2026-12-27).
- **Managed bridge fixture:** An isolated owner-thread frontend exercised the real managed evidence client through LuaSocket and the patched native adapter, returning two correlated available observations with initial/continuous ordering. Lifecycle completeness, semantic eligibility and actual transition evidence remain open; see [S10](stories/archive/S10-protocol-contract-test.md#managed-to-native-bridge-probe-2026-12-27).
- **Frame callback boundary risk:** Instrumentation of that bridge path observed both available captures inside active `runLoop` depth, conflicting with the earlier fixture's conservative refusal throughout execution. This does not prove corrupt data or a safe snapshot; establish a verified observation boundary or fail closed before eligibility. See the [S10 probe](stories/archive/S10-protocol-contract-test.md#frame-callback-execution-boundary-probe).
- **Lifecycle fail-closed follow-up:** The native prototype now defaults to `Unsupported/lifecycle_unverified`; no runtime path authorizes the unverified lifecycle. Controlled fixtures verify reset/direct-load exclusion and sticky unsupported named loads, while a Lua-enabled managed bridge confirms refusal even after an isolated button enqueue. Callback quiescence, other mutations and real transitions still block eligibility; see [S10](stories/archive/S10-protocol-contract-test.md#fail-closed-lifecycle-boundary-follow-up).
- **T4 fail-closed lifecycle regression (2026-12-28):** The pinned native fixture adds a runtime-default regression across direct CPU/WRAM mutation, reset, successful/rejected State loads, rewind, unload/reload and cartridge yank; 157 unified checks plus 11 CNG fixtures pass. This does not authorize the lifecycle flag: direct `SM83Core`/internal `GB` memory access bypasses observer hooks, concurrent observer/capture safety is unverified, and the producer still has no production reauthorization path. Under the user's S10 course correction, this refusal behavior is the closure target for T4; production eligibility remains a future gate. See [S10 T4 lifecycle follow-up](stories/archive/S10-protocol-contract-test.md#t4-native-lifecycle-fail-closed-regression-2026-12-28).
- **Legacy Lua state contract:** The managed `get_state` deserializer now maps actual snake_case fields, validates the required root and six-party shape, and rejects null, incomplete, malformed or Lua error responses instead of returning default-valued state. Positive and explicit false/zero fixtures are included in the latest managed run (137/137); this verifies DTO binding, not progress-evidence eligibility. See [S10](stories/archive/S10-protocol-contract-test.md#implementation-steps).
- **Isolated State inventory:** Three copied PNG States loaded in the isolated patched core. Candidate starter bits differ between the first and later two, but the States' lineage and any intervening transition are unverified; the guarded bridge returned unsupported throughout. No badge, starter or completion transition is accepted; see [S10](stories/archive/S10-protocol-contract-test.md#isolated-state-inventory).
- **Isolated starter diagnostic:** Two owned runs observed the candidate starter bit change after a copied State load; two later runs repeated it from `NEW GAME` without a State load. The adapter refused before and after; these are raw diagnostics, not eligible producer evidence or a passed acceptance gate. See [S10](stories/archive/S10-protocol-contract-test.md#isolated-starter-gameplay-diagnostic).
- **Producer admission:** Multiple unverified native binaries shared the prototype producer ID that the managed client previously accepted. The public client now admits no producer builds until provenance and lifecycle eligibility are verified; fixture-only injection retains continuity testing. See [S10](stories/archive/S10-protocol-contract-test.md#unverified-producer-build-admission).
- **Direct cartridge lifecycle follow-up:** The Qt source calls `GBYankROM` outside mCore callbacks. Controlled owner-thread REDs showed both yank/reset and direct unload/reload could revive available samples; the native patch now makes yank and removal of a loaded image sticky unsupported. This does not certify Qt, load atomicity or complete mutation coverage; see [S10](stories/archive/S10-protocol-contract-test.md#direct-rom-unload-follow-up).
- **Native sampler prototype:** Seven extracted-source checksum checks and 11 Windows CNG mechanical checks passed against independent pristine/mutated host SHA-256. A fresh pinned-source Windows GB-core target then passed six actual cartridge/bus-RAM/patch/state-restore/reset checks, plus the same 11 CNG fixtures. Actual ROM patching changes the capture hash while the core's backing-file checksum remains unchanged. This is a single-threaded non-running core with controlled RAM writes, manually supplied generation/support and fixture deadlines, not automatic lifecycle or progress eligibility. Source/archive/builder/binary hashes, build fixes and separate fixture timing are recorded in S10. Native/Lua/bridge integration, automatic mutation coverage, final wire/read definitions and required game transitions remain open; no production sampler code or UI/learner change is delivered by the TEMP prototype.
- **Native load observer follow-up:** A test-only patch in the extracted TEMP source now invokes an observer before _GBCoreLoadState deserialization. A discriminating rejected-load test failed on unmodified core, then six native load-observer checks plus 11 CNG fixtures passed with the hook. Rejected/successful/repeated native loads invalidate retained evidence; pre-restore RAM ordering, external generation and exhaustion were checked. This is a harness-attached single-core sidecar, not production/session/concurrency coverage. Alternate/partial deserialization, reset/rewind/image/guest paths and Qt/Lua/bridge still require verification. [S10](stories/archive/S10-protocol-contract-test.md#native-load-observer-checkpoint-2026-10-31) records exact patch/source/build identities and retained original artifacts; the official submodule, wire/read approval and semantic gates are unchanged.
- **Native reset observer follow-up:** A separate TEMP reset probe passed six checks plus 11 CNG fixtures after a specific RED without entry dispatch; the rebuilt loadState regression passed its six plus 11 against the combined core. Controlled PC values prove callback-before-reset ordering, external-generation invalidation/saturation and detach. Two single-core sidecars are not a unified lifecycle policy. Source comparison uses the archive plus patches without overwriting current edits; [S10](stories/archive/S10-protocol-contract-test.md#native-reset-observer-checkpoint-2026-10-31) distinguishes current/historical artifact hashes. Per-core lifetime, actual rewind, other/partial mutation paths, guest behavior, Qt/Lua/bridge and semantic acceptance remain open; no guest execution, production feature or Git operation occurred.
- **Per-core/rewind follow-up:** A shared two-core TEMP registry passed ten checks plus 11 CNG fixtures after RED with load unwired. Actual synchronous rewind reaches the native load hook; a corrupted in-memory State also proves rewind can return true while its named loader rejects the load. A return value cannot reauthorize evidence; post-rejection savedata/RTC processing and earlier extraction failures remain coverage risks. Owner isolation, manual attachment reuse rejection and local generation exhaustion were tested, not automatic lifetime, process identity, concurrency or guest progress. [S10](stories/archive/S10-protocol-contract-test.md#native-per-core-and-rewind-checkpoint-2026-10-31) retains hashes and comparisons of the three controlling source paths. No production sampler/schema/fork or full acceptance gate is delivered.
- **Named-load boundary follow-up:** The expanded TEMP harness passed 14 native checks plus 11 CNG fixtures after RED on short-State extraction bypassing native load invalidation. A guarded whole-named-load entry/exit observer covers that rejection and remains active while a rejected native State actually restores controlled SRAM from 0x99 to 0x42. Successful named load and actual rewind with both hooks advance the test generation once, with paired exits and no automatic reauthorization. [S10](stories/archive/S10-protocol-contract-test.md#native-named-load-boundary-checkpoint-2026-10-31) records strict no-fuzz reproduction, current hashes and the preserved prior executable. Other partial mutations, automatic core/image/guest lifetime, threads, Qt/Lua/bridge and semantic acceptance remain open; no production or Git lifecycle operation occurred.
- **Automatic core/image lifetime follow-up:** A separate TEMP harness passed 12 checks plus 11 CNG fixtures after RED on missing init dispatch. Native init/load/unload/deinit automatically bind/invalidate/drop owners; NULL rejection retains native bytes but not sample attribution, map-failed replacement removes the old image, and actual same-address core reuse receives a different attachment. Capacity/exhaustion remain fail-closed. The prior 14 reset/load/rewind checks plus 11 fixtures pass on the combined source in a separate regression binary, with previous executables preserved. [S10](stories/archive/S10-protocol-contract-test.md#native-automatic-coreimage-lifetime-checkpoint-2026-10-31) records hashes and strict comparison of four owning source paths. Registries remain separate and non-threaded; unified attribution, remaining mutations, guest/Qt/Lua/semantic/transition gates remain open. No official submodule or Git lifecycle operation occurred.
- **Unified attribution follow-up:** Existing TEMP callbacks now share one automatically bound image/reset/native/named registry. After RED on reset routing, 15 checks plus 11 fixtures pass, including actual RAM/State/rewind invalidation, a named barrier during actual SRAM restore, once-only nested epoch advancement and explicit unavailable RAM before test-owned initialization. Image-only helper regression passes 12 plus 11 separately, without overwriting old binaries. [S10](stories/archive/S10-protocol-contract-test.md#native-unified-attribution-checkpoint-2026-10-31) records identities, strict unchanged-source comparisons and the corrected premature test RAM-write crash. Readiness is fixture-owned; reset/native entry hooks do not certify whole-operation concurrency safety. Remaining mutations, guest/threads/Qt/Lua/semantic/transition/review gates remain open; no production/Git lifecycle operation occurred.
- **Offline ROM/source evidence:** The local Pokemon Red ROM in both worktrees matches pret/pokered commit 171e2c204f9c1ff8e577ca387a4bbb009e130843's canonical SHA-1. The S10 plan records exact hashes, badge-bit identities and candidate semantics; a verified portable RGBDS 1.0.4 RAM-only build independently derives their numeric addresses/indices, not runtime-eligible reads. mGBA 0.10.5 source at 26b7884bc25a5933960f3cdcd98bac1ae14d42e2 exposes CRC32-only Lua checksum, unlike newer vendored source; a reusable loaded-image attribution protocol remains unimplemented. Champion-event flags reset at Hall of Fame; its saturating one-byte counter changes before credits/save completion. Final field/completion-stage selection and real transitions remain open. That offline stage used only TEMP tools/artifacts without emulator/gameplay; the subsequent authorized runtime diagnostic is recorded separately below.
- **Loaded-image proof investigation:** A TEMP C probe using the exact pinned domain macros/readRange and controlled core/string stubs passed full-image reconstruction and bank-boundary checks; it also showed that the domain reader does not reject an out-of-image request. That source probe is not execution of mGBA/Lua or real GBView8. The S10 plan contains an unapproved bounded proof draft: one retained image, strict chunks/full host hash and one shared 5-second budget. Production protocol, patch/lifetime behavior and image-to-RAM association remain Q1 blockers. No new command, build-order change, production implementation or standing live access is approved by that draft.
- **Authorized read-only runtime evidence:** The user directly approved the proposed 120-second ROM/Lua API check. In the existing mGBA PID 139728, exact UI Automation console controls executed two read-only Lua commands, with no TCP commands, game input, RAM reads, reset/save-load, training or bridge edits. Actual cart0/size/checksum-length capabilities passed; a single complete 1 MiB ROM snapshot finished after 75.067432 seconds of UI/setup/capture and its host SHA-1/SHA-256 matched the pinned Red reference. TEMP binary/exact transcript hashes and original HWND/process UTC identity are recorded in S10. This verifies that snapshot, not an atomic/fresh RAM sample, reusable proof protocol, five-second latency target, transition test or completed T4/T9. That diagnostic permission was consumed; the later 2026-10-31 live grant is independent. Protected save/SQLite hashes stayed unchanged.
- **Emulator:** historical Windows host mGBA 0.10.5; official source submodule external/mgba is available. The approved target permits a reproducibly pinned upstream or project-owned build; this correction selects/builds none yet.
- **S10 managed transport checkpoint:** On 2026-10-31 explicit approval started transport-first build. Core now shares one serial async owner and one original admission/connect/retry/write/read deadline, with strict UTF-8/LF, LF-inclusive 1 KiB/64 KiB bounds, failure invalidation and no automatic resend. Factory and actual ControlPanel probes reuse it through independent short-lived connections and shorter timeouts. All 37 new managed cases and 30 existing S9 cases passed (67 total, zero skipped); the eight-project solution build passed with existing warnings. Lua partial framing/harness, correlated v1/action outcomes, evidence schema/proof, semantic transitions and separately authorized live smoke remain open. No gameplay, save/restore, training or commit occurred; this is not complete T1/T2 or S10 acceptance.
- **S10 Lua producer checkpoint:** The subsequent continue request completed bounded partial producer framing and its offline prerequisite: actual bridge callbacks now poll nonblocking each frame, retain bounded RX and one TX response, honor absolute LuaSocket send offsets, reject malformed/oversized frames and expire partial RX/TX without budget renewal. Observed wall-clock rollback fails closed; this is not paused-callback preemption or monotonic-time proof. Portable Lua 5.4.7 from the existing local archive ran the actual script under isolated stubs: 28/28 passed after reproduced RED/GREEN failures. Managed tests remain 67/67 and solution build passed. Lua framing/harness is no longer an unresolved implementation prerequisite; v1 outcomes/correlation, native/live compatibility, evidence semantics and S10 acceptance remain open. No live/gameplay/data/commit operation occurred.
- **S10 opt-in action checkpoint:** Correlated v1 actions and explicit NotSent/Rejected/Accepted/Unknown results now exist in IButtonCommandClient/MGBAEmulatorClient and Lua. Strict response validation runs under the same owner/deadline; possible-write failures are Unknown without resend/fallback. Lua validates duplicate/null/depth/schema fields and prepares bounded ACKs before enqueue, closing without false rejection after uncertain enqueue. Accepted means enqueue only; legacy APIs/learner are unchanged. Action tests passed 33/33, full managed 100/100 and separate actual-script/bundled-codec Lua 58/58; solution build passed with existing warnings. This supersedes earlier unimplemented-action notes only. Deterministic partial-write/direct Core-to-Lua/native/live verification, evidence semantics and S10 acceptance remain open; no live/data/commit operation occurred.
- **S10 offline write/integration checkpoint:** Six deterministic possible-write failures now verify Unknown, exact prefix/EOF, invalidation and no resend through an internal writer seam; the public write path is unchanged. Thirteen connected source tests exchange actual Core requests and actual Lua/codec ACKs through a loopback/stdio relay, covering all eight buttons, producer rejection, bad ID and lost ACK with enqueue/key-call counts. Full configured managed tests passed 119/119, zero skipped; standalone Lua remained 58/58 and the eight-project build passed. POKEMONREDRL_TEST_LUA explicitly enables the required integration gate; without it the theory skips, not passes acceptance. This supersedes earlier partial-write/direct-source integration gaps only, not native LuaSocket/mGBA/live, progress/evidence/proof/read eligibility, real transitions or S10 acceptance. No live/data/Git operation occurred.
- **S10 evidence proposal checkpoint:** No next-scope option was explicitly selected while the user was unavailable; autonomous offline source/design work did not authorize native/live or proof implementation. The unapproved proof draft now requires one compound owner/deadline across capture/chunks/hash/release, not repeated ExchangeAsync budgets or nested semaphore admission. Pinned endgame source orders HoF counter/archive, credits return, unused Elite 4 marker, then main SaveGameData. RGBDS independently evaluated the proposed post-credits marker at wElite4Flags 0xD734 bit 0/mask 0x01; title entry clears its byte, and save/load/alias lifecycle plus real transitions remain unverified. Recommend the post-credits-return stage for discussion, not an accepted completion predicate or durable-save claim. No source/runtime eligibility or lifecycle status changed; Q1/Q2 and full S10 remain open.
- **S10 candidate lifecycle audit:** Pinned source now traces main-data save/load and primary bulk initialization for the proposed post-credits byte. Main-menu autoload restores saved data before Continue is chosen; main-data copy can precede a later component's load failure, and wSaveFileStatus=2 is assigned before writing. Init clears WRAM; New Game's broad [0xD158,0xDEE2) clear includes 0xD734, while the smaller game-progress range does not. Thus even a 0-to-1 bit transition can be a restore rather than new credits, and bit disappearance does not establish a new playthrough. Five additional source digests and static checks are recorded; no actual load/reset/transition was executed. Alias/external-restore/source-lifetime attribution, final stage approval and runtime evidence remain open; no eligible predicate, production/test code or lifecycle status changed.
- **S10 pinned callback audit:** Exact local Git blobs for mGBA 0.10.5 confirm seven forwarded script callbacks and separate start/reset/shutdown sites, with raw-core versus adapter reset behavior differing. The core callback interface has no dedicated state-load member; Qt emits stateLoaded on reviewed loads but the inspected scripting-controller wiring does not forward it. Rewind reaches core state deserialization, and guest Init/save autoload remain distinct from emulator reset. Eight immutable blob IDs and source checks are recorded, without running mGBA or changing its checkout. Lua-only generation is therefore not verified lifetime attribution: Q1 now needs an approved enforced mutation boundary or separately scoped frontend/core lifecycle integration. Neither is implemented or authorized here; progress remains ineligible and all runtime/semantic acceptance gates remain open.
- **S10 native ROM patch invalidation:** A test-first IPS check reproduced stale attribution after actual `mCore->loadPatch` changed the active ROM byte at `0x150`. The test-only begin/end observer now invalidates before the patch attempt and leaves the image unverified afterward. Strict pinned replay passes 101 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures, with all five controlling-source comparisons intact. This covers that ROM-patch route only; remaining mutation/concurrency/publication paths, production eligibility and guest semantic transitions remain open. Exact hashes and test limits are recorded in [S10](stories/archive/S10-protocol-contract-test.md#native-rom-patch-invalidation-2026-11-01).
- **S10 native cheat ROM/RAM invalidation:** The test-only native check exercises `mCheatRefresh` through actual `rawWrite8` ROM patch application/removal and ordinary `busWrite8` RAM assignment. RED confirms the bytes change while stale attribution remains current without the observer; GREEN invalidates before each mutation. Strict replay passes 106 unified + 11 CNG and 12 image-only + 11 fixtures. Other mutation paths, concurrency/publication, production eligibility and guest semantics remain open. Evidence and hashes: [S10](stories/archive/S10-protocol-contract-test.md#native-cheat-rom-and-ram-invalidation-2026-12-27).
- **S10 direct SM83 field boundary:** A test-only diagnostic confirms direct mutation of `SM83Core.a` bypasses the supported mCore observers and leaves the ROM/RAM sample current. `mCore::cpu` is a `void*` and `SM83Core` fields are defined by an internal header; arbitrary external field writes cannot be instrumented through the current hooks. This remains an explicit integration boundary to resolve, not production eligibility or accepted proof. Evidence: [S10](stories/archive/S10-protocol-contract-test.md#native-sm83-field-boundary-2026-12-27).
- **UI:** WPF ControlPanel (`net10.0-windows`)
- **Containerization:** Docker Compose (Redis + Agent)

### Project-Local S10 Storage (2026-10-31)

The user requested preserving and relocating our two C: TEMP roots. All 6,522 files (193,293,607 bytes) are SHA-256 verified in ignored runs/s10-native/archive/reference and archive/lua; canonical reusable inputs/launchers live in [tools/s10-native](../tools/s10-native/README.md), with a separate D: working build tree. Fresh offline native 15+11 and image-only 12+11 checks, plus relocated standalone Lua 58/58, pass; manifests/transcripts/fresh binary hashes are in the [S10 storage checkpoint](stories/archive/S10-protocol-contract-test.md#project-local-experiment-storage-2026-10-31). Dated TEMP locations above are historical. Ignored payload needs disk backup, not git clean; no Git publication, original-data mutation or production acceptance is implied. Only those two exact verified TEMP roots are eligible for requested cleanup.

### Direct-Write Coverage (2026-11-01)

The earlier [S10 counterexamples](stories/archive/S10-protocol-contract-test.md#direct-write-counterexamples-2026-11-01) proved unobserved mutations could leave old snapshots matching. The [direct board reset follow-up](stories/archive/S10-protocol-contract-test.md#native-direct-board-reset-barrier-2026-11-01) brackets complete GBReset through savedata unmasking via the existing nullable CPU observer. Native 99+11 and image-only 12+11 pass after actual board-reset RED: direct/repeated board calls refuse capture inside the original active-region callback and through exit, with one outer epoch, fresh actual RAM and owner isolation. Coordinated CPU/mCore reset now includes nested board pairs but retains one epoch and original reset count. Strict replay still compares five sources. CPU field/component/cheat/internal-memory/other pointer/adoption/thread paths and final native/Lua/bridge publication remain open; this is not production ownership/deadline/eligibility policy or guest Init/New Game/completion proof. Historical artifacts/archives and all schema/guest/real-transition/review gates are preserved. No production sampler or .NET/Lua source change occurred.

### Savedata Restore Invalidation (2026-12-27)

The [S10 test-only savedata follow-up](stories/archive/S10-protocol-contract-test.md#native-savedata-restore-invalidation-2026-12-27) verifies actual SRAM mutation through `_GBCoreSavedataRestore`, a path without raw-write notifications. RED left retained attribution current; GREEN brackets restore, advances a standalone generation once, refuses capture during mutation and keeps nested restore inside the outer barrier. Strict pinned replay passes 109 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures, with all five source comparisons passing. This is harness evidence only: production invalidation, internal-memory/component mutations, adoption and thread-owned publication remain open; no acceptance/status or semantic gate changes.

### Internal WRAM Mutation Boundary (2026-12-27)

The [S10 internal-memory diagnostic](stories/archive/S10-protocol-contract-test.md#native-internal-wram-mutation-boundary-2026-12-27) directly mutates `gb->memory.wramBank[0x356]` and confirms bus address `0xD356` changes while the captured RAM sample remains stale and attributable, without raw-write notification or generation advancement. Internal `GB` memory access therefore remains outside the mCore observer guarantee; the result is an unsupported boundary, not production eligibility. Strict replay remains 109 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Remaining component/device paths, owner adoption and thread-owned native/Lua/bridge publication remain open; no S10 status or acceptance gate changes.

The legacy `get_state` path exposes raw `0xD356` as a bitmask, but `StatePreprocessorService` divides `GameState.Badges` by 8 and `RewardCalculatorService` treats integer mask deltas as badge counts. This pre-existing semantic mismatch is not fixed by T4/T5; S10 evidence keeps `BadgesMask` explicit and actor-isolated. S11 owns removal of RAM-backed actor features and S22 owns validated milestone/reward semantics; see the [S10 source/consumer trace](stories/archive/S10-protocol-contract-test.md#legacy-badge-mask-semantics-review-2026-12-28).

### Owner Adoption and Thread Publication Audit (2026-12-27)

The [S10 source audit](stories/archive/S10-protocol-contract-test.md#native-owner-adoption-and-thread-publication-audit-2026-12-27) finds `mCoreThread` receives an existing `mCore*` and schedules callbacks through its own state mutex; the fixture registry keys only by `mCore*` and is unsynchronized. `mCoreThreadRunFunction` may support a future owner-thread capture boundary, but it is not wired to the sampler and does not itself establish publication/observer ordering. No thread or guest frames were started. Adoption and cross-thread publication remain unverified and S10 gates stay open.

### MBC3 External SRAM Mutation (2026-12-27)

The [S10 MBC3 follow-up](stories/archive/S10-protocol-contract-test.md#native-mbc3-external-sram-mutation-2026-12-27) exercises the pinned Pokémon Red cartridge type `0x13`: with MBC3 SRAM enabled and bank 0 selected, an actual `0xA000` bus write changes SRAM storage. RED leaves the old sample attributable without the observer; GREEN invalidates before mutation and advances one generation. Strict offline replay passes 111 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Other mapper/RTC paths, owner-thread publication and all semantic/acceptance gates remain open.

### Owner-Thread Adoption and Publication Probe (2026-12-27)

The [S10 native probe](stories/archive/S10-protocol-contract-test.md#native-owner-thread-adoption-and-publication-probe-2026-12-27) adopts an existing core with `mCoreThreadStart`, pauses the worker, and uses `mCoreThreadRunFunction` to reload and capture there. The prior sample is invalidated at startup; a fresh sample remains current after the synchronized handoff. Strict replay passes 113 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. This verifies serialized callback ownership only: the registry remains unsynchronized, concurrent observer/capture and Lua/.NET publication remain unverified, and no production eligibility or semantic gate changes.

### MBC3 ROM-Bank Switch Invalidation (2026-12-27)

The [S10 MBC3 mapper probe](stories/archive/S10-protocol-contract-test.md#native-mbc3-rom-bank-switch-invalidation-2026-12-27) verifies a `0x2000` bank-register write changes the active mapping on the pinned cartridge. RED leaves the old sample attributable without the observer; GREEN invalidates before remapping. Strict replay passes 115 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. This does not cover RTC or other mapper implementations, and all production, semantic and acceptance gates remain open.

### Video Register and Memory Write Invalidation (2026-12-27)

The [S10 video-device probe](stories/archive/S10-protocol-contract-test.md#native-video-register-and-memory-write-invalidation-2026-12-27) verifies actual SCY/SCX, VRAM and OAM mutations through the core bus. Observer-disabled mutations leave stale attribution current; observed writes invalidate before mutation. Strict replay passes 119 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. This covers selected video routes only; other device, concurrency, production eligibility and semantic gates remain open.

### Timer and Isolated Socket Smoke (2026-12-27)

The [S10 Story](stories/archive/S10-protocol-contract-test.md) records the actual TAC timer-register checks, test-only `mCore->savedataRestore` writeback plus `mCore->loadSave` and `mCore->loadTemporarySave` SRAM mutation/invalidation probes, and a bounded mGBA 0.10.5 smoke using an isolated working copy and port 12983. Strict native replay passes 130 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. One `ping\n` returned `pong` through the mGBA-hosted LuaSocket listener; the process exited and the listener was absent after UI cleanup. This verifies only a basic native request/reply, not the C# transport, action outcomes, evidence/read eligibility, complete restore/lifecycle coverage or semantic transitions. The isolated `.sav` existed before the ping and its modification time advanced during shutdown; it was preserved, and unchanged save contents are not claimed.

### Memory-Only Savedata Restore Writeback (2026-12-27)

The [S10 native probe](stories/archive/S10-protocol-contract-test.md#native-memory-only-savedata-restore-writeback-2026-12-27) covers the `mCore->savedataRestore(..., true)` no-VFile fallback, verifying actual memory-backed SRAM mutation, capture refusal before mutation, one generation advance, no raw/bus-write notification, stale-sample rejection and fresh post-restore capture. Strict replay passes 134 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the active-VFile writeback branch remains separately covered. This remains single-threaded test-only evidence; production eligibility, other mutation routes and S10 semantic/acceptance gates remain open.

### Oversized Memory-Only Savedata Restore (2026-12-27)

The [S10 probe](stories/archive/S10-protocol-contract-test.md#native-oversized-memory-only-savedata-restore-2026-12-27) verifies the no-VFile `savedataRestore(..., true)` fallback clamps a `0x20001`-byte input to `0x20000`. Observer-disabled RED confirms actual SRAM mutation without invalidation; GREEN confirms the capture barrier, one generation advance, no raw/bus-write notification and a fresh sample after restore. Strict replay passes 139 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Production lifecycle integration, concurrent ownership, bridge publication and semantic transition gates remain open.

### Native Progress-Evidence Bridge Checkpoint (2026-12-27)

The [latest S10 checkpoint](stories/archive/S10-protocol-contract-test.md#native-progress-evidence-bridge-checkpoint-2026-12-27) adds a canonical patch against pinned mGBA source, an owner-thread active-image/CNG capture and mapped-fact adapter, correlated evidence handling in the actual Lua bridge, and a strict managed client. Offline checks pass: 146 unified native + 11 CNG fixtures, 12 lifetime + 11 fixtures, Lua 70/70, managed 126/126 with zero skips, and the eight-project solution build. The scripting-enabled core compiled with `USE_LUA=OFF`; no actual Lua backend/adapter call, patched frontend, live managed exchange, or required game transition is claimed. Known observer-bypass risks and all S10 acceptance/review gates remain open.

The subsequent [contended capture follow-up](stories/archive/S10-protocol-contract-test.md#contended-capture-boundary) replaces the native prototype's blocking evidence-mutex wait with fail-fast `capture_busy`; strict replay passes 155 unified plus 11 CNG and 12 lifetime plus 11 CNG. A rebuilt Lua-enabled fixture confirms the existing unsupported/action path without injected contention. This does not establish a hard end-to-end deadline or lifecycle eligibility.

The later [reentrant capture follow-up](stories/archive/S10-protocol-contract-test.md#reentrant-capture-boundary) rejects nested same-thread capture without consuming sequence; strict replay passes 156 unified plus 11 CNG and 12 lifetime plus 11 CNG. A freshly rebuilt Lua-enabled fixture confirms the unsupported/action path without injecting reentrancy. Reentrant mutations and complete lifecycle eligibility remain unverified.

### Reentrant Mutation During Capture (2026-12-28)

The [S10 native follow-up](stories/archive/S10-protocol-contract-test.md#native-reentrant-capture-publication-guard-2026-12-28) fixes a fixture-confirmed race in which a reentrant bus-write callback could mutate RAM after candidate sampling began and still permit `Available` publication. A final guard now rejects sticky unsupported state or mutation-depth/generation changes before publication. Pinned native replay passed 156 unified checks plus 11 CNG fixtures and 12 lifetime checks plus 11 fixtures; the solution build succeeded, configured managed tests passed 137/137 with zero skips, and the standalone Lua bridge suite passed 70/70. These offline results do not establish production lifecycle eligibility or real Badge/post-credits transitions; S10 remains In Progress.

The native runner now checks the embedded producer ID against the pinned source revision and records a per-run provenance manifest with preserved canonical inputs, launcher, CMake caches, Docker image/build-script identity, profiles and copied artifact hashes. The [current manifest](../runs/s10-native/work/native-core-prototype/provenance/20261227T220533021Z-75b446cb/manifest.json) (SHA-256 `D998A68FDCAA8A347B81BA3E04099E423E91667D3B506DD2323D12A45DC66CF1`) was independently revalidated against the source archive, all 22 canonical inputs, build inputs, profile caches and three artifacts. This binds the locally built test artifacts to their recorded inputs, but the producer-reported ID does not attest a live TCP peer; runtime admission and complete lifecycle/transition evidence remain open.

The initial local trust audit found that the pinned image could not build the actual frontend because GUI/Lua development dependencies were missing. That prerequisite has since been resolved: a pinned Windows x64 SDL2/Lua 5.4.9/libepoxy 1.5.10 frontend was built from mGBA revision `c65e8a3d4666b0ea68a01578232452f31b185332`, with the executable hash and full provenance recorded in the [S10 manifest](../runs/s10-native/work/frontend-toolchain-20261228-bf193735db2c48888eb406aea2af3ab2/provenance/frontend-build-manifest.json). All 20 recorded input/output/profile/log hashes were rechecked, and the embedded producer ID matched. The `--version` process exited 0 but returned before SDL/core initialization. SDL's optional debugger engine handles `.mrc` CLI scripts, not Lua; the existing Qt ScriptingController registers Lua but only loads by path and does not pin content hashes. A pinned-container Qt configure probe found neither Qt6 nor Qt5 development modules, and no Qt target was generated from the verified dependency set. The actual Lua/native/socket smoke remains unrun, and no host-owned process/session path binds the executable and loaded bridge to the exact TCP peer and Core runtime session. Keep eligibility fail-closed pending an approved Lua bootstrap with script identity, host session binding, and independent lifecycle/transition evidence.

### Offline T1-T3, T7, and T8 Audit (2026-12-28)

Added missing-field rejection cases for every required legacy game-state field and every required envelope, valid-payload, and fact field in the progress-evidence response. The managed/Lua-enabled project passed 138/138 with zero skips, the standalone Lua bridge suite passed 70/70, and the full solution build succeeded with zero errors; existing NU1902/NU1510 warnings remain. A subsequent T8 follow-up added a separately scoped `EnvironmentProgressEvidenceConsumer` over `IProgressEvidenceClient`; it forwards results unchanged and is not consumed by `ExplorationAgent`. The prior full managed/Lua-enabled run passed 145/145 with zero skips and the solution built with zero errors. After adding explicit unsupported-schema/host-freshness, legacy numeric type/range, and managed-client-through-consumer checks, the focused run passed 25/25 with zero skips. The requirement-to-test mapping is recorded in the [S10 story](stories/archive/S10-protocol-contract-test.md#t1-t3-and-t7-requirement-to-test-mapping). Data-flow inspection found no evidence path into the actor, preprocessor or Models. This addresses only offline parser/consumer coverage: the legacy RAM-backed badge actor input predates S10, and T8's broader gate plus runtime trust/lifecycle, real game transitions, T9 and required review remain open. S10 remains In Progress.

Final S10 verification (2026-12-28): the full Lua-enabled Vision.Tests suite passed **147/147, zero skipped** using Lua 5.4.7; `dotnet build src\PokemonRedRL.sln --no-restore --verbosity minimal` succeeded with zero errors (three NU1902 advisories and one NU1510 warning). The required `/bmad-review` returned **Blocked**, not due to an automated test failure but because T4/T5/T6/T9 runtime attribution and independently grounded transition gates remain open; exact findings and prerequisites are recorded in the S10 story. S10 was In Progress at that checkpoint; the later user-approved reduced-scope correction below supersedes that status, not the deferred eligibility and transition gates.

### SDL Lua Bootstrap and Live Fail-Closed Check (2026-12-28)

The pinned SDL frontend now initializes mGBA's supported Lua context, verifies the canonical bridge's SHA-256 before loading the same bytes, and binds that context to the core thread. The final network-disabled build produced `mgba-sdl.exe` SHA-256 `D2B39EF6F8B6D8990F1DA1209A629C35230417B3DCDC99F108EE7C3143753785`; the focused source-linked no-ROM bootstrap test passed. A separate copied-ROM run verified the frontend process path and its sole loopback listener owner, then sent one correlated read-only evidence request. The producer returned `unsupported/lifecycle_unverified`, as required while lifecycle attribution is unverified; the process was stopped and the copied ROM remained hash-identical. No gameplay input or state load/restore occurred. This proves bootstrap and one isolated transport exchange only—not production process/session attestation, eligible evidence, or semantic transitions. T4-T6/T9 and required `/bmad-review` remain open; S10 remains In Progress. See the [supplemental provenance record](../runs/s10-native/work/frontend-toolchain-20261228-bf193735db2c48888eb406aea2af3ab2/provenance/sdl-lua-bootstrap-verification.json) and [S10 story checkpoint](stories/archive/S10-protocol-contract-test.md#sdl-lua-bootstrap-and-isolated-read-only-exchange-2026-12-28).

The [local Windows runtime attestor](stories/archive/S10-protocol-contract-test.md#local-windows-runtime-attestation-follow-up-2026-12-28) now derives the loopback listener PID from the OS TCP table, binds process start time/path/hash and a host-generated session, and checks the accepted TCP tuple after a response; non-loopback peers fail closed. Focused tests and the full Lua-enabled Vision.Tests suite pass 152/152, and the solution builds with zero errors. The exact pinned frontend/provenance hashes still match. A repeat managed-client live smoke did not reach the bridge because its isolated frontend opened no listener within 12 seconds; it was stopped without a request, gameplay input or State/save operation, and the existing port-12345 mGBA session was untouched. Native lifecycle eligibility remains false by default, with direct CPU-field/internal-WRAM and other device paths still unverified. The updated required acceptance review remains **Blocked**; T4-T6/T9 stay open and S10 remains In Progress.

### Architecture (simplified)
```
mGBA (Lua bridge) ←→ .NET Agent (TCP) ←→ Redis Stack
                         ↕
                  WPF ControlPanel
```

### Key metrics
- **Frame capture:** OS-level `PrintWindow`, ~141–145 Hz (validated)
- **GPU:** RTX 4070 SUPER, CUDA available
- **Agents:** Configurable via `NUMBER_OF_AGENTS` (default 10)
- **Algorithm:** Double DQN + prioritized experience replay (SumTree)

---

## Work Tracking

The active Initiative, completed history, child Epics/Stories/Bugs, statuses, dependencies, branch state, and next action are maintained only in the [Work Items Registry](WORK_ITEMS.md). Read [I1](initiatives/I1-computer-vision-rl-overhaul.md) for its outcome and success signals; read each linked Epic for decomposition detail. Do not copy progress or dependency tables into this project-context document.

### Key Decisions (from completed tasks + brainstorms)

| Decision | Source | Rationale |
|---|---|---|
| OS-level `PrintWindow` for frame capture | S1 | ~141–145 Hz vs ~1 Hz for `emu:screenshot()` |
| Window↔agent correlation via process handle | S1 | Window titles not distinguishable across instances |
| Historical manual mGBA attach | S3; [E3 runtime correction](epics/E3-emulator-integration-runtime.md) | The tested 0.10.5 startup limitation remains historical evidence; managed sessions and embedded views are approved follow-on direction, not blocked by a fixed-version requirement. |
| Visual/history actor with environment-side RAM | [ADR-0005](adr/ADR-0005-visual-policy-ram-progress-boundary.md) | Replaces the historical hybrid CNN+14-RAM fusion; milestones evaluate progress without becoming actor features |
| Existing `Vision.Enabled` delivery boundary | S9 / ADR-0003 | S11 explicitly selects the visual route and does not use memory-only fallback for capture failure; live runtime wiring remains unverified |
| TorchSharp-only preprocessing (no OpenCV) | [BR-0002](../_bmad-output/archive/brainstorms/BR-0002-full-architecture-review.md) | `torchvision.transforms` covers Resize→Grayscale→Normalize |
| 84×84 grayscale frames | [BR-0002](../_bmad-output/archive/brainstorms/BR-0002-full-architecture-review.md) | Atari DQN standard, saves VRAM |
| Historical vision representation | [ADR-0001](adr/ADR-0001-vision-representation.md) | Superseded by ADR-0005; S9's capture/normalization remains reusable, mandatory14-feature fusion does not |
| RL algorithm: Double DQN + Dueling + Noisy Nets (ADR-0002) | [ADR-0002](adr/ADR-0002-rl-algorithm-review.md) | PPO rejected (on-policy conflicts with Redis), N-step deferred, Distributional rejected. The historical ~261 MB estimate for 10 agents does not validate the revised visual/temporal workload; S11 measures capacity. |
| Redis stays (Kafka rejected) | [BR-0002](../_bmad-output/archive/brainstorms/BR-0002-full-architecture-review.md) | Redis covers the reviewed use cases without another datastore |
| mGBA basis with replaceable builds | [E3 runtime correction](epics/E3-emulator-integration-runtime.md); historical [BR-0002](../_bmad-output/archive/brainstorms/BR-0002-full-architecture-review.md) | Reuse existing integration; upstream upgrades or minimal project-owned forks are permitted. Verify the selected binary, not assumptions from another version. |
| Long-term full-stack Docker target | [BR-0002](../_bmad-output/archive/brainstorms/BR-0002-full-architecture-review.md) | Current Compose starts Redis + Agent; S16 evaluates adding headless mGBA so `docker compose up` can start the full runtime, with P/Invoke remaining a later S17 spike. |
| Full-depth Story archive record | [S27](stories/archive/S27-full-flow-story-archive.md) | Preserve the detailed spec and companions in `_bmad-output`; use a concise canonical record under the Story archive directory while Light/Standard plans continue to move as before. |

### Open Risks

| Risk | Severity | Mitigation |
|---|---|---|
| CPU process-memory ceiling for visual temporal learning | MEDIUM | The user selected CPU as the training target. A 1,000-cycle trainer soak completed with a stable managed heap but process-private memory ranged from 524,906,496 B to 760,516,608 B and ended at 725,733,376 B; full agent runtime limits remain unmeasured. |
| Tensor/native resource lifecycle | HIGH | Per-step tensors are scoped and trainer-owned model/optimizer are disposed. A bounded 1,000-cycle CPU trainer soak completed, but its elevated process-private memory is not proof of native release; cancellation/failure and longer agent-runtime behavior remain unverified. |
| Redis payload size and encoder-version correctness | HIGH | Redis 7.4.7 measured 35,310 B serialized per fixed-shape transition; at the selected 2,000,000 B pilot cap, 48 records remained at 1,995,652 B while ten independent processes each completed one batch of 32. This is not a deployment budget or sustained capacity measure; horizon/rate remain unmeasured. |
| Wrong/stale RAM creates false achievements | HIGH | S10 pins ROM/read-map identity, but runtime/lifecycle and real transitions remain unqualified. S22 must disable legacy `GameState`-derived rewards and exclude unknown-provenance replay entries until a qualified source exists, then version its event catalog and suppress invalid/replayed achievements. Eight badges alone do not prove completion. |
| Privileged data leaks into policy | HIGH | Separate environment and actor/replay schemas; an offline synthetic perturbation test changed all exposed RAM/progress/ledger/reward/event fixtures with fixed visual history/model state and observed identical inputs/actions. Live source/runtime isolation remains unqualified. |
| Sparse rewards or novelty loops defeat learning | HIGH | S11 reports candidate-only progress separately from unverified completion, zero progress reward, disabled novelty, and learner loss. Candidate observations do not authorize production rewards, termination, or verified completion. |
| Incomplete test coverage and no CI | MEDIUM | S9 adds focused xUnit and live capacity evidence; the user accepts remaining unverified live DPI/long multi-window soak risks, recorded in its Pass with Notes review. Broader infrastructure is S14 and protocol coverage S10. |
| mGBA C API instability (P/Invoke) | MEDIUM | Pin mGBA version; spike first (S17); TCP+Lua is fallback |
| Incomplete native lifecycle attribution | HIGH | S10 tests selected-build load/rewind/image/core changes and relevant guest Init/autoload counterexamples; unsupported lifetime remains ineligible. A fork/token alone does not close Q1/Q2. |
| ControlPanel performance with 20 streams | MEDIUM | 5 fps/agent; WriteableBitmap pooling; Blazor Server as Plan B |

---

## BMAD Process Integration

### How this file stays in sync

Each BMAD prompt updates this file at specific checkpoints:

| Prompt | Updates |
|---|---|
| `/start-flow` | Reads WORK_ITEMS, project context, and worktree state; creates/resumes only the selected item's branch from its exact parent and records its branch state; stops if an ancestor branch is missing |
| `/bmad-help` | Reads WORK_ITEMS, current branch, and work records; recommends the next command without editing |
| `/bmad-plan` | Adds or updates the active Story plan and WORK_ITEMS row after approval |
| `/bmad-correct-course` | Revises materially changed requirements/scope only after proposal approval |
| `/bmad-decompose` | Adds or updates child Epics/Stories and dependencies in WORK_ITEMS and the owning parent record |
| `/bmad-test-design` | Adds optional risk-based verification design; does not write test code |
| `/bmad-ux` | Adds an approved interaction contract for material UI changes |
| `/bmad-build` | Moves the allocated WORK_ITEMS row to `In Progress`; builds from the approved plan |
| `/bmad-review` | Records `Reviewed` on the Story plan and registry; item remains unfinished until committed |
| `/bmad-code-review` | Optional standalone source review; no project status update |
| `/bmad-archive` | Moves the completed work record and updates its canonical path; completion status waits for `/bmad-commit` |
| `/bmad-commit` | Commits reviewed implementation and prepared archive changes; marks Story `Done` in WORK_ITEMS |
| `/bmad-merge` | Merges one parent level, records integration state in the merge commit, then asks before pushing and verifies the parent remote ref |
| `/bmad-retrospective` | Writes an evidence-based report; applies approved lessons to project context |
| `/bmad-architecture` | Registers ADR ID in WORK_ITEMS; updates the decision and artifact links here |
| `/bmad-brainstorm` | Reserves BR ID in WORK_ITEMS; maintains brainstorm lifecycle and citations here |
| `/cartograph` | Regenerates `docs/CODEBASE_MAP.md` after structural changes |

### Conventions for machine readability

- Canonical work records are named `<ID>-<slug>.md`; branches use the configured type prefix plus lowercase ID and slug. Current IDs and lifecycle state are maintained only in WORK_ITEMS.
- Dates: `YYYY-MM-DD`
- File paths: relative to repo root, no `./` prefix

---

## Artifact Dependency Graph

```mermaid
flowchart TD
    WI["docs/WORK_ITEMS.md<br/>(Work tracking authority)"]
    PS["docs/PROJECT_SPEC.md<br/>(Technical context and ADR/BR register)"]
    SP["Active Story plan<br/>(configured path)"]

    PS --> CI[".github/copilot-instructions.md"]
    PS --> CM["docs/CODEBASE_MAP.md"]
    PS --> PO["docs/PROJECT_OVERVIEW.md"]
    PS --> RM["README.md"]
    PS --> BM["docs/BMAD-MIGRATION.md"]
    PS --> BW["docs/BMAD-WORKFLOW.md"]

    WI --> INIT["docs/initiatives/I1-computer-vision-rl-overhaul.md"]
    INIT --> E1["docs/epics/E1-vision-perception.md"]
    INIT --> E2["docs/epics/archive/E2-rl-training-and-models.md"]
    INIT --> E3["docs/epics/E3-emulator-integration-runtime.md"]
    INIT --> E4["docs/epics/E4-reliability-validation.md"]

    subgraph BMAD["BMAD workflow commands"]
        START["/start-flow"]
        HELP["/bmad-help"]
        BRAINSTORM["/bmad-brainstorm"]
        DECOMP["/bmad-decompose"]
        PLAN["/bmad-plan"]
        COURSE["/bmad-correct-course"]
        UX["/bmad-ux"]
        TESTDESIGN["/bmad-test-design"]
        BUILD["/bmad-build"]
        REVIEW["/bmad-review"]
        CODEREVIEW["/bmad-code-review"]
        ARCHIVE["/bmad-archive"]
        COMMIT["/bmad-commit"]
        MERGE["/bmad-merge"]
        RETRO["/bmad-retrospective"]
        CARTOGRAPH["/cartograph"]
    end

    WI --> START
    WI --> HELP
    WI --> DECOMP
    WI --> PLAN
    WI --> COURSE
    WI --> BUILD
    WI --> REVIEW
    WI --> ARCHIVE
    WI --> COMMIT
    WI --> MERGE
    START -->|"Quick Story"| BUILD
    START -->|"Full Story"| PLAN
    START -->|"orient"| HELP
    START -->|"branch Active; exact parent"| WI
    BRAINSTORM -->|"selected outcome"| START
    START -->|"decompose parent"| DECOMP
    PLAN -->|"create/approve plan"| SP
    PLAN -->|"optional UX / verification"| UX
    PLAN -->|"optional high-risk checks"| TESTDESIGN
    BUILD -->|"plan status: Implemented"| SP
    REVIEW -->|"plan status: Reviewed"| SP
    REVIEW -->|"optional source audit"| CODEREVIEW
    REVIEW -->|"prepare archive"| ARCHIVE
    ARCHIVE -->|"move plan"| SP
    ARCHIVE -->|"reviewed changes"| COMMIT
    BRAINSTORM -->|"BR ID and artifact status"| WI
    BRAINSTORM -->|"lifecycle and citations"| PS
    ARCH -->|"ADR ID"| WI
    ARCH -->|"decision links"| PS
    DECOMP -->|"hierarchy and dependencies"| WI
    PLAN -->|"ID and lifecycle"| WI
    COURSE -->|"approved scope/status changes"| WI
    BUILD -->|"In Progress"| WI
    REVIEW -->|"Reviewed"| WI
    COMMIT -->|"Done"| WI
    MERGE -->|"branch integration"| WI
    ARCHIVE -->|"canonical path and parent state"| WI
    RETRO -->|"approved context lessons"| PS
    CARTOGRAPH -->|"regenerate map"| CM
```
