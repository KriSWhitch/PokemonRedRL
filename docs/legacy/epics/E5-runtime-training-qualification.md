# Epic E5: Runtime and Training Qualification

**ID:** E5
**Parent Initiative:** [Computer-Vision + RL Overhaul](../initiatives/I1-computer-vision-rl-overhaul.md)
**Tracking:** See [Work Items Registry](../WORK_ITEMS.md) for status, branch, dependencies, and next work.
**Owner:** E5 delivery owner, with emulator/evidence, learning/persistence and reliability expertise as assigned in each Story plan.

## Outcome

Qualify the real emulator-to-training path and sustained operating envelope so a researcher can use verified progress rewards, resume a rewarded playthrough safely, and understand the limits of long-running training. These are I1 completion gates, not a claim that the current implementation meets them.

## Boundaries and Dependencies

- E3/S10 owns the historical reduced-scope protocol contract; E5/S29 owns the deferred production runtime, actual transition and reward/termination qualification. Do not reopen or relabel completed S10.
- E2/S22 owns the reward contract and E2/S11 the learner; E5/S29 owns their qualified end-to-end use, not a replacement reward or policy design. E2/S13 owns baseline checkpointing; E5/S30 owns qualified reward-enabled resume. E5/S31 owns sustained native-memory and replay-capacity qualification; E4 retains general testing infrastructure and documentation ownership.
- E2's applicable S22, S11 and S13 deliverables must first be reviewed and integrated into I1 through their own authorized flow. Their presence on another branch is not delivery on I1. S29 depends on S10, S22 and S11; S30 depends on S29 and S13; S31 depends on S11 and S13 and can proceed independently of S29 when its baseline is integrated.
- Until S29 passes its gates, progress rewards and progress termination remain disabled for production; unsupported, stale, untrusted or discontinuous evidence fails closed. Planning this Epic does not enable them.
- Preserve images/own-history-only actor inputs, protected original saves and sessions, pinned identities, independently attributable evidence, and I1's existing success signals. Fixtures, endpoint snapshots and short smoke tests are not proof of actual transitions, full completion or long-term stability.
- New algorithm selection, unrelated emulator/UI features, automatic full-game mastery claims and closure of E3/E4/I1 are non-goals.

## Success Signals

1. A pinned, attributable runtime safely supplies fresh evidence across supported lifecycle and action paths; independently witnessed real badge, selected story and post-credits transitions drive exactly-once rewards and correct termination in an isolated playthrough, with failure and reload paths unable to manufacture progress.
2. A reward-enabled checkpoint resumes the same compatible logical playthrough with its achievement ledger and training state intact; a newly earned achievement pays once, previously paid achievements never pay again, and incompatible or interrupted restores fail safely.
3. Reproducible long-duration native-memory and finite replay-capacity measurements meet thresholds defined before execution for a declared representative ten-agent workload, or explicitly block acceptance with evidence. Reports include actual throughput, retention, storage and resource trends, device and configuration.
4. A declared, repeatable comparison across seeds and checkpoints measures how temporal context behaves under partial observability, with outcomes and limitations reported rather than inferred from a short smoke.

## Child User Stories

| ID | Story and owner | Intent | Done signal |
|---|---|---|---|
| S29 | Runtime evidence and progress qualification; emulator/evidence owner with E2 reward/learner owner | Qualify S10's deferred runtime and real transitions and enable verified progress rewards/termination only after evidence supports them. | Pin and attest build, ROM/read-map, process/session and producer identities; demonstrate a safe observation boundary and lifecycle/mutation coverage or explicit refusal, with correlated live action outcomes and freshness/continuity. In isolated working copies independently witness actual badge, `EVENT_GOT_STARTER` and post-credits transitions and verify all eight badge mappings and completion independent of badge count. Exercise end-to-end one-time payouts, unpaid baseline, repeated/stale/invalid reads, reset/load/reconnect and recovery, preserving fail-closed behavior and policy isolation. Enable rewards and termination only for qualified configurations after all gates pass; record reproducible evidence and do not treat unrelated State endpoints as a transition. |
| S30 | Reward-enabled resume qualification; E5 persistence/learner owner | Resume a qualified rewarded playthrough without losing or duplicating progress or corrupting training state. | With S29-qualified rewards and S13 checkpoints, test actual save/restart/resume of model, optimizer and applicable counters, RNG, versions, temporal state and playthrough ledger identity. A paid achievement remains unpaid after reload while a later newly earned achievement pays once; interruption, mismatch, corruption and incompatible versions reject before unsafe mutation. Verify reset/recovery and policy isolation; publish reproducible results. |
| S31 | Sustained native memory and replay capacity; E5 learning/reliability owner | Establish the sustainable training and replay envelope for a declared finite workload and measure temporal behavior under partial observability. | Before running, define duration, repetitions, representative ten-agent workload, finite memory/storage budget and quantitative pass/fail thresholds. Measure private/native memory over start, training, failure, cancellation and repeated disposal, demonstrating a bounded plateau rather than relying on a short CPU soak. Measure real replay bytes, sequence retention/eviction and read/write throughput at the declared workload against the budget; measure peak GPU VRAM when applicable or record it as a blocker. Validate replay/encoder version and gradient correctness. Define a repeatable temporal-context comparison across seeds and checkpoints, report its measurements and limitations, and publish resource measurements and limits. |

## Delivery

The reserved Epic branch is `epic/e5-runtime-training-qualification`, based on `initiative/i1-computer-vision-rl-overhaul`. S29, S30 and S31 were reserved by this decomposition. Each Story needs its own scoped delivery authority, plan and acceptance review. Establish thresholds before collecting evidence, preserve unsuccessful results and stop on unresolved failures.

On 2026-12-29, the E5 startup agent selected the Full route and Automated mode under the standing project delegation in ADR-0012, with the coordinator's explicit scope limited to Epic activation and publication. The parent baseline is I1 commit `32e6b99caa8720b1001df93760dc1579c9045a73`. This decision is not a human approval or qualification result.

S29 uses the assigned app branch `kriswhitch-s29-runtime-qualification` rather than its originally reserved Git branch name. The host mapping, assignment and E5 base commit are recorded in [WORK_ITEMS](../WORK_ITEMS.md#s29-host-branch-mapping-2026-12-29); its ID, scope and qualification signals are unchanged. Its 2027-01-02 preservation checkpoint is merged into this Epic as incomplete WIP under explicit user direction. The checkpoint contains partial identity and ledger safeguards and experimental diagnostic and visual-commit preparation; it is not a completed Story, a final acceptance review, or evidence of qualified runtime transitions. S29 remains In Progress and CAP-1 through CAP-5 remain open. Redis integration for the visual candidate and producer, lifecycle, real-transition and learner gates remain unverified; production rewards and termination remain disabled.

S31 is Planned and has no implementation branch; the former local alias pointed only to the E5 activation commit. S30 has not been created. E5 remains In Progress, with all qualification and capacity gates open.
