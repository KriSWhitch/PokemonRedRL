---
name: bmad-archive
description: "Skill: Archive a completed Story, Epic, Initiative, or a dispositioned brainstorm artifact. Verifies lifecycle prerequisites; never stages, commits, merges, or pushes."
---

# BMAD Archive

Archive one completed work record before it is committed and merged into its parent, or archive one dispositioned brainstorm artifact. This prompt owns record movement or canonical-record creation and archive metadata only. It never stages or commits, creates or merges branches, pushes, or deletes branches.

Recover the exact work item's recorded mode and authority or the standing delegation under `/start-flow`'s automated delivery contract. Automated mode performs the same prerequisites and archive edits without routine approval, then continues to commit. Approval requests below apply to Manual mode; the standing delegation also covers dispositioned brainstorms.

## Preconditions

For a `BR-<4-digit-sequence>` target, use the dedicated **Archive a Brainstorm Artifact** route and skip work-item branch/review/child-completion checks; mode and ID/citation validation still apply.

1. Read `_bmad/config.toml`, `[paths].work_items_file`, and the ID registry at `[ids].registry_file`. For a BR target, resolve only the artifact and citation paths; for a work-item target, resolve its record, parent, children, status, and dependencies from WORK_ITEMS and verify the ID/filename against the parent list. Archive preserves existing IDs and filenames; it never allocates replacements.
2. For work-item archives only, verify the current branch matches the work record. For a Story archive, a passing review and its expected implementation diff may be present; unrelated changes are not allowed. For Epic/Initiative closure, require a clean worktree before archive edits. BR artifacts do not require a matching branch or work-item review.
3. If any precondition fails, explain the blocker and stop without changing files.
4. Identify the exact archive/status/path changes. In Manual mode wait for approval; in Automated mode proceed under the recorded authority.
5. Complete Documentation reconciliation for work-item records and affected parent/child links using verified facts. Confirm each changed Markdown link target exists and run `pwsh -NoProfile -File tools\bmad\Test-DocumentationLinks.ps1 -Path <changed-markdown-files>` before moving or creating a canonical record. Do not update completion status ahead of its owning commit phase.

## Archive a Brainstorm Artifact

Use this route for an identified, dispositioned brainstorm, including one selected under the standing delegation.

1. Read the artifact and verify its `BR-<4-digit-sequence>` ID and filename against `[ids].registry_file`.
2. Archive only when its status is `Incorporated` or its disposition is explicitly `Not pursued`, and the outcome/rationale is recorded. An `Active` or unresolved brainstorm must first be dispositioned through `/bmad-brainstorm`.
3. Identify the move from `[paths].brainstorm_dir` to `[paths].brainstorm_archive_dir`, preserving the ID and filename, and list every known citation to update. In Manual mode wait for approval; in Automated mode record the decision.
4. Move only that artifact and update its Project Spec artifact-register row, canonical path, and known citations. Set the artifact status to `Archived — Incorporated` or `Archived — Not pursued`, preserving its disposition. Do not change delivery status in WORK_ITEMS or copy brainstorm options into authoritative project decisions; the consuming Initiative/Epic/Story/ADR owns accepted decisions.
5. Report the archived BR ID/path. Do not commit, create branches, or update delivery statuses. Stop here; do not continue into **Archive by Work Level** or **Complete the Archive**.

Do not physically archive ADRs. An obsolete decision remains in `[paths].adr_dir` with `Status: Superseded` or `Deprecated` and a successor/reason link; use `/bmad-architecture` to record that transition.

## Archive by Work Level

### User Story or Bug

