# S27 — Full Flow Story Archive Contract

**Status:** Done
**ID:** S27
**Type:** Bug
**Flow:** Quick
**Depth:** Standard
**Initiative:** I1 — Computer-Vision + RL Overhaul
**Parent Epic:** E2 — RL Training and Models
**Parent Branch:** `epic/e2-rl-training-and-models`
**Branch:** `bug/s27-full-flow-story-archive`
**Created:** 2026-12-28

## Why

`/bmad-archive` currently expects every Story plan to be in `docs/stories/`, so it cannot archive a Full-depth plan stored in `_bmad-output/spec-S<n>-<slug>/` without violating the rule that full specifications and companion artifacts remain there. Add a lightweight canonical archive record for Full-depth plans while retaining the existing plan move for Light and Standard depth.

## What

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Archive a Full-depth Story without moving its detailed plan or companion artifacts from `_bmad-output`. | The archive creates `docs/stories/archive/S<n>-<slug>.md` as a concise canonical record linking to the preserved full spec and companions; their paths remain unchanged. |
| CAP-2 | Preserve existing archive behavior for Light and Standard plans and protect lifecycle gates. | Light/Standard plans are still moved to the story archive; review, branch/parent, status, approval, staging, commit, push, and merge responsibilities remain unchanged. |
| CAP-3 | Keep the archive lifecycle contracts consistent across prompts, skills, and project guidance. | Archive/commit/merge procedures, repository instructions, and the BMAD guide agree; prompt/skill synchronization and its focused checks pass. |

## Constraints

- Select Full depth by the spec folder's location under configured `[paths].full_specs_dir`, not by the Quick/Full delivery route; planning depth and delivery route are separate dimensions.
- Resolve artifact locations from `_bmad/config.toml [paths]`.
- The canonical archive record must be ID-prefixed and link to the detailed spec and relevant companions without duplicating or moving them.
- Do not change S11's scope, status, dependencies, or implementation session.

## Non-goals

- Do not move, copy, delete, or rewrite full specs or companion artifacts under `_bmad-output`.
- Do not change Light/Standard plan storage or archive behavior.
- Do not stage, commit, push, merge, or integrate E2 into I1 or `development`.

## Success Signal

A Full-depth Story can pass the unchanged `/bmad-review` and archive approval checks, receive a canonical record under the configured Story archive directory, and retain its detailed spec and companions in `_bmad-output`; Light/Standard archive flows and all subsequent commit/merge gates remain unchanged.

## Steps

- [x] Update the archive procedure to create a lightweight canonical record for Full-depth plans while retaining the existing Light/Standard move.
- [x] Align commit and merge procedures with the canonical archive record and preserved full-spec location.
- [x] Regenerate paired skills from prompts and update the BMAD guide and repository instructions.
- [x] Verify prompt/skill parity, the repository's synchronization checks, link/path behavior, and `git diff --check`.

## Verification

- [x] Run `pwsh -NoProfile -File tools/bmad/Sync-Skills.ps1 -Write`, review generated skills, then run `pwsh -NoProfile -File tools/bmad/Sync-Skills.ps1`.
- [x] Run `pwsh -NoProfile -File tools/bmad/Test-SyncSkills.ps1`.
- [x] Verify Full-depth archive references preserve the spec and companions, Light/Standard still move the plan, and lifecycle/permission gates remain present in all three procedures.
- [x] Run `git diff --check`.

No live archive run was performed: the workflow is prompt-driven, no Full-depth spec fixture exists on this branch, and S11's separate session was explicitly left untouched. The new path and gate behavior was checked against the procedure text and synchronization tests.

## Risks

Confusing Full Flow delivery with Full planning-artifact depth could change Light/Standard behavior; determine depth from the configured artifact path.
