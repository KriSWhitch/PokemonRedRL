---
name: bmad-commit
description: "Skill: Commit reviewed implementation with prepared archive/status changes and publish it according to the recorded delivery mode. Never archives or merges."
---

# BMAD Commit — Record Approved Changes

Commit the reviewed implementation and archive changes prepared by `/bmad-archive`. Recover the exact item's mode and authority under `/start-flow`'s automated delivery contract. In Automated mode commit and publish the reviewed child without routine confirmation, then continue to merge. In Manual mode retain the separate approval gates below. This command does not move/archive records or merge branches.

## Preconditions

1. Read the repository instructions and resolve the current plan/work record, ID registry, and `[paths].work_items_file` from `_bmad/config.toml`. Confirm the ID matches across the Light/Standard archived plan or, for Full depth, the canonical archive record and the spec folder/kernel filenames, parent registry, and current branch; stop on mismatch rather than changing the ID during commit.
2. For implementation changes, require a passing `/bmad-review` verdict. Parent-only archive commits may rely on `/bmad-archive`'s completed-child checks.
3. Require `/bmad-archive` to have prepared the archive/status changes for this work level.
4. Run the project's documented verification commands when applicable. Do not invent a build or test command.
5. Verify the required Documentation reconciliation is included for facts changed by this delivery, and validate changed Markdown links with `pwsh -NoProfile -File tools\bmad\Test-DocumentationLinks.ps1 -Path <changed-markdown-files>`.
6. Inspect `git status`; preserve unrelated changes. Stop on merge conflicts, detached HEAD, or ambiguous worktree ownership.

## Review the Proposed Commit

1. Summarize changed paths and both unstaged and staged diffs. Call out generated, licensed, large, or otherwise restricted files according to repository instructions.
2. Select a Conventional Commit type and scope from the actual diff and project conventions. Include the stable work-item ID in the subject/body when the repo's commit convention supports it; do not use a fixed component-scope list from this prompt.
3. Reference the canonical work record using its current path after archive, resolved from `_bmad/config.toml [paths]`. For Full depth, also identify the detailed spec kernel and companions that remain under `[paths].full_specs_dir`.
4. Determine the exact commit message and paths to stage. In Manual mode show them and obtain approval before staging or committing; in Automated mode record them and proceed under the item's delegated authority.

## Commit

1. Update the approved plan and WORK_ITEMS row to the committed/done statuses defined by this project's workflow. For Full depth, update the canonical archive record and WORK_ITEMS while leaving the full spec and companions at their existing paths. On successful commit, set work-item status to `Done` and branch state to `Committed; awaiting merge`. Preserve any parent state that `/bmad-archive` prepared; do not copy status tables into PROJECT_SPEC.
2. Stage only the reviewed implementation, plan/spec and its approved companion changes, canonical archive record, and required status/link changes. Never use `git add -A` or stage unrelated user changes by default.
3. Inspect the staged diff and confirm it contains exactly the approved paths. Commit with the approved message.
4. Report the resulting commit hash and exact remote branch target. In Manual mode obtain separate approval to push; in Automated mode proceed under the recorded authority. Use `git push --set-upstream <remote> <branch>` for a branch without an upstream, or `git push` for its existing upstream. Never force-push. If the remote has diverged, stop and report it.
5. If any step fails, stop and report the failure; do not silently repair unrelated changes.

Do not move files, archive records, or merge here. If push is declined or blocked, leave the branch committed locally and do not merge until it is published. After a successful push, continue to `/bmad-merge` in Automated mode or suggest it in Manual mode.

## Publish an Existing Commit

If the work item is already committed and the worktree is clean, this prompt may be run again solely to publish the existing branch. For this route, do not require new archive/status edits or create another commit; verify the passing review, canonical archived work record, its linked Full-depth spec and companions when applicable, current branch, and existing commit. Record the exact remote target and apply the item's mode to authorization. Do not create an empty or metadata-only commit just to push. Use the same non-force push rules above.
