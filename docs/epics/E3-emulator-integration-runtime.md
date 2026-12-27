# Epic E3: Emulator Integration and Runtime

**ID:** E3
**Parent Initiative:** [Computer-Vision + RL Overhaul](../initiatives/I1-computer-vision-rl-overhaul.md)
**Tracking:** See [Work Items Registry](../WORK_ITEMS.md) for status, branch, dependencies, and next work.

## Outcome

Keep the host-attached mGBA Lua/C# button/evidence bridge explicit and verified. Under the user-approved2026-10-30 correction, RAM is environment-side progress evidence, never a policy input. Headless/containerized mGBA and direct in-process/P/Invoke runtime work remain post-Initiative candidates.

## Success Signals

- Lua-produced JSON is parsed through `GameStateSerializer.Deserialize` into `GameStateResponse`, with all contract fields verified; serialization tests use `System.Text.Json` directly because the current helper exposes no `Serialize` method.
- No protocol change is introduced without coordinated producer/consumer updates; if a bridge change is needed, it has a real-mGBA smoke check.
- Pin the supported ROM identity and read-map version; validate selected badge/story/completion evidence against actual transitions and independent ROM-specific references. Old implausible party values/stale battle flags are known defects, not trustworthy fixtures. Missing/invalid/stale data is explicit and cannot assert progress or successful completion.

## Child User Stories

| ID | User Story | Intent | Done Signal |
|---|---|---|---|
| S3 | [Desktop ControlPanel MVP](../stories/archive/S3-controlpanel-mvp.md) | Manage agent processes and manual emulator attachment. | WPF MVP supports session manifest, process lifecycle, attach, preview, and telemetry; unsupported auto-launch is explicit. |
| S10 | Protocol and RAM evidence verification | Verify button commands, framing/JSON and the ROM-specific evidence S22 needs for progress evaluation. | Assert parsing with the existing serializer and malformed/missing/stale evidence behavior. Record ROM/read-map identity, supported fields, ranges, before/after traces and validity semantics for badges, selected events and a completion predicate; never infer completion from badges alone. Repair necessary Lua/C# reads together with regression tests and a real-mGBA smoke when changed. No guessed address, reward weighting, policy tensor or datastore migration. Screen/RAM non-atomicity remains explicit. |

S10 supplies verified observations; E2/S22 owns event selection, reward values and once-per-playthrough accounting. A JSON fixture alone cannot certify game semantics. Detailed S10 planning must identify unavailable event-transition evidence honestly and cannot mark an unobserved full-game completion path passed. Use legitimate existing checkpoints only with explicit restore authorization; this scope correction authorizes no reset/load/save or gameplay operation.

## Future Candidates

- S16 — Build headless Linux mGBA without Qt/SDL, connect it to the Agent over TCP, and evaluate the full-stack `docker compose up` target (`story/s16-headless-mgba-docker`).
- S17 — Build mGBA as a shared library and spike `mCoreInitConfig`/`mCoreLoadROM` from C# (`story/s17-mgba-pinvoke-spike`); retain TCP+Lua as fallback.

See WORK_ITEMS for the authoritative dependency edges for these candidates.

These items are outside the current Initiative completion scope and require a separately approved scope update or follow-on Initiative.

## Branch and Delivery

Create each story branch from `epic/e3-emulator-integration-runtime`. Quick/Full selection applies to stories and bugs; this Epic itself is decomposed rather than built as one change.