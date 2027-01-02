# Work Item Registry

**Updated:** 2027-01-02
**Authority:** This file is the single source of truth for work-item hierarchy, status, scope, dependencies, next actions, and branch state. Initiative/Epic/Story records hold intent, acceptance signals, constraints, and implementation detail; they do not override the status or dependency data here.

## ID Allocation

IDs are project-global, sequential by type, stable, and never reused or renumbered. Allocate an ID in the owning flow before creating its canonical record or branch. Prefixes and registry path are configured in `_bmad/config.toml [ids]`.

| Namespace | Allocated | Next available |
|---|---|---|
| Initiative | I1-I2 | I3 |
| Epic | E1-E15 | E16 |
| Story/Bug | S0, S1-S19, S21-S34 | S35 |
| Retired Story ID | S20 (mistaken migration allocation; never reuse) | - |
| ADR | ADR-0001-ADR-0019 (including external branch reservations) | ADR-0020 |
| Brainstorm | BR-0001-BR-0002 | BR-0003 |

Historical collision: independent parallel branches allocated `ADR-0010` to
[`ADR-0010-visual-temporal-dqn-bounded-replay.md`](../adr/ADR-0010-visual-temporal-dqn-bounded-replay.md)
and [`ADR-0010-automated-bmad-delivery.md`](../adr/ADR-0010-automated-bmad-delivery.md).
Both records and their IDs are retained; distinguish them by their full
filenames. The visual DQN decision remains accepted; the automated delivery
decision is superseded by ADR-0012.

ADR allocation reconciled at the 2027-01-02 user-directed preservation sync:
S23's `ADR-0013-windowless-managed-emulator-host.md` and S29's
`ADR-0014-progress-observation-identity.md`, `ADR-0016-progress-commit-transition-identity.md`,
`ADR-0018-experimental-settled-evidence-producer.md`, and
`ADR-0019-experimental-visual-progress-commit.md` are distinct records.
S29's earlier ADR-0013 proposal was reassigned to ADR-0016 before publication.
S16 owns `ADR-0015-headless-container-transport.md`; ADR-0017 remains reserved
for S24 and no ADR-0017 record is integrated. See the exact record links below
and in PROJECT_SPEC; do not infer S29 qualification from accepted design records.

The user explicitly directed preservation of current branch changes in
`development` without completing unfinished Stories. This sync follows the
reviewed-slice intermediate hierarchy route for E3/S16/S23 and preserves the
incomplete S29 checkpoint as WIP; it is a documented exception to S34's
original CAP-3 non-goal, not an acceptance or closure. E3 and E5 remain open,
S24 remains Planned/not created, S29 remains In Progress with CAP-1–CAP-5 open
and production admission disabled, and S31 remains Planned/not created.

Legacy roadmap aliases: T1=S1, T2=S2, T2b=S3, T3=S4, T3b=S5, T4a=S6, T4=S7, T5=S8, T6=S9, T7=S10, T8=S11, T9=S12, T10=S13, T11=S14, T12=S15, T13=S16, T14=S17, T15=S18, T16=S19. S0 is the historical repository refactor; S20 is retired and never reused; S21 is the Copilot BMAD workflow.

## Initiative

| ID | Initiative | Status | Branch | Branch state | Progress | Next |
|---|---|---|---|---|---|---|
| I1 | [Computer-Vision + RL Overhaul](../initiatives/I1-computer-vision-rl-overhaul.md) | In Progress | `initiative/i1-computer-vision-rl-overhaul` | Merged into development (user-directed preservation sync) | 11/16 original core Stories done; E5 adds 3 qualification gates | Continue S29/S31 qualification |
| I2 | [Rust Platform Migration](initiatives/I2-rust-platform-migration.md) | Planned | `initiative/i2-rust-platform-migration` | Active; PM draft branch | Baseline, PRD, migration plan and proposed E6-E15 map drafted; review required | PM review; architecture and implementation remain gated |

## Epics

| ID | Epic | Parent | Status | Branch | Branch state | Child Stories |
|---|---|---|---|---|---|---|
| E1 | [Vision Perception and Pipeline](../epics/E1-vision-perception.md) | I1 | Planned | `epic/e1-vision-perception` | Merged into initiative/i1-computer-vision-rl-overhaul | S1, S7, S9, S12 |
| E2 | [RL Training and Models](../epics/archive/E2-rl-training-and-models.md) | I1 | Done | `epic/e2-rl-training-and-models` | Merged into initiative/i1-computer-vision-rl-overhaul | S8, S22, S11, S13, S27, S32 |
| E3 | [Emulator Integration and Runtime](../epics/E3-emulator-integration-runtime.md) | I1 | Planned | `epic/e3-emulator-integration-runtime` | Merged into `initiative/i1-computer-vision-rl-overhaul` | S3, S10, S16, S17, S18, S23, S24 |
| E4 | [Reliability and Validation](../epics/E4-reliability-validation.md) | I1 | Planned | `epic/e4-reliability-validation` | Active | S2, S4, S5, S6, S14, S15 |
| E5 | [Runtime and Training Qualification](../epics/E5-runtime-training-qualification.md) | I1 | In Progress | `epic/e5-runtime-training-qualification` | Merged into `initiative/i1-computer-vision-rl-overhaul` | S29, S30, S31 |
| E6 | [Baseline, Requirements and SDD](epics/E6-baseline-requirements-sdd.md) | I2 | Planned | `epic/e6-baseline-requirements-sdd` | Not created | None; not decomposed |
| E7 | [Proof-of-Fit and Architecture Gates](epics/E7-proof-of-fit-architecture-gates.md) | I2 | Planned | `epic/e7-proof-of-fit-architecture-gates` | Not created | None; not decomposed |
| E8 | [Rust Workspace and Contracts](epics/E8-rust-workspace-contracts.md) | I2 | Planned | `epic/e8-rust-workspace-contracts` | Not created | None; not decomposed |
| E9 | [Deterministic Emulator Environment](epics/E9-deterministic-emulator-environment.md) | I2 | Planned | `epic/e9-deterministic-emulator-environment` | Not created | None; not decomposed |
| E10 | [Training and Evaluation Vertical Slice](epics/E10-training-evaluation.md) | I2 | Planned | `epic/e10-training-evaluation` | Not created | None; not decomposed |
| E11 | [Progress, Checkpoints and Recovery](epics/E11-progress-checkpoints-recovery.md) | I2 | Planned | `epic/e11-progress-checkpoints-recovery` | Not created | None; not decomposed |
| E12 | [Desktop Operator Experience](epics/E12-desktop-operator-experience.md) | I2 | Planned | `epic/e12-desktop-operator-experience` | Not created | None; not decomposed |
| E13 | [Scale and Storage](epics/E13-scale-and-storage.md) | I2 | Planned | `epic/e13-scale-and-storage` | Not created | None; not decomposed |
| E14 | [Docker Runtime Packaging](epics/E14-docker-runtime-packaging.md) | I2 | Planned | `epic/e14-docker-runtime-packaging` | Not created | None; not decomposed |
| E15 | [Legacy Cutover and Retirement](epics/E15-legacy-cutover-retirement.md) | I2 | Planned | `epic/e15-legacy-cutover-retirement` | Not created | None; not decomposed |

## Core Stories

