# I1 — Computer-Vision + RL Overhaul

**ID:** I1
**Tracking:** See [Work Items Registry](../WORK_ITEMS.md) for status, branch, progress, dependencies, and next work.

## Outcome

Build an agent that learns to play Pokemon Red from visual observations and its own interaction history. RAM is an environment-side source for verified progress rewards, termination and research metrics, not a policy input. Retain the .NET, TorchSharp, Redis and mGBA stack, deliberate learner selection, recoverable checkpoints and verified backend foundation. The objective is all eight badges and verified game completion; short learning runs demonstrate pipeline operation, not a promise of full-game mastery. Full headless-emulator Docker startup remains S16, outside I1's core-story completion gates.

## Approved Course Correction (2026-10-30)

The user explicitly approved pixels/history for the model and RAM for progress evaluation, and authorized revising the affected plans; [ADR-0005](../adr/ADR-0005-visual-policy-ram-progress-boundary.md) records the boundary. Replace the old mandatory14-feature fusion and hand-authored visual context classifier with that separation. S9 remains completed capture/preprocessing infrastructure; its historical compatibility checks are not new learner requirements. S12 becomes optional generic novelty. S10 verifies the emulator truth source; new S22 owns the progress/reward contract; S11 owns the visual learner, temporal memory and online interaction loop. Do not expand visual-template research or silently reuse old learner/reward behavior. Detailed design/build approvals remain required for the revised stories.

## Initiative Success Signals

- Policy inputs contain only images and permitted own-interaction history; no RAM features, event IDs, progress counters or reward components enter action selection. A leakage test holds observations/history fixed while varying RAM and requires identical policy inputs and deterministic evaluation outputs.
- The S1 capture mechanism is sustained and measured against the training cadence by S9; latency, dropped frames, and supported concurrency are reported rather than inferred from the 3-window spike.
- Verified badge/story/completion rewards are attributed once per achievement in a logical playthrough; repeated reads and recovery/reload cannot manufacture payouts. Optional novelty is separately bounded and cannot be reported as story progress.
- S11 demonstrates capture -> action -> observation -> reward -> actual parameter update against mGBA, with learning/evaluation modes and temporal-state boundaries tested. Full-game success is measured by verified achievements and completion across declared runs, not inferred from a short smoke test.
- S11 measures actual visual/temporal training VRAM and Redis observation/sequence costs against a finite storage budget and records residual limits. Storage reduction must preserve encoder-gradient and version validity; cached embeddings are not an automatic fallback.
- Versioned checkpoints resume with their training metadata; regression tests/manual checks cover the agreed high-risk boundaries.
- The solution builds after each story. Docker Compose continues to start Redis and the Agent; full headless-mGBA-in-Docker remains explicitly assigned to S16, not silently counted as complete here.

## Child Epics

Each Epic owns its child user stories and has a long-lived branch cut from this Initiative branch. Story branches are cut from their Epic branch. Completed historical work is recorded in its Epic but is not replayed through the new branch hierarchy.

| ID | Epic | Outcome |
|---|---|---|
| E1 | [Vision perception and pipeline](../epics/E1-vision-perception.md) | Reliable visual input and optional bounded generic novelty. |
| E2 | [RL training and models](../epics/archive/E2-rl-training-and-models.md) | Bounded visual temporal learning, fail-closed progress contract and compatible disabled-reward checkpoints; E5 owns remaining qualification. |
| E3 | [Emulator integration and runtime](../epics/E3-emulator-integration-runtime.md) | Verified host-attached emulator contract. |
| E4 | [Reliability and validation](../epics/E4-reliability-validation.md) | Buildable, testable, documented platform. |
| E5 | [Runtime and training qualification](../epics/E5-runtime-training-qualification.md) | Qualify real progress evidence, reward-enabled resume and sustained training capacity. |

The Initiative is complete only after all five Epics are complete, archived, and merged into this branch, and all existing Initiative success signals are met. E5 adds three qualification Stories; it does not weaken any existing gate or close E3/E4. Then the Initiative itself is archived and merged into the configured base branch (`development`). Promotion from `development` to `main` is manual and outside this workflow.

## Confirmed Decisions

| Decision | Rationale |
|---|---|
| Keep mGBA and TorchSharp | Existing scripting and C# ML stack meet the project needs. |
| Use OS-level `PrintWindow` capture | S1 measured ~141–145 Hz, versus ~1 Hz for `emu:screenshot()`. |
| Visual policy, environment-side RAM | Images and own-interaction history reach the model; validated RAM reaches reward/metrics/termination only. The previous14-feature fusion is historical, not the target. Reuse S9 preprocessing where suitable; S11 must settle temporal memory and measure its costs. |
| Keep Redis | It supports the current replay and shared-parameter use cases without another datastore. |
| Preserve historical runtime without making it the target | S9 diagnostics and the old disabled runtime remain available until deliberately changed; the new visual learner must not fall back to RAM policy input when capture fails. |
| Use Double DQN + Dueling Heads + Noisy Nets for the vision-enabled learner | Accepted by the [RL algorithm ADR](../adr/ADR-0002-rl-algorithm-review.md); PPO remains a separate experiment. |
| Treat P/Invoke as a later spike | Keep TCP+Lua as the working fallback until API stability is demonstrated. |

