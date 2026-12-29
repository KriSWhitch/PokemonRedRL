# Epic E2: RL Training and Models

**ID:** E2
**Parent Initiative:** [Computer-Vision + RL Overhaul](../../initiatives/I1-computer-vision-rl-overhaul.md)
**Tracking:** See [Work Items Registry](../../WORK_ITEMS.md) for status, branch, dependencies, and next work.

## Outcome

Deliver a bounded visual learning pilot with temporal context, a fail-closed versioned progress-reward contract, measured pilot storage costs and compatible disabled-reward checkpoints. Production progress rewards, reward-enabled resume and sustained deployment qualification remain I1 gates assigned to [E5](../E5-runtime-training-qualification.md). The user approved replacing policy RAM fusion with pixels/history on 2026-10-30; this does not change the historical completion of S7/S8/S9.

## Success Signals

- Action selection uses images and permitted own history only; changing environment RAM with identical actor inputs cannot change deterministic action outputs. No privileged critic/auxiliary target is introduced implicitly.
- S22 rejects unqualified evidence and verifies versioned reward and ledger semantics with synthetic fixtures; production rewards and termination remain disabled. The bounded visual trainer performs real updates and reports candidate badges and milestones, completion qualification, novelty and training loss separately.
- The selected Double DQN + Dueling + Noisy learner uses a documented temporal/replay boundary and supports evaluation without training or exploration noise. A short smoke does not establish game learning; S31 owns the repeatable partial-observability comparison. Any algorithm replacement needs its own decision.
- Raw visual observation replay and Redis costs are measured against a finite ten-agent CPU pilot budget; this is not a production retention or capacity determination.
- Compatible disabled-reward checkpoints save, identify and resume relevant CPU training metadata; incompatible or reward-enabled contracts are rejected. S30 owns qualified reward-enabled resume.

## Course Correction — 2026-12-29

The user authorized the narrower fail-closed E2 outcome and separate planning
without weakening I1. Under E2's recorded Automated authority, the agent
selected this revision based on S10's unqualified lifecycle/real transitions,
S22's disabled production path, S13's unsupported reward-enabled resume and
S11's bounded rather than deployment-scale resource evidence. This is a
delegated decision, not a claim that the user reviewed individual artifacts.

The former outcome “environment-side verified progress rewards” becomes the
fail-closed contract above; qualified production behavior is assigned to S29.
The former S22 success signal “emits verified, versioned progress rewards”
becomes fixture-verified semantics and disabled production behavior; S29 owns
live proof and enablement. The former S11 partial-observability and sustained
capacity obligations move to S31, including repeatable seeded/checkpoint
comparisons, ten-agent workload, native cleanup and applicable GPU measurements.
The former reward-enabled checkpoint/ledger requirement moves to S30. Existing
bounded pilot measurements remain evidence only for their declared setup.

S29 depends on S10, S22 and S11; S30 depends on S29 and S13; S31 depends on
S11 and S13. All require E2 delivery integrated into I1. I1's original success
signals remain unchanged; E5 and S29-S31 are additional core gates, not
completed work. Synthetic fixtures, the one-step smoke and bounded soak do not
qualify real transitions, production rewards, game completion or long-duration
resource release.

## Child User Stories

