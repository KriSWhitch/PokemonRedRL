# S12 - Vision-aware Reward Shaping

**Status:** Done
**ID:** S12
**Depth:** Standard
**Flow:** Full
**Initiative:** I1-computer-vision-rl-overhaul
**Parent Epic:** E1-vision-perception
**Parent Branch:** `epic/e1-vision-perception`
**Branch:** `story/s12-vision-aware-reward-shaping`
**Created:** 2026-10-30
**Direction approved:** 2026-10-30 - visual/history policy, RAM progress evaluation and affected planning revisions
**Revised plan approval:** Approved 2026-12-27; generic signature settings and revised verification matrix approved
**Architecture:** [ADR-0005](../../adr/ADR-0005-visual-policy-ram-progress-boundary.md) remains the system boundary; S12 component architecture approved 2026-12-27 and recorded below
**Acceptance review:** Pass - 2026-12-27

## Current Revised Plan

This section is the approved current S12 contract after the user-approved course correction. All content under Historical Plan and Research below is superseded planning/evidence, retained for provenance. Do not resume v1-v3 recognition tuning or use its World/Menu/Battle acceptance gates for this revision.

### Why and Scope

The agent should learn game concepts from images, not depend on a hand-authored Pokemon recognizer. S22 owns verified RAM progress rewards; S11 owns the visual learner, temporal memory and online loop. S12 is only an optional, learner-independent generic visual novelty component. It is not required for the first progress-reward baseline and does not claim that a changed image means useful exploration or story progress.

### Capabilities

| ID | Intent | Success Signal |
|---|---|---|
| CAP-1 | Provide bounded stable visual novelty without repeatedly paying familiar signatures. | Deterministic valid-image sequences demonstrate unpaid initial priming, a single bounded payout for stable unfamiliar B, no payout for identical frames or A-B-A revisits under the declared signature thresholds, and exact finite limits for arbitrary sequences. Semantic animation invariance is not promised. |
| CAP-2 | Handle technical observation eligibility without inferring game semantics. | Valid geometry/source and unavailable/invalid/discontinuous observations produce explicit statuses/reasons. No RAM, object/menu templates, OCR, World/Menu/Battle classifier or fallback-to-World exists. A menu image can be technically valid and may earn a first novelty credit. |
| CAP-3 | Expose an attributable optional auxiliary contract. | Versioned run/episode/decision results contain integer credits, technical status/reason and remaining budget. Disabled contributes zero without constructing/calling capture. A fake consumer proves single application without old calculator/trainer calls. |
| CAP-4 | Bound and isolate history across lifecycle changes. | Per-agent/per-run serial state, non-evicting capacity and budget hold across duplicates, stale/wrong-owner IDs, episode changes, cancellation, outages and geometry/source changes; recovery primes without payout and retains spent budget/ledger. |
| CAP-5 | Verify independently while defining future composition. | Standalone evaluator/fake consumer requires neither learner nor Redis; exact S9 binding/config/platform guards are checked. S11 can omit this component and owns any explicit scaling/composition alongside S22. |
| CAP-6 | Report what novelty measures and what it does not. | Deterministic streams expose attribution, settings/version, technical status, suppression and budget. Bounded live evidence reports capture/latency/resources and observed UI/animation behavior without claiming semantic recognition, learning improvement or game completion. |

### Constraints and Non-goals

- Keep S9 exact binding/viewport/ownership and the ordinary enabled-learning guard. No new capture path, guessed crop, game action, Lua change, native backlog or new production dependency.
- Analyze images only; RAM reward/event/metrics code belongs to S10/S22. No hand-curated game vocabulary, supported menu list or semantic Unknown/World gate. Technical invalidity is not semantic uncertainty.
- Retain bounded integer credits, non-evicting history, explicit serial request ownership and no-payout recovery. A finite budget limits exposure, not the incentive to seek UI/animation novelty. Do not promise universal exploit resistance.
- No trained encoder, network/trainer, recurrent memory, policy RAM removal, progress-event catalog, checkpoint migration or reward-weight selection in S12. Those changes belong to the revised owning stories.
- Preserve source images, frozen v1-v3 and historical reports. These are research history, not production template data or evidence that the revised session passes.
- All new test/live commands finish below five minutes. No existing replay/model/ROM/save data is reset, overwritten or migrated.

### Proposed Component Details

Reuse the useful ADR-0004 session mechanics through ADR-0005: VisualRewardSession in Vision and an early standalone Agent route before Redis/trainer construction. Host checks request eligibility before capture; session checks again on acceptance. An accepted unavailable decision consumes its ID; duplicate/stale retries do not recapture or mutate history/budget. Wrong owner is rejected and cancellation cannot partially commit a debit.

Use deterministic full-viewport dHash64 with three stable observations within three bits of a fixed candidate anchor, familiar distance at most six against every retained representative, MaxStepCredits=1, MaxRunCredits=256 and MaxSeenScenes=4096. Use no game-specific masks or active-terrain box; the old profile191x173 canonical/template pipeline is not required.

The approved signature specification samples an exact 9x8 grid at source-pixel cell centers. For sample `(x,y)`, use `sx=min(width-1, floor((2*x+1)*width/18))` and `sy=min(height-1, floor((2*y+1)*height/16))`; calculate integer luma as `(77R+150G+29B+128)>>8`. Visit rows top-to-bottom and columns left-to-right; for each adjacent pair, set bit `row*8+column` iff the left luma is strictly greater than the right luma (ties are zero). Hamming distance is the population count of XOR. Signature version is `dhash64-center-9x8-luma601-v1`.

The implementation boundary is `PokemonRedRL.Vision`: a pure signature calculator and serial session retain only signature/scalar history. `PokemonRedRL.Agent` runs `--Vision:Enabled true --vision-novelty-evaluator true` before normal host/Redis construction and reuses S9's strict binding and frame provider; the existing diagnostics and normal-learning guard remain intact. Results carry run, episode and decision attribution plus versioned technical status/reason, credits and remaining budget. No new ADR or production dependency is needed because ADR-0005 establishes the policy/reward boundary and this record owns its approved component detail.

Prime and remember the initial stable image without payout. For a stable unfamiliar image, remember before debiting once. Episode/source/geometry/capture discontinuities require a fresh unpaid baseline without clearing remembered signatures/budget; there are no semantic menu/battle discontinuities. Capacity or budget exhaustion suppresses further novelty. Results/history retain signatures/scalars only, no RGB/tensor/native ownership. S11's initial progress baseline keeps this auxiliary disabled; its optional consumer reports/scales it separately from achievements.

### Implementation Steps

- [x] Approve the revised plan, generic signature settings and affected test design; reconcile the component contract with ADR-0005.
- [x] Implement pure signature/session logic and technical eligibility in the existing Vision project; focused tests reuse Vision.Tests.
- [x] Implement disabled/fake-consumer attribution and standalone evaluator routing with S9 binding and cleanup; retain current normal-learning rejection until S11.
- [x] Run focused unit/startup checks and build the full solution.
- [x] Run the bounded live evaluator after separate authorization and provision of a valid manifest/viewport; record actual outcomes before acceptance review.

### Revised Verification Matrix (Approved)

T1-T9 identifiers are retained; the historical semantic T4 oracle and earlier matrix approval no longer apply to this revision.

| ID / Capability | Planned Check and Concrete Oracle |
|---|---|
| T1 / CAP-1 | Exact generic dHash fixtures and distances around3/6, fixed-anchor drift/collision cases; deterministic expected bits and conservative collision suppression. |
| T2 / CAP-1, CAP-4 | Initial A, stable B, A revisit, identical/unstable images and repeated cycles; exact payout/budget traces. Include UI/animation examples as observed risks, not universally zero-reward classes. |
| T3 / CAP-1, CAP-4 | Default/small capacities, unpaid baselines, long sequences, invalid limits, integer boundaries; history<=4096, total<=256 and each payout<=1 under proposed defaults, no eviction/refill. |
| T4 / CAP-2 | Valid, unavailable, invalid geometry/source and discontinuity inputs; explicit technical states, no game-context classifier/template/RAM dependency. Valid menu imagery is not rejected merely for being a menu. |
| T5 / CAP-3, CAP-5 | Disabled no-provider spies; conflicting/invalid config/manifest/platform and evaluator with unavailable store; reject before native/store work and preserve normal-learning guard. |
| T6 / CAP-3, CAP-4 | Duplicate/stale/wrong-owner requests, consumed unavailable ID and cancellation; no recapture on duplicate, no mutation or partial debit. |
| T7 / CAP-4 | Episode, outage, source/geometry changes and independent scopes; retained ledger/budget, unpaid re-priming, monotonic run decisions and balanced disposal. |
| T8 / CAP-3, CAP-5, CAP-6 | Fake-consumer attribution, result versions and duplicate application; optional novelty is separate from progress reward and cannot be reported as a badge/completion. |
| T9 / CAP-4, CAP-6 | Ownership/disposal tests pass in the focused suite. Run the authorized4Hz/60s live evaluator under external<5min deadline when a valid manifest/viewport and separate live-run authorization are available; report requested/completed samples, failures, latency/resources and missing scenarios without claiming learning quality. |

### Execution Evidence and Acceptance Review

**Verdict: Pass.** The required acceptance review found no BLOCKER, HIGH, MEDIUM, or LOW findings.

- T1-T8: `dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore` passed 47/47 tests, including signature, limits, lifecycle, cancellation, fake-consumer, configuration, and Redis-free startup coverage.
- Full solution: `dotnet build src/PokemonRedRL.sln --no-restore` succeeded with 0 errors. Existing MessagePack NU1902 and System.Drawing.Common NU1510 warnings remain outside this change.
- T9 live run: 60.006 seconds at 4 Hz; 240 requested and completed, 0 failed, 0 missed deadlines; P50 7 ms and final P95 10 ms (maximum reported P95 11 ms). Across 49 interval reports, private bytes ranged from 11,784,192 to 18,173,952 and ended at 14,905,344; CPU peaked at 0.52% and GDI handles remained 0.
- Novelty output: 1 retained scene, 0 credits spent; 160 Unstable, 1 Priming, and 79 Familiar observations. No screenshots were saved and no gameplay input or scene transition was induced, so the run validates capture/evaluator operation but does not label particular UI/animation transitions or establish novelty quality, learning improvement, or game completion.

### Risks and Acceptance Gate