## Source Artifacts

- [Epic roadmap review brainstorm](../../_bmad-output/archive/brainstorms/BR-0001-epic-roadmap-review.md)
- [Full architecture review brainstorm](../../_bmad-output/archive/brainstorms/BR-0002-full-architecture-review.md)
- [Frame-capture evidence](../stories/archive/S1-frame-capture-spike.md)
- [Vision representation ADR](../adr/ADR-0001-vision-representation.md)
- [RL algorithm ADR](../adr/ADR-0002-rl-algorithm-review.md)

## Completed Baseline

- [S1 frame-capture spike](../stories/archive/S1-frame-capture-spike.md), [S2 pre-overhaul cleanup](../stories/archive/S2-pre-overhaul-cleanup.md), [S3 ControlPanel MVP](../stories/archive/S3-controlpanel-mvp.md), [S4 .NET modernization](../stories/archive/S4-net-package-modernization.md), [S5 Docker Compose](../stories/archive/S5-docker-containerization.md), [S6 OpenCV removal](../stories/archive/S6-remove-opencv-adopt-torchvision.md), [S7 vision representation](../stories/archive/S7-design-vision-representation.md), and [S8 RL algorithm review](../stories/archive/S8-rl-algorithm-review.md) are complete.
- The selected learner is Double DQN + Dueling Heads + Noisy Nets. PPO remains an experiment, not the current implementation.

## Future Candidates

These are not part of the Initiative completion count. Start a new Initiative
or explicitly add them through a scope update before implementation, except
S19, which the user approved as a standalone Follow-on on 2026-12-29:

- S16 — Headless mGBA in Docker.
- S17 — P/Invoke spike for mGBA core.
- S18 — ControlPanel UX modernization and screenshot grid.
- S19 — PPO + LSTM experiment.

See WORK_ITEMS for the authoritative scope and dependency edges for these candidates.

S16 evaluates a Linux headless mGBA build without Qt/SDL, container networking to the Agent, and the full-stack `docker compose up` target. S17 tests `mCoreInitConfig`/`mCoreLoadROM` through P/Invoke with TCP+Lua retained as fallback. S18 refreshes the WPF operator interface with a readable, responsive dark visual direction and adds a read-only screenshot grid at the planned per-agent refresh rate. Its interaction contract will be settled when the story starts; current run and manual-attach semantics remain unchanged, and S18 does not include S23 managed startup or S24 interactive embedded views. The supplied reference informs mood and hierarchy only; do not copy its branding or artwork. S19 ports CleanRL PPO with LSTM to TorchSharp and evaluates it against the navigation task; it is not the selected S11 algorithm.

## Cross-Epic Risks

| Risk | Severity | Mitigation |
|---|---|---|
| Tensor leaks grow with frame tensors | High | DisposeScope review and soak tests in S9/S11. |
| Redis payload size grows with stored frames/history | High | S11 measured a finite pilot; S31 measures the representative target workload and retention against a finite budget. Do not silently replace trainable-encoder replay with stale embeddings. |
| S8 VRAM budget is theoretical rather than a measured live baseline | Medium | S31 measures peak CNN training memory when CUDA is applicable; if unavailable, record the blocker and keep the capacity assumption explicit. |
| Broader test infrastructure and CI remain incomplete | Medium | Reuse Vision.Tests where available on the owning branch; otherwise approve suitable test infrastructure in that story's plan. S9 is available in the I1 baseline after the approved interim integration. S14 owns broader infrastructure. |
| RAM fields are wrong, stale or ROM-specific | High | S10 records the pinned contract; S29 must qualify runtime identity and actual transitions. S22 rejects invalid evidence and versions the reward/event catalog. No guessed address, raw flag or old battle/HP field is trusted by default. |
| Visual partial observability and sparse rewards impede learning | High | S11 verifies bounded temporal context; S31 measures a repeatable comparison across declared seeds/checkpoints. S22 selects sparse meaningful milestones; optional S12 is an ablatable auxiliary, not proof of progress. |
| Privileged data leaks into policy or replay observations | High | Separate actor and environment contracts; test RAM perturbations, serialized observations and evaluation. Progress diagnostics remain outside policy tensors and temporal inputs. |
| mGBA C API changes | Medium | Pin version and retain TCP+Lua fallback. |

## Scope Changes

Material changes to this Initiative update this file and affected Epics before child stories proceed. Do not silently add scope to an active story.