# S33 — Continuous autonomous BMAD workflow

**Status:** Committed
**ID:** S33
**Depth:** Standard
**Flow:** Full
**Mode:** Automated
**Authority:** The user requested fully autonomous project work; the coordinator
selected standalone Full/Automated delivery through development and push.
Plan and architecture decisions are agent decisions, not human artifact review.
**Initiative:** None
**Parent Epic:** Standalone
**Parent Branch:** `development`
**Branch:** `kriswhitch-s33-autonomous-bmad-workflow`
**Created:** 2026-12-29

## Why

S28 delegates a single item but repeatedly requires a user to select work,
extend authority, approve cross-scope corrections, or answer child sessions.
The user wants unattended project improvement across work items and sessions.

## What

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Preserve a durable, revocable delegation for project work. | Repository guidance records the user's standing request, its provenance and precedence; fresh sessions and delegated children recover it without treating an agent decision as human approval. |
| CAP-2 | Enable autonomous decisions through the whole lifecycle. | Start, decomposition, planning, architecture, correction, build, review, archive, commit, push and merge continue under delegation, including hierarchy and scope changes, while explicit user restrictions and actual permissions prevail. |
| CAP-3 | Continue useful work after completion or a genuine blocker. | A deterministic selection procedure prioritizes ready registered work, records blockers and switches to independent work, and creates evidence-based improvements when existing work is exhausted; it terminates honestly if none is safe. |
| CAP-4 | Keep safety and evidence meaningful. | Guidance prohibits force-push, destructive loss of user data, publication of ROMs or secrets, fabricated checks and weakening success signals merely to pass; host permissions and user actions are never bypassed. |
| CAP-5 | Make active guidance consistent and testable. | Prompt/skill pairs synchronize; static contract checks cover guidance on startup, correction, child authorization, continuation, safety and explicit manual overrides; related personas and workflow docs agree. |

### Constraints

- Higher-priority instructions, host permissions, branch protections, explicit
  user restrictions and existing data ownership prevail over repository text.
- Preserve unrelated concurrent work and do not touch the main checkout or E2.
- Decisions and genuine evidence must be attributed accurately; historical
  approvals and scope limitations remain historical, not blanket current facts.
- Automated instructions cannot keep a client running after its session stops
  or cause a scheduler to exist; no runtime guarantee is implied.

### Non-goals

- Setting up a scheduler, changing platform permissions, or promoting to main.
- Publishing protected ROMs, secrets, or user data.
- Falsely passing tests or changing project success criteria to hide failures.

### Success signal

An agent can trace the user's durable authorization across new work, delegated
decisions and blockers through every active procedure without a routine human
gate, while static checks guard the documented safety and override boundaries.

## How

Architecture: record a successor to ADR-0010, preserving its history. Prompts
are authoritative procedures; generated skills mirror them. Instructions and
workflow guide supply entry-point and continuation rules; personas inherit them.

- [x] 1. Audit active guidance and record the standing authority and successor ADR.
- [x] 2. Update lifecycle, correction, decomposition, child handoff, continuation,
   personas and documentation; regenerate skills.
- [x] 3. Add focused behavioral contract checks and run synchronization, regression,
   diff and relevant documentation checks; inspect all remaining human gates.
- [ ] 4. Perform acceptance review, archive, commit and deliver to development subject
   to concurrent work, real permissions and safe integration.

## Risks and verification

| Risk | Mitigation |
|---|---|
| Persistent text is mistaken for permission to bypass platform rules. | State precedence and fail closed at actual permissions and protected actions. |
| Automated planning invents work or loops around blockers. | Prefer evidence-based ready work; record blocker, avoid repeated retries, stop when no independent safe work exists. |
| Concurrent IDs or registry changes conflict. | Recheck remote refs and registry before delivery; do not overwrite concurrent state. |
| Instructions appear consistent but an agent behaves differently. | Test textual contracts and synchronization; report that these do not prove execution across clients. |

### Implementation evidence

- The new contract regression failed before implementation on the missing
  standing-delegation text, then passed after the procedure updates.
- Prompt/skill synchronization verified all 17 pairs; its regression exercised
  mismatched, missing and unregistered pairs as well as autonomy contract markers.
- `git diff --check` passed. No .NET implementation changed, so the solution was
  not built. Static checks do not prove clients will execute or obey procedures.

### Acceptance review

**Verdict:** Pass with Notes, by the agent under delegated authority.
CAP-1 traces from repository instructions and ADR-0012 to start-flow and
coordinator handoffs; CAP-2 through startup, decomposition, correction and
lifecycle procedures; CAP-3 through the ready-work and blocker selection loop;
CAP-4 through safety, evidence and platform boundaries; CAP-5 through the guide,
personas, generated skills and static contract checks. No BLOCKER or HIGH
finding was identified.

**Note:** Contract checks test text and parity, not an unattended end-to-end
session or platform permission grants. A stopped client cannot be restarted by
these instructions. This is not a user review.
