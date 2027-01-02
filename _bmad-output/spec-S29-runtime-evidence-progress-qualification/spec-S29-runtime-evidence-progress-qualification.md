---
companions: [architecture.md, tickets.toml, .memlog.md, verification.md]
sources:
  - docs/WORK_ITEMS.md
  - docs/epics/E5-runtime-training-qualification.md
  - docs/stories/archive/S10-protocol-contract-test.md
  - docs/stories/archive/S22-verified-progress-rewards.md
  - docs/adr/ADR-0005-visual-policy-ram-progress-boundary.md
  - docs/adr/ADR-0006-bounded-emulator-evidence-protocol.md
  - docs/adr/ADR-0007-native-environment-sampler.md
  - docs/adr/ADR-0009-atomic-progress-reward-commits.md
---

# Spec: S29 Runtime Evidence and Progress Qualification

**Status:** Approved
**ID:** S29
**Depth:** Full
**Flow:** Full
**Mode:** Automated
**Authority:** Standing project delegation and coordinator-directed S29 scope; agent decision, not human plan review.
**Initiative:** I1
**Parent Epic:** E5
**Parent Branch:** `epic/e5-runtime-training-qualification`
**Parent commit at start:** `6a53b6fd700a8c18fb1394fe52a17154af408674`
**Canonical slug:** `S29-runtime-evidence-progress-qualification`
**App-assigned branch:** `kriswhitch-s29-runtime-qualification` (mapping and provenance in WORK_ITEMS)
**Created:** 2026-12-29

## Why

The bounded S10 and S22 contracts intentionally refuse unqualified runtime evidence; the visual learner records zero reward and never terminates on progress. Qualify an attributable real emulator-to-learner path before enabling those signals.

## Capabilities

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Admit only attributable, supported runtime evidence. | Independently attest the actual build, ROM, read map, producer and process/session identity; demonstrate safe observation and lifecycle/mutation coverage or explicit refusal, with correlated live action outcomes and fresh, continuous observations. |
| CAP-2 | Establish achievement and completion semantics from actual gameplay. | Independently witness attributed before/after real badge, `EVENT_GOT_STARTER` and post-credits transitions in isolated copies; verify all eight badge mappings and completion independently of badge count. Endpoint snapshots and fixtures do not satisfy these signals. |
| CAP-3 | Provide correct progress rewards and termination. | End-to-end tests show an unpaid baseline, one payout per newly earned achievement, correct completion termination, and no fabricated payouts or termination on repeated, stale or invalid reads. |
| CAP-4 | Preserve safety across recovery and policy boundaries. | Reset, load, reconnect and recovery cannot manufacture progress or cross logical playthroughs; untrusted, discontinuous or unsupported evidence fails closed. Actor inputs remain images and permitted own-action history only under RAM perturbation. |
| CAP-5 | Restrict enablement to qualified configurations. | Each enabled configuration has reproducible evidence for every preceding gate; incomplete or failed gates keep production progress rewards and termination disabled. |

## Constraints

- Preserve original ROMs, saves, models, replay, sessions and configurations; use isolated copies and never publish protected assets.
- Retain S10's historical reduced-scope closure and S22's atomic reward and replay contracts; neither fixtures nor short smokes qualify a production transition.
- Do not infer identity or completion from file names, endpoint values, badge count, self-reported producer IDs or unrelated State endpoints.
- Bind action results, evidence freshness, lifecycle and continuity to the same attested process and playthrough; explicitly refuse uncovered or uncertain mutation paths.
- Do not mix RAM, evidence, achievements, rewards or privileged metadata into policy observations or action selection.
- Keep unsupported configurations fail-closed; do not enable reward or termination until all gates pass for the exact configuration.

## Non-goals

- Reward-enabled checkpoint resume, owned by S30, and sustained capacity or temporal-context evaluation, owned by S31.
- Replacing the DQN algorithm, reopening S10, closing E5 or I1, or claiming complete-game mastery.

## Success Signal

An independently reviewed, reproducible isolated live qualification proves all five capabilities for each enabled configuration; otherwise the relevant gate remains failed or unverified and rewards and termination remain disabled.

## Current Qualification Boundary