- Require a passing `/bmad-review`. The reviewed implementation and story plan may still be uncommitted; verify their diffs match the approved plan and do not stage or commit them here.
- Determine planning depth from the configured artifact location: a `spec-<S-ID>-<slug>` directory under `[paths].full_specs_dir` is Full; a plan under `[paths].stories_dir` is Light or Standard. Do not infer depth from the Quick/Full delivery route. Confirm the ID and parent match the branch's flow metadata.
- Leave completion statuses unchanged until `/bmad-commit` succeeds. Preserve the plan's current review status.
- For Light/Standard depth, confirm the `<S-ID>-<slug>.md` plan is under `[paths].stories_dir`, then move it without staging to `[paths].story_archive_dir`, preserving its filename and existing behavior. Update links affected by the move; `/bmad-commit` stages the reviewed move later.
- For Full depth, confirm the kernel is `<paths.full_specs_dir>/spec-<S-ID>-<slug>/spec-<S-ID>-<slug>.md` and the folder and kernel filenames carry the same ID. Leave the full spec folder and every companion at their existing paths. Create a concise canonical record at `[paths].story_archive_dir/<S-ID>-<slug>.md` with the ID, title, current review status, parent, branch, `Depth: Full`, a relative link to the spec kernel, and relative links to each companion declared by the kernel. Update WORK_ITEMS to point to this canonical record. Do not copy the full spec into the record.
- Do not move Full-depth specs or any other artifacts under `[paths].full_specs_dir`; they remain durable project records.

### Epic

- Require every non-historical child Story to be committed, archived, and merged into this Epic branch. Verify each recorded Story branch is an ancestor of `HEAD` with `git merge-base --is-ancestor <story-branch> HEAD`.
- Verify the Epic's own acceptance signals on the integrated branch using its documented cross-story checks; child Story reviews do not prove the combined Epic works. If the verification strategy is missing, stop and use `/bmad-test-design`; if the checks are defined but not executed or failing, return to `/bmad-build`. Retry archive only after the accepted checks pass.
- Recommend `/bmad-retrospective` after child integration to inspect cross-story findings and follow-up actions. It is an optional Epic-level learning step, not a per-Story gate.
- Record the Epic's canonical archive path in WORK_ITEMS; leave its completion status unchanged until `/bmad-commit` succeeds. Update the parent Initiative's link only if the Epic's canonical path changed; do not write status fields into either record.
- Resolve `[paths].epics_dir` and `[paths].epic_archive_dir`; create the archive directory if needed, then move the existing `E<n>-<slug>.md` record without staging (for example, with PowerShell `Move-Item`), preserving its ID-prefixed filename; update relative links affected by the move. `/bmad-commit` stages the reviewed move later.

### Initiative

- Require every child Epic to be archived and merged into this Initiative branch. Verify each recorded Epic branch is an ancestor of `HEAD`.
- Verify any Initiative-level success signals and cross-Epic integration evidence documented by the project; do not infer them from child Epic completion alone. If criteria or scope are missing or invalidated, stop and return to `/bmad-decompose` or `/bmad-correct-course` before closure.
- Record the Initiative's canonical archive path in WORK_ITEMS; leave its completion status unchanged until `/bmad-commit` succeeds. Update its own record to point to the archived location without adding a status field.
- Resolve `[paths].initiatives_dir` and `[paths].initiative_archive_dir`; create the archive directory if needed, then move the existing `I<n>-<slug>.md` record without staging (for example, with PowerShell `Move-Item`), preserving its ID-prefixed filename; update relative links affected by the move. `/bmad-commit` stages the reviewed move later.

Children marked historical/baseline in WORK_ITEMS are complete baseline work and do not require new branch merges. Use the status vocabulary defined in WORK_ITEMS; never archive a parent while any active child remains incomplete or unmerged.

## Complete the Archive

1. Perform only the approved record move or canonical-record creation and archive metadata/status/link updates. Do not edit implementation code or the full spec/companions.
2. Inspect the exact changed paths and `git diff`; run `git diff --check` and the Documentation reconciliation link check for changed Markdown records.
3. Report the archived paths and state that all archive changes remain uncommitted for `/bmad-commit`.

Finish this phase here. `/bmad-commit` commits the reviewed implementation plus archive changes; `/bmad-merge` follows only after that commit succeeds. Automated mode continues without a new user request.