# Epic E2: RL Training and Models

**ID:** E2
**Parent Initiative:** [Computer-Vision + RL Overhaul](../initiatives/I1-computer-vision-rl-overhaul.md)
**Tracking:** See [Work Items Registry](../WORK_ITEMS.md) for status, branch, dependencies, and next work.

## Outcome

Implement visual learning with temporal context, environment-side verified progress rewards, measurable storage costs and recoverable checkpoints. The user approved replacing policy RAM fusion with pixels/history on2026-10-30. This changes future S11, not the historical completion of S7/S8/S9.

## Success Signals

- Action selection uses images and permitted own history only; changing environment RAM with identical actor inputs cannot change deterministic action outputs. No privileged critic/auxiliary target is introduced implicitly.
- S22 emits verified, versioned progress rewards; the trainer performs real online updates and reports badges, milestones and completion separately from optional novelty and training loss.
- Double DQN + Dueling + Noisy Nets remains the selected starting learner, not an already implemented visual/memory solution. S11 must settle temporal memory/replay boundaries and measure partial-observability behavior before build; any algorithm replacement needs its own decision.
- Redis storage impact is measured against the 10-agent workload before choosing raw-frame or embedding persistence.
- Checkpoints can be saved, identified, and resumed with relevant training metadata.

## Child User Stories

| ID | User Story | Intent | Done Signal |
|---|---|---|---|
| S8 | [Select RL algorithm](../stories/archive/S8-rl-algorithm-review.md) | Compare candidate algorithms against data reuse, Redis, and compute constraints. | ADR records Double DQN + Dueling Heads + Noisy Nets, rejected/deferred alternatives, and the VRAM estimate. The estimate is theoretical; S11 owns runtime validation. |
| S22 | Verified progress rewards | Convert validated S10 RAM evidence into environment-side badge, selected story milestone and completion rewards without leaking it to the policy. | Pin ROM/read-map and event-catalog versions; verify all eight badge identities and a completion predicate independently of badge count. Each selected milestone pays once per logical playthrough; initial pre-existing progress pays zero; repeated/stale/invalid reads, recovery/reload and incompatible resume cannot fabricate reward. Exact weights, finite limits, event list and any signed failure terms require plan approval; levels/money/repeat battles are metrics by default. No trainer or RAM repair by guesswork. |
| S11 | Visual policy and online trainer | Build the selected learner using images and own-interaction history; compose the S22 objective and optional S12 explicitly. | Verify temporal observation/memory and sequence replay/reset rules, actor RAM-isolation, real parameter updates, evaluation without learning/noise, native/tensor disposal and measured GPU memory. Run a bounded live interaction/training smoke; do not call it successful game completion. Measure raw observation/sequence Redis costs for a finite budget before choosing storage. Trainable-encoder embeddings cannot silently replace replay observations; any cache/frozen encoder needs a version/gradient-validity decision. Missing visual capture cannot fall back to RAM action selection. |
| S13 | Model persistence redesign | Save and resume compatible visual-policy checkpoints and experiment state. | Round-trip model/optimizer/exploration/RNG metadata as applicable, observation/action/reward versions, training counters and playthrough achievement-ledger identity. Explicitly initialize or restore temporal state without rewarding a pre-existing achievement again; incompatible checkpoints/data are rejected, isolated or deliberately migrated, never silently reused. |
| S27 (Bug) | [Full Flow story archive contract](../stories/archive/S27-full-flow-story-archive.md) | Restore archive support for Full-depth plans whose detailed specification and companions live in `_bmad-output`. | A lightweight canonical record under `docs/stories/archive/` links to the preserved full spec; Light/Standard movement and review/status/permission gates remain unchanged. |

## Delivery Order and Boundaries

Validate emulator evidence in S10 before implementing S22; complete the approved progress contract before S11's rewarded end-to-end acceptance. S11 need not wait for optional S12. S13 follows the new training/reward formats. RAM may be stored as access-separated diagnostic evidence, but must not be concatenated into actor observations, recurrent inputs or model-accessible replay fields. Scalar rewards/done signals train the learner and control episode lifecycle; they are not extra RAM features fed into action selection. The goal is full-game learning; no finite smoke-test duration guarantees it.

S27 is a separate workflow Bug that enables archiving Full-depth story plans; it does not change S11's scope, status, dependencies, or implementation session.

## Verification Strategy

The E2 Automated-mode decision is to retain the following cross-story checks;
they do not authorize rewards from unqualified evidence. The Epic owner is
responsible for unresolved checks until explicit follow-up ownership is recorded.
Child-story reviews alone do not satisfy Epic acceptance.