| ID | User Story | Intent | Done Signal |
|---|---|---|---|
| S8 | [Select RL algorithm](../../stories/archive/S8-rl-algorithm-review.md) | Compare candidate algorithms against data reuse, Redis, and compute constraints. | ADR records Double DQN + Dueling Heads + Noisy Nets, rejected/deferred alternatives, and the VRAM estimate. The estimate is theoretical; S31 owns applicable runtime GPU measurement. |
| S22 | Verified progress rewards | Define environment-side badge, story and completion reward semantics without admitting unqualified evidence or leaking it to the policy. | Synthetic fixtures verify the pinned catalog, eight identities, completion independent of badge count, unpaid baseline and once-only ledger. Unsupported, stale and invalid evidence cannot pay or terminate. S29 owns real transitions and qualified production use. |
| S11 | Visual policy and online trainer | Build the selected learner using images and own-interaction history with fail-closed progress and optional S12 kept separate. | Verify temporal/replay/reset rules, actor isolation, real CPU updates, deterministic evaluation, bounded disposal and finite ten-agent pilot storage. The one-step live smoke is wiring evidence, not completion or learning. Trainable embeddings cannot silently replace observations; missing capture cannot fall back to RAM. S29 and S31 own the remaining live and sustained qualifications. |
| S13 | Model persistence redesign | Save and resume compatible visual-policy checkpoints and experiment state. | Round-trip supported disabled-reward model/optimizer/RNG and version metadata, reject incompatible contracts, and reset temporal history before fresh frames. S30 owns the compatible reward-enabled ledger identity and no-duplicate proof. |
| S27 (Bug) | [Full Flow story archive contract](../../stories/archive/S27-full-flow-story-archive.md) | Restore archive support for Full-depth plans whose detailed specification and companions live in `_bmad-output`. | A lightweight canonical record under `docs/stories/archive/` links to the preserved full spec; Light/Standard movement and review/status/permission gates remain unchanged. |
| S32 (Bug) | [Ten-agent learner update failure](#s32-ten-agent-learner-update-failure) | Diagnose and resolve the integrated pilot's missing learner update without weakening its acceptance oracle. | Establish the cause with a repeatable focused regression; pass the original ten-agent workload twice against the E2-derived fix under the documented bounded conditions. |

### S32: Ten-agent learner update failure

**Intent:** Resolve the observed failure of the bounded concurrent visual
learner pilot so that its real updates and finite replay budget can be verified
reliably before E2 closes. S32 depends on S11 and S13 and was delivered on
`bug/s32-ten-agent-learner-update-failure` and
[Quick plan](../../stories/archive/S32-ten-agent-learner-update-failure.md).

**Evidence:** The integrated test failed at worker 0's update 37 with a 6 GiB
container limit, no swap, six CPUs and `OMP_NUM_THREADS=1`; peak container
memory was 4,660,203,520 bytes and cgroup reported no OOM or OOM kill. The
exact interleaving is not established. The S32 plan records a reproduced
sampling/eviction race and a focused regression. The earlier 3 GiB attempts
also failed with OOM.

**Done signals:**

- Identify the observed failure mechanism and distinguish product behavior
  from an invalid test assumption using recorded evidence. Add a focused,
  repeatable regression demonstrating the diagnosed case and its resolution;
  do not rely on a passing retry alone.
- Preserve the original pilot oracle: ten independent CPU workers each perform
  50 real learner updates, with final isolated Redis replay key memory at or
  below 2,000,000 bytes and its existing retention and index assertions intact.
  Run the workload twice successfully against the E2-derived fix with the
  documented 6 GiB/no-swap, six-CPU and `OMP_NUM_THREADS=1` setup, record
  per-run outcome and memory/OOM measurements, and report any unavailable
  evidence honestly. Rerun E2's required integrated-branch check after merge.
- Preserve eligible replay and fail-closed reward/termination contracts, and
  run focused tests for any changed behavior. Do not silently weaken the
  per-update assertion or treat skipped updates as completed training.

S32 does not qualify live game transitions, enable production rewards or
termination, or replace S31's sustained memory and deployment-capacity work.

## Delivery Order and Boundaries

S10's reduced-scope contract precedes S22; qualified real evidence and rewarded end-to-end acceptance remain with S29. S11 need not wait for optional S12. S13 follows the supported disabled-reward training format; S30 owns the rewarded extension. RAM may be stored as access-separated diagnostic evidence, but must not be concatenated into actor observations, recurrent inputs or model-accessible replay fields. Scalar rewards/done signals train the learner and control episode lifecycle; they are not extra RAM features fed into action selection. The I1 goal is full-game learning; no finite smoke-test duration guarantees it.

S27 is a separate workflow Bug that enables archiving Full-depth story plans; it does not change S11's scope, status, dependencies, or implementation session.

## Verification Strategy

The E2 Automated-mode decision is to retain the following cross-story checks;
they do not authorize rewards from unqualified evidence. S29-S31 own the
explicitly deferred I1 checks below. Child-story reviews alone do not satisfy
Epic acceptance.

| Requirement | Risk (impact / likelihood / priority) | Scenario and boundary | Oracle and evidence | Setup and disposition |
|---|---|---|---|---|
| Pixels and own history only | Privileged input leak / critical / medium / High | Hold visual history and weights fixed while perturbing environment-only data; inspect replay observation fields. | Identical policy inputs and deterministic actions; run `DeterministicActorActionIsInvariantToEnvironmentOnlyPerturbations` and `VisualExperienceTests`. | Disposable Redis Stack and CPU; passed in the checkpoint below. |
| Progress rewards and termination | Invalid source pays or terminates / critical / medium / High | Exercise unqualified, stale, discontinuous, baseline, duplicate, reload and visual replay boundaries. | Unqualified inputs are zero and nonterminal; synthetic qualified claims pay once; run `ProgressRewardSafetyTests`, `ProgressRewardCommitTests` and `VisualExperienceTests`. | CPU and disposable Redis Stack; fixture checks passed. They do not prove an eligible production reward path. |
| Actual S10 evidence and transitions | Restore or misattribution fakes progress / critical / high / High | Qualify runtime/lifecycle and attributed badge, starter and post-credits transitions, then verify reward and termination end to end. | Pinned source and session continuity, independently observed transitions, one payout and no reload duplicate; completion independent of badge count. | **S29 / I1 gate, not revised E2 acceptance:** not executed. Requires an isolated emulator, eligible producer and attributable fixtures; do not touch user saves. |
| Temporal learner and evaluation | Stale history or no-op training / high / medium / High | Test chronological windows, reset, synthetic update, evaluation and checkpoint restore. | Four fresh frames after reset, finite loss and changed parameters, deterministic evaluation and round-trip/next-update equality; run `VisualAgentStateTests`, `VisualExperienceTests`, and `VisualTrainingCheckpointTests`. | CPU and temporary files; fixture checks passed. A single capture-to-replay-to-restart integration is not established by these separate tests. |
| Learner and partial observability | Wrong learner or insufficient context / high / medium / High | Check the selected Double DQN, Dueling and Noisy architecture and compare temporal-window conditions across repeatable seeds. | Algorithm-specific evidence plus a declared comparison protocol and measured outcomes; an update alone is not the comparison. | Selected learner and bounded update checked for E2; **S31 / I1 gate:** comparison protocol and measurements remain open. |
| Redis compatibility and ten-agent costs | Incompatible samples or exceeded budget / critical / medium / High | Test isolated writers/readers, schema rejection, eviction and lost-response reconciliation with a finite byte cap. | Unknown/legacy samples excluded without rewriting; index and atomic ledger remain consistent; measured key memory stays within the stated test cap. | Disposable Redis Stack; focused checks passed. The bounded pilot is not a deployment capacity determination. |
| Checkpoint and achievement ledger | Partial restore or duplicate achievement / critical / medium / High | Round-trip compatible state, reject corruption and incompatible identity, reset temporal state, then test a qualified reward-enabled resume. | Restore preserves the next update, rejects incompatible data before mutation and never duplicates an achievement. | CPU temporary files passed for current mode; **S30 / I1 gate:** reward-enabled resume remains unsupported and unverified. |
| Native lifecycle and GPU capacity | Native memory growth / high / medium / High; unmeasured VRAM / medium / medium / Medium | Repeated start, train, failure, cancellation and dispose; measure native/private memory and peak GPU VRAM where applicable. | Report time series and baseline/plateau against thresholds set before execution; report device and peak or an explicit blocker. | Bounded CPU soak passed for E2; **S31 / I1 gate:** long-duration cleanup and GPU measurements remain open. |

### Integrated checkpoint

On the merged E2 branch, the solution build succeeded with existing package
warnings. With a disposable Redis Stack container on a loopback-only ephemeral
port, temporary `/data`, and no user data, this focused run reported **47
passed, 5 skipped, 0 failed**:

```powershell
dotnet test src\PokemonRedRL.Vision.Tests\PokemonRedRL.Vision.Tests.csproj --no-build --no-restore --filter 'FullyQualifiedName~ProgressRewardSafetyTests|FullyQualifiedName~ProgressRewardCommitTests|FullyQualifiedName~VisualExperienceTests|FullyQualifiedName~VisualAgentStateTests|FullyQualifiedName~VisualTrainingCheckpointTests|FullyQualifiedName~RedisVisualExperienceRepositoryTests' --verbosity minimal
```

Set `S11_TEST_REDIS_PORT` and `S22_TEST_REDIS_PORT` to the disposable instance's
port, leave `S11_RUN_EXTENDED_TESTS` and `S11_RUN_LIVE_MGBA` unset, verify
Redis readiness, and remove only the instance created for this run. The five
skips include the extended soak, live mGBA smoke, extended ten-agent workload,
and two subprocess entry points. No live transition, production reward,
reward-enabled resume, deployment capacity, long-duration native cleanup,
partial-observability comparison, or GPU measurement was established.
All five revised E2 success signals have scenarios above. Open live and
sustained High risks remain I1/E5 blockers, not evidence of success; the
original broader E2 contract is not claimed to have passed.

The separate `VisualEpisodeMetricsTests` filter also passed **3/3** on CPU.
Together with the fixture and Redis checks above, it verifies the bounded
fail-closed reporting boundary, not a production reward path.

The bounded CPU resource test was subsequently run separately against another
disposable Redis Stack instance with `S11_RUN_EXTENDED_TESTS=1` and filter
`FullyQualifiedName~RepeatedTrainerCreationTrainingAndDisposalSoak`: **1
passed**. For 1,000 sequential trainer create/evaluate/train/dispose cycles,
private bytes were 471,625,728 at baseline, 755,159,040 at the sampled peak,
and 618,938,368 at the final checkpoint. These are test-only guardrails, not a
production memory limit or evidence of long-duration agent stability.

### Revised E2 acceptance evidence

| E2 signal | Evidence and result |
|---|---|
| Actor isolation | The integrated Redis/CPU run passed the environment-only perturbation oracle and `VisualExperienceTests`; the actor input and replay observation contracts exclude RAM evidence. |
| Fail-closed reward and separate reporting | `ProgressRewardSafetyTests`, `ProgressRewardCommitTests` and `VisualEpisodeMetricsTests` passed with synthetic fixtures and isolated Redis. Production reward and termination remain disabled. |
| Selected temporal learner | The integrated CPU tests passed temporal/reset, parameter-update and evaluation checks. `VisualPokeDQN` and `VisualDqnTrainer` implement the selected dueling/noisy network and Double DQN update. The archived [S11 verification](../../../_bmad-output/spec-S11-dual-modality-network-trainer/verification.md) records the one-step live disabled-reward wiring smoke. |
| Finite ten-agent pilot costs | The post-S32 integrated E2 pilot passed all original assertions: ten independent CPU learners each completed 50 real batch updates; 48 records remained at 1,997,360 bytes under the 2,000,000-byte cap, with matching index counts. The bounded synthetic result is not a production capacity estimate. |
| Disabled-reward checkpoint resume | `VisualTrainingCheckpointTests` passed CPU round-trip, compatibility rejection and next-update checks with temporary files. Reward-enabled ledger resume remains unsupported and belongs to S30. |

### Acceptance review

**Verdict: Pass.** The five revised signals map to the checks above, including
the post-S32 integrated pilot below, and all non-historical child branches are
ancestors of E2. On the merged S32 branch, the solution build passed and the
focused Linux CPU/Redis regression run reported 43 passed and 5 skipped; the
extended pilot was run separately on the integrated E2 branch. No live or
sustained qualification is inferred from this bounded result.

An earlier integrated-branch ten-agent rerun failed in the bounded
environment: with a 3 GiB container memory limit and no swap, a worker test host
crashed. Cgroup counters reported `oom 16` and `oom_kill 3`; no successful
workload or memory measurement was produced in that run.
The runner initially failed before execution because its Linux VSTest expected
`additionalProbingPaths` in the generated development runtime configuration;
an isolated read-only configuration override resolved that setup issue before
the resource-limited test was attempted. The Redis and test containers were
disposable; no user Redis data was used. A second 3 GiB attempt using
`DOTNET_GCConserveMemory=9`, `DOTNET_GCHeapHardLimit=8000000` (hex),
`DOTNET_gcServer=0` and `MALLOC_ARENA_MAX=2` also failed, with cgroup
`oom 7` and `oom_kill 2`.

After host memory was freed, the same integrated test was retried with a
6 GiB container limit, no swap, six CPUs and `OMP_NUM_THREADS=1`. It again
failed: worker 0 did not complete learner update 37. Container peak memory was
4,660,203,520 bytes and cgroup reported `oom 0`, `oom_kill 0`; this attempt
was not an OOM failure. The exact interleaving of this failure was not
recorded. The [S32 archive](../../stories/archive/S32-ten-agent-learner-update-failure.md)
documents a reproduced sampling/eviction race and a failing-before,
passing-after regression; the earlier S11 pilot remains historical evidence.

After S32 was merged, E2 commit `f57541a11acf81349be7268eaae7b093ecad166d`
passed `TenIndependentAgentProcessesTrainAgainstSharedReplayWithinTestBudget`
on Linux CPU using a disposable isolated Redis Stack and test containers. All
ten workers completed 50 actual 32-record updates; 48 records remained at
1,997,360 bytes and the original stream/index assertions passed. The runner
had a 6,442,450,944-byte memory limit, zero swap, `cpu.max=600000 100000`,
and `OMP_NUM_THREADS=1`. Peak cgroup memory was 4,791,300,096 bytes;
`oom=0` and `oom_kill=0`. The test returned 1 passed, 0 failed. Containers
and the temporary image were removed. The isolated Linux build succeeded with
existing compiler warnings and NU1900 warnings because vulnerability metadata
was unavailable without network access. This check is synthetic and does not
qualify deployment capacity or live game transitions.

The user-authorized Automated mode does not turn a failure into acceptance or
represent human review. Live rewards/termination, rewarded resume, sustained
deployment capacity and native cleanup, GPU measurement, and the
partial-observability comparison remain assigned to S29-S31 as I1 gates.

## Future Candidate

S19 — Port CleanRL PPO + LSTM to TorchSharp and evaluate it against the navigation task (`story/s19-ppo-lstm-spike`). The user approved moving this planned Follow-on from E2 to Standalone on 2026-12-29, preserving its S11 dependency and scope; it remains outside I1 completion and does not replace the S8-selected learner for S11. Its future base is `development`; starting it requires its own flow. See WORK_ITEMS for dependency edges.

## Branch and Delivery

Create each story branch from `epic/e2-rl-training-and-models`. Use Quick Flow for a single well-defined build; use Full Flow when requirements or architecture must be settled first. Light/Standard plans live under `docs/stories/`; Full-depth spec folders live under `_bmad-output/spec-S<n>-<slug>/`.

E2 uses Full Flow in Automated mode, with parent
`initiative/i1-computer-vision-rl-overhaul`. The user directly authorized this
mode and the associated planning and ordinary Git operations in the combined
approval for E2 closure. This delegates decisions, not evidence: do not
archive E2 unless its applicable success signals and verification pass; do not
close I1, weaken its criteria, force-push, or treat unqualified evidence as
eligible for production rewards or termination.