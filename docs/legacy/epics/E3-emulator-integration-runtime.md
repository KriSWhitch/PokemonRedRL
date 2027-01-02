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

- S16 — [Headless Linux mGBA and TCP evaluation](../stories/archive/S16-headless-mgba-docker.md) is complete at the recorded bounded transport scope; full-stack training and Linux visual learning remain unverified.
- S17 — Build mGBA as a shared library and spike `mCoreInitConfig`/`mCoreLoadROM` from C# (`story/s17-mgba-pinvoke-spike`); retain TCP+Lua as fallback.
- S18 — ControlPanel UX modernization and read-only screenshot grid (`story/s18-controlpanel-screenshot-grid`). Refresh the WPF operator experience with a restrained dark palette, clearer session/status/error hierarchy, and a layout that adapts to window size and agent count. At 960x640 and 1440x900, verify the primary controls remain reachable without horizontal clipping; review layouts with 1, 9, and 10 agents. Status and error meaning must remain readable without relying on color alone, and normal text must meet WCAG AA contrast. The screenshot grid remains read-only and preserves current run, manual-attach, preview, and log behavior. It does not include managed startup (S23) or interactive embedded views (S24); settle the screen and interaction details through the UX contract when S18 starts. Use the supplied image as general dark-interface inspiration only; do not reproduce its branding or artwork.

S16 is authorized as a separate follow-on under the standing project delegation
and coordinator assignment; it remains outside I1 completion scope. Its
[Full Flow plan](../stories/archive/S16-headless-mgba-docker.md) records the exact
boundary and verification gates.

### Approved Desktop Runtime Envelopes (2026-10-31)

| ID | User Story | Intent | Done Signal |
|---|---|---|---|
| S23 | [Managed emulator sessions](../stories/archive/S23-managed-emulator-sessions.md) | Open a configured emulator workspace without manual process, ROM/save or script setup. | Starting ControlPanel with an explicitly enabled saved startup profile launches the configured owned instances and loads the chosen ROM, selected State and/or battery save with explicit restore ordering, and required Lua scripts. One-slot and at least two concurrent-slot checks verify distinct directories/ports, attributable process/core identity, readiness before agent operations, bounded startup/failure/cancellation and cleanup. Missing files, incompatible builds/State, port conflict, script failure and restart cannot silently attach another instance or leave owned orphans. Original inputs remain unchanged; training never starts merely because ControlPanel opens. |
| S24 | Embedded emulator views | Inspect and interact with each managed game inside ControlPanel rather than external emulator windows. | One-slot and at least two concurrent-slot runs show the correct live interactive game surfaces inside the application; focused keyboard input reaches only the selected slot. Verify resize/DPI, focus loss, close/restart, unavailable capture and process replacement with correct identity/history invalidation and cleanup. Validate game-only training pixels against the chosen render path, preserving bounded frame ownership and platform guards. Screenshots, external floating windows or successful SetParent alone cannot pass. |

**Constraints:** choose a reproducible upstream or minimal project-owned build, not a permanent 0.10.5 requirement. Review MPL-2.0 and third-party obligations before distributing modified binaries. Use working copies and per-slot save/config directories; do not overwrite originals or kill unowned instances. Distinguish battery saves from emulator State and fail explicitly on incompatible formats. Select and approve the concrete startup/render/input/capture architecture and WPF UX contract in the owning Full Flow; cross-process window hosting and native framebuffer/IPC are options to compare, not decisions already made. Preserve manual attachment only where useful as an explicitly separate mode.

**Non-goals:** neither desktop story delivers headless Linux/Docker, requires S16/S17 or enables the learner/training pipeline. S23 does not implement embedded views; S24 does not replace S10's evidence semantics. S18's read-only preview scope is not silently renamed or counted as S24 delivery. Historical S3/S9 acceptance is not reopened, and a new capture path needs its own measured evidence.

Detailed plans will be S23-managed-emulator-sessions.md and S24-embedded-emulator-views.md when their flows start; the acceptance envelopes above are their current canonical records. S23 consumes S3/S10; S24 consumes S9/S23. Do not promote either into I1 core completion or make future UI delivery a prerequisite for S10.

See WORK_ITEMS for the authoritative dependency edges for these candidates.

These items are outside the current Initiative completion scope and require a separately approved scope update or follow-on Initiative.

The approved envelopes above are restored from historical checkpoint `6c843d646170e2bb29813ee3cf0a142bf99db7d8`; their omission from the I1 baseline did not cancel or weaken them. On 2026-12-29, the user prioritized S23 and delegated preparation of its E3 parent in Automated mode; this restoration does not start a Story flow or implement a launcher.

The prioritized S23 Windows slice must launch owned sessions without separate system emulator windows, with explicit ROM, optional State and script selection. Its Full Flow determines the architecture and verifies this outcome; embedded interactive views remain S24.

## Branch and Delivery

Create each story branch from `epic/e3-emulator-integration-runtime`. Quick/Full selection applies to stories and bugs; this Epic itself is decomposed rather than built as one change.