UI/animation/camera changes can consume novelty budget; collisions can suppress distinct views; no semantic mask or guarantee is offered. The live check is bounded evidence, not proof of freshness or long-term leak freedom. Keep the component optional and disabled for the initial progress-reward baseline.

CAP-1..6 have explicit signals and mapped checks above. The revised plan was approved, implementation and required verification passed, and acceptance review is complete. S12 remains on its existing branch; priority moves to S10 -> S22 -> S11 -> S13 through their proper workflow branches. Do not stash/switch/commit automatically.

## Historical Plan and Research (Superseded)

Everything below preserves the earlier approved plan, its old verification checklist and v1-v3 experiments. It is not the active scope, approval gate, execution checklist or next action. Historical approval does not reactivate the retired semantic detector requirements.

## Why (Historical)

The overhaul is a redesign, not a compatibility extension of the current learner and reward calculator. E1 requires visual novelty and menu/battle cues without depending on S11's network or learner. S9 supplies validated RGB frames. S12 defines a new, independently testable visual-reward contract that the redesigned training pipeline can consume.

## Design Authority

On 2026-10-30 the user clarified that existing training, rewards, and related behavior are substantially obsolete and are being rebuilt. Existing source describes historical behavior and integration hazards; it is not the acceptance oracle. Do not preserve old formulas, scales, interfaces, the current memory policy, or incidental implementation choices merely for compatibility.

This direction replaces the draft's proposed legacy-calculator wrapper and legacy training mode. It does not expand S12 into implementing all of S11 or authorize deleting saved data. Previously accepted ADRs must be explicitly reconciled with the redesign during architecture; do not silently rewrite their history or treat an obsolete compatibility requirement as binding without that review.

## What

### Capabilities

| ID | Intent | Success Signal |
|---|---|---|
| CAP-1 | Recognize meaningful visual novelty without paying repeatedly for familiar scenes. | A stable new eligible scene can receive one bonus; identical frames, supported animation/noise variants, and A-B-A revisits receive no additional bonus. All bonuses are finite and nonnegative; per-step and per-run limits hold for arbitrary input sequences. |
| CAP-2 | Distinguish supported world, menu, and battle contexts conservatively. | A versioned, manually labelled fixture catalog covers overworld, an explicitly supported menu, wild/trainer battle, and unsupported/transition images. Supported cases pass the approved detector contract; ambiguous or unsupported cases return Unknown. Menu, Battle, and Unknown produce zero novelty bonus, not a second battle-win reward. |
| CAP-3 | Expose visual reward through an explicit contract for the redesigned reward pipeline. | Approved fixtures produce the specified component value, context, reason, and lifecycle outcome without invoking the old calculator. Disabling the visual component produces zero visual contribution and no frame-provider construction/call. Composition and duplicate-decision tests use the new contract, not old reward values or interfaces. |
| CAP-4 | Keep visual reward history bounded and isolated across agents and lifecycle changes. | Two scoped consumers cannot affect one another. Episode reset, capture failure/recovery, cancellation, stale/out-of-order observations, and source/geometry changes cannot manufacture a novelty payout or replenish the run budget. The history never exceeds its configured capacity and exhaustion fails closed. |
| CAP-5 | Validate visual reward independently of any learner while defining its future integration boundary. | A standalone evaluator and fake consumer exercise the production contract without the current DQN, future S11 model, or Redis. Exact slot binding, unsupported-platform handling, configuration rejection, and disabled no-capture behavior are tested. The documented observation/decision/reset/disposal contract is sufficient for a future consumer to integrate without accessing visual implementation state. |
| CAP-6 | Make reward decisions and verification evidence attributable. | A deterministic harness reports visual contribution, context, suppression reason, decision identity, and remaining budget. Automated fixtures and a bounded live check identify exercised detector support and limitations; no old-model parity, learning-quality claim, or unexecuted live scenario is reported as a pass. |

### Constraints

- The new visual component must be optional: disabled means zero visual contribution and no native capture. That requirement does not freeze the old calculator, its normalization, the current state vector, or the old learner.
- S9 currently rejects enabled normal learning until S11. Do not add a legacy-learning exception merely to demonstrate S12. Validate the new contract in a standalone evaluator; architecture must explicitly resolve any changed configuration or ADR guarantees before implementation.
- Reuse manifest index/host/port/PID/HWND validation, the manually verified physical game viewport, and S9 capture cleanup. No title matching, guessed crop, Lua command, or capture backlog.
- Sample at most once after the action/state update for a reward decision. Screen and RAM reads are not atomic; document that limitation rather than asserting exact emulator-frame synchronization or freshness from nonuniform pixels.
- Use per-agent, per-run history and budget. Episode reset clears temporal comparison state, not the novelty ledger or already-spent budget. Rebinding/recovery must not flush the ledger to create fresh reward.
- Keep novelty storage finite. Do not evict paid scenes and subsequently reward them again; when capacity is exhausted, suppress further novelty until a new explicit run.
- Visual state cues must be supported by image evidence. RAM may cross-check labels but must not be presented as a visual classifier; never silently drop menu/battle coverage because fixtures are missing.
- Keep image analysis and visual history independent of the trainer. Define ownership and the new reward contract around the intended architecture, not around IRewardCalculatorService or ExplorationAgent's current signature; do not introduce circular project dependencies.
- No new production package or learned encoder is proposed. Reuse the existing test infrastructure and available imaging dependencies. S12 does not implement a replay, parameter server, or learner; their future contracts are not frozen to today's formats.
- The evaluator must not read, overwrite, reset, or migrate existing replay/model data. Future learning integration must distinguish incompatible reward versions and isolate experiments; that is an explicit handoff requirement, not a requirement to retrofit every old Redis consumer in S12.
- All new tests/live checks must finish within five minutes each. S9's accepted waivers and historical soak are not S12 test results or permission to skip its verification.

### Non-goals

- CNN/fusion, S11 trainer work, learned visual embeddings, replaying frames, RL algorithm changes, or a claim that shaping improves completion rate.
- General OCR, universal menu recognition, automatic menu navigation, WPF redesign, Lua/protocol changes, or automated emulator launch.
- Recreating old money/badge/battle formulas, compatibility wrappers, an old-learner reward-only training mode, or incidental cleanup of obsolete Redis/trainer code and the deferred MessagePack advisory.

### Success Signal

The approved fixture catalog and lifecycle sequences demonstrate CAP-1 through CAP-6. A standalone evaluator and fake consumer produce the specified bounded visual result through the new production contract without depending on a learner or datastore; disabling the component produces zero contribution without capture. Solution build and focused tests pass. Any missing required labels or live evidence is explicitly resolved at review rather than assumed successful.

## Approved Planning Decisions

1. Use a deterministic perceptual hash and verified dynamic-region handling, not a learned embedding. Architecture specifies the exact hash, thresholds, stability rule, detector masks, supported image layouts, and fixture expectations before build.
2. Make the visual novelty component nonnegative and bounded, without constraining the future overall reward function to positive-only values. Architecture must define explicit reward units and finite MaxStepBonus/MaxRunBonus settings against the new objectives, not the old calculator's scale. Propose MaxSeenScenes=4096 as a bounded-history starting point. Tests use explicit approved settings; invalid/nonfinite values fail configuration and rounding cannot overspend the budget.
3. Use a no-payout initial/recovery baseline and require stable eligible observations before paying a new scene. Preserve the seen ledger and remaining budget across episode resets, outages, and source changes within a run. Every paid signature remains protected from repayment.
4. Treat supported Menu/Battle contexts as reward-suppression signals and diagnostics, not extra progress bonuses. Unknown is explicit and also suppresses novelty; recognition coverage must be measured, including distinct overworld scenes, not inferred from synthetic tests alone.
5. Provide standalone visual-reward evaluation using one explicit slot/manifest/viewport on an interactive Windows host, without constructing a learner or Redis clients. Pure scoring and fake-consumer checks remain platform independent. Architecture defines the evaluator invocation and reconciles the flag/ownership contract with ADR-0003; no legacy-training mode is required.

## How

### Architecture Notes

The user approved [ADR-0004](../../adr/ADR-0004-visual-reward-contract.md) and its record on 2026-10-30. It is the authoritative component/contract decision; it complements rather than supersedes the representation/capture ADRs. Dated scope clarifications in ADR-0001 and ADR-0003 distinguish historical legacy parity from the new component's acceptance criteria.

Accepted flow: validated S9 RGB observation -> evidence-backed context profile -> scoped VisualRewardSession in Vision -> versioned result -> standalone Agent evaluator or fake consumer. Agent routes evaluation before Redis/learner initialization; no legacy calculator wrapper or old-policy training mode is introduced. A future training consumer owns deliberate conversion/composition and reward-version/store isolation.

The result attributes RunId/EpisodeId/DecisionId, contract/profile settings version, context, integer Credits, suppression reason, and remaining budget. A repeated/stale decision issues zero new credits without capture/reprocessing; wrong-owner input cannot mutate the session. Decision IDs remain run-scoped across episode resets.

Accepted starting settings: a deterministic 64-bit dHash over the reviewed profile region; three stable observations within three bits of a fixed candidate anchor; familiar distance at most six bits; MaxStepCredits=1, MaxRunCredits=256, MaxSeenScenes=4096. The bounded non-evicting ledger remembers initial/recovery baselines as well as paid scenes. Episode reset, capture loss, Menu/Battle/Unknown, and source/geometry changes require fresh no-payout priming without clearing history or budget. Credits are new component units, not the old reward scale.

Recognition profile cues, exact luminance/sampling/masks, golden/held-out fixtures, and measured threshold support remain an explicit input/review gate before detector implementation. The risk-based verification matrix below was approved on 2026-10-30; approval is not execution evidence. Existing checklists are not evidence that the remaining gates have passed. Native cleanup follows S9; results/history retain no RGB, tensor, or native resource ownership.

### Steps

- [ ] 1. Approve architecture and risk-based verification before build.
  - **Files:** this plan; an allocated ADR under docs/adr; ADR-0003 if its mode guard is amended; configured ADR registry/map entries.
  - **What:** settle the new reward contract and units, hash/masking/stability rules, supported cue catalog, decision identity, history/budget lifecycle, module ownership, and evaluator configuration. Identify accepted ADR compatibility requirements that conflict with the user's redesign direction and explicitly amend/supersede them through the architecture workflow. Document future integration/data-versioning requirements without implementing the old trainer.
  - **Verify:** each capability maps to a concrete test; no old/new learner dependency, unapproved production package, or ambiguous enabled configuration. Missing fixture/label evidence is a blocking input, not a fallback to guessed semantics.
