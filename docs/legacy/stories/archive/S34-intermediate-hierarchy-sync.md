# S34 — Intermediate hierarchy synchronization

**Status:** Committed

**Route:** Quick, step-by-step; **mode:** Automated

**Parent:** Standalone; `development` at `0019ae7aed8d68b63555d98373dd113354634049`

**Branch:** `kriswhitch-s34-intermediate-hierarchy-sync`

**Authority:** The user-directed assignment authorizes this bounded procedure change and automated decisions. The agent selected this plan; it is not a claim of human review.

## Intent and acceptance

- **CAP-1:** Provide a distinct, explicitly authorized route to propagate reviewed, verified committed slices one immediate hierarchy level at a time without closing an unfinished parent. The procedure must require exact authorization, source and destination commits, clean worktrees, reviewed slice evidence, content/conflict review, preserved open status and acceptance, traceable documentation, non-force merge commits, verification, and confirmed remote heads.
- **CAP-2:** Preserve normal archive/merge rules. Stop on dirty work, unaccepted changes, conflicts, failed verification, unexpected ref movement, protection or permission failures. Check the workflow contract and prompt/skill synchronization with lightweight existing tooling.
- **CAP-3:** Reconcile the registry and relevant workflow documentation without claiming E3/E4/E5, S29, or S31 completion or integrating their branches.

## Constraints and non-goals

No E3/E4/E5 hierarchy integration, modification of their refs or worktrees, trainer/native/.NET workload, force-push, reset, stash, or data removal. Source commits must not be interpreted as accepted solely because they are committed or present in a parent branch. General delegation or silence alone is not operation-specific authorization.

## Steps and verification

1. [x] Define the independent procedure and route with exact authorization, slice and ref evidence, conflict and failure gates, post-push checks and immutable traceability.
2. [x] Extend the existing lightweight workflow contract checker to require the safety gates; regenerate synchronized skills.
3. [x] Run `Sync-Skills.ps1`, `Test-SyncSkills.ps1`, the documentation link checker on changed Markdown and `git diff --check`; proceed to acceptance review and archive via the appropriate BMAD phases.

Verification: the new contract check failed before the route was written and passed afterward; prompt/skill parity and changed-document links passed. Four absent ignored `runs/` links in PROJECT_SPEC were reported and skipped by the existing checker. No actual hierarchy merge or runtime workload was performed.

## Acceptance review

**Verdict: Pass with Notes (agent review).** CAP-1 traces from start-flow to the separate guide procedure and its authorization, immutable-ref, evidence, merge, documentation and remote-verification gates. CAP-2 is covered by the guide's explicit stop rules and the test-first contract/parity checks; the normal merge procedure is unchanged. CAP-3 is covered by the standalone registry entry and documentation reconciliation; no parent status was changed. Note: the lightweight contract test detects missing required wording, not actual Git execution; live synchronization is intentionally outside this Story. The existing checker skipped four absent ignored runtime-artifact links.
