# S32 — Ten-agent learner update failure

**Status:** Done
**Parent:** I1 / E2; `epic/e2-rl-training-and-models` at `ee0115cd688b3049172c312e753182c34d383282`
**Branch:** `bug/s32-ten-agent-learner-update-failure`
**Route and authority:** Quick Flow, Automated, explicitly delegated for S32 by the user. Agent approval of this plan is not human review. Child delivery is authorized; the E2 session owns the immediate-parent merge and integrated rerun.

## Intent and acceptance

- **CAP-1:** Establish the mechanism behind the observed missing update, distinguishing an invalid test assumption from product behavior. A focused repeatable regression must demonstrate the diagnosed condition and its resolution; a passing retry alone is insufficient.
- **CAP-2:** Preserve the original pilot oracle: twice, ten independent CPU processes each complete 50 actual 32-record learner updates with a 2,000,000-byte replay budget, 42–64 retained records, and matching replay/index counts. Run each with a 6 GiB memory limit, no swap, six CPUs and `OMP_NUM_THREADS=1`; record peak memory and OOM counters.
- **CAP-3:** Preserve eligible replay and fail-closed reward/termination contracts, and verify changed behavior and the integrated solution.

## Constraints and non-goals

Use disposable isolated Redis and test containers; remove them after execution without touching existing containers or user data. Do not weaken assertions, count skipped updates as training, or assume a retry fixes the defect. Production reward, termination, live game qualification, sustained capacity, and E2 merge are outside this child flow.

## Steps

1. Reproduce and instrument the bounded failure, or construct a controlled reproduction linked to the observed failure path. Record evidence and alternatives without asserting an unsupported cause.
2. Add a focused regression that fails before the correction; implement the smallest correction consistent with the evidence and replay contracts.
3. Build, run focused regressions and two independent original pilot runs; capture outcomes, resource measurements, and cleanup.
4. Perform required acceptance review, archive and commit the reviewed changes, then push this branch. Hand off the resulting SHA to E2 for its merge and integrated check.

## Verification

Run the solution build and focused tests covering the diagnosed case and preserved eligibility, reward, replay, and index behavior. Execute the exact extended pilot test twice against isolated Redis under the stated cgroup limits. Record command outcomes and any unavailable evidence rather than treating missing checks as passes.

## Diagnosis

On the E2 tip, one unmodified pilot passed, but an instrumented disposable copy
reproduced the missing-update path: uniform returned 8, prioritized returned 31,
all 8 overlapped, and the distinct batch had 31 entries. A separate instrumented
run selected 32 from 48 indexed candidates but read only 31 while the writer
status was `updating` and the index again contained 48. The repository reads
selected stream entries individually without holding its write lock; a
concurrent budget trim can delete an entry between selection and reading. The
learner correctly refuses a partial batch; the original worker assertion
correctly detects that no update occurred. These observations establish this
failure mechanism in the reproduced pilot, not the uninstrumented historical
run's exact interleaving. Both diagnostic runs had zero cgroup OOM events.

## Implementation and verification

Both replay sampling methods now hold the existing distributed write lock across
index validation, selection and stream reads. A focused test simulates a
writer holding that lock across a stream/index mutation: it failed against the
original code and passes for both uniform and prioritized sampling after the
fix. Operations also fail instead of returning success if the 30-second lock
lease is lost; a focused test replaces the lock during sampling. Sampling still
returns fewer records when insufficient eligible data is available; the
trainer's full-batch check remains unchanged.

- `dotnet build src/PokemonRedRL.sln --no-restore`: passed; existing MessagePack
  advisory and System.Drawing warnings remain.
- Linux CPU focused replay, eligibility, checkpoint and reward tests against
  disposable Redis: 43 passed, 5 skipped (two worker-only entries, extended
  soak, live smoke and the separately executed extended pilot).
- Two independent original extended pilot runs each passed all existing
  assertions for ten workers × 50 real 32-record CPU updates. Run 1 retained
  48 records at 1,997,360 bytes, with peak cgroup memory 4,720,492,544 bytes;
  run 2 retained 48 at 1,997,360 bytes, with peak 4,634,710,016 bytes. Each
  used a fresh Redis and test container, 6,442,450,944-byte memory limit,
  zero swap, `cpu.max=600000 100000` and `OMP_NUM_THREADS=1`. Both reported
  zero `oom` and `oom_kill` events; stream and both index counts matched.
- Temporary Redis/test containers and the temporary test image were removed.
  The pilot is synthetic and does not qualify live game transitions, sustained
  capacity or production rewards.

## Acceptance review

**Verdict: Pass.** No blocker or high-severity finding. CAP-1 is supported by
the instrumented pilot and the failing-before/passing-after synchronization
regression; the historical failure did not retain per-sample diagnostics, so
its exact interleaving cannot be independently established. CAP-2's original
assertions and bounded conditions passed twice on the final implementation.
CAP-3 is supported by the focused replay, checkpoint and fail-closed reward
tests and solution build. The shared lock is released in `finally` on success,
failure and cancellation, and a lost lease fails the operation rather than
returning a potentially inconsistent sample. The existing lock is not renewed:
operations exceeding its lease fail and require caller-level recovery. No
production or sustained-capacity claim is made. The E2 session must still
perform the post-merge integrated check.