- [ ] 2. Implement bounded visual observation and novelty scoring.
  - **Files:** new visual reward contract/service beside existing services in src/PokemonRedRL.Vision; focused cases in src/PokemonRedRL.Vision.Tests/VisualRewardTests.cs.
  - **What:** deterministic signature calculation, comparison/stability policy, first-sample priming, retained novelty ledger, finite bonus/budget arithmetic, exhaustion behavior, reset/recovery, and scoped isolation.
  - **Verify:** exact repeat, A-B-A, supported animation variants, rapid changes, long unique sequences, full capacity, invalid settings, cancellation, and nonfinite/rounding boundary cases; memory remains bounded without an eviction payout loophole.
- [ ] 3. Implement and verify the supported visual state cues.
  - **Files:** detector and compact fixture definitions in src/PokemonRedRL.Vision; src/PokemonRedRL.Vision.Tests/VisualStateTests.cs and its versioned fixture data if required.
  - **What:** add only the approved evidence-backed menu/battle/world support and an explicit Unknown result. Preserve raw diagnostic captures locally; commit only minimal reviewed regression data, not ROM/save/runtime artifacts.
  - **Verify:** manually labelled supported and held-out examples, multiple overworld scenes, wild/trainer battle, menu open/close, transition/unsupported images, and expected palette/scale variations. False or ambiguous recognition must not issue a novelty bonus.
- [ ] 4. Define and test the redesigned consumer boundary.
  - **Files:** new reward result/consumer contract in the owning project selected by architecture; src/PokemonRedRL.Vision.Tests/RewardCompositionTests.cs. No legacy-calculator wrapper is prescribed.
  - **What:** expose component values and attribution using the new contract, implement duplicate-decision protection and disabled zero-contribution semantics, and exercise consumption with a fake consumer independent of DQN/Redis. Specify future composition and reward-version boundaries for S11 or its approved follow-up.
  - **Verify:** expected results derive from the approved new contract and fixtures; no call into the old reward calculator/trainer; disabled provider is never constructed/called; repeats, retry, reset, and temporary capture loss cannot double-pay or misattribute a result.
- [ ] 5. Wire explicit startup/configuration and bounded diagnostics.
  - **Files:** evaluator entry point and scoped registration selected by architecture, potentially AgentRuntimeConfiguration.cs, Program.cs, appsettings.json, and VisionDiagnostics.cs under src/PokemonRedRL.Agent; configuration/startup tests in the existing test project.
  - **What:** implement standalone evaluation, S9 binding reuse, scoped lifetimes, fail-closed platform/config checks, and explicit component telemetry. Keep this route independent of learner initialization and datastore availability; do not retrofit a mode into the obsolete training loop solely for compatibility.
  - **Verify:** configuration matrix, invalid manifests/viewport/slot, unsupported-platform rejection before native work, disabled no-capture behavior, and evaluator success with an intentionally unavailable store. No hidden fallback to another window or training mode.
- [ ] 6. Verify acceptance and document the supported boundary.
  - **Files:** this plan, docs/PROJECT_SPEC.md, docs/PROJECT_OVERVIEW.md, docs/CODEBASE_MAP.md, affected invocation documentation.
  - **What:** record automated evidence, labelled cue coverage, a bounded live evaluator sequence, requested versus completed samples, latency, managed/native resource observations, and limitations. Record the future integration boundary; do not use old training data or run the old learner to satisfy S12 acceptance.
  - **Verify:** required capability checks pass or receive an explicit review disposition. No test exceeds five minutes, and no absence of resource growth in a short check is called a long soak.

### Dependencies

- S2 and S9 are Done; S9 is merged into E1 at b43f7b3. S12 does not require S11.
- Production packages: none proposed. Hash/cue code must use the standard library or already approved dependencies.
- Persistence/protocol: S12 evaluation requires no datastore and does not migrate old replay/model data. Future storage/composition must adopt the approved new reward contract rather than assuming old payload compatibility.
- Configuration: standalone evaluator selection and validated reward limits are proposed additions. The visual component is optional; no ControlPanel UI change or old-learner training mode is required.

## Risks and Edge Cases

| Risk | Mitigation |
|---|---|
| Animations, camera movement, noise, or repeated menu entry farm reward | Approved masks/stability and all-seen novelty comparison, no bonus for non-world/Unknown, hard run budget, adversarial sequence tests. Novelty is not proof of game progress. |
| A hash collision suppresses real novelty | Prefer a conservative missed bonus to an unbounded payout; retain a collision/threshold fixture and document the limitation. |
| Source reset, new episode, or an outage clears anti-farming state | Prime temporal state without a payout; retain ledger/budget until a new explicit run; test cross-episode and recovery sequences. |
| Scene recognition lacks representative evidence | Require labelled and held-out real captures; block or correct course rather than claiming generic recognition from synthetic fixtures. |
| Old replay/model state is mistaken for compatible training evidence | Keep evaluation datastore-free; document reward-version/isolation requirements for future integration and never silently reuse, migrate, or delete old data. |
| PrintWindow returns cached pixels or capture is not synchronized to RAM | Do not claim freshness; repeats earn zero, reject invalid ordering/identity, expose capture limitations in diagnostics. |
| Obsolete implementation accidentally becomes the new specification | Derive expected results from approved objectives and fixtures, not old formulas/APIs; test the new contract independently from Redis/trainer construction. |

## Verification

**Approved:** 2026-10-30 - T1-T9 strategy and recording in this plan only. No application/test implementation, package change, or test execution is authorized by this approval. Reuse the existing xUnit project when build is separately authorized.

### Risk-Based Matrix

Risk notation is impact / likelihood -> priority: H = High, M = Medium. Each row describes planned evidence, not a passed check. Expected values come from ADR-0004 and the reviewed profile/fixtures, never the old reward calculator or learner.

| ID / Requirement | Risk: failure, impact / likelihood -> priority | Scenario | Evidence | Boundary | Oracle | Setup |
|---|---|---|---|---|---|---|
| T1 / CAP-1 | Unstable signatures or drifting anchors manufacture novelty; H / M -> High | Golden dHash outputs; distances immediately below/at/above 3 and 6; gradual drift; collision case. | Deterministic unit assertions and signature/distance results. | Pure signature and candidate/familiarity comparison. | Exact approved 64-bit signatures; three stable observations use the fixed candidate anchor; familiarity checks every remembered representative. A collision suppresses rather than creates novelty. | Synthetic images plus reviewed golden captures; freeze luminance, sampling, ties, masks, and profile version before implementation. No capture service. |
| T2 / CAP-1, CAP-4 | Repeats, revisits, or animation farm reward; H / H -> High | Initial A, stable unfamiliar B, return to A, identical frames, supported animation/noise, and short-lived changes. | Session unit tests with expected payout traces. | Temporal stability and retained novelty ledger. | Initial A pays zero; eligible stable B pays once; A revisit, repeats, and unstable candidates pay zero. Reviewed animation/noise variants cannot earn additional credits. | Explicit decision sequences and approved variants; independent fresh run per case; record expected credits and remaining budget. |
| T3 / CAP-1, CAP-4 | Capacity, arithmetic, or configuration bypasses bounds; H / M -> High | Exhaust budget and history, including unpaid baselines; long unique sequences; invalid limits/settings and arithmetic boundaries. | Deterministic boundary and sequence tests. | Configuration, integer credit arithmetic, and storage. | With approved defaults each payout is 0..1, total <=256, history <=4096; no eviction, wraparound, or refill. Exhaustion fails closed; invalid/nonfinite configuration is rejected before use. | Approved fixed run settings; parameterized valid limits for small boundary cases and default-limit cases; no Redis/native resources. |
| T4 / CAP-2 | Menu, battle, or unsupported pixels are accepted as World; H / H -> High | Distinct overworld scenes, supported menu open/close, wild/trainer battle, transitions, conflicting cues, and supported palette/scale variations. | Golden assertions and a held-out labelled confusion matrix with fixture IDs. | Visual context detector and supported profile. | Match approved supported labels; conflicting/unsupported evidence yields Unknown. Menu/Battle/Unknown produce zero novelty; World requires positive visual evidence. | Versioned manually reviewed real captures; separate golden and held-out sets. Freeze profile before held-out evaluation; do not tune on held-out data or substitute RAM labels for image recognition. |
| T5 / CAP-3, CAP-5 | Hidden capture, datastore, or legacy-learning dependencies; H / M -> High | Disabled component; conflicting modes; invalid manifest/slot/viewport/platform; evaluator with unavailable Redis; ordinary enabled-learning rejection. | DI factory/call spies plus bounded subprocess startup tests, exit codes, and logs. | Agent configuration, evaluator routing, native/platform and service-construction boundaries. | Disabled returns zero with no provider construction/call. Invalid setup fails before native/Redis/trainer work; evaluator does not construct/use learner or datastore. Exact binding and the ordinary-learning guard remain. | Existing test infrastructure, fake factories, invalid configurations and unavailable store endpoint; owned child-process cleanup. Actual platform runs are required for platform-specific claims; unavailable platforms are not marked passed. |
| T6 / CAP-3, CAP-4 | Retry, wrong ownership, or cancellation pays/mutates twice; H / M -> High | Duplicate/stale/out-of-order IDs, wrong RunId or retired EpisodeId, same-ID retry after unavailable capture, and cancellation around processing/commit. | Session/evaluator tests comparing credits, ledger, budget, identity, and capture call counts. | Serial request eligibility, capture invocation, and atomic session mutation. | Duplicate/stale gives zero new credits without recapture/reprocessing or ledger/budget mutation. Wrong owner is rejected without mutation. Accepted unavailable decisions consume their ID; cancellation cannot partially debit credits. | Fake capture and deterministic cancellation points; explicit run/episode transitions; no real native call needed. |
| T7 / CAP-4 | Reset/rebinding launders history or leaks across agents; H / H -> High | Next episode, capture loss/recovery, Menu/Battle/Unknown, source/geometry change, and two independent scoped consumers. | Lifecycle unit tests with exact state/result traces and scope isolation assertions. | Per-agent/per-run session ownership and recovery. | Fresh no-payout priming after discontinuities; retain all remembered baselines/paid scenes and spent budget. Decision IDs do not restart with episodes; one scope cannot affect another. Only an explicit new run starts a new ledger/budget. | Fake source identities/geometry and captures; independent DI scopes and explicit disposal; no emulator reset or saved-data changes. |
| T8 / CAP-6 | Results are misattributed or applied incompatibly; H / M -> High | Fake consumer receives normal/suppressed results, repeats, and changed contract/profile versions. | Contract/consumer assertions and expected machine-readable result streams. | Production result boundary and future-consumer handoff, not old replay payloads. | Run/Episode/Decision attribution, contract/profile settings identity, context, reason, credits, and remaining budget are present and correct. Fake consumer prevents duplicate application and detects incompatible versions; no old calculator/trainer calls. | Approved contract examples and fake consumer only. Document future conversion/weighting and reward-version/store isolation without retrofitting Redis or S11. |
| T9 / CAP-4, CAP-6 | Resource leaks or misleading live evidence hide failures; H / M -> High | Repeated lifecycle/disposal plus interactive Windows evaluation at 4 Hz for 60 seconds with reviewed scene transitions and failure/recovery where exercised. | Ownership/disposal tests and live result/metrics logs with before/after resource samples. | Managed/native ownership, evaluator process, real capture, and reporting. | No retained RGB/tensor/native ownership in history/results; bounded ledger and balanced owned-resource cleanup. Report requested/completed samples, failures, context/reasons, latency and resource trends after warmup. Missing scenes and unsupported freshness/long-soak claims are not passes. | Reviewed profile, valid absolute manifest and exact slot/host/port/PID/HWND/viewport. User operates emulator scenes; agent runs evaluator/metrics after build authorization. Use a fresh run, external deadline under five minutes, and cleanup of only the owned evaluator/resources. |

### Inputs, Ownership, and Execution Limits

- The user is the named operator for manually attached mGBA, viewport confirmation, scene transitions, and approval of scene labels. The coding agent prepares the minimal versioned catalog, automation, and evidence after separate build authorization. No automated game actions, emulator launch, ROM/save edits, or datastore access are part of this strategy.
- The reviewed support profile and real golden/held-out catalog are missing inputs, not assumed coverage. They must identify layouts, regions/masks, cues, exact signature rules, fixture IDs/labels, and supported variations. Missing required menu or wild/trainer battle evidence blocks the relevant detector acceptance; do not silently reduce support or guess thresholds.
- Every test/live command must complete within five minutes; use focused filters and bounded subprocess lifetimes. The live starting check is 4 Hz for 60 seconds, not a repeat of S9's historical soak. Capture is synchronous: cancellation is only observed between native calls. An external process deadline may terminate the owned evaluator; it is not a hard in-call PrintWindow timeout guarantee and must not terminate mGBA.
- Resource evidence combines exact fake-backend ownership/disposal assertions with measured live managed/native trends. A short stable series is not proof of long-term leak freedom. Cached pixels and non-atomic screen/RAM observations remain limitations; nonuniform pixels do not establish freshness.
- Review records each case as passed, failed, blocked, or not run with an evidence reference. A blocked platform/scene/resource check needs an explicit user review disposition; no S9 waiver is inherited. No claim about improved learning quality is supported by this matrix.

### Coverage and Remaining Gates

| Capability | Planned cases |
|---|---|
| CAP-1 | T1, T2, T3 |
| CAP-2 | T4; suppression/lifecycle checks in T2, T7 |
| CAP-3 | T5, T6 |
| CAP-4 | T2, T3, T6, T7, T9 |
| CAP-5 | T5; independent consumer boundary in T8 |
| CAP-6 | T8, T9; labelled evidence in T4 |

All six acceptance signals and all listed High risks have planned evidence; none is declared verified by this design approval. Profile/fixture review and interactive Windows prerequisites remain open. The user must approve the supported profile and separately authorize build before implementation. Missing execution evidence is resolved in the required acceptance review, not by changing registry status here.

### Profile Input Review (2026-10-30)

Read-only inspection of existing S9 artifacts identified the following candidate evidence. These are preliminary visual observations, not an approved fixture catalog, detector profile, or executed T4 result. Paths under runs are local ignored artifacts; retain originals, and do not make automated tests depend on their availability.

| Existing artifact | Observed content | Permitted use and limitation |
|---|---|---|
| [S9 game-only image](../../../../runs/s9-live/captures/20261030-143420/game-4hz.png) | A character in an interior room. | Candidate World example after operator label confirmation; one image does not establish positive World cues or animation stability. |
| [S9 full-client image](../../../../runs/s9-live/captures/20261030-143420/full-client.png) | The same room plus mGBA menu and decorative border. | Helps verify viewport exclusion; emulator UI/border must never become game-context evidence. |
| [Three-window overview](../../../../runs/s9-live/captures/20261030-152108/three-windows.png) | Three views of the same room with different positions/visible areas. | Candidate scene variation, not evidence from distinct locations. The montage is not a game-only fixture. |
| [Ten-window overview](../../../../runs/s9-live/captures/20261030-153229/ten-windows.png) | Room views, title-screen animation, and a largely uniform transition image. | Title/transition images are candidate Unknown negatives after review. The montage is not a game-only fixture and does not establish menu or battle support. |

The inspected artifacts do not supply a reviewed in-game menu, wild-battle, or trainer-battle example. Distinct supported World locations, repeated animation observations, operator-confirmed labels, and independent held-out examples are also outstanding. The old manifest is historical provenance, not a current valid process/window binding.

To resume, the user supplies a labelled image directory or manually prepares these scenes in mGBA. Existing capture tooling may collect snapshots without learner/Redis initialization or game actions, but its full-client outputs still require an explicitly verified game viewport. Do not run its lifecycle/resize mode merely to collect fixtures. Assign provenance and reviewed labels, separate golden and held-out captures before tuning, then propose exact layout/cues/masks/signature rules for approval. Do not silently crop montages, infer labels from RAM, or invent thresholds to bypass this input gate.

No new captures, game actions, source/test implementation, or data modifications were performed during this input review. The profile remains unapproved; this record does not change S12 status/dependencies or authorize build. Required manual scene preparation is unavailable at this checkpoint, so the input gate cannot honestly be closed autonomously.

### Follow-Up Fixture Collection (2026-10-30)

After the initial input review, the user requested agent-controlled exploration of their manually opened mGBA and started the Lua socket server at 127.0.0.1:12345. This authorizes a separate fixture-collection procedure through existing button commands, not reward implementation, training, or execution of the T1-T9 acceptance matrix. For this collection only, agent-issued Lua buttons replace the earlier manual scene-preparation procedure; the approved production evaluator still issues no game actions. Labels, detector support, and exact profile rules remain subject to review.

Current collection artifacts are local and ignored:

- [Representative golden-candidate review sheet](../../../../runs/s12-fixtures/20261030-165037/review-sheet.png): 15 selected images, no held-out images included.
- [Collection catalog](../../../../runs/s12-fixtures/20261030-165037/collection.json): 69 images, proposed labels, partitions, SHA256, raw capture manifests, viewport, and separate RAM observations.
- [Integrity and hold-out audit](../../../../runs/s12-fixtures/20261030-165037/integrity.json): verified file integrity, duplicate quarantine, final state, and limitations.
- [Button history](../../../../runs/s12-fixtures/20261030-165037/actions.json): 254 acknowledged button commands, separate from read-only ping/get_state commands.
- [Fresh binding manifest](../../../../runs/s12-fixtures/20261030-165037/manifest.json): collection-time PID 139728, game HWND 7474676, index 0, host 127.0.0.1, port 12345. The listener owner was checked against that PID. Do not reuse these identities after the process/window changes.

All 69 game-only PNGs are 191x173 with individually verified SHA256 and preserved raw manifests. Each probe capture checked process start identity, client 340x290, 96 DPI, and non-minimized state before accepting the visually reviewed viewport 74,69,191,173. There are 53 distinct file hashes; repeated observations are intentional stability inputs, not 69 distinct scenes. Proposed counts are World=23, Menu=6, Battle=25, Unknown=15. Every label remains NeedsOperatorReview.

Captured content includes the bedroom, ground floor, Pallet Town, Oak's laboratory, Route 1, Start/party menus, dialogue/starter-information screens, one trainer encounter with Gary/Charmander, and one wild Rattata encounter. Battle material includes intro, command, move-selection, and changed-HP/text states. The initial trainer battle ended normally; the wild encounter ended through Run. No game reset, load-state, manual save command, emulator termination, learner, Redis, or training-store access was used.

The initial split contains 62 golden candidates and seven held-out candidates. Two held-out files are byte-identical to golden files: heldout-trainer-late-02 matches trainer-progress-05, and heldout-wild-turn-01 matches wild-progress-01. The audit quarantines both as QuarantinedGoldenPixelDuplicate without deleting/reassigning originals. The other five are still only candidates: temporal separation in one session, near-duplicate risk, and one encounter of each type do not demonstrate independent generalization. No hash/cue/profile tuning was performed, and no held-out accuracy is claimed.

Observed legacy Lua limitations reinforce visual label authority: party HP/level/stat fields were implausible, and in_trainer_battle remained true in the visually confirmed wild encounter after the trainer battle. The party screen showed 19/19 HP before the wild encounter; RAM did not establish that fact. Preserve RAM observations as non-atomic diagnostics, not classifier truth. Fixing those old readers is outside this collection.

Before the first button, the on-disk pokemon_red.sav and ss1/ss2/ss3 files were copied to before-* files in the collection directory and SHA256-verified. These copies preserve the disk files, not a new checkpoint of emulator RAM. Because mGBA holds the sav open, verification required read-only FileStream access with FileShare.ReadWrite. At completion the sav differed from its before-copy; retain both rather than silently reverting progress. The worktree also contains a changed nointro.sqlite3, which was left untouched. No runtime change is implicitly approved for staging/commit by this collection.

The TCP connection closed with BYE. mGBA remains open outside battle on Route 1, map 12 at x=7,y=28. No reward/recognition source or tests were implemented. This collection is not the 4 Hz/60-second evaluator acceptance check, a performance soak, or a passing T4/T9 result. Next: review candidate labels/support and obtain any additional independent fixtures, approve exact profile rules and golden expectations, then separately authorize build. S12 status/dependencies and unchecked execution gates remain unchanged.

### Recognition Profile Proposal (2026-10-30)

**Status:** Proposed, not ready for approval/build - the post-freeze probe below exposed World coverage misses. Assistant-reviewed evidence and exact candidate settings are retained for diagnosis; user approval of the revised direction and separate build authorization remain required. Profile version: pokemon-red-sgb-191x173-v1-proposed. This is not an accepted ADR amendment, a production detector, or an acceptance-test result.