| ID | Story/Bug | Parent | Scope | Status | Depends on | Blocks | Branch | Branch state | Canonical record |
|---|---|---|---|---|---|---|---|---|---|
| S1 | Frame-capture spike | E1 | Core | Done | - | S7, S9 | - | Historical; branch not tracked | [Archive](../stories/archive/S1-frame-capture-spike.md) |
| S2 | Pre-overhaul cleanup | E4 | Core | Done | - | S12 | - | Historical; branch not tracked | [Archive](../stories/archive/S2-pre-overhaul-cleanup.md) |
| S3 | ControlPanel MVP | E3 | Core | Done | - | S9, S23 | - | Historical; branch not tracked | [Archive](../stories/archive/S3-controlpanel-mvp.md) |
| S4 | .NET and package modernization | E4 | Core | Done | - | - | - | Historical; branch not tracked | [Archive](../stories/archive/S4-net-package-modernization.md) |
| S5 | Docker Compose for Redis and Agent | E4 | Core | Done | - | S7 (hard gate) | - | Historical; branch not tracked | [Archive](../stories/archive/S5-docker-containerization.md) |
| S6 | Remove OpenCV, adopt torchvision | E4 | Core | Done | - | S7 | - | Historical; branch not tracked | [Archive](../stories/archive/S6-remove-opencv-adopt-torchvision.md) |
| S7 | Vision-memory representation | E1 | Core | Done | S1, S5, S6 | S9, S11 | - | Historical; branch not tracked | [Archive](../stories/archive/S7-design-vision-representation.md) |
| S8 | RL algorithm review | E2 | Core | Done | - | S11 | - | Historical; branch not tracked | [Archive](../stories/archive/S8-rl-algorithm-review.md) |
| S9 | Vision project and frame pipeline | E1 | Core | Done | S1, S3, S7 | S11, S12, S18, S24 | `story/s9-vision-project-frame-pipeline` | Merged into epic/e1-vision-perception | [Archive](../stories/archive/S9-vision-project-frame-pipeline.md) |
| S10 | Protocol and RAM evidence verification | E3 | Core | Done | S1 | S22, S11, S29, S23 | `story/s10-protocol-contract-test-closeout` | Merged into epic/e3-emulator-integration-runtime | [Archive](../stories/archive/S10-protocol-contract-test.md) |
| S11 | Visual policy and online trainer | E2 | Core | Done | S7, S8, S9, S10, S22 | S13, S16, S19, S29, S31 | `story/s11-dual-modality-network-trainer` | Merged into epic/e2-rl-training-and-models | [Archive](../stories/archive/S11-dual-modality-network-trainer.md); [Full spec](../_bmad-output/spec-S11-dual-modality-network-trainer/spec-S11-dual-modality-network-trainer.md); [Architecture](../_bmad-output/spec-S11-dual-modality-network-trainer/architecture.md); [Verification results](../_bmad-output/spec-S11-dual-modality-network-trainer/verification.md); [ADR-0010](../adr/ADR-0010-visual-temporal-dqn-bounded-replay.md); [Epic](../epics/archive/E2-rl-training-and-models.md#child-user-stories) |
| S12 | Optional bounded visual novelty | E1 | Core | Done | S2, S9 | - | `story/s12-vision-aware-reward-shaping` | Merged into epic/e1-vision-perception | [Archive](../stories/archive/S12-vision-aware-reward-shaping.md) |
| S13 | Model persistence redesign | E2 | Core | Done | S11, S22 | S30, S31 | `kriswhitch-s13-training-persistence` | Merged into epic/e2-rl-training-and-models | [Archive](../stories/archive/S13-model-persistence-redesign.md); [Full spec](../_bmad-output/spec-S13-model-persistence-redesign/spec-S13-model-persistence-redesign.md); [Architecture](../_bmad-output/spec-S13-model-persistence-redesign/architecture.md); [Verification](../_bmad-output/spec-S13-model-persistence-redesign/verification.md); [ADR-0011](../adr/ADR-0011-versioned-visual-training-checkpoints.md); [Epic detail](../epics/archive/E2-rl-training-and-models.md#child-user-stories) |
| S22 | Verified progress rewards | E2 | Core | Done | S10 | S11, S13, S29 | `story/s22-verified-progress-rewards` | Merged into epic/e2-rl-training-and-models | [Archive](../stories/archive/S22-verified-progress-rewards.md) |
| S14 | Testing infrastructure | E4 | Core | Planned | - | - | `story/s14-testing-infrastructure` | Not created | [Epic detail](../epics/E4-reliability-validation.md#child-user-stories) |
| S15 | Documentation catch-up | E4 | Core | Planned | S1-S14, S22, S29-S31 | - | `story/s15-documentation-catch-up` | Not created | [Epic detail](../epics/E4-reliability-validation.md#child-user-stories) |
| S29 | Runtime evidence and progress qualification | E5 | Core | In Progress | S10, S22, S11; E2 delivery integrated into I1 | S30, S15 | `kriswhitch-s29-runtime-qualification` | Incomplete WIP checkpoint merged through E5/I1 into development; CAP-1-CAP-5 open | [Full spec](../_bmad-output/spec-S29-runtime-evidence-progress-qualification/spec-S29-runtime-evidence-progress-qualification.md); [verification](../_bmad-output/spec-S29-runtime-evidence-progress-qualification/verification.md#preservation-checkpoint-2027-01-02); [Epic detail](../epics/E5-runtime-training-qualification.md#child-user-stories) |
| S30 | Reward-enabled resume qualification | E5 | Core | Planned | S29, S13; E2 delivery integrated into I1 | S15 | `story/s30-reward-enabled-resume-qualification` | Not created | [Epic detail](../epics/E5-runtime-training-qualification.md#child-user-stories) |
| S31 | Sustained native memory and replay capacity | E5 | Core | Planned | S11, S13; E2 delivery integrated into I1 | S15 | `story/s31-native-memory-replay-capacity` | Not created; former local ref was only E5 activation commit | [Epic detail](../epics/E5-runtime-training-qualification.md#child-user-stories) |
| S32 | Ten-agent learner update failure | E2 | Core | Done | S11, S13 | E2 archive and integration | `bug/s32-ten-agent-learner-update-failure` | Merged into epic/e2-rl-training-and-models | [Archive](../stories/archive/S32-ten-agent-learner-update-failure.md) |

## Follow-on Stories

These IDs are allocated, but the work is outside I1 completion scope unless the Initiative is explicitly amended or a new Initiative is created.

| ID | Story/Bug | Parent | Scope | Status | Depends on | Blocks | Branch | Branch state | Canonical record |
|---|---|---|---|---|---|---|---|---|---|
| S16 | Headless mGBA in Docker | E3 | Follow-on | Done | S11 | S17 | `kriswhitch-s16-headless-mgba-docker` | Merged into E3, then synchronized through I1 into development | [Archive](../stories/archive/S16-headless-mgba-docker.md); [Epic detail](../epics/E3-emulator-integration-runtime.md#future-candidates) |
| S17 | P/Invoke spike for mGBA core | E3 | Follow-on | Planned | S16 | - | `story/s17-mgba-pinvoke-spike` | Not created | [Epic detail](../epics/E3-emulator-integration-runtime.md#future-candidates) |
| S18 | ControlPanel UX modernization and screenshot grid | E3 | Follow-on | Planned | S9 | - | `story/s18-controlpanel-screenshot-grid` | Not created | [Epic detail](../epics/E3-emulator-integration-runtime.md#future-candidates) |
| S19 | PPO + LSTM experiment | Standalone | Follow-on | Planned | S11 | - | `story/s19-ppo-lstm-spike` | Not created | [Scope and E2 provenance](../epics/archive/E2-rl-training-and-models.md#future-candidate) |
| S23 | Managed emulator sessions | E3 | Follow-on | Done | S3, S10 | S24 | `kriswhitch-s23-managed-emulator-sessions` | Merged into E3, then synchronized through I1 into development | [Archive](../stories/archive/S23-managed-emulator-sessions.md) |
| S24 | Embedded emulator views | E3 | Follow-on | Planned | S9, S23 | - | `story/s24-embedded-emulator-views` | Not created; inspected alias contained only E3 synchronization ancestry | [Epic detail](../epics/E3-emulator-integration-runtime.md#approved-desktop-runtime-envelopes-2026-10-31) |
| S27 | Full Flow story archive contract | E2 | Follow-on | Done | - | - | `bug/s27-full-flow-story-archive` | Merged into epic/e2-rl-training-and-models | [Archive](../stories/archive/S27-full-flow-story-archive.md) |

## Standalone and Historical Stories

| ID | Story/Bug | Parent | Branch | Status | Branch state | Canonical record |
|---|---|---|---|---|---|---|
| S0 | Repository refactor and PROJECT_OVERVIEW documentation | Standalone, historical | - | Done | Historical; branch not tracked | [Archive](../stories/archive/S0-repo-refactor-project-overview.md) |
| S21 | GitHub Copilot BMAD workflow | Standalone | `story/s21-copilot-bmad-workflow` | Done | Merged into development | [Archive](../stories/archive/S21-copilot-bmad-workflow.md) |
| S25 | Copilot BMAD skills portability | Standalone | `story/s25-copilot-bmad-skills` | Done | Merged into `development` | [Archive](../stories/archive/S25-copilot-bmad-skills.md) |
| S26 | Safe S10 historical archive | Standalone | `kriswhitch-s26-s10-historical-archive` | Done | Merged into `development` | [Archive](../stories/archive/S26-s10-historical-archive.md) |
| S28 | Automated BMAD delivery | Standalone | `kriswhitch-s28-automated-bmad-flow` | Done | Merged into `development` | [Archive](../stories/archive/S28-automated-bmad-flow.md) |
| S33 | Continuous autonomous BMAD workflow | Standalone | `kriswhitch-s33-autonomous-bmad-workflow` | Done | Merged into `development` | [Archive](../stories/archive/S33-autonomous-bmad-workflow.md) |
| S34 | Intermediate hierarchy synchronization | Standalone | `kriswhitch-s34-intermediate-hierarchy-sync` | Done | Merged into `development` | [Archive](../stories/archive/S34-intermediate-hierarchy-sync.md) |

New Bugs use the next global `S<n>` and appear in their owning Epic's child list and the corresponding section above.

## S29 Host Branch Mapping (2026-12-29)

Automated course correction: S29 retains canonical ID and slug `S29-runtime-evidence-progress-qualification`, E5 parent and unchanged acceptance. Its assigned app worktree prohibits creating or switching Git branches and the host rename operation limits the requested slug to 40 characters. The host returned `kriswhitch-s29-runtime-qualification` for `s29-runtime-qualification`. Before changes, the clean assigned branch HEAD and fetched `origin/epic/e5-runtime-training-qualification` were both `6a53b6fd700a8c18fb1394fe52a17154af408674`; the coordinator assigned this S29 worktree and approved the host mapping as an agent decision, not a human review. Resume requires the recorded mapping, host assignment and parent ancestry, not name similarity. The formerly reserved `story/s29-runtime-evidence-progress-qualification` was absent locally and remotely and is not a second flow.

On 2027-01-02 the coordinator relayed the user's redirection to preserve and integrate the incomplete work rather than finish S29 now. This branch was a preservation checkpoint, not a review, completed Story, E5 closure or production qualification. Its implementation and outstanding evidence are recorded in the [S29 checkpoint](../_bmad-output/spec-S29-runtime-evidence-progress-qualification/verification.md#preservation-checkpoint-2027-01-02); the subsequent hierarchy synchronization is recorded below.

## S29 Preservation Integration (2027-01-02)

The user explicitly authorized merging the published checkpoint `56f2af970fcc8b48625288d92113bbd4f6b38593` as-is for preservation, notwithstanding the normal reviewed-slice eligibility gate. The whole checkpoint is merged into E5, not cherry-picked. This exception does not constitute acceptance review: S29 remains In Progress, CAP-1 through CAP-5 remain open, E5 remains In Progress, and production progress rewards and termination remain disabled.

## User-Directed Preservation Synchronization (2027-01-02)

The I1 synchronization branch started from `development` at
`5b16a304c41f1a94c294bd1777c6b5275c18bf8f`. Published E3 tip
`ed62cfc03adefd5b529531a83df63b3e0e0489fc` was synchronized into I1 by merge
`95cde2cbd50cbd598220a7a808334b0cbd4e389d`; published E5 tip
`9896b9f5162fd7af0007f023fced2ac1a260aaca` was synchronized by merge
`7942b60dbb38ede376451b7361b098410fedbecd`. The whole S29 checkpoint remains
WIP. This records the user's explicit preservation direction, including the
documented exception to S34's original CAP-3 non-goal; it does not claim E3/E5
acceptance, Initiative completion, or qualification. The final edge
synchronized `origin/initiative/i1-computer-vision-rl-overhaul` at
`5b2c6af9db68ea6d23e0febc91bec314c2106ee2` into `origin/development` from
`5b16a304c41f1a94c294bd1777c6b5275c18bf8f` with merge
`7f4d35835ae869eacd9569867de2405d83bea88a`; I1 remains In Progress.

Combined-tree verification passed: `dotnet build src/PokemonRedRL.sln` had
zero errors and nine package/nullable warnings; `PokemonRedRL.Vision.Tests`
passed 281, skipped 41, failed 0. Changed Markdown links passed; four absent
ignored `runs/` artifacts were skipped. Environment-gated tests did not run,
and no Redis-backed, protected-ROM/save, live-emulator, training, or S29/S31
qualification workload was used.

## I2 Rust Migration PM Draft (2027-01-02)

I2 and E6-E15 are reserved for the proposed migration hierarchy, with no child Stories or Epic branches created. The PM artifacts are [CURRENT_STATE](CURRENT_STATE.md), [PRD](PRD.md), [MIGRATION_PLAN](MIGRATION_PLAN.md), and the [I2 charter](initiatives/I2-rust-platform-migration.md). Candidate technologies remain unselected; architecture approval, Rust workspace creation and Story work are gated on PM review. I1 remains the configured active Initiative until the user reviews the proposed transition.

## I1 Qualification Decomposition (2026-12-29)

The user explicitly authorized separate planning for deferred S10 runtime/progress qualification, reward-enabled resume, and sustained native memory/replay capacity, plus ordinary commit and push of that plan to I1. Under that narrow automated planning authority, E5 and S29-S31 are reserved as I1 core gates; this is not approval to deliver their child branches or evidence that any verification passed. Canonical Story plans are `S29-runtime-evidence-progress-qualification.md`, `S30-reward-enabled-resume-qualification.md` and `S31-native-memory-replay-capacity.md`; each Story follows its own delivery flow. E2's S22/S11/S13 deliverables are now integrated into I1/development as prerequisites, not proof that any E5 qualification gate passed. E3 and E4 remain open, I1's success signals remain unchanged, and progress rewards/termination remain disabled pending S29 qualification.

## E2 Course Correction (2026-12-29)

Under user-authorized Automated delivery, E2's outcome is narrowed to the
bounded fail-closed pilot and disabled-reward checkpoint contract described in
its Epic record. The original live reward and termination gates are assigned
to S29, rewarded ledger/checkpoint resume to S30, and ten-agent capacity,
native-memory, applicable GPU and partial-observability measurement to S31.
This delegated planning decision does not change completed Story history,
qualify those gates, or weaken I1's success signals. At this checkpoint E2
still had to pass its revised integration checks; it subsequently passed,
was archived and merged into I1, and I1 was merged into development at
`3455cee37b83a509fb4f964f1c952217e0b9244d`.

## E2 Bug Decomposition

Under E2's recorded Automated authority, the agent reserved S32 to investigate
and resolve the failed integrated ten-agent pilot. Its scope and done signals
are recorded in E2; this decision did not itself authorize creation or delivery
of the child branch. The subsequently authorized Quick plan and evidence are
in the [S32 archive](../stories/archive/S32-ten-agent-learner-update-failure.md).

## S19 Hierarchy Correction (2026-12-29)

The user directly approved moving S19 from E2 to a standalone Follow-on. Its
ID, Planned status, PPO + LSTM navigation experiment, S11 dependency and
not-created branch remain unchanged; its future branch starts from
`development`, with future plan `S19-ppo-lstm-spike.md`. S19 was already
outside I1 completion scope. This resolves the
conflict between that exclusion and the archive rule requiring every
non-historical Epic child to be completed and merged. It does not authorize
starting S19 or replacing S11's selected learner.

## Approved Course Correction (2026-10-30)

The user approved visual/history-only policy input and RAM-backed environment rewards/metrics, authorizing affected hierarchy revisions. S22 is allocated under E2; S10 -> S22 -> S11 -> S13 is the priority path. S12's revised plan and standalone implementation passed acceptance review on 2026-12-27; it remains optional and is not a learner dependency. Existing branch names are retained as identifiers, not architecture descriptions. No branch switch/creation, commit, push or merge is part of this checkpoint. Start/resume S10 through the owning workflow when its parent branch prerequisites are met; do not automatically leave or stash this dirty S12 worktree. Completed records are not reopened.

## Approved Interim Integration (2026-10-30)

The user separately approved an exception to the usual completed-Epic merge gate: integrate the completed S9 foundation from E1 into I1, then transfer the documentation checkpoint, leaving E1 and S12 open. Merge `7b7be94` integrates E1 at `b43f7b3`; cherry-pick `fd2ae9f` transfers checkpoint `c95e4fb`. This is partial foundation integration, not Epic completion or S12 delivery; the branch states above remain unchanged. I1 now includes Vision and Vision.Tests, available to future children created from that baseline. The work was performed in the separate `PokemonRedRL-I1` worktree; the original dirty S12 worktree and its runtime files are preserved. No push, archive, E3/S10 branch creation or change to detailed-plan approval is included.

## Approved Interim Integration (2026-12-28)

The user explicitly authorized integrating E1 and E3 into I1 and promoting the latest I1/development state into `development` before the four Epics then in scope were complete. This was an interim synchronization exception only: E1 and E3 remain Planned, I1 remains In Progress, and the original I1 completion gate still required each then-listed Epic to be complete, archived and merged into I1. E5 was added to I1 on 2026-12-29; the current registry requires all five Epics to pass that gate. S12 remains Done from its archived reviewed implementation; S10 is Done only at its user-approved reduced contract scope, with runtime eligibility, real badge/story/completion transitions and S22 use still deferred. No Epic or Initiative archive/closure is implied.

E1 source tip `de9fd325` and E3 source tip `b217e4d9` were integrated into I1 with merge commits `f205c1a` and `b0ed591`. Development baseline `33b696d` was merged in at `5999d15`; that final commit is published at both `origin/initiative/i1-computer-vision-rl-overhaul` and `origin/development`.

## Approved Runtime Course Correction (2026-10-31)

After permitting live access and a custom mGBA build/fork, the user explicitly authorized the proposed structure and all required document changes. S10 may select an upstream or minimal project-owned build and necessary native lifecycle integration; 0.10.5/manual attachment are not permanent constraints. The revised detailed plan returns to Planned for approval before implementation resumes; its active branch and historical transport evidence remain intact. Next: approve the revised S10 plan, then resolve the selected-build lifecycle/proof and completion-stage gates. Blanket live permission is no longer an outstanding input; protected isolated execution and actual evidence remain required.

S23 and S24 are allocated under E3 in delivery order: managed emulator startup/bootstrap, then embedded interactive views. Their acceptance envelopes are in E3; detailed plans will use S23-managed-emulator-sessions.md and S24-embedded-emulator-views.md when their flows start. Both remain Follow-on, outside I1's 16 core-story gates; neither blocks S10, S22 or S11. Existing S16/S17/S18 IDs and scope are retained, with no headless/P/Invoke dependency added to desktop automation. No new branch, code, emulator build, live test, archive, commit, push or merge is part of this planning checkpoint. Original saves/State and existing user sessions remain protected.

## Approved Native Sampler Slice (2026-10-31)

The user explicitly approved the presented native sampler, ADR creation and limited isolated-build prototype. ADR-0007 is allocated and Accepted; ADR-0008 is next. S10 resumes In Progress on its existing branch, with the revised runtime/native prototype boundary Approved. The structure correction's earlier Planned/approval pause is superseded for this slice, not for unselected proof-wire/read definitions or completion-stage semantics. The limited fresh-core prototype passed six actual-core checks plus 11 CNG fixtures; evidence is in S10, not semantic acceptance. Next: implement and verify automatic lifecycle/native-Lua/bridge integration and final wire/read eligibility; retain Q1/Q2 and all required transition/review gates. No original save/session mutation, learner/UI work or Git lifecycle operation is authorized.

The subsequent limited load-observer experiment passed six native-entry checks plus 11 CNG fixtures after a discriminating RED on unmodified core. Only the extracted TEMP source is patched; this is not production lifecycle delivery or a fork/pin change. Next extend verified coverage beyond loadState to the remaining reset/rewind/mutation boundaries, then native/Lua/bridge and final wire/read eligibility. S10's status, full steps, Q1/Q2 and all real-transition/review gates remain unchanged; exact evidence and remaining limits are in its plan.

The reset follow-up passed six native reset-observer checks plus 11 CNG fixtures after test-first RED, and the rebuilt loadState regression passed six plus 11. These remain separate TEMP sidecars, not complete per-core/session attribution. Next combine verified reset/load boundaries and execute rewind/remaining mutation coverage, then native/Lua/bridge and final evidence eligibility. No status/ID/dependency, fork/pin/publication or original runtime change is part of this checkpoint.

The per-core/rewind follow-up now passes ten checks plus 11 CNG fixtures with shared owner-keyed reset/load generation and actual synchronous rewind. Corrupted-State rewind can return true despite named-load rejection; this does not restore sample eligibility. Next cover earlier extraction/post-load partial failure boundaries, automatic core/image lifetime and remaining mutations, then thread-owned native/Lua/bridge publication. Binding and metadata remain test-controlled; full S10/Q1/Q2/real-transition gates and all registry statuses/IDs/dependencies remain unchanged.

The named-load boundary follow-up now passes 14 native checks plus 11 CNG fixtures after early-extraction RED. A guarded whole-named-load observer covers short-State rejection and remains active during actual SRAM restoration after native rejection; nested native load/actual rewind advances once and paired exits never reauthorize evidence. Only extracted TEMP source is patched, with strict no-fuzz reproduction and the prior executable preserved. Next verify automatic core/image lifetime and remaining mutation paths, then thread-owned native/Lua/bridge publication. Other partial variants, guest/semantic/transition/review gates and all registry statuses/IDs/dependencies remain unchanged; exact evidence is in S10.

The automatic core/image lifetime follow-up passes 12 checks plus 11 CNG fixtures after RED without native init dispatch. Actual init/load/unload/deinit now bind/invalidate/drop test owners; NULL and destructive map-failure rejection cannot preserve old attribution, and actual address reuse gets a fresh attachment. A separate combined-source regression passes the preceding 14 reset/load/rewind checks plus 11 fixtures without overwriting earlier binaries. Only extracted TEMP source changes. Next combine automatic image lifetime with reset/named-load attribution, cover remaining mutations, then thread-owned native/Lua/bridge publication. Separate fixture registries are not production eligibility; full S10/Q1/Q2/guest/transition/review gates and statuses/IDs/dependencies remain unchanged. Exact identities, comparisons and remaining limits are in S10.

The unified attribution follow-up passes 15 checks plus 11 CNG fixtures after RED with reset unrouted. Existing image/reset/native/named callbacks now share one automatically bound fixture registry; actual SRAM mutation blocks capture during named load, nested native/rewind advancement occurs once, and unavailable pre-initialization RAM is not emitted as zero. The shared helper's image-only regression passes 12 plus 11 in a new binary; old binaries/native patches are preserved. Next cover remaining mutation boundaries and establish thread-owned native/Lua/bridge publication. Test-owned readiness/entry-only invalidation are not production eligibility or full-operation locks; full S10/Q1/Q2/guest/transition/review gates and statuses/IDs/dependencies remain unchanged. Evidence and current/historical identities are in S10.

## Project-Local S10 Storage (2026-10-31)

The user requested moving our two project-specific C: TEMP roots for preservation/reuse. Full 6,522-file payload (193,293,607 bytes) is verified under ignored runs/s10-native archives; 32 canonical source/input/script/document files are available under [tools/s10-native](../../../tools/s10-native/README.md). Fresh D: native build/checks 15+11 and image-only 12+11, plus relocated Lua 58/58, pass. Complete manifests and transcripts are retained locally; no commit/publication occurs and ignored payload requires project disk backup. Only the two recorded roots may be removed after full destination/source verification. See the [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#project-local-experiment-storage-2026-10-31) for cleanup outcome and exact identities.

This storage checkpoint supersedes earlier TEMP-as-current wording, not work-item lifecycle or acceptance. All statuses, IDs, dependencies, branches, five full steps and Q1/Q2/real-transition/review gates remain unchanged. After relocation, next native work remains remaining mutation boundaries and thread-owned native/Lua/bridge publication, not training or semantic acceptance.

## Direct-Write Coverage (2026-11-01)

The continued limited native experiment reproduces two missing-invalidation counterexamples: actual bus RAM write and raw ROM patch change captured facts without advancing the fixture epoch, so old snapshots still match. Native checks now pass 17+11 including these negative cases; image-only regression remains 12+11. This demonstrates unsupported paths, not repaired production coverage. Exact current hashes/transcript and preserved prior binaries are in [S10](../stories/archive/S10-protocol-contract-test.md#direct-write-counterexamples-2026-11-01). Next verify write/patch invalidation or an enforced unsupported-mutation boundary, then thread-owned native/Lua/bridge publication. All lifecycle statuses, IDs, dependencies, branches, full steps and Q1/Q2/transition/review gates remain unchanged; no Git publication or original-data mutation occurred.

## Native Byte-Write Invalidation (2026-11-01)

The limited follow-up resolves the two prior counterexamples only for guarded mCore busWrite8/rawWrite8 with explicit observer registration. RED reproduced missing bus-write invalidation; GREEN verifies pre-write bytes, old-snapshot rejection, once-per-write external epoch, owner isolation and saturation. Native 17+11 and image-only 12+11 pass. Actual fresh -Prepare from the pinned archive/current patches also passes, matches reviewed source and refuses existing-tree overwrite; no archived patched tree is reused as current source. [S10](../stories/archive/S10-protocol-contract-test.md#native-byte-write-invalidation-2026-11-01) records full current identities, transcripts and retained previous binaries. Next cover wider/native alias mutation paths and establish thread-owned publication. This is test-only entry invalidation, not production eligibility; statuses, IDs, dependencies, branches, full steps and Q1/Q2/guest/transition/review gates remain unchanged.

## Native Wide-Write Invalidation (2026-11-01)

The limited follow-up covers guarded mCore busWrite16/32 and rawWrite16/32, which bypass the 8-bit wrappers. RED failed on busWrite16; GREEN verifies each actual-WRAM call invalidates once before its first byte, preserves copied RAM, advances one epoch and leaves the other core current. Native 21+11 and image-only 12+11 pass. Prior source/patch/core/binaries are preserved; exact hashes/transcripts are in [S10](../stories/archive/S10-protocol-contract-test.md#native-wide-write-invalidation-2026-11-01). Next cover lower-level/cheat/alias paths and thread-owned publication; six guarded write wrappers are not complete mutation or semantic support. All statuses, IDs, dependencies, branches, full steps and Q1/Q2/guest/transition/review gates remain unchanged.

## Native WRAM Alias Refusal (2026-11-01)

Actual retained WRAM aliases bypassed write observers across two captures. The [provisional test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-wram-alias-refusal-2026-11-01) invalidates before alias return and refuses samples until owner deinit, preserving refusal through reset/reload and the complete output on rejection. Native 23+11 and image-only 12+11 pass after discriminating RED. Next resolve other aliases/cheat/CPU stores, adoption and thread-owned publication; no final eligibility policy or semantic/bridge delivery. Prior artifacts/archives and all statuses/IDs/branches/full steps/Q1Q2/transition/review gates remain unchanged.

## Native ROM Copy and Alias Refusal (2026-11-01)

Retained ROM aliases changed independent active-image hashes twice without epoch notifications. The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-rom-copy-and-alias-refusal-2026-11-01) moves sampler copying/length inspection to exact-capacity caller-owned buffers and provisionally refuses samples after public ROM exposure until deinit. Native 27+11 and image-only 12+11 pass after discriminating ROM refusal RED; reset/reload persistence, fresh attachment, owner isolation and unchanged output are checked. Next cover remaining blocks/cheat/CPU/adoption and thread-owned publication; no final API/eligibility or semantic/bridge delivery. Prior identities/archives and statuses/IDs/branches/full steps/Q1Q2/transition/review gates remain unchanged.

## Native Memory Block Alias Refusal (2026-11-01)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-memory-block-alias-refusal-2026-11-01) covers VRAM/SRAM/OAM/HRAM returns with a generic opt-in observer and sticky per-owner refusal. Native 36+11 and image-only 12+11 pass after VRAM RED: actual mutations, exact ID/epoch/notification, unchanged output, reset/reload persistence, fresh attachment and unknown-ID non-exposure are checked. All six memory-block return branches are now covered, not every native pointer or mutation API. Next resolve other escapes/cheat/CPU/adoption and thread-owned publication. Historical artifacts/archives and all statuses/IDs/branches/full steps/Q1Q2/schema/guest/transition/review gates remain unchanged; no production or semantic delivery.

## Native CPU Execution Barrier (2026-11-01)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-cpu-execution-barrier-2026-11-01) brackets step/runLoop/runFrame with shared per-owner execution depth and one outer epoch. Native 44+11 and image-only 12+11 pass after real step-store/barrier RED; capture refusal through exit, full unchanged output, immutable copied RAM, fresh capture, nested-step balance and owner isolation are checked. RunLoop fixture now handles already-due events before baseline, without emulator semantic changes. Next resolve direct low-level/cheat/register/other mutation APIs, adoption and thread-owned publication. Historical artifacts/archives and statuses/IDs/branches/full steps/Q1Q2/schema/guest/transition/review gates remain unchanged; no production or semantic delivery.

## Native Register Write Barrier (2026-11-01)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-register-write-barrier-2026-11-01) brackets complete mCore writeRegister attempts with shared execution depth and one outer epoch, conservatively including rejection. Native 79+11 and image-only 12+11 pass after actual masked-write RED: 14 supported names, three rejections, entry/exit register values, unchanged output, post-return capture, owner isolation and read-only behavior are checked. Strict replay now uses balanced insertion context without a fuzz/source-comparison bypass. Next resolve direct CPU/register-field/cheat/other mutation APIs, adoption and thread-owned publication. Historical artifacts/archives and statuses/IDs/branches/full steps/Q1Q2/schema/guest/transition/review gates remain unchanged; no production or semantic delivery.

## Native Direct CPU Barrier (2026-11-01)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-direct-cpu-barrier-2026-11-01) brackets complete SM83Tick/Run calls and shares owner depth with mCore callbacks. Native 83+11 and image-only 12+11 pass after real Tick-store RED: standalone per-call epochs, unchanged output at every callback, immutable RAM, post-return capture, mCore/write non-notification, owner isolation and existing nested/register cases are checked. Strict replay now compares all five controlling sources. Next resolve direct register-field/reset/IRQ/component/cheat/internal-memory/other mutation APIs, adoption and thread-owned publication. Historical artifacts/archives and statuses/IDs/branches/full steps/Q1Q2/schema/guest/transition/review gates remain unchanged; no production or semantic delivery.

## Native CPU IRQ Barrier (2026-11-01)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-cpu-irq-barrier-2026-11-01) brackets complete SM83RaiseIRQ requests with shared CPU depth. Native 89+11 and image-only 12+11 pass after actual pending-flag RED: fresh/idempotent/nested requests, pre/post flag values, unchanged output through every exit, one outer epoch, post-return capture and owner isolation are checked. Repeated requests conservatively invalidate; interrupt servicing/guest achievement delivery is not proved. Next resolve direct CPU field/reset/component/cheat/internal-memory/other mutation APIs, adoption and thread-owned publication. Historical artifacts/archives and statuses/IDs/branches/full steps/Q1Q2/schema/guest/transition/review gates remain unchanged; no production or semantic delivery.

## Native Coordinated CPU Reset Barrier (2026-11-01)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-coordinated-cpu-reset-barrier-2026-11-01) brackets complete SM83Reset and mCore reset, with fixture reset epoch deduplicated under shared depth. Native 95+11 and image-only 12+11 pass after real CPU/board reset RED: direct/mCore/repeated resets, actual board callback, cleared pending state, unchanged output through callback/exit, original reset count, one outer epoch, fresh actual RAM and owner isolation are checked. Next resolve direct GBReset/CPU field/component/cheat/internal-memory/other mutation APIs, adoption and thread-owned publication. Historical artifacts/archives and statuses/IDs/branches/full steps/Q1Q2/schema/guest/transition/review gates remain unchanged; no production or semantic delivery.

## Native Direct Board Reset Barrier (2026-11-01)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-direct-board-reset-barrier-2026-11-01) brackets complete GBReset via the same CPU observer. Native 99+11 and image-only 12+11 pass after actual board/PC reset RED: direct/repeated calls, capture refusal inside the original active-region callback and through exit, fresh actual RAM, one outer epoch and owner isolation are checked. Coordinated CPU/mCore cases now include nested board pairs, retaining one epoch and original reset count. Next resolve direct CPU/register fields, components/cheats/internal-memory/other APIs, adoption and thread-owned publication. Historical artifacts/archives and statuses/IDs/branches/full steps/Q1Q2/schema/guest/transition/review gates remain unchanged; no production or semantic delivery.

## Native ROM Patch Invalidation (2026-11-01)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-rom-patch-invalidation-2026-11-01) adds actual `mCore->loadPatch` coverage. RED changed active ROM byte `0x150` via IPS while stale attribution remained usable; GREEN invalidates before patch parsing/mutation and keeps the image unverified after either result. Strict pinned replay passes 101 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; all five controlled source comparisons pass. Exact artifact hashes and transcript are in S10. Next cover remaining direct CPU/register/component/cheat/internal-memory mutation paths, then owner adoption and thread-owned native/Lua/bridge publication. No production eligibility or semantic evidence is implied; all lifecycle statuses, IDs, branches, full steps, Q1/Q2, transition and review gates remain unchanged.

## Native Cheat ROM and RAM Invalidation (2026-12-27)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-cheat-rom-and-ram-invalidation-2026-12-27) confirms `mCheatRefresh` changes/restores an actual ROM patch through `rawWrite8` and applies an ordinary RAM assignment through `busWrite8`. RED confirms actual ROM and RAM mutation while disabling the observer leaves attribution current; GREEN observes patch apply/removal and RAM assignment before mutation, advances one generation per write and invalidates the retained sample. Strict pinned replay passes 106 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; all five controlled source comparisons pass. Other CPU-field, component/cheat, internal-memory, adoption and thread-owned publication paths remain open. No production eligibility, semantic evidence or lifecycle status change is implied.

## Native SM83 Field Boundary (2026-12-27)

The [test-only boundary check](../stories/archive/S10-protocol-contract-test.md#native-sm83-field-boundary-2026-12-27) confirms `mCore::cpu` is an exposed `void*` and the internal `SM83Core` type exposes registers. Directly changing `SM83Core.a` changes CPU state without invoking the mCore register, raw-write or execution observers; the retained ROM/RAM sample remains current. This is not a supported mutation boundary and no generic observer can intercept arbitrary C field assignments. Before claiming attribution, integration must keep raw internal CPU pointers outside the sampler's consumers or otherwise resolve this boundary. S10 acceptance and lifecycle statuses remain open.

## Native Savedata Restore Invalidation (2026-12-27)

The [test-only follow-up](../stories/archive/S10-protocol-contract-test.md#native-savedata-restore-invalidation-2026-12-27) verifies `_GBCoreSavedataRestore` changes actual SRAM without raw-write notifications. RED left the previous sample attributable; GREEN brackets the restore, advances a standalone restore once, blocks capture during mutation, and preserves the enclosing barrier for nested restores. Strict replay passes 109 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; all five controlled-source comparisons pass. Internal-memory/component paths, adoption and thread-owned publication remain open. S10 status and acceptance gates are unchanged.

## Native Internal WRAM Mutation Boundary (2026-12-27)

The [test-only boundary probe](../stories/archive/S10-protocol-contract-test.md#native-internal-wram-mutation-boundary-2026-12-27) directly changes `gb->memory.wramBank[0x356]` and confirms bus address `0xD356` changes while the captured RAM byte remains stale, no mCore observer/generation changes, and the old sample still matches. Direct internal WRAM access is therefore an unsupported attribution boundary, not a covered write path. Strict replay remains 109 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the diagnostic adds no assertion. Remaining component/device routes, adoption and thread-owned publication are next; status and acceptance gates are unchanged.

## Native Owner Adoption and Thread Publication Audit (2026-12-27)

The [bounded source audit](../stories/archive/S10-protocol-contract-test.md#native-owner-adoption-and-thread-publication-audit-2026-12-27) finds `mCoreThread` accepts an existing core pointer, while the fixture registry keys owners only by `mCore*` in unsynchronized static state. `mCoreThreadRunFunction` offers a queued owner-thread callback mechanism, but the sampler does not use it and no transfer, publication or concurrency test was run. No thread/game frames were started. Adoption and cross-thread publication remain open gates; S10 status is unchanged.

## Native MBC3 External SRAM Mutation (2026-12-27)

The [MBC3 SRAM follow-up](../stories/archive/S10-protocol-contract-test.md#native-mbc3-external-sram-mutation-2026-12-27) exercises Pokémon Red's cartridge type `0x13`: enable RAM, select bank 0, and write through `mCore->busWrite8` at `0xA000`. RED confirms actual selected SRAM bytes change while stale attribution survives without the observer; GREEN observes before mutation and advances one generation. Replay passes 111 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. This covers the selected MBC3 RAM route only; RTC/other mapper paths, remaining devices, owner-thread publication and acceptance gates remain open.

## Native Owner-Thread Adoption and Publication Probe (2026-12-27)

The [serialized owner-thread probe](../stories/archive/S10-protocol-contract-test.md#native-owner-thread-adoption-and-publication-probe-2026-12-27) adopts the existing core with `mCoreThreadStart`, then uses `mCoreThreadRunFunction` to reload and capture on the worker. The prior sample is invalidated at thread startup and the fresh sample remains current across the synchronized callback return. Strict replay passes 113 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. This does not make the fixture registry thread-safe or verify concurrent observer/capture, Lua/.NET publication, production eligibility or acceptance gates; S10 remains in progress.

## Native MBC3 ROM-Bank Switch Invalidation (2026-12-27)

The [MBC3 bank-switch probe](../stories/archive/S10-protocol-contract-test.md#native-mbc3-rom-bank-switch-invalidation-2026-12-27) verifies an actual `0x2000` bank-register write changes the active ROM mapping. RED leaves old attribution current without the observer; GREEN invalidates before the MBC3 remap. Replay passes 115 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. RTC and other mapper/device paths, production eligibility and S10 acceptance gates remain open.

## Native Video Register and Memory Write Invalidation (2026-12-27)

The [video-device probe](../stories/archive/S10-protocol-contract-test.md#native-video-register-and-memory-write-invalidation-2026-12-27) checks SCY/SCX register writes and actual VRAM/OAM bytes through `mCore->busWrite8`. RED cases show stale attribution after observer-disabled mutations; GREEN cases verify invalidation before the observed write. Replay passes 119 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Other I/O/device routes, concurrency, production eligibility and S10 acceptance gates remain open.

## Native Timer Control Register Invalidation (2026-12-27)

The [timer-control probe](../stories/archive/S10-protocol-contract-test.md#native-game-boy-timer-control-invalidation-2026-12-27) exercises TAC (`0xFF07`) through `mCore->busWrite8`, verifying actual timer-period changes and RED/GREEN sample-attribution behavior. Strict replay passes 121 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. This covers TAC only; other device routes, concurrency, production eligibility and S10 acceptance gates remain open.

## Native mCore Save-Load Invalidation (2026-12-27)

The [save-load probe](../stories/archive/S10-protocol-contract-test.md#native-mcore-save-load-invalidation-2026-12-27) verifies `mCore->loadSave` changes actual SRAM and invalidates attribution before mutation through a test-only observer hook. Strict replay passes 124 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. This covers the `mCore->loadSave` route only; complete restore coverage, concurrency, production eligibility and S10 acceptance gates remain open.

## Native mCore Temporary-Save Invalidation (2026-12-27)

The [temporary-save probe](../stories/archive/S10-protocol-contract-test.md#native-mcore-temporary-save-invalidation-2026-12-27) confirms `mCore->loadTemporarySave` changes the active SRAM mapping and invalidates attribution before the remap through the test-only observer. Strict replay passes 127 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Other save/restore routes, concurrency, production eligibility and S10 acceptance gates remain open.

## Native Savedata Restore Writeback (2026-12-27)

The [restore-writeback probe](../stories/archive/S10-protocol-contract-test.md#native-savedata-restore-writeback-2026-12-27) covers the `writeback=true` branch against the active in-memory save file and verifies invalidation before mutation. Strict replay passes 130 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Other save/restore routes, concurrency, production eligibility and S10 acceptance gates remain open.

## Native Memory-Only Savedata Restore Writeback (2026-12-27)

The [memory-only restore probe](../stories/archive/S10-protocol-contract-test.md#native-memory-only-savedata-restore-writeback-2026-12-27) verifies `writeback=true` with no backing VFile changes actual in-memory SRAM and invalidates the prior sample before mutation. Strict replay passes 134 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Other save/restore/device routes, concurrency, production eligibility and S10 acceptance gates remain open.

## Delegated S10 Evidence Contract Decision (2026-12-27)

The user instructed continuation through S10 and delegated the remaining decisions. Select one compact correlated `mgba.progress-evidence.v1` native capture with active-ROM CNG SHA-256, the pinned Pokémon Red read-map, raw candidate fields, per-core source/generation/sequence attribution, and strict fail-closed outcomes. Select `EVENT_GOT_STARTER` as the required story transition and post-credits return as the completion stage; do not claim durable save completion. The exact contract and rationale are in [ADR-0006/0007 and the S10 decision record](../stories/archive/S10-protocol-contract-test.md#delegated-evidence-contract-and-q2-decision-2026-12-27). This is a design checkpoint only: no production capture, eligible RAM evidence, semantic transition or status change is claimed. Next: implement/test the strict managed contract and producer/lifecycle path; retry the bounded live smoke through the UI service when available.

## Native Oversized Memory-Only Savedata Restore (2026-12-27)

The [oversized restore probe](../stories/archive/S10-protocol-contract-test.md#native-oversized-memory-only-savedata-restore-2026-12-27) verifies `savedataRestore(..., true)` clamps a `0x20001`-byte memory-only input to `0x20000`, with observer-disabled stale-attribution RED and barrier/invalidation GREEN. Strict replay passes 139 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. The managed evidence contract is implemented and tested; native producer/lifecycle integration, concurrency, bridge publication, semantic transitions and S10 acceptance remain open.

## Native Progress-Evidence Bridge Checkpoint (2026-12-27)

The [S10 checkpoint](../stories/archive/S10-protocol-contract-test.md#native-progress-evidence-bridge-checkpoint-2026-12-27) advances the offline implementation: the pinned-source patch adds owner-thread active-ROM/CNG capture, mapped facts, per-core attribution and a native JSON adapter; the actual Lua bridge and strict managed client now exchange correlated evidence. Verification passed 146 unified native checks plus 11 CNG fixtures, 12 lifetime checks plus 11 fixtures, Lua 70/70, configured managed 126/126 with zero skips, and the eight-project build. The scripting-enabled native profile used `USE_LUA=OFF`, so this is not proof of native-method invocation from mGBA's Lua runtime; no patched frontend or real game transition was tested. S10 stays **In Progress**. Next: verify a Lua-enabled patched mGBA and managed-client exchange in an isolated runtime, close mutation/lifecycle and semantic transition gates, then complete required review.

## Lua-Enabled Frontend Adapter Probe (2026-12-27)

The [isolated frontend probe](../stories/archive/S10-protocol-contract-test.md#lua-enabled-frontend-adapter-probe-2026-12-27) confirms actual Lua-to-native invocation and explicit invalid-map/lifecycle refusals on a working-copy ROM. Headless startup does not provide the required owner thread, so eligible capture and the real Lua bridge/managed-client exchange remain unverified. S10 remains **In Progress**. Next: obtain an isolated owned-thread runtime and verify the full correlated exchange, lifecycle boundaries and actual transitions before required review.

The subsequent [owner-thread Lua harness](../stories/archive/S10-protocol-contract-test.md#owner-thread-lua-capture-probe-2026-12-27) produced two consecutive valid native samples with consistent ROM/source/generation identity. It is an isolated fixture, not a supported frontend or semantic verification. The real bridge/managed exchange, lifecycle boundaries, actual transitions and required review remain open; S10 stays **In Progress**.

The [lifecycle boundary follow-up](../stories/archive/S10-protocol-contract-test.md#fail-closed-lifecycle-boundary-follow-up) prevents unverified native progress from being published: the actual managed/Lua/native bridge returns unsupported by default, while controlled fixtures cover reset/direct State-load exclusion and sticky named-load refusal. An isolated button enqueue was acknowledged and its press/release logged. S10 remains **In Progress**; verified lifecycle/callback coverage, real transitions and review remain necessary.

The [managed-to-native bridge probe](../stories/archive/S10-protocol-contract-test.md#managed-to-native-bridge-probe-2026-12-27) exercised the actual managed client, LuaSocket bridge, Lua engine and patched core in one isolated owned-thread fixture: two correlated available responses had sequences 1 and 2. It does not certify production lifecycle, transition semantics or all T9 cases. Next: close those gates and complete required review; S10 stays **In Progress**.

## Isolated Manual State 1 Input Boundary (2026-12-28)

The latest [S10 UI checkpoint](../stories/archive/S10-protocol-contract-test.md#L1717) confirms the user's manual State 1 load was observed in the isolated scratch mGBA instance, with matching bedroom scene and badge baseline. Supported Computer Use did not produce game movement, so no first-Badge or post-credits transition was captured. T5/T6 and runtime eligibility remain open; next obtain the required attributed transitions and lifecycle evidence through a supported input/producer path, then complete the required review. S10 remains **In Progress**.

The [native capture follow-up](../stories/archive/S10-protocol-contract-test.md#native-reentrant-capture-publication-guard-2026-12-28) closes a fixture-detected reentrant publication race with a final sticky-unsupported/mutation-generation check. The pinned replay passes 156 unified checks plus 11 CNG fixtures and 12 lifetime checks plus 11 fixtures; the solution build, configured managed tests (137/137, zero skipped), and Lua bridge suite (70/70) pass. This remains offline verification only: production lifecycle eligibility, attributed Badge/post-credits transitions, T5/T6/T9 and required review remain open. S10 remains **In Progress**.

The native runner now retains hash-bound local provenance for each successful build, including exact patched inputs, CMake profiles, producer ID, and copies of the tested binaries; the current manifest is independently hash-verified. This improves reproducibility only: the producer ID is not peer attestation, admission remains closed, and S10's runtime lifecycle, transition and review gates remain open.

The initial frontend-toolchain audit found that the pinned image lacked GUI/Lua dependencies; that build prerequisite has since been resolved locally. A retained, network-disabled Windows x64 SDL2/Lua 5.4.9/libepoxy 1.5.10 frontend was built from mGBA revision `c65e8a3d4666b0ea68a01578232452f31b185332`; its executable SHA-256 is `55846721bfdf931236b2fbff3d82b2129f0db4c50725d4b4e217a4673ca342c7`, with full input/output provenance in the [manifest](../../../runs/s10-native/work/frontend-toolchain-20261228-bf193735db2c48888eb406aea2af3ab2/provenance/frontend-build-manifest.json). The emulator runtime was not launched; the later `--version` invocation returned before SDL initialization, and the build remains `not-trusted-for-runtime`.

The host audit found no current process/session trust root: `AgentProcessManager` owns only the .NET Agent, the emulator PID is persisted/selected metadata, and neither the executable hash nor loaded Lua bridge identity or exact TCP listener owner is bound to the evidence client. A partial PID/hash check would leave the bridge response spoofable, so no attestation code or admission change was made. **Next:** approve and design a host-owned launcher/session binding for the pinned executable and canonical bridge script, with OS-derived process identity, exact connection-owner association, and a per-runtime session passed to Core; then test failure on PID/hash/owner/peer/restart before attempting runtime eligibility. Keep T4-T6/T9 and required review open; S10 remains **In Progress**.

The follow-up provenance audit independently matched all 20 manifest input/output/profile/log hashes and the embedded producer ID. The bounded `mgba-sdl.exe --version` smoke exited 0 without captured output but returns before SDL initialization. Source inspection confirms the current SDL profile compiles Lua without installing a Lua engine or loading a script, so no Lua/socket/native integration smoke was run. An approved SDL Lua bootstrap with canonical script identity is additionally required before that isolated smoke; runtime admission and T4-T6/T9 remain open.

The pinned-source debugger audit found that SDL's optional debugger script engine accepts `.mrc` CLI command files, not Lua; enabling it would not register the Lua engine. The Qt `ScriptingController` does register Lua and loads scripts by path, but its autorun model stores only path/active state and does not verify a content hash. A network-disabled Qt configure probe in the pinned image could not find Qt6 or Qt5 (`Cannot find Qt modules`); the `mgba-qt` target was absent and its bounded build attempt failed with `unknown target`. The verified dependency bundle has no Qt development SDK, so no profile was changed and no integration smoke ran. Next prerequisite: approved pinned Qt6 cross-SDK plus script-hash enforcement (or an approved SDL Lua bootstrap), then a process/config/port-isolated no-ROM/read-only smoke. Keep admission fail-closed and S10 In Progress.

**User-approved S10 course correction (2026-12-28):** The supplied State 1/3/4/5/9 roles and copy hashes do not establish an attributable transition. One OS-verified scratch read for each State4- and State5-labeled context returned `D356/D72A/D755=00/00/00` and `01/01/C4`, with the Brock bit clear/set respectively; the bridge cannot attest either loaded State, and two endpoints are not a transition. The long-form T5 transition sampler remains unrun. The user subsequently approved closing every T1-T9 under the reduced, explicit criteria in the S10 course-correction table: bounded transport and action contracts, strict schemas, fail-closed runtime refusal, exhaustive badge-mask mapping, raw candidate-only milestone contracts, freshness rejection, learner-free consumer isolation, and an unsupported correlated exchange. Existing evidence does not establish runtime eligibility, real badge/story/completion transitions, playthrough accounting or the live action matrix; these remain future gates. The Lua-enabled test suite passes 157/157 with zero skips, the standalone Lua bridge suite passes 70/70, and the solution builds with zero errors (existing package warnings). The T5 scripts and endpoint records, C-scratch inventory, and concise canonical source/provenance hashes are preserved in [the S10 research archive](../../../tools/s10-research/README.md); raw D-run transcripts/logs and bulk outputs are deliberately excluded. The Story is archived and S10 is **Done at the approved reduced contract scope**; runtime eligibility and real transition evidence remain deferred. Unrelated local changes remain preserved. S22 must not use candidate evidence for rewards or termination until a future qualification closes the deferred runtime/lifecycle/transition gates. Full disposition: [S10 course correction](../stories/archive/S10-protocol-contract-test.md#user-approved-course-correction-2026-12-28).
## Approved Interim Integration (2026-12-27)

At the user's explicit direction, E1 (`epic/e1-vision-perception`) was integrated directly into `development` from source commit `de9fd32`, bypassing the normal E1 -> I1 -> `development` promotion path for synchronization. This is an interim code integration only; it does not close or archive E1 or I1, change their registered lifecycle states, or promote anything to `main`.

## ControlPanel UX Planning Update (2026-12-30)

Under the standing project delegation and the user's request to plan a modern, comfortable, more adaptive ControlPanel, S18's future scope now includes a WPF visual refresh as well as its read-only screenshot grid. The direction is a restrained charcoal/gray interface with green accents, clear hierarchy for run controls, agent state and errors, and adaptive layouts verified at 960x640 and 1440x900 with 1, 9 and 10 agents. Statuses must not depend on color alone, and normal text must meet WCAG AA contrast. Preserve existing run, manual-attach, preview and log behavior; do not copy branding or artwork from the supplied reference. This planning update changes no ID, dependency, status, branch state, or S23/S24 scope; S18 remains a future candidate and its interaction contract is deferred until its own flow starts.

## Progress Rules

- This file owns status, parent/child relationships, scope, dependencies, branch state, and the next actionable item. Update it in the same approved operation that creates/revises a work item or changes its lifecycle state.
- `/bmad-plan`/`/bmad-decompose` reserve IDs and add rows before a child branch starts. `/start-flow` records the exact branch and sets its state to `Active` when creating it; `/bmad-build` moves the row to `In Progress`; `/bmad-review` records `Reviewed`; `/bmad-commit` marks the item `Done` and the branch `Committed; awaiting merge`; `/bmad-merge` records `Merged into <parent>` and refreshes the parent's next item.
- Branch states are `Not created`, `Active`, `Committed; awaiting merge`, `Merged into <parent>`, or `Historical; branch not tracked`. Every active Story row records its exact branch name; historical items without a tracked branch use `-`.
- The status vocabulary is `Planned`, `Next`, `In Progress`, `Implemented`, `Reviewed`, `Done`, `Blocked`, or `Cancelled`. Use `Follow-on` in Scope rather than a special status.
- Preserve completed records. Do not delete rows or reuse IDs. If scope is rejected, mark `Cancelled` and retain the ID and rationale.
- This file owns ID allocation for I/E/S/ADR/BR. ADR and brainstorm decision status and citations are registered in the Decision and Brainstorm Records section of `docs/PROJECT_SPEC.md`; do not duplicate artifact lifecycle status here.
