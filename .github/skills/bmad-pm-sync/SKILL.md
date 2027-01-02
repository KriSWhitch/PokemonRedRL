---
name: bmad-pm-sync
description: "Skill: Synchronize an explicitly user-approved PM planning slice from an open Initiative into its configured base without closing the Initiative."
---

# BMAD PM Slice Synchronization

Propagate one explicitly user-approved PM planning checkpoint from an open Initiative to its configured base. This is a dedicated source-checkpoint and intermediate-sync route; it does not archive or complete an Initiative, Epic, Story, or implementation phase.

Use this procedure only when the user explicitly authorizes the exact PM slice, source-to-destination integration, and required source/destination publication. Do not infer authority from standing delegation, an agent decision, an approval of a different scope, or a branch name. In Automated mode, execute the user's recorded authorization without routine re-approval. If any pre-commit scope, status, review, verification, ownership, or source-ref condition fails, stop without staging, committing, switching, merging, or pushing. If a later source publication fails after the source checkpoint commit, preserve that commit and stop before destination changes.

## Eligibility and scope

1. Read repository instructions, `_bmad/config.toml`, `docs/WORK_ITEMS.md`, the active Initiative, its PRD/current-state/migration records, and `docs/BMAD-WORKFLOW.md`.
2. Confirm the Initiative is active and open, the PM package is explicitly marked user-approved, the user authorization names the configured base destination, and no architecture or implementation approval is inferred.
3. This route is restricted to PM-stage planning documents and the directly required BMAD prompt/skill/test/navigation updates. It must not include production code, runtime changes, architecture decisions or accepted ADRs, Stories, protected ROM/save/model data, or unrelated changes. Keep the Initiative open and all unstarted Epics Planned.
4. Record in the Initiative and WORK_ITEMS the exact approved scope, approval provenance/date, current Initiative state, and that this route is PM-slice synchronization rather than closure. Do not alter acceptance signals or mark any item Done.

## Review and verify the source slice

1. Record the current branch name as an assigned source ref; do not rename a host-assigned branch. The ref label does not change the active Initiative ID. Never push through an upstream shorthand: always specify both the configured remote and exact source ref.
2. Inspect `git status --short --branch`, the complete staged and unstaged diffs, and every untracked path. Build an explicit path allowlist for this authorized PM slice. If any path is unrelated, protected, unexplained, or outside that allowlist, stop and preserve all changes.
3. Review the proposed slice against the user's exact approval and the Initiative/PRD acceptance contract. User PM approval is evidence only for the named product baseline, requirements, migration strategy, and proposed Epic map; it is not architecture approval or code review.
4. Run the checks applicable to the slice. For prompt/skill changes, run `pwsh -NoProfile -File tools/bmad/Sync-Skills.ps1 -Write`, then `pwsh -NoProfile -File tools/bmad/Sync-Skills.ps1` and `pwsh -NoProfile -File tools/bmad/Test-SyncSkills.ps1`. Run `pwsh -NoProfile -File tools/bmad/Test-DocumentationLinks.ps1`; run `git diff --check` and `git diff --cached --check`. Record skips and failures as unverified/failed; do not weaken a check.
5. Stage only the reviewed allowlisted paths, using explicit path arguments; never use `git add -A`. Inspect the complete staged diff and verify that no pre-existing staged change was omitted or silently replaced. If the staged snapshot differs from the reviewed scope, stop before committing.

## Create and publish the source snapshot

1. Confirm `HEAD` is the recorded source base and has not moved since scope review. Confirm the source branch name is not the configured destination branch.
2. Create an ordinary commit for the complete approved source snapshot, using a Conventional Commit subject that identifies the Initiative and PM sync. Include the repository's required Copilot co-author trailer. Do not amend or force-push.
3. Fetch the exact source and destination refs. If a remote source ref already exists, require its fetched tip to be an ancestor of the new source commit; otherwise stop on divergence or unexpected movement. Publish only the source ref with an explicit non-force refspec, for example `git push <remote> HEAD:refs/heads/<source-branch>`. Never allow the current branch's upstream to redirect this push to the destination.
4. Fetch again and record the immutable full source SHA and destination-before SHA. Require the source remote ref to equal the source SHA. If publication fails, stop before destination changes.

## Prepare a clean destination checkout

1. Use the configured default base branch and remote from `_bmad/config.toml`; do not guess another target.
2. Do not inspect, switch, clean, or modify the user's primary checkout. If the base branch is already checked out there, create a separate clean checkout under D: (a separate clone is acceptable) and check out the exact destination branch there. Resolve a new, unused D: path first; never reuse or overwrite an existing directory. Do not use `--force`, `--ignore-other-worktrees`, stash, reset, or clean.
3. In that destination checkout, require an empty tracked and untracked status, the exact configured destination branch, and `HEAD == freshly fetched <remote>/<destination>`. Record the full SHA. If a clean D: destination checkout cannot be obtained without affecting another worktree, stop without changing destination refs.
4. Verify the fetched source ref still equals the recorded source SHA and is reachable from that ref. Inspect the complete source-only commit range and diff from the merge base. Every changed path and behavior must be within the approved allowlist and the user-authorized slice. Stop on unexpected commits, mixed scope, a changed remote, or ambiguity.

## Merge as an open-Initiative checkpoint

1. Recheck source and destination remote SHAs immediately before integration. Start `git merge --no-ff --no-commit <recorded-source-SHA>` only in the clean destination checkout. On any conflict, stop and preserve the conflict state; never guess, abort, reset, or push.
2. Inspect the complete merge result. Update only evidence-backed PM sync metadata in WORK_ITEMS: record that the approved PM slice is synchronized to the configured base and link the integration record through the merge commit. Keep the Initiative open and PM-approved, keep architecture/proof-of-fit pending, and keep E1–E10 Planned. Do not move records to archive paths, allocate Stories, or alter other status fields.
3. The merge commit message must record the source branch/ref, full source SHA, configured destination ref, full destination-before SHA, the exact authorized PM scope, the approval provenance, and explicit non-closure state. Use an ordinary `--no-ff` merge commit and include the required Copilot co-author trailer.
4. Run all applicable approved-plan checks, the focused Markdown link check for changed records, `git diff --check`, and `git diff --cached --check`. Inspect the complete staged result before committing. Any failure stops publication.
5. Immediately before pushing, fetch and require the remote source and destination refs still equal their recorded SHAs. Push only the configured destination branch, non-force. If either ref moved or push fails, stop; do not retry blindly.
6. Fetch and verify the remote destination equals the merge commit, the source ref still equals the source SHA, and the destination checkout is clean. Report source SHA, destination-before SHA, merge SHA, verification, publication result, and remaining open gates.

## Non-closure boundary

This route is not `/bmad-archive`, `/bmad-commit`, or `/bmad-merge` and cannot be used to bypass their prerequisites for completed Story/Epic/Initiative delivery. It synchronizes only the approved PM planning slice. All normal acceptance, archive, commit, and upward-merge requirements remain unchanged. Architecture work starts only in a subsequent authorized flow after this synchronization is verified.
