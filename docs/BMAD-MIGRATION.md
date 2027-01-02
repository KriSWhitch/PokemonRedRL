# Active BMAD Planning Generation

The repository retains its BMAD-adapted Copilot workflow. The active Rust migration generation starts with Initiative I1 and proposed Epics E1–E10; no Stories or architecture ADRs are allocated. The reset is user-directed and does not rewrite previous records.

## Current paths and authority

- [`WORK_ITEMS.md`](WORK_ITEMS.md) and `_bmad/config.toml` define the active registry, ID sequence and document paths.
- Active records live in `docs/initiatives/`, `docs/epics/`, `docs/stories/` and `docs/adr/`; full-depth specs and new project artifacts use `_bmad-output/`.
- Previous initiatives, epics, stories, ADRs, work registries, project documents and BMAD evidence are under [`legacy/`](legacy/README.md). Legacy IDs are historical and do not reserve active I/E/S or decision-artifact IDs.
- [`BMAD-WORKFLOW.md`](BMAD-WORKFLOW.md) describes phase routing and validation. The canonical procedures remain paired in `.github/prompts/` and `.github/skills/`.

## Planning gates

Review the I1 outcome, PRD, current-state evidence and E1–E10 map before implementation planning. E2's proof-of-fit and architecture gates must resolve before creating the `rust/` workspace or decomposing Stories. The current package is Draft/Planned; do not treat the presence of an active record as PM or architecture approval.

The existing C#/.NET implementation remains at its current source paths as the legacy baseline until a verified cutover. Do not move source or protected runtime data as part of this documentation reset.

## Procedure maintenance

When a prompt changes, update its generated skill using `pwsh -NoProfile -File tools\bmad\Sync-Skills.ps1 -Write`, review the diff, then verify with `pwsh -NoProfile -File tools\bmad\Sync-Skills.ps1` and `pwsh -NoProfile -File tools\bmad\Test-SyncSkills.ps1`. The documentation-link checker scans active and legacy Markdown; repair moved links rather than excluding history.