| Requirement | Risk (impact / likelihood / priority) | Scenario and boundary | Oracle and evidence | Setup and disposition |
|---|---|---|---|---|
| Pixels and own history only | Privileged input leak / critical / medium / High | Hold visual history and weights fixed while perturbing environment-only data; inspect replay observation fields. | Identical policy inputs and deterministic actions; run `DeterministicActorActionIsInvariantToEnvironmentOnlyPerturbations` and `VisualExperienceTests`. | Disposable Redis Stack and CPU; passed in the checkpoint below. |
| Progress rewards and termination | Invalid source pays or terminates / critical / medium / High | Exercise unqualified, stale, discontinuous, baseline, duplicate, reload and visual replay boundaries. | Unqualified inputs are zero and nonterminal; synthetic qualified claims pay once; run `ProgressRewardSafetyTests`, `ProgressRewardCommitTests` and `VisualExperienceTests`. | CPU and disposable Redis Stack; fixture checks passed. They do not prove an eligible production reward path. |
| Actual S10 evidence and transitions | Restore or misattribution fakes progress / critical / high / High | Qualify runtime/lifecycle and attributed badge, starter and post-credits transitions, then verify reward and termination end to end. | Pinned source and session continuity, independently observed transitions, one payout and no reload duplicate; completion independent of badge count. | Not executed. Requires an isolated emulator, eligible producer and attributable fixtures; do not touch user saves. |
| Temporal learner and evaluation | Stale history or no-op training / high / medium / High | Test chronological windows, reset, synthetic update, evaluation and checkpoint restore. | Four fresh frames after reset, finite loss and changed parameters, deterministic evaluation and round-trip/next-update equality; run `VisualAgentStateTests`, `VisualExperienceTests`, and `VisualTrainingCheckpointTests`. | CPU and temporary files; fixture checks passed. A single capture-to-replay-to-restart integration is not established by these separate tests. |
| Learner and partial observability | Wrong learner or insufficient context / high / medium / High | Check the selected Double DQN, Dueling and Noisy architecture and compare temporal-window conditions across repeatable seeds. | Algorithm-specific evidence plus a declared comparison protocol and measured outcomes; an update alone is not the comparison. | Comparison protocol and measurements remain open. |
| Redis compatibility and ten-agent costs | Incompatible samples or exceeded budget / critical / medium / High | Test isolated writers/readers, schema rejection, eviction and lost-response reconciliation with a finite byte cap. | Unknown/legacy samples excluded without rewriting; index and atomic ledger remain consistent; measured key memory stays within the stated test cap. | Disposable Redis Stack; focused checks passed. The bounded pilot is not a deployment capacity determination. |
| Checkpoint and achievement ledger | Partial restore or duplicate achievement / critical / medium / High | Round-trip compatible state, reject corruption and incompatible identity, reset temporal state, then test a qualified reward-enabled resume. | Restore preserves the next update, rejects incompatible data before mutation and never duplicates an achievement. | CPU temporary files for current mode; reward-enabled resume remains unsupported and unverified. |
| Native lifecycle and GPU capacity | Native memory growth / high / medium / High; unmeasured VRAM / medium / medium / Medium | Repeated start, train, failure, cancellation and dispose; measure native/private memory and peak GPU VRAM where applicable. | Report time series and baseline/plateau against thresholds set before execution; report device and peak or an explicit blocker. | Long-duration cleanup and GPU measurements remain open; the bounded CPU soak is not proof of long-term release. |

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
All five current Epic success signals have scenarios above; open High risks
remain blockers to claiming the unchanged Epic contract is fully verified.

The bounded CPU resource test was subsequently run separately against another
disposable Redis Stack instance with `S11_RUN_EXTENDED_TESTS=1` and filter
`FullyQualifiedName~RepeatedTrainerCreationTrainingAndDisposalSoak`: **1
passed**. For 1,000 sequential trainer create/evaluate/train/dispose cycles,
private bytes were 471,625,728 at baseline, 755,159,040 at the sampled peak,
and 618,938,368 at the final checkpoint. These are test-only guardrails, not a
production memory limit or evidence of long-duration agent stability.

## Future Candidate

S19 — Port CleanRL PPO + LSTM to TorchSharp and evaluate it against the navigation task (`story/s19-ppo-lstm-spike`) is outside the current Initiative completion scope and requires a separately approved scope update or follow-on Initiative; it does not replace the S8-selected learner for S11. See WORK_ITEMS for dependency edges.

## Branch and Delivery

Create each story branch from `epic/e2-rl-training-and-models`. Use Quick Flow for a single well-defined build; use Full Flow when requirements or architecture must be settled first. Light/Standard plans live under `docs/stories/`; Full-depth spec folders live under `_bmad-output/spec-S<n>-<slug>/`.

E2 uses Full Flow in Automated mode, with parent
`initiative/i1-computer-vision-rl-overhaul`. The user directly authorized this
mode and the associated planning and ordinary Git operations in the combined
approval for E2 closure. This delegates decisions, not evidence: do not
archive E2 unless its applicable success signals and verification pass; do not
close I1, weaken its criteria, force-push, or treat unqualified evidence as
eligible for production rewards or termination.