The [reproducible profile proposal](../../../../runs/s12-fixtures/20261030-165037/profile-proposal-v1.json) records source-image and canonical-luminance hashes, 10 World and 19 UI template bit vectors, source rectangles, all 62 proposed golden expectations/signatures, decision ordering, and limitations. It is an ignored review artifact, not a portable committed fixture bundle. Preserve the original collection catalog and held-out partitions unchanged; prepare the minimal versioned regression data only in the separately authorized build.

#### Label Review

All 48 distinct golden images representing 62 IDs were visually reviewed on [page 1](../../../../runs/s12-fixtures/20261030-165037/label-review-01.png), [page 2](../../../../runs/s12-fixtures/20261030-165037/label-review-02.png), [page 3](../../../../runs/s12-fixtures/20261030-165037/label-review-03.png), and [page 4](../../../../runs/s12-fixtures/20261030-165037/label-review-04.png). Two corrections are proposed, not silently applied to the source catalog:

| Fixture | Original candidate | Proposed | Visual reason |
|---|---|---|---|
| oak-intro-03 | Unknown | World | Tile-map view without a dialogue overlay. Automatic follow movement is not distinguishable as another visual context from this one image. World must not claim free input/control or actual progress. |
| wild-run-result-01 | Unknown | Battle | The battle HUD is still visible while Got away safely awaits acknowledgement; the later map transition has not happened yet. |

The proposed golden-only counts become World=22, Menu=4, Battle=23, Unknown=13. These are assistant-reviewed labels awaiting the user's approval, not OperatorApproved labels and not revised counts for the original 69-image catalog.

#### Exact Candidate Rules

- **Domain:** the observed English Pokemon Red US/Europe SGB layout and exact 191x173 game-only input. FireRed, arbitrary dimensions/palettes/menus, universal OCR, action controllability, and semantic progress are not supported claims. Capture still requires current verified S9 identity/viewport; do not bake the collection's PID/HWND into the profile.
- **Canonical image:** 160x144. Sample source coordinates with integer floor((2*x+1)*191/(2*160)) and floor((2*y+1)*173/(2*144)). Luminance is (77*R+150*G+29*B+128)>>8. This does not change S9's policy-tensor pipeline or use its normalized F=2 tensor.
- **Patch encoding:** compute local minimum/maximum luminance; reject contrast below 16. A pixel is ink iff 2*Y<=minY+maxY. Encode row-major, index zero in the least-significant bit of the first uint64; unused high bits are zero. No learned features, text-value comparison, or RAM label is used.
- **Positive World evidence:** two nonoverlapping 16x16 patch matches of one approved family, each at Hamming distance <=20/256 from its template. Search all integer x=0..144, y=0..128 in the canonical image. Families are bedroom floor/TV, ground-floor floor/TV, laboratory floor/bookshelf, Pallet fence/roof, and Route 1 grass/bush. Source coordinates and exact bits are in the proposal. This supports observed asset families, not every unseen location by default.
- **Static UI evidence:** exact normalized-bit matching (distance zero) at the recorded rectangles. Start requires four menu-frame corners. Party requires the lower prompt-frame corners plus the party HP header. Battle HUD requires enemy HP and player HP; the latter searches x=80,y=56..80 with size16x8. Battle intro requires two player-back patches plus the party-indicator edge. Battle move selection requires enemy HP, TYPE/ header, and the four move-list frame corners. Names, HP numbers, move/type values, cursor position, and message content are not intended anchors.
- **Context ordering:** simultaneous Menu and Battle evidence -> Unknown; otherwise Battle(HUD/intro/moves), then Menu(Start/party), then a dialogue frame -> Unknown, then positive World, otherwise Unknown. World texture behind an overlay never overrides its suppression. Unsupported input/profile geometry must not be silently rescaled into apparent support.
- **Novelty signature:** full canonical World region (0,0,160,144), with an empty mask list. Reduce to 9x8 cells: column interval [floor(c*160/9),floor((c+1)*160/9)), row interval [r*18,(r+1)*18). Each sample is floor(sum(Y)/pixelCount). Bit r*8+c is one iff the left sample exceeds the right; ties are zero. Proposed reduced-grid oracles: flat/ascending=0000000000000000, descending=FFFFFFFFFFFFFFFF, alternating high at even row+column=AA55AA55AA55AA55. No unreviewed NPC/player mask is invented.
- **Unchanged ADR defaults:** three stable observations within three bits of a fixed candidate anchor, familiar distance <=6 against every representative, step credits1/run credits256/history4096, no-payout priming and retained run history/budget. The profile does not amend these accepted session/lifecycle rules.

#### Measured Evidence and Limits

[Draft signature measurements](../../../../runs/s12-fixtures/20261030-165037/draft-signatures.json) show distance2 between the observed Pallet animation variants and distance35 after the substantial bedroom camera/view change. This supports those two examples, not universal animation/noise immunity or meaningful progress detection. Empty masks remain a proposal; unobserved animation variants still need explicit verification.

[World-cue measurements](../../../../runs/s12-fixtures/20261030-165037/draft-world-cues.json) found a nonoverlapping template pair with worst per-patch distance at most20 for every reviewed golden World image. A nearly uniform proposed Pallet ground patch failed the contrast check and was replaced by the visible fence; the contrast threshold was not lowered. The minimum unconstrained per-family lower bound for golden Battle images was55, so nonoverlap filtering did not hide a Battle-to-World match at threshold20 in this probe.

The [initial UI probe](../../../../runs/s12-fixtures/20261030-165037/draft-ui-cues.json) matched46/48 distinct golden images; move-selection overlays obscured the player's HP anchor in the two misses. The [revised UI probe](../../../../runs/s12-fixtures/20261030-165037/draft-ui-cues-r2.json) adds explicit move-selection evidence and agrees with all48 reviewed golden images/all62 proposed IDs. This is development-set resubstitution after tuning, not independent recognition accuracy, a passed T4, or evidence that arbitrary invalid/ambiguous inputs fail closed.

No held-out image was loaded for this initial profile calibration. At the proposal-freeze checkpoint the two quarantined duplicates remained unusable as independent evidence, the other five temporal candidates still required review, and there was no usable held-out wild-battle or Unknown example. The subsequent separate collection below supplies fresh candidates, not an inherited S9 waiver. Broader title/transition/menu, palette/scale, adversarial/synthetic and animation coverage is still unexecuted.

No new emulator connection, button command, save/reset/load action, learner/datastore access, production source, or automated test was added during this offline review. Next: user approval of these labels/support/rules, resolve the independent fixture gaps, then separately authorize build and record actual evidence through the required acceptance review. S12 registry status and execution checklists remain unchanged.

### Post-Freeze Held-Out Collection and Probe (2026-10-30)

After the proposal was written, a separate follow-up collection used the user's existing permission for agent-controlled fixture gathering. Before capture, the exact proposal was frozen at SHA256 3EEE52EE7C56C891FA4562753B7338B8FC9166B5FE8A630603B807406BA8242F. That file, its thresholds/templates, the original 69-image catalog, and the original held-out partitions were not changed during or after this probe.

The same game process/start identity and Lua listener owner were revalidated with a fresh manifest. Its current position was map12,x14,y14 in another wild Rattata encounter, rather than the previous collection's final position; the initial snapshot was inspected before buttons and labelled Battle despite its provisional fresh-world-baseline filename. Four new shared-read, SHA256-verified disk backups were taken before buttons. One Tackle, normal menu navigation, and Run were used; no reset, load-state, manual save, learner, or Redis. TCP ended with BYE and the emulator was left open on map12,x14,y14 outside battle and menus.

Local ignored evidence:

- [Fresh post-freeze review sheet](../../../../runs/s12-fixtures/20261030-165037/fresh-holdout/20261030-174510/review-sheet.png): all11 newly captured images, viewed for labels/navigation only after freezing the proposal.
- [Audited fresh catalog](../../../../runs/s12-fixtures/20261030-165037/fresh-holdout/20261030-174510/collection-audited-r2.json): source hashes/manifests, frozen proposal hash, proposed labels, golden-duplicate exclusion, and backup provenance.
- [Audited frozen-probe results](../../../../runs/s12-fixtures/20261030-165037/fresh-holdout/20261030-174510/frozen-probe-r2.json): unchanged predictions and honest per-frame comparison against assistant-proposed labels.
- [Follow-up button history](../../../../runs/s12-fixtures/20261030-165037/fresh-holdout/20261030-174510/actions.json): acknowledged collection actions, not a training/evaluator run.

Eleven fresh images cover Battle=5, World=2, Menu=1, Unknown=3. One command-HUD image is a golden pixel duplicate and was quarantined; the remaining ten file hashes are distinct and not golden duplicates. These are another encounter/scene segment in the same emulator run, not cross-run/ROM generalization. Stats/submenu pages are proposed Unknown because they are outside the profile's explicitly supported Start/party-list menus; user label approval remains outstanding.

| Fresh eligible cases | Expected candidate | Frozen prediction | Outcome |
|---|---|---|---|
| Four nonduplicate wild-battle intro/HUD/move/message images | Battle | Battle | Agreement on these images only. |
| One new Start-menu image | Menu | Menu | Agreement on this image only. |
| Party action submenu and two Pokemon stats pages | Unknown | Unknown | Agreement on these unsupported UI examples only. |
| fresh-world-after-wild-01 and fresh-final-world-01, two views of one northern Route1 scene | World | Unknown | Positive World evidence was insufficient outside the tuned golden views. Preserve these misses; do not relabel them to manufacture a pass. |

The result is eight agreements and two World-to-Unknown misses among ten eligible images, not a general accuracy estimate or a T4/T9 pass. No Menu/Battle/Unknown image became World in this tiny set; that does not prove broad false-positive safety. Conservative suppression avoids a false payout but misses eligible exploration, so the profile is not ready to satisfy the intended World coverage.

The first exclusion report incorrectly treated empty duplicate-ID metadata serialized as [null] as a nonempty duplicate list. The r2 catalog/report fix only that audit representation using actual golden SHA matches. Original reports remain for traceability; labels, predictions, and profile parameters were not altered to obtain the corrected totals.

**Open decision:** revise the positive World-recognition design using an explicitly approved development-data/version boundary, then reserve new unseen fixtures for that revision. Do not tune v1 on these revealed held-out images, silently narrow World coverage, or call the original golden48/48 result acceptance. A new profile/version and its fresh verification require explicit review; production implementation is still not authorized. The existing T1-T9 strategy, S12 status/dependencies, and unchecked execution gates remain unchanged.

