# S14: Testing Infrastructure

**Status:** Done
**Review:** Pass
**ID:** S14
**Parent:** E4 — Reliability and Validation
**Flow:** Quick
**Mode:** Automated
**Authority:** The user's current request and standing project delegation under ADR-0012. Decisions below are agent decisions, not human review.
**Branch:** `story/s14-testing-infrastructure`, created from `epic/e4-reliability-validation`; E4 was created from `origin/initiative/i1-computer-vision-rl-overhaul` at `32e6b99caa8720b1001df93760dc1579c9045a73`.
**App-managed worktree:** The generated session branch was left intact; the exact BMAD Epic and Story branches were created from the fetched parent refs in this worktree.

## Intent

Extend the existing `PokemonRedRL.Vision.Tests` suite with deterministic, offline regression checks for the visual actor/environment boundary and malformed replay action-history state.

## Capabilities and Success Signals

### C1 — Actor/environment separation

**Intent:** Keep environment-only state and progress evidence out of visual actor decisions while preserving environment diagnostics as a separate result.

**Success signal:** A deterministic, CPU-only test presents identical visual/history observations alongside materially different synthetic environment fixtures; reports differ, but evaluation actions remain identical. The test runs without Redis, emulator processes, or replay mutation.

### C2 — Replay action-history validation

**Intent:** Reject malformed action history before it can enter training through visual replay.

**Success signal:** Focused cases reject nonzero padding in invalid action-history slots and reserved validity-mask bits, while existing valid history cases remain accepted.

### C3 — Existing regression boundaries remain executable

**Intent:** Reuse the established test project and preserve relevant ledger, replay, checkpoint, agent-history, and preprocessing checks without taking ownership of their semantics.

**Success signal:** The focused offline suite passes. Redis-dependent integration and capacity tests remain explicitly opt-in and are not reported as executed unless run against an isolated disposable Redis instance.

## Constraints

- Reuse `src/PokemonRedRL.Vision.Tests`; do not add a test framework or project.
- Keep tests deterministic and CPU-only; the actor/environment check performs evaluation only, not a learner update.
- Do not redefine S10 protocol/RAM truth, S22 reward semantics, S9 capture acceptance, or S11 learner-update/temporal acceptance. Do not use historical reward formulas as an oracle.
- Do not run emulator, Redis-capacity, memory/replay soak, or other resource-intensive qualification tests concurrently with S31. Do not touch S23 or integrate S29/S31 branches.

## Non-goals

- Changing production behavior, reward policy, replay persistence, checkpoint format, or training algorithms.
- Qualifying live emulator behavior, Redis concurrency/capacity, multi-agent training, CUDA, or CI.

## Implementation Steps

1. [x] Make the existing deterministic actor/environment perturbation regression runnable without Redis by using isolated in-memory test doubles; preserve its separation assertions.
2. [x] Add focused replay eligibility cases for nonzero invalid-slot action padding and reserved mask bits.
3. [x] Run the bounded offline tests and solution build; record actual results and any skipped environment-dependent coverage.

## Verification

| Requirement | Risk | Scenario and boundary | Evidence and oracle | Setup |
|---|---|---|---|---|
| C1 / actor-environment invariant | High: privileged progress data could influence action selection. | Perturb synthetic game/progress/ledger/reward inputs while holding visual/history data fixed; actor evaluation must return the same action and environment reports must remain distinct. | Deterministic unit test; identical actor outputs, different environment reports, no Redis access or replay mutation. | CPU-only trainer, fixed observation, in-memory repository and parameter-server doubles. |
| C2 / replay action-history validity | High: malformed replay could silently misalign action history. | Exercise nonzero padding in invalid slots and high reserved mask bits, in addition to existing malformed-mask/action cases. | Pure policy tests; each malformed record is ineligible, valid fixtures remain eligible. | Synthetic `VisualExperienceV1`; no external service. |
| C3 / ledger, replay, checkpoint, preprocessing regression | High: persistence/schema failures can corrupt or contaminate training; Medium: preprocessing/history regressions can change observations. | Run established offline contract, checkpoint integrity/restore, agent-history and preprocessing tests. Redis-backed atomic commit, lock, and capacity tests remain environment-dependent. | Focused xUnit run passes; opt-in Redis tests are identified as unrun rather than treated as passes. | Existing test fixtures; no emulator, Redis, or load/soak process started. |
| Build compatibility | Medium: test or project changes may break the solution. | Build the configured solution after edits. | `dotnet build src\PokemonRedRL.sln --no-restore --verbosity minimal` exits successfully. | Installed .NET 10 SDK and restored repository packages. |

## Agent Decision

The existing Vision.Tests project already contains broad S9/S10/S11/S13/S22-era checks. The immediate S14 gap selected here is that the actor/environment perturbation test is unnecessarily gated on Redis even though its oracle is deterministic evaluation, plus replay action-history padding/reserved-bit cases are not explicit. Keep persistence semantics in their owning stories; do not start Redis or load tests while S31 may be active.

**Plan approval:** Approved by the agent under the standing Automated delegation, based on the bounded acceptance scope above and existing in-memory test patterns. This is not represented as user review.

## Verification Results

- Focused xUnit suite covering actor isolation, replay eligibility, agent history, checkpoint contracts, preprocessing, reward-safety regression, and pre-Redis commit validation: **42 passed, 0 failed, 0 skipped**.
- `dotnet build src\PokemonRedRL.sln --verbosity minimal`: **passed, 0 errors**. Existing package warnings remain: MessagePack 3.1.8 NU1902 advisory and the ControlPanel System.Drawing.Common NU1510 warning.
- Redis-backed commit/lock/replay integration cases, emulator checks, and resource-intensive capacity/soak tests were **not run**; they require isolated runtime resources and were excluded to avoid interference with S31.

## Acceptance Review

**Verdict:** Pass. No BLOCKER or HIGH findings.

- C1 is covered by the now-offline deterministic perturbation test; identical actor observations retain the same evaluation action while environment reports differ, and forbidden replay/parameter-server access throws.
- C2 is covered by replay eligibility cases for nonzero invalid-slot padding and reserved validity-mask bits.
- C3 is covered by the focused offline regression suite for existing agent history, checkpoint, preprocessing, replay policy, reward-safety, and pre-Redis commit validation checks.
- The solution build passed; the codebase map and project risk note were updated. Redis-dependent integration, live-emulator, and capacity/soak checks remain unrun as recorded above.

This is the required delegated acceptance review, not a human review.
