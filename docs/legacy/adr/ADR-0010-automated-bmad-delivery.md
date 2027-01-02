# ADR-0010: Automated BMAD delivery

**ID:** ADR-0010
**Date:** 2026-12-29
**Status:** Superseded
**Superseded by:** [ADR-0012](ADR-0012-continuous-autonomous-work.md)
**Supersedes:** None
**Story:** [S28](../stories/archive/S28-automated-bmad-flow.md)
**Authority:** The user delegated the plan and architecture decisions for S28.

## Context and invariants

The complete BMAD prompt/skill pairs currently require repeated user approvals.
The user wants an automated Quick or Full route without repeated requests to
inspect results. Required review, truthful evidence, immediate-parent hierarchy,
protection of existing work, and platform permission boundaries remain invariant.
The existing generator and branch conventions are implementation seed facts.

## Decision

At start, distinguish Quick/Full delivery from Automated/Manual authorization.
Present the combined choices once and explain that selecting Automated delegates
the current work item's planning and lifecycle, including publishing and
immediate-parent integration, within stated restrictions. Persist the exact
item, route, mode, parent and authority in its work record; recover these on
resume, never borrowing authority from another item. Manual remains available.

Automated mode executes the same planning, architecture, verification and
review gates, makes bounded in-scope decisions and fixes, records evidence and
continues through archive, commit, push and immediate-parent merge. It never
describes the agent's decision as a human review or approval. Failure, uncertain
ownership, unsafe destructive operations, unavailable permission, protected
branches or unresolved conflicts block the relevant operation. Higher-priority
instructions, explicit user restrictions and real tool permissions always win.
Completing an item does not authorize closing its parent or beginning another.

Prompt procedures remain complete; skills are generated and checked from them
under ADR-0008. Active guidance and personas must agree. Existing worktrees and
branches keep their existing files until their owners deliberately incorporate
the new development commit; no automatic cross-branch mutation is implied.

## Alternatives

- Retain per-operation questions: rejected because it defeats unattended delivery.
- Treat all invocations as automated: rejected because it would silently broaden
  existing authorization and lose a manual route.
- Add an external workflow engine: rejected because the existing local records
  and procedures can carry the contract without a new runtime dependency.

## Consequences

The workflow records delegated decisions rather than manufacturing user approval.
Static parity and contract checks cannot establish runtime behavior across all
Copilot clients. Parent integration and publication remain contingent on actual
permissions, clean state, consistent refs, and successful checks.
