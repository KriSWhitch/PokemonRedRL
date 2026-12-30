# Epic E3: Emulator Integration and Runtime

**ID:** E3
**Parent Initiative:** [Computer-Vision + RL Overhaul](../initiatives/I1-computer-vision-rl-overhaul.md)
**Tracking:** See [Work Items Registry](../WORK_ITEMS.md) for status, branch, dependencies, and next work.

## Outcome

Keep the mGBA button/environment-evidence bridge explicit and verified on a reproducible supported build. Under the user-approved 2026-10-30 correction, RAM is environment-side progress evidence, never a policy input. The approved 2026-10-31 runtime correction permits live checks and an upstream upgrade or minimal project-owned build/fork/native lifecycle integration; 0.10.5 and manual attachment are historical baselines, not product constraints. Managed desktop sessions and embedded interactive views are follow-on capabilities. Headless/containerized mGBA and direct in-process/P/Invoke runtime work remain separate post-Initiative candidates.

## Success Signals

- Verified environment JSON retains explicit names, presence/types/ranges and eligibility separately from legacy GameStateResponse diagnostics. Reuse GameStateSerializer where appropriate; serialization tests use System.Text.Json directly because the current helper exposes no Serialize method. Diagnostic parsing does not certify progress.
- No protocol change is introduced without coordinated producer/consumer updates; if a bridge change is needed, it has a real-mGBA smoke check.
- Pin the supported ROM identity and read-map version; validate selected badge/story/completion evidence against actual transitions and independent ROM-specific references. Old implausible party values/stale battle flags are known defects, not trustworthy fixtures. Missing/invalid/stale data is explicit and cannot assert progress or successful completion.
- Record selected emulator source revision/build identity and verify actual native/Lua capability and lifecycle coverage. A fork or new source token alone does not establish restore attribution or guest-game semantics. Keep bounded transport, original-data protection and visual-policy isolation.

## Child User Stories

| ID | User Story | Intent | Done Signal |
|---|---|---|---|
| S3 | [Desktop ControlPanel MVP](../stories/archive/S3-controlpanel-mvp.md) | Manage agent processes and manual emulator attachment. | WPF MVP supports session manifest, process lifecycle, attach, preview, and telemetry; unsupported auto-launch is explicit for this historical delivery, not a permanent constraint. |
| S10 | [Protocol and RAM evidence verification](../stories/archive/S10-protocol-contract-test.md) | Close T1-T9 at the user-approved reduced contract-verification scope while preserving fail-closed behavior before any runtime evidence qualification. | The S10 course-correction table maps all nine original tasks to concrete reduced evidence: bounded transport/action contracts, strict schema, fail-closed attribution, exhaustive badge-mask mapping, raw milestone candidates, source-order freshness, learner-free consumer isolation, and an unsupported correlated exchange. Unverified runtime/lifecycle and game semantics remain unsupported. The course correction defers production eligibility, real badge/story/completion transitions, playthrough accounting, and the live success/action matrix; S10 does not certify progress evidence for S22. State4/State5-labeled endpoint samples are diagnostic only: the bridge cannot attest loaded State identity, and separate endpoints do not constitute a captured transition. Selected reusable research sources, C-scratch inventory, and excluded-input hashes are indexed in `tools/s10-research/`; raw D-run outputs are excluded. No guessed address, reward weighting, policy tensor or datastore migration. Screen/RAM non-atomicity remains explicit. |

S10 supplies a bounded contract and source-backed candidates, but under the user-approved 2026-12-28 course correction it does not supply runtime-eligible progress observations. E2/S22 owns event selection, reward values and once-per-playthrough accounting, and remains blocked from reward/termination use until a future qualification closes the explicit S10 runtime, lifecycle and transition gates. A JSON fixture, endpoint State, or unsupported live response cannot certify game semantics. The separate State4/State5-labeled scratch endpoints are preserved as diagnostics; neither loaded State identity nor a continuous transition is attested. Live diagnostics and bounded S10 checks use isolated instances, separate ports and working copies of legitimate ROM/State/battery-save inputs. Preserve originals and existing user sessions; mutating an existing session, overwriting originals, training or migration needs separate approval. Minimal native integration belongs in S10 only where required by its approved evidence contract, not as the full future desktop workflow.

## Future Candidates

- S16 — Build headless Linux mGBA without Qt/SDL, connect it to the Agent over TCP, and evaluate the full-stack `docker compose up` target (`story/s16-headless-mgba-docker`).
- S17 — Build mGBA as a shared library and spike `mCoreInitConfig`/`mCoreLoadROM` from C# (`story/s17-mgba-pinvoke-spike`); retain TCP+Lua as fallback.
- S18 — ControlPanel UX modernization and read-only screenshot grid (`story/s18-controlpanel-screenshot-grid`). Refresh the WPF operator experience with a restrained dark palette, clearer session/status/error hierarchy, and a layout that adapts to window size and agent count. At 960x640 and 1440x900, verify the primary controls remain reachable without horizontal clipping; review layouts with 1, 9, and 10 agents. Status and error meaning must remain readable without relying on color alone, and normal text must meet WCAG AA contrast. The screenshot grid remains read-only and preserves current run, manual-attach, preview, and log behavior. It does not include managed startup (S23) or interactive embedded views (S24); settle the screen and interaction details through the UX contract when S18 starts. Use the supplied image as general dark-interface inspiration only; do not reproduce its branding or artwork.

## Branch and Delivery

Create each story branch from `epic/e3-emulator-integration-runtime`. Quick/Full selection applies to stories and bugs; this Epic itself is decomposed rather than built as one change.