All five capabilities remain open. The [verification record](verification.md#acceptance-and-lifecycle-gate-inventory-2026-12-30) maps existing code and synthetic checks to each missing live gate; the current [acceptance review](verification.md#acceptance-review--blocked-2026-12-30) is Blocked, not the required independent final acceptance. V1 action acknowledgements still establish enqueue only. Experimental v3 now correlates an unqualified action diagnostic to an explicit unsupported capture attempt and fixed read-map/frame, but returns no sample and proves no trusted action-to-sample relationship. No independently witnessed real badge, starter or post-credits transitions are available as qualifying evidence. Production progress rewards and termination remain disabled.

On 2027-01-02 the coordinator relayed the user's direction to preserve this incomplete work for integration instead of completing S29 now. The [preservation checkpoint](verification.md#preservation-checkpoint--2027-01-02) records its exact verification and outstanding gates; it does not change this plan's status or authorize production admission.

## Minimum Delivery Path and Deferred Product Direction — 2026-12-30

S29's mandatory delivery remains CAP-1 through CAP-5 without weakened success signals. The minimum target is one exact, reproducible CLI-launched configuration of the already-modified mGBA producer and its Agent consumer; a general multi-emulator UI, ROM/State/script preconfiguration workflow, and support for additional configurations are not prerequisites to qualifying that one configuration. Any configuration enabled later must independently satisfy CAP-5.

The shortest valid path is to establish a trusted producer from recoverable source, dependencies, build recipe and provenance (or a separately pinned, reviewed replacement); verify process/session, loaded image, ROM/read-map and complete lifecycle/mutation boundaries; then obtain independently witnessed real badge, starter and post-credits transitions in a safely isolated legitimate ROM copy, followed by the required payout, invalid/stale, recovery and policy-isolation evidence. The existing S29 no-Lua diagnostic build cannot substitute: its pinned hash `00FB8DF79BE91243D5CD29632604D015CD07398B10D5D6FDEEC0B689A2B31679` identifies a refusal-only host, not an eligible producer. The historical SDL/Lua pin `D2B39EF6F8B6D8990F1DA1209A629C35230417B3DCDC99F108EE7C3143753785` is not present at its recorded `runs/s10-native` path in this worktree, and the sampled lifecycle gate remains fixture-only. If these mandatory producer and live-transition prerequisites cannot be established safely, S29 remains blocked and production rewards/termination remain disabled.

The [producer-to-learner path inventory](verification.md#producer-to-learner-critical-path--2027-01-01) also identifies a required integration boundary: the existing atomic progress commit stores `ModelExperience`, while the visual learner accepts only `VisualExperienceV1` with `DisabledZero`. A qualified visual transition needs its own versioned atomic ledger/replay contract and guarded training admission; simply changing the agent's reward fields cannot satisfy CAP-3 or CAP-4.

Defer broader AI-agent orchestration and convenient UI/CLI selection or preconfiguration of ROMs, States and scripts to future scoping under the existing [E3 S23/S24 follow-on allocations](../../docs/WORK_ITEMS.md#follow-on-stories); refine whether those stories own this workflow when their plans are created. Additional diagnostic protocol variants, synthetic-fixture expansion and host hardening beyond the isolation required for the qualifying run are also future candidates, not S29 acceptance gates. This prioritization does not change the E5 hierarchy or allocate a new Story ID.

## Course Correction — New Producer Investigation (2026-12-30)

**Evidence:** The earlier architecture required recovering the historical SDL bootstrap or first reproducing an alternative before designing the action contract. The committed S23 host source and offline build recipe at Git ref `695746055ffda13c31ab370b649e97208d15ec9a` provide a distinct source starting point. The pinned mGBA `mCoreThreadRunFunction` path calls its requested function on the core thread after `runLoop` returns; this is a candidate boundary, not a verified lifecycle or observation guarantee. The native sampler still defaults to `lifecycle_unverified`; the S23 host is not an evidence producer.

**Decision:** Under Automated delegation and the coordinator's instruction, permit a separately identified S29 experimental producer and matching consumer to be designed and developed from independently reviewable inputs before its runtime qualification is complete. [ADR-0018](../../docs/adr/ADR-0018-experimental-settled-evidence-producer.md) records the approved experimental architecture. It must remain unable to authorize progress: no changes to historical v1 meanings or trusted pins, no production reward/termination enablement, and no fabricated source, build, session, action or transition evidence. The alternative of waiting exclusively for the historical bootstrap is no longer necessary; accepting unverified host identity or fixture behavior as qualification remains rejected.

**Old → new:** “Do not select exact wire fields, allocate a new ADR, change the protocol or pin a new build until an attributable producer and its lifecycle contract can be reproduced and reviewed” → “A separately reviewed experimental contract and reproducible candidate may be developed first, with a new coordinated ADR ID and symmetric negative tests; admission, trusted pins and any eligible output remain blocked until the actual build, owner boundary, mutation coverage, session provenance and transition gates are independently verified.”

This changes the sequencing and research approach, not CAP-1–CAP-5, the E5/I1 outcomes, protected-data constraints, or the requirement for independent acceptance. S23, S24 and S31 remain separate and unmodified. Respect coordinator resource-slot assignments. An experimental action diagnostic, controlled host and supervised consumer exist, but no qualified evidence producer or candidate exists.

## Open Questions

- Q1: Can the currently unsupported native lifecycle and frame-callback boundary be made complete and independently verifiable for a bounded production configuration?
- Q2: Can isolated pre-transition and post-credits gameplay be prepared and observed without modifying user-owned sessions or assets?
- Q3: Which exact runtime configuration can satisfy independent process, loaded-image, producer and read-map attestation?
- Q4: Are there external consumers of the public `ConnectionManager.Stream` property that depend on its former concrete `NetworkStream` type? Repository call sites do not establish external API compatibility.
- Q5: Can the exact pinned SDL bootstrap source and provenance be recovered, or can the identified alternative be independently built and reviewed with a trustworthy lifecycle/session boundary? Experimental development may proceed under the course correction, but admission and trusted pins cannot precede that evidence.

## Assumptions

- S10, S22 and S11 are integrated through E2/I1 into the E5 starting commit.
- The absent ignored S10 source archive and prepared build tree are not evidence of an unavailable source globally; reconstruct only from lawful, pinned, independently verified inputs and preserve existing data.
