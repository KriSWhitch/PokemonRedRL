# ADR-0012: Continuous autonomous work

**ID:** ADR-0012
**Date:** 2026-12-29
**Status:** Accepted
**Supersedes:** [ADR-0010-automated-bmad-delivery.md](ADR-0010-automated-bmad-delivery.md)
**Story:** [S33](../stories/archive/S33-autonomous-bmad-workflow.md)
**Authority:** The user requested unattended autonomous project work; the
coordinator selected S33 Full/Automated. This is an agent decision, not a claim
that the user reviewed this ADR.

## Context and invariants

Per-item delegation leaves gaps at task selection, cross-scope corrections and
child handoffs. Real tool permissions, higher-priority instructions, explicit
user restrictions, evidence, data protection and traceable decisions remain
invariants. Prompt/skill generation and the existing registry are seed facts.

## Decision

Record a revocable standing project-work delegation in repository instructions.
Default to Automated for project work, select the route and resolve ordinary
decisions, including planning, hierarchy, scope and lifecycle, in that authority.
Explicit Manual or narrower instructions override it. Coordinators can make
and relay delegated decisions, but cannot grant platform permissions or
misrepresent decisions as human review. Keep work-item records and real review.

On completion or a blocker select independent ready registry work; if exhausted,
derive a bounded evidence-based improvement and register it. Record blockers
and avoid repeated attempts without changed evidence. Stop honestly when no
safe independent action is available. This is a procedure, not a scheduler or
a promise that a stopped session restarts.

Never bypass host permissions or protections, force-push, destroy user data,
publish ROMs or secrets, invent checks, or weaken success signals merely to
pass. Do not silently relax substantive outcomes; document and justify material
revisions, preserve evidence and distinguish unfinished work from completion.
Do not promote to main under this standing delegation.

## Alternatives

- Per-item authorization: rejected because it prevents unattended continuation.
- Unbounded autonomy overriding platform controls: rejected as impossible and
  unsafe. A manual override remains available.
- A new scheduler or service: unnecessary for the procedural change and cannot
  guarantee continuation when the host stops the session.

## Consequences and migration

New sessions read repository instructions and recover authority; older branches
must incorporate the change through their own safe integration flow. The
registry and work records document real decisions, blockers and evidence.
Static contract tests and generated-skill parity do not prove all clients will
obey instructions or grant tools access. Actual operations remain conditional.
