# ADR-0008: Copilot BMAD Skills

**ID:** ADR-0008
**Date:** 2026-12-28
**Status:** Accepted
**Supersedes:** None
**Story:** [S25](../stories/archive/S25-copilot-bmad-skills.md)
**Approval:** The user delegated S25 plan and architecture decisions for autonomous completion on 2026-12-28.

## Context and invariants

The existing 17 complete prompt procedures and their VS Code command names must remain usable. Copilot clients also need actual self-contained repository skills, not skill files that merely direct an agent to read the prompts. All existing BMAD approval and Git safety boundaries remain unchanged. Supported artifact types, invocation and client availability differ.

The approval-boundary statement above describes the original S25 decision.
[ADR-0010](ADR-0010-automated-bmad-delivery.md) subsequently introduces an
explicitly selected, work-item-scoped automated mode; the prompt/skill
generation and Git safety decisions in this ADR remain in force.

## Decision

Keep `.github/prompts/<name>.prompt.md` as complete, maintained procedures and generate `.github/skills/<name>/SKILL.md` as standalone copies with skill-compatible name and description metadata. The procedure body is identical, including all gates; `start-flow` routes to the representation appropriate to the invoking surface. A deterministic local check compares every generated skill with its prompt and fails on missing, extra or changed files. Prompt changes require regenerating and checking their paired skills in the same change; the check complements semantic review and client smoke tests rather than replacing them.

For the Local harness's duplicate slash suggestions, prefix each generated skill description with `Skill: ` while leaving its name, directory and complete procedure unchanged. Prompt names and descriptions remain unchanged. The label is ordinary portable description text, not a harness-specific metadata switch; users must select the labeled suggestion rather than assume an unselected same-name command chooses a particular representation. Verify that distinction in each relevant client; description labels do not establish which representation runs when a client omits the description or resolves a typed command automatically.

Preserve the seven persona bodies while using `.agent.md` filenames; update live references. Keep project-specific paths in `_bmad/config.toml`, and record documented support separately from observed client behavior. Do not preauthorize tools in skill metadata.

## Alternatives

- Thin prompt wrappers: rejected because the user requires complete working prompt procedures to remain.
- Manually maintain two unrelated bodies: rejected because approval gates could drift without a deterministic comparison.
- Prompt-only operation: rejected because it does not expose native project skills to other Copilot clients.

## Consequences and verification

Copies are intentionally committed so skill-capable clients can discover and load them without running a generator. Maintainers update prompts and regenerate the matching skills; verification fails closed on drift. Discovery, invocation, command collisions and unavailable environments must be reported per client and harness; static parity cannot prove client execution. Git archive, commit, push and merge remain separately governed by the BMAD procedures and current user authorization.