### World Miss Diagnosis and Revision Proposal (2026-10-30)

**Status:** Diagnostic evidence and a proposed next experiment, not an approved v2 profile, data reassignment, or build authorization. The user's request to continue was used for read-only diagnosis and this proposal; no emulator connection, button action, new fixture, production source, or test was added.

The local hypothesis was that one required member of the Route family could not match within the frozen tolerance, rather than a UI veto or a nonoverlap-only failure. The cheap discriminating check scanned every valid 16x16 position at the unchanged contrast16/threshold20 and recorded each original template's minimum Hamming distance. Input SHA256 and geometry were checked. As a positive control, world-route1-entry-01 exactly self-matched RouteGrass and RouteBush (distance0). The first diagnostic invocation misread the existing helper's output shape; after inspecting its contract, the corrected invocation consumed distance/x/y triples and passed the control. This bookkeeping correction did not change image processing or profile parameters.

| Original template | fresh-world-after-wild-01 minimum | fresh-final-world-01 minimum |
|---|---|---|
| BedroomFloor / BedroomTelevision | 41 / 87 | 41 / 87 |
| GroundFloor / GroundTelevision | 41 / 82 | 41 / 82 |
| LabFloor / LabBookshelf | 60 / 102 | 58 / 102 |
| PalletFence / PalletRoof | 67 / 42 | 67 / 42 |
| RouteGrass / RouteBush | 20 / 22 | 20 / 22 |

Only RouteGrass has any match within20 in either image. Its best positions are (80,32) and (64,32), respectively; the best RouteBush position is (128,64) in both. Those best grass/bush rectangles do not overlap. Because even the unconstrained bush minimum is22, the frozen paired rule must fail before nonoverlap matters. Mixing the existing families cannot supply a second distinct template within20 either. The evidence supports a tolerance/appearance-coverage gap, not proof that the bush asset is absent, that scaling caused the difference, or that increasing the threshold to22 would be safe.

**Recommended next experiment, pending approval:** retain positive paired World evidence and the conservative UI/Unknown precedence while evaluating appearance tolerance on a declared development set. Do not replace World with absence of known UI, a single grass match, or RAM map identity. Do not add a one-off template or raise20 to22 merely to fix these revealed cases. The original vocabulary is small, so broader scene coverage must still be measured even if a tolerance revision succeeds here.

Proposed data and decision boundary:

1. Keep v1, its frozen SHA, original partitions, and all probe reports immutable. Keep the two misses labelled candidate World; approval of labels is separate from changing parameters.
2. With explicit approval, designate the entire revealed fresh collection as diagnostic/development evidence for a new v2 lineage, retaining its original held-out-v1 provenance. Do not reuse any of its ten eligible images as independent v2 acceptance evidence or quote the same8/10 as v2 accuracy. Do not silently move files or rewrite either source catalog.
3. Before choosing new rules, declare development capture groups for distinct interior/exterior views, repeated animation/camera variants, and Menu/Battle/Unknown negatives, including overlays over a matching world background. Record minimum-distance distributions and spatial matches, inspect ambiguous cases, and decide whether tolerance, encoding, or additional supported appearance variants are warranted. New thresholds/templates must be justified by those development measurements; no numerical v2 setting is selected here.
4. Freeze a complete v2 profile/version, development manifest, supported domain, and exact expected labels before revealing a new evaluation batch. Reserve scene/encounter groups rather than adjacent frames; quarantine exact duplicates and review near-duplicate leakage. Report separate World coverage and non-World-to-World errors rather than one aggregate percentage. A second emulator run, if available, provides stronger separation; otherwise explicitly retain the single-run limitation.
5. Evaluate the frozen revision once on the newly reserved batch, including distinct World views and wild/trainer/Menu/Unknown cases. Any resulting revision retires that batch as independent evidence for the next version. Resolve missing required cases explicitly at review; no S9 waiver or golden resubstitution closes T4. Profile/evidence approval and separate build authorization remain required before production work.

This proposal changes neither CAP-1 through CAP-6 nor ADR-0004's novelty/session defaults. The T1-T9 matrix, unchecked execution gates, and registry status/dependencies remain unchanged. The next user decision is approval or correction of this bounded experiment and data lineage, not approval of a detector already claimed to work.

#### Delegated Experiment Boundary (2026-10-30)

When asked specifically about the v2 experiment/data boundary, the user delegated routine decisions and requested autonomous continuation for later review. Under that delegation, the agent proceeds with the bounded offline experiment above, not production build or label/profile acceptance. Original source catalogs, partitions, v1 parameters, and reports remain immutable. A separate generated v2 development manifest may reference all previously revealed golden and fresh images, preserving each image's original provenance. The revealed fresh batch is development-only for v2; its original v1 evaluation remains historical evidence, not v2 validation. The five unrevealed original temporal candidates remain untouched and are not assumed independent.

The first experiment compares the existing paired-template rule at fixed per-patch distances20,22,24 on that declared development set, with unchanged contrast, encoding, UI precedence, and novelty/session settings. This is a local sensitivity check motivated by the observed20/22 miss, not proof that22 is safe. Report every non-World-to-World error separately from World misses. A candidate may be frozen for new-image evaluation only if it preserves the reviewed development labels; otherwise report the conflict rather than silently weaken suppression. Fresh evaluation requires a new separately recorded capture group after the candidate freeze. No already revealed image can establish its accuracy.

#### V2 Experiment Outcome (2026-10-30)

**Result:** Not ready for profile approval or production implementation. The bounded experiment completed; v2 did not transfer adequately to the new Route1 views. No further parameter/template revision was made after revealing this batch.

The [separate development manifest](../../../../runs/s12-fixtures/20261030-165037/v2-development-20261030-203116.json) references73 source IDs/58 unique images: the48 distinct v1 golden images plus10 nonduplicate revealed fresh images. Original catalogs and partitions were not rewritten; the five unrevealed original temporal candidates were not opened. These remain assistant-proposed labels, not user-approved truth. The [predeclared sensitivity report](../../../../runs/s12-fixtures/20261030-165037/v2-sensitivity-20261030-203116.json) reproduced v1's56/58 development agreements at20;22 and24 each agreed with58/58. This is development fit, not accuracy. At22,14 non-World development images had raw World matches suppressed by UI; the additional raw match relative to20 was the Start overlay. UI suppression therefore remains load-bearing.

The [v2 candidate](../../../../runs/s12-fixtures/20261030-165037/profile-proposal-v2-20261030-203154.json) selected the smallest passing tested tolerance22, with no change to templates, encoding, UI precedence, hash, or session defaults. It was frozen before new captures at SHA256 C92AA90FB04D1FC7FD3666AE9B914BDE65EDCEC6C57C6AB746AD084846FBF69A. This experimental version and v1 remain immutable; neither has user profile approval or production implementation.

The same manually opened process/window and listener owner were revalidated, and four new shared-read, SHA-verified disk backups preceded any button. A bounded33-button collection used movement and Start/Pokemon/inventory navigation, without attack, item use, reset, load-state, manual save, learner, or Redis. No new wild/trainer battle occurred; further movement was stopped at a visible obstacle instead of extending collection indefinitely. TCP ended with BYE and owned socket resources were disposed. mGBA was left open on Route1,map12,x8,y14, outside battle and menus. Disk backups are not fresh emulator-RAM checkpoints; do not restore or stage runtime changes implicitly.

New local ignored evidence:

- [Nine-frame visual review sheet](../../../../runs/s12-fixtures/20261030-165037/v2-holdout/20261030-203234/review-sheet.png): six candidate World, two supported Menu, and one unsupported inventory/Unknown image. Labels were recorded before classifier scoring.
- [Post-freeze collection and labels](../../../../runs/s12-fixtures/20261030-165037/v2-holdout/20261030-203234/collection.json): image hashes, source manifests, backup provenance, development-duplicate checks, and capture groups.
- [Frozen v2 probe](../../../../runs/s12-fixtures/20261030-165037/v2-holdout/20261030-203234/frozen-probe.json): all predictions, errors, exclusions, and unchanged candidate hash.
- [Button history](../../../../runs/s12-fixtures/20261030-165037/v2-holdout/20261030-203234/actions.json) and [cleanup](../../../../runs/s12-fixtures/20261030-165037/v2-holdout/20261030-203234/cleanup.json): bounded collection and final state, not a reward-evaluator run.

The initial image resembles the known development view and is diagnostic only, despite a new file hash. Excluding that image leaves eight same-run, correlated candidate observations, not eight independent trials. No exact development duplicate was used as primary evidence. Multiple UI/return images share the western view; the batch does not establish cross-run, broad map, animation, palette, or battle generalization.

| New candidate cases excluding the close baseline | Expected | Frozen v2 result |
|---|---|---|
| v2-south-view-01 | World | World |
| v2-west-view-01, v2-returned-world-01, v2-traverse-scene-01, v2-north-scene-01 | World | Unknown in all four cases; paired World evidence absent at22. |
| v2-start-overlay-01 and v2-party-list-01 | Menu | Menu |
| v2-item-list-01, unsupported empty inventory over the map | Unknown | Menu; a fixed UI-layout rule also recognizes this unsupported screen. Suppression remains conservative, but the promised context/support boundary is not satisfied. |

Three/eight candidate agreements, four World misses, and one Unknown-to-Menu mismatch are retained without relabelling or retuning. There was no non-World-to-World error in this small batch; that does not prove broad safety, and no reward/session was executed. Missing fresh wild/trainer evidence, user label approval, and required T1-T9 execution remain open. Neither58/58 development fit nor the close baseline's correct World result closes these gates.

**Recommendation for review:** do not approve v2 or continue raising thresholds against this now-revealed batch. The current small paired-asset vocabulary and fixed UI-layout assumptions need a recognition-design review with representative scene/overlay evidence, not another claimed acceptance pass after local tuning. Preserve positive World evidence, explicit Unknown, no new production package/learned encoder, and the accepted reward/session contract unless a separately reviewed scope/ADR change authorizes otherwise. Any successor must declare its development lineage, justify its rules, freeze before a new unseen group, and retain errors honestly. Autonomous work here completed the bounded experiment, not S12 or its approval gate.

#### Recognition Failure Review (2026-10-30)

Read-only follow-up hypotheses, not a successor profile or permission to revise frozen parameters:

- World may depend on a particular second visible object rather than terrain context: the western/northern camera views lack the initial view's right-hand bush column. Check every original template's minimum distance/position on the four misses and the successful initial/south controls at the unchanged v2 tolerance22. A within22 grass/bush pair in a missed frame would disconfirm the simple missing-second-template explanation and require examining nonoverlap or classification control flow instead.
- The unsupported inventory may inherit the Start classification because all four underlying Start-frame corners remain visible behind its nested window. Check exact Start-corner matches, Party/Prompt signals, and the nested window's visible content against the supported Start image. If a corner is absent or another branch controls the prediction, the frame-only explanation is false. Do not repair this by relabelling inventory Menu or accepting every screen with a matching border.

No new emulator connection, capture, game action, production source, package, or acceptance test is needed for these local checks. Existing versions, evaluation labels, and source partitions remain immutable; any measured follow-up is diagnostic/development evidence only.

##### Diagnostic Results

The [frozen-rule failure analysis](../../../../runs/s12-fixtures/20261030-165037/recognition-failure-review-20261030-205336.json) reproduces the original predictions/World and Start signals on eight existing images, using the original hashes, contrast16, tolerance22, templates, and helpers. Successful initial/south images are controls. No parameter, label, partition, or image was changed.

| Frame | Minimum RouteGrass / RouteBush distance | Original templates within22 | Consequence |
|---|---|---|---|
| Initial and south controls | 20 / 22 in each | Grass and bush | Paired World evidence succeeds. |
| West and returned World | 20 / 42 in each | Grass only | No second template can satisfy a pair; not an overlap or UI-veto defect. |
| Traverse World | 22 / 41 | Grass only | Same second-template dependency. |
| North World | 88 / 43 | None of all ten templates | The missing-bush hypothesis alone is insufficient: this view lacks any supported terrain appearance at22. |

The successful controls contain the right-hand bush column; camera movement can remove that particular object without changing visual World context. Three misses preserve grass evidence and no second match. The fourth exposes a broader vocabulary/appearance gap. This does not establish a safe larger threshold, a universal terrain vocabulary, or a capture/scaling defect.

All four Start-corner flags are true for both the supported Start screen and unsupported inventory; Prompt and Party are false in both. The visible nested inventory covers the Start text while leaving its border corners. Thus border-only support, not another classifier branch, explains inventory-to-Menu. Its existing candidate Unknown label is retained.

There is also a concrete counterexample to simply pooling existing World templates across families: the Start image matches RouteGrass20 and PalletRoof16 at nonoverlapping positions; inventory matches RouteGrass20 and PalletRoof0 at nonoverlapping positions. The roof reference is therefore not exclusive terrain evidence. Loosening the pairing rule could accept these UI images as raw World. Requiring menu text alone would not close this hole: when unsupported inventory fails the narrower Menu check, it still needs an independent overlay veto before any World decision.

##### Recommended Recognition Design

This is a profile-level design proposal for review, not an accepted successor profile, ADR amendment, or production implementation:

| Responsibility | Proposed change | Discriminating evidence required |
|---|---|---|
| Supported Menu classification | Require visible supported content in addition to its frame; use reviewed static menu-label/party-header patches, not changing names, cursor, or numbers. Content-specific anchors are not universal OCR. | Start/party variants remain Menu; the nested inventory remains Unknown with its old Start corners still visible. Preserve the historical failure rather than relabelling it. |
| Overlay suppression independent of Menu identity | Detect a supported closed UI-frame layout as a veto on World even when its content cannot be named. Recognized Menu/Battle keep their labels; an otherwise unsupported framed overlay yields Unknown. Frame presence alone must not claim Menu semantics. | Put reviewed opaque/partial/nested overlays over World backgrounds that still contain matching terrain; none may become World. World textures that resemble a corner/line alone must not trigger the veto. |
| Positive World evidence | Prototype reviewed local terrain evidence distributed across multiple screen cells with measurable matched area/coverage, instead of requiring a named TV, roof, or bush to be co-visible. Record each feature's source, ambiguity, spatial support, and encoding. Do not equate repetition, lack of known UI, a single grass patch, or an arbitrary cross-family pair with World. | World views without the original special object remain eligible; the northern view needs real appearance support. Menu/Battle/Unknown negatives, including the measured grass/roof UI counterexamples, must remain suppressed. Thresholds, vocabulary and coverage limits need development measurements before freezing a successor. |

Keep the accepted result/session/lifecycle contract, no new production dependency/learned encoder, and no RAM classifier. A deterministic scene detector cannot claim generic semantic certainty from this small catalog. The proposed distributed evidence is an investigation direction, not a proven replacement: insufficient positive evidence remains Unknown, but its missed-World rate must be reported rather than excused as safety.

Before a successor experiment, record a separate development lineage that explicitly references the now-revealed v2 batch without rewriting its historical evaluation. Include the above overlay counterexamples and object-absent World views. Freeze all new recognition rules and labels before a new unseen scene/encounter group; retain missing fresh battle/trainer and cross-run evidence as gaps. Production code remains behind profile/evidence approval and separate build authorization. This read-only review leaves the T1-T9 matrix, capability IDs, execution checkboxes, and registry unchanged.

##### Isolated UI Prototype Evidence

A separate diagnostic experiment evaluates only the proposed Menu/content versus frame-veto separation on67 already revealed unique images. The [development manifest](../../../../runs/s12-fixtures/20261030-165037/ui-isolation-r2-development-20261030-210002.json) preserves82 source IDs and their original roles/labels, including the revealed v2 batch; none becomes unseen evidence. World/Battle signals are reused from the SHA-verified frozen v2 reports, not recomputed or modified. Freshly calculated Start/Prompt/Party flags reproduce those reports before applying the UI change. This is not a full detector/evaluator test or an accepted v3 profile.

The initial coordinate probe stopped before scoring because y72/y88 were blank. Direct [canonical coordinate review](../../../../runs/s12-fixtures/20261030-165037/ui-content-coordinate-review.png) confirmed Option at(88,80,48,8) and Exit at(88,96,32,8) in menu-start-01; menu composition did not explain this setup error. The corrected probe keeps contrast16, exact normalized bits, source-image hashes, and the original expectations. It requires the four old Start corners plus both static content patches for supported Start; Party is unchanged. An unidentified Start frame or the existing Prompt frame yields Unknown before World. Known Battle/Menu precedence and conflict handling are unchanged. This veto covers only the existing frame layouts, not arbitrary UI.

The [UI-only result](../../../../runs/s12-fixtures/20261030-165037/ui-isolation-r2-results-20261030-210002.json) changes exactly one case: v2-item-list-01 moves from Menu to its existing candidate Unknown label, with both content anchors absent and its Start corners still present. Other66 predictions are unchanged. Development agreements become63/67 versus62/67 for v2; all four World misses remain, with no non-World-to-World result in this development set. This is local diagnostic fit on revealed, assistant-labelled data, not independent accuracy, user label acceptance, or a T4/T9 pass.

The [counterfactual control-flow check](../../../../runs/s12-fixtures/20261030-165037/ui-overlay-counterfactual-20261030-210116.json) uses the measured nonoverlapping grass/roof matches in the Start and inventory images. With that hypothetical pooled World signal, content-validated Start stays Menu. Inventory would become World if only Menu were narrowed; retaining its independent known-frame veto produces Unknown. The pooled World rule is not adopted, no novelty/session is executed, and the check does not establish a general overlay detector's safety.

The useful outcome is an evidence-backed local UI correction to carry into a reviewed successor prototype, not a ready reward component. Positive World appearance coverage and general overlay handling remain unresolved. No new capture, game action, datastore access, production source, package, automated acceptance test, profile approval, or build authorization was introduced by this offline work. Both frozen profiles and all historical evaluation labels/reports remain unchanged.

##### Distributed Tile Coverage Experiment Boundary

The next bounded offline hypothesis is that local appearance coverage can recognize the revealed object-absent World views without requiring one particular pair of objects. Build a deterministic candidate dictionary only from the18 distinct World images in the earlier58-image development set; do not extract vocabulary from the nine revealed v2 images. Evaluate all67 revealed images diagnostically, preserving the latter batch's historical evaluation role and the original labels/partitions. This is not a new unseen split, semantic ground truth for each extracted tile, or permission to implement a production detector.

Predeclare8x8 canonical cells at origin(0,0), stride8, with the frozen luminance/local-midpoint encoding, contrast>=16, and4..60 ink bits. Matching is exact64-bit equality, not another Hamming-threshold increase. Candidate patterns may include sprites or other non-terrain pixels from a World image; dictionary provenance and false matches must be reported before any reviewed terrain claim. Record unique pattern count and source-cell provenance; no model, RAM label, or new package.

Measure matched cells out of all360 cells, distinct matched patterns, and distribution across a4x4 image grid. A qualifying bin has at least four matched cells. The predeclared candidate gates are20%,35%,50% coverage, at least eight qualifying bins, and at least four distinct patterns. These are exploratory operating points, not accepted defaults. Compare raw World evidence and composed context separately, retaining the isolated UI prototype and frozen Battle signals; do not infer World merely from lack of an overlay.

The cheap discriminating check is whether any operating point covers the four previously missed World views while preserving non-World suppression. Include the measured UI-background counterexamples and expose any non-World raw matches even when the known-frame veto hides them. If coverage, exact grid alignment, or unknown-overlay safety fails, preserve that result rather than tune on the revealed targets or quietly broaden the domain. No frozen v1/v2 rule, reward/session setting, approval gate, or production source changes in this experiment.

The first measurements recognize the four formerly missed Route1 views but miss one existing compact-room image at the spatial-distribution gate. Two generated unsupported UI layouts over a high-coverage prior World background both incorrectly become World at all three operating points. These are development failures, not acceptance passes. Keep their source manifest, original outputs, and exact191x173-to-canonical roundtrip evidence.

A local UI follow-up tests whether translated known corner styles plus border continuity can veto these overlays without rejecting real World. Predeclare the original Start/Prompt/Moves8x8 corner patterns, any integer position, minimum outer width32/full height24, and at least90% dark-line continuity independently on each edge (midpoint from the matched corners). A clipped top-framed panel needs both top corners, its top edge, and at least24 pixels of both descending side edges; it need not have bottom corners. This is a conservative overlay-presence cue, not Menu classification or universal arbitrary-window support. Test all67 real diagnostic images and both generated negatives; report false World vetoes as well as leaked overlays. Bound candidate work; exhaustion must suppress as Unknown and be reported, not claim a detected UI frame. Do not change terrain gates to hide a veto failure.

