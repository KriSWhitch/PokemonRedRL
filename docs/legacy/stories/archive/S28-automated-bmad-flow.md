# S28 — Automated BMAD delivery

**Status:** Committed
**ID:** S28
**Depth:** Standard
**Flow:** Full
**Mode:** Automated
**Authority:** The user delegated all plan, design, implementation, review,
archive, commit, push and immediate-parent merge decisions for S28. The
coordinator forwarded this authorization; agent decisions are not human review.
**Initiative:** None
**Parent Epic:** Standalone
**Parent Branch:** `development`
**Branch:** `kriswhitch-s28-automated-bmad-flow`
**Created:** 2026-12-29

## Why

The existing BMAD workflow repeatedly pauses for approval and asks the user to
inspect results even when they want autonomous delivery. The user delegated the
decisions and lifecycle operations for this task and requested a selectable,
automated route for future tasks.

## What

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Let a user select an automated Quick or Full delivery route once at start. | Start/resume records the chosen route and autonomous authority for the specific work item, applies it across phases and resumes, and retains an explicit non-automated route. |
| CAP-2 | Complete the chosen lifecycle without routine user confirmation. | Planning, architecture, build, review, archive, commit, child push, immediate-parent merge and parent push continue in order under the recorded authority; no user approval or inspection is falsely attributed. |
| CAP-3 | Preserve reliable validation and bounded safety. | Automated delivery performs actual required checks and review, fixes in-scope findings, stops on unresolved blockers, preserves unrelated changes, avoids force pushes or destructive operations, and respects higher-priority permissions and branch protection. |
| CAP-4 | Make all active guidance consistent and maintainable. | Relevant prompts, generated skills, personas and workflow documentation agree; all 17 prompt/skill pairs pass synchronization and its regression checks. |
| CAP-5 | Preserve branch isolation and communicate adoption. | S28 is standalone from development, does not alter E2, and explains how existing Initiative/Epic branches receive the updated procedures without silently rewriting them. |

### Constraints

- The user has delegated plan, architecture, build, archive, commit, push and
  merge decisions for S28. Record delegated decisions as such, not as specific
  human review or approval of generated text.
- S27 is already allocated on a concurrent branch; S28 is the next available ID.
  The app-managed branch name is retained instead of renaming it with raw Git.
- Authorization is limited to the selected work item and its recorded immediate
  parent; do not assume authority to close parent work or promote `main`.
- Always honor higher-priority instructions, actual tool permissions, and
  explicit user restrictions. Never claim these documents override them.
- Keep review, test evidence, safe Git checks, and prompt/skill synchronization.

### Non-goals

- Closing or modifying E2, integrating its unpublished work, or changing the
  status of S13 or S22 in this standalone branch.
- Force-pushing, deleting branches or data, silently resolving uncertain
  conflicts, or changing protected ROMs, saves, models or user work.
- Claiming all clients execute skills identically or that checks were run when
  they were not.

### Success signal

The selected route survives phase handoffs, the documented full automated
delivery path contains no mandatory routine human confirmation, manual mode and
hard safety boundaries remain explicit, and the repository checks pass.

## How

### Architecture notes

The user-delegated architecture decision is [ADR-0010](../../adr/ADR-0010-automated-bmad-delivery.md).
Extend the existing start-flow contract and complete prompt procedures; retain
the deterministic prompt-to-skill generator and project-local records. Phase
procedures inherit the recorded work-item mode, while standalone invocations do
not silently acquire automated authority. No runtime, package, emulator,
protocol or storage dependency is introduced.

### Steps

- [x] Audit current approval, resume, safety, and lifecycle instructions.
- [x] Update start-flow, phase procedures, personas and documentation with
  scope-bound automated and manual behavior, including resume and blockers.
- [x] Regenerate and review skills; test synchronization and representative
  end-to-end textual contracts, including failure and manual-mode boundaries.
- [x] Run required acceptance review and prepare the archive.
- [ ] Publish and integrate into the immediate parent as permitted.

### Risks and verification

| Risk | Mitigation |
|---|---|
| Mode is lost or silently applies to another task. | Record it in the active work record; require an explicit selection on start and exact-ID recovery on resume. |
| Automated permission bypasses safety or host approval. | Explicitly subordinate it to higher-priority constraints, tool permissions, protection, and destructive-operation boundaries. |
| A phase reintroduces approval pauses. | Audit all routed prompts, personas and process guidance; check both manual and automated paths. |
| Concurrent S27/development changes conflict. | Recheck remote and allocated IDs before delivery; integrate only cleanly and do not touch the other worktree. |
| Old work branches retain old workflows. | Document deliberate synchronization from development subject to their own ownership and constraints. |

Verification: run `tools/bmad/Sync-Skills.ps1`, `tools/bmad/Test-SyncSkills.ps1`,
focused workflow contract checks, and `git diff --check`; inspect relevant
phase instructions and record limitations. Documentation-only workflow changes
do not require a .NET build.

### Implementation evidence

- The synchronization check verifies 17 complete prompt/skill pairs.
- The synchronization regression exercises altered, missing and unregistered
  files, and checks representative automated/manual lifecycle markers.
- Static inspection traces choice and saved authority from start-flow through
  plan, build, review, archive, commit and immediate-parent merge. It does not
  prove model compliance or execute autonomous Git operations in a client.
- `git diff --check` passes. The .NET solution is unchanged and was not built.

### Acceptance review

**Verdict:** Pass with Notes, by the agent under the user's delegated authority.
CAP-1 and CAP-2 trace the selected work-item mode through start, planning,
review and the separate lifecycle phases. CAP-3 retains checks, non-force Git,
permissions and blocker boundaries. CAP-4 is covered by the 17-pair check,
regression fixture and active guidance inspection. CAP-5 is covered by the
standalone branch and explicit branch-adoption guidance; E2 was not changed.
No BLOCKER or HIGH finding was identified.

**Note:** Static contract checks and the loaded skills do not demonstrate
end-to-end autonomous behavior in every client or prove tool permissions.
This limitation is accepted under the delegated S28 authority, not as human
verification. Actual integration still depends on parent worktree availability.