The corner/edge follow-up suppresses both generated windows and introduces no World veto in the24 real World examples; the compact-room miss remains. A separate context-only margin experiment therefore tests the full-frame coverage assumption, not the hash or capture geometry. Before measuring, define the active-cell bounding box from cells containing any luminance>32 pixel; this observed dark-margin rule is not palette-independent background segmentation. Require at least72 matching cells (the original20%-of-frame minimum), four distinct patterns, and eight qualifying4x4 bins relative to that box; compare the same20/35/50% coverage levels within it. Empty support fails closed. Derive the box from image brightness, not matched templates, and report its bounds. Run all known/generic UI vetoes on the full canonical frame before allowing World. Do not change the S9 viewport, canonical image, dHash region/masks, or session defaults. The rule is a measured development candidate only; test both synthetic failures again and retain any new false positives or World misses.

##### Distributed Coverage Outcomes and Frozen V3 Candidate

The [development manifest](../../../../runs/s12-fixtures/20261030-165037/terrain-development-20261030-210639.json), [appearance bank](../../../../runs/s12-fixtures/20261030-165037/terrain-bank-20261030-210639.json), and [full-frame coverage report](../../../../runs/s12-fixtures/20261030-165037/terrain-coverage-20261030-210639.json) preserve the declared lineage:18 earlier World images supply4401 eligible cells/467 distinct exact patterns; all67 revealed images are diagnostic targets, not independent evaluation. Every20/35/50% operating point recovers the four Route1 misses and agrees with66/67 labels after UI composition. Raw World matches occur on16/15/6 non-World images respectively, showing why independent UI suppression matters. The remaining compact-room World has120/360 matches,48 patterns, but only six qualifying full-frame bins versus eight required; its aliases include world-ground-floor-02. It was itself a dictionary source, so this is a spatial-gate failure, not unseen coverage evidence.

The [synthetic-negative manifest](../../../../runs/s12-fixtures/20261030-165037/terrain-negative-manifest-20261030-211041.json) and [original negative results](../../../../runs/s12-fixtures/20261030-165037/terrain-negative-results-20261030-211041.json) retain the unsafe outcome: a real Start panel relocated to(8,16), full80x112 or clipped80x80, over a prior high-coverage World background becomes World at all three levels with only fixed-position UI checks. Both generated191x173 images roundtrip exactly to the intended canonical pixels. They are constructed stress cases, not live unsupported-UI evidence.

The [translated-veto manifest](../../../../runs/s12-fixtures/20261030-165037/panel-veto-development-20261030-211412.json) and [results](../../../../runs/s12-fixtures/20261030-165037/panel-veto-results-20261030-211412.json) suppress both original negatives to Unknown at every level, with zero World vetoes among24 real World examples and zero candidate-budget exhaustions. The full panel is detected at(8,16,80,112); the partial panel reports only minimum observed extent(8,16,80,32), not an inferred full rectangle. Real-image agreements remain66/67. Known exact corner styles, minimum sizes, and edge continuity do not establish safety for arbitrary, noisy, differently clipped, unframed, or palette-shifted overlays.

The separately predeclared [active-cell manifest](../../../../runs/s12-fixtures/20261030-165037/active-terrain-development-20261030-211633.json) and [results](../../../../runs/s12-fixtures/20261030-165037/active-terrain-results-20261030-211633.json) produce67/67 diagnostic agreements and suppress both synthetic negatives at20/35/50%. The compact-room cell box is(0,6,10,12), containing120 matched cells/120 cells,48 patterns, and16 qualifying bins. This changes only the context coverage denominator/bin coordinates, retains the absolute72-match floor and full-frame UI checks, and does not change capture geometry, canonical pixels, dHash, or reward/session defaults. The luminance>32 margin rule is presentation-specific and selected after exposing a development failure; it is not independent validation or general background segmentation.

The separate [frozen v3 proposal](../../../../runs/s12-fixtures/20261030-165037/profile-proposal-v3-20261030-211917.json) records the exact467-word bank, content-supported Start, translated known-style veto, active-cell rules, and provenance. SHA256: B6C3CEAF36103AB57C68C27797377CEF0DC7C549CFED25F44AEEFF0B23A0FF27. It selects50%, the strictest predeclared coverage level retaining the development labels after the explicit margin correction. It is an unapproved experimental candidate, not an accepted production profile. V1/v2 and historical labels/reports remain unchanged. No independent v3 evaluation has run; all67 revealed images and both synthetic cases are development evidence and excluded from such claims.

This bounded offline experiment adds no game I/O, new live frames, production source/package, training, or S12 acceptance tests. General overlay safety, semantic ambiguity of dictionary patches, grid/palette robustness, new scene/encounter groups, and cross-run support remain gaps. Review the complete candidate and labels, obtain genuinely unseen evidence without retuning the frozen version, and separately authorize production build. T1-T9 execution gates and registry status remain unchanged.

##### V3 Reserved Temporal Probe Boundary

Before opening or scoring the remaining original temporal candidates, freeze this evaluation boundary: use heldout-menu-pallet-01/02, heldout-trainer-turn-01, heldout-world-pallet-late-01, and heldout-world-route1-after-battle-01 only if their SHA256 is absent from every revealed development source. Keep heldout-trainer-late-02 and heldout-wild-turn-01 quarantined as known golden duplicates. Verify actual image hashes and the frozen v3 hash, preserve original catalogs, and record any additional duplicate exclusions before scoring. Visually review candidate labels before predictions; RAM and filenames are not label truth. Labels remain assistant proposals requiring operator review.

Run the unchanged frozen v3 rules, including its exact bank/content anchors, full-frame UI precedence/veto, and active-cell50% coverage with72 absolute matches. First reproduce the recorded development outputs with the evaluation helper; do not score reserved candidates if that control fails. Record every context prediction, World miss, non-World-to-World result, and candidate-budget exhaustion without tuning, relabelling to fit, or changing the frozen artifact. These are previously unexposed temporal frames from the same scenes/encounters and emulator run, captured before v3 freeze, not newly collected independent scene/run evidence or a T4/T9 pass. Opening them consumes their reserved status for future versions.

##### V3 Reserved Temporal Probe Outcome

The [pre-scoring boundary and controls](../../../../runs/s12-fixtures/20261030-165037/v3-temporal-boundary-20261030-212258.json) verify all seven original candidate image hashes against the unchanged source catalog and all82 development source references. Five have no exact development duplicate; the two previously quarantined duplicates remain excluded. Before revealing the five images, fresh computation from frozen-v3 templates/bank reproduced the recorded predictions, matched-cell counts, and qualified-bin counts on all67 real development images and both synthetic negatives. No cached World/Battle prediction substituted for this control calculation.

Direct visual review produced the [five labels](../../../../runs/s12-fixtures/20261030-165037/v3-temporal-labels-20261030-212258.json) before any reserved prediction: two supported Start menus, one visible battle with HUD/text, and two outdoor World images without a visible overlay. A manually transcribed SHA typo in the second label was caught and corrected against the boundary before scoring; no class or image changed. The two menu images are visually near-duplicates despite distinct hashes. These labels remain assistant proposals, not operator-approved ground truth.

The [frozen temporal results](../../../../runs/s12-fixtures/20261030-165037/v3-temporal-results-20261030-212638.json) record5/5 agreements, zero World misses among two World images, zero non-World-to-World outputs among three supported Menu/Battle images, and zero candidate-budget exhaustions. Both Menu predictions use content-supported Menu; Battle uses supported Battle. Pallet World has285/360 matching cells (79.167%) and16 qualifying bins; Route1 World has343/360 (95.278%) and16 bins. The report retains per-frame hashes, canonical hashes, UI/panel diagnostics, active-box measurements, label-before-score timestamps, and boundary/label hashes. Frozen v3 remains B6C3CEAF36103AB57C68C27797377CEF0DC7C549CFED25F44AEEFF0B23A0FF27; no parameter or label was changed to fit results.

This consumes all five reserved images: they are now revealed evidence, not unseen candidates for a future revision. They were captured before v3 freeze in the original run and reuse represented scenes/encounter; this is temporal transfer only, not independent scene/run generalization. There is no unsupported/Unknown negative here, so zero false-World outputs does not establish unknown-overlay safety. No new game connection/action/capture, production implementation, training, or S12 acceptance test ran. Fresh scene/encounter groups, cross-run/presentation support, broader negative coverage, profile/label review, and separate production authorization remain required; S12 status and T1-T9 gates are unchanged.

## Verification Checklist

- [ ] Plan explicitly approved; architecture and recommended test-design gates completed before implementation.
- [ ] `dotnet build src/PokemonRedRL.sln` passes after each implementation step.
- [ ] `dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj` passes; each test/live command is bounded below five minutes.
- [ ] Fixture catalog, detector support, hash policy, default limits, and lifecycle matrix are recorded and testable.
- [ ] Disabled visual contribution is zero with no provider allocation/call; new contract tests do not depend on old reward values, interfaces, or learner behavior.
- [ ] Bounds, duplicate suppression, history exhaustion, scoped independence, capture loss/recovery, and cancellation are verified.
- [ ] Native/tensor cleanup and platform guards follow S9; isolated diagnostics need neither Redis nor a learner.
- [ ] Live evidence and any unexecuted scenario are honestly recorded; S9 waivers are not inherited.
- [ ] No existing replay/model state, ROM/save/config backup, or unrelated dependency is modified for verification.
- [ ] Map and technical context reflect actual added files; required bmad-review occurs before archive/commit/merge.

## Plan Validation

Spec Law self-check: CAP-1 through CAP-6 each state an intent and observable success signal; mechanisms and proposed settings are separated from intent; constraints rule out concrete shortcuts; non-goals keep the learner rewrite in its owning story; bounded fixture/lifecycle checks define success; IDs are unique. E1's novelty, menu/battle, finite reward, repeated-frame, and learner-independence requirements are retained. The user's redesign direction explicitly supersedes this draft's old-calculator parity and legacy-policy integration proposals. Conflicting historical ADR requirements and future data compatibility require explicit architectural resolution, not silent preservation or deletion.

## Approval Gate (Historical, Superseded)

The user approved the revised plan, the architecture/ADR record, and the T1-T9 verification strategy on 2026-10-30. Standard artifact depth is separate from the selected Full Flow delivery route. Next: resolve the post-freeze World-coverage finding through explicit profile-direction/data-boundary review, approve the revised support profile and evidence, then obtain separate build authorization. Offline probes are recorded but are not executed production acceptance gates; no implementation, commit, push, or merge is authorized by these approvals.