# S26: Safe S10 historical archive

**Status:** Committed
**ID:** S26
**Flow:** Quick
**Initiative:** None
**Parent Epic:** Standalone
**Parent Branch:** `development`
**Branch:** `kriswhitch-s26-s10-historical-archive`
**Created:** 2026-12-28

## Intent and acceptance

Preserve useful, publishable historical variants from the S10 Git tree without replacing active files or misrepresenting excluded data as backed up.

- Inventory every path in source commit `6c843d646170e2bb29813ee3cf0a142bf99db7d8` against the pinned development baseline, distinguishing identical, moved, archived and excluded material, with a reason for each exclusion.
- Preserve publishable, different historical source and document variants under a clearly historical root directory, without making archived agent instructions active. Verify the copies against their source blobs.
- Do not add ROMs, saves, databases, local configuration, secrets, personal identifiers, raw run logs or generated build artifacts. Where a text variant contains local paths and safe publication is uncertain, exclude the original and say so.
- Record the existing research archive and the untracked/ignored-data limitation. No statement should imply that excluded material is backed up remotely.
- Validate the manifest against both Git trees and the archive, run `git diff --check`, update the codebase map, and complete acceptance review before archival and commit.

## Constraints and non-goals

- Never alter the original S10 worktree or overwrite an active file with its historic variant.
- No emulator, training, application behavior, or general workflow change.
- A user-approved one-time exception uses this app-managed branch name instead of `story/s26-...`; normal BMAD branch naming remains unchanged.
- User delegated approval of the lifecycle and authorized a non-force publication to `origin/development`; no pull request was requested.
- This is a Quick Flow; application architecture and runtime integration remain unchanged.

## Steps

- [x] Compare all tracked source paths with the pinned development tree and classify protected material.
- [x] Preserve eligible differing variants, record every path and explain exclusions.
- [x] Verify coverage, bytes, public-data boundary and map; record the acceptance verdict.
- [ ] Archive this reviewed plan, commit, and integrate into the unchanged remote parent without touching the user's checkout.

## Verification

Use the source commit and pinned baseline as the inventory oracle; independently check every manifest row, every copied blob, and excluded classes. Run `git diff --check` and verify the actual remote parent before publication. The baseline `dotnet build --no-restore` cannot run in this clean worktree without restored NuGet assets; these archive-only changes do not alter the solution.

## Implementation evidence

- The source tree has 307 entries: the inventory identifies 245 existing, seven moved, 25 archived and 30 excluded. Of the 80 paths changed in the source commit, 64 match the same baseline path, 15 differ and one is absent at its old path.
- The verifier checks all 307 entries against both locally available trees and the source parent, checks all 25 archive bytes against their source blob IDs, and rejects an intentionally modified archive copy.
- Six non-identical source paths are excluded: the historical S10 plan, project overview and native README contain local paths; a save and two local configuration files are protected. Other excluded baseline-identical assets are not copied either. Ignored run data, raw logs, builds and original protected data are not backed up here.
- The project map identifies the archive and its per-file inventory. Archive files carry a historical suffix and are not active instructions or solution inputs. The pinned development remote was unchanged at implementation.
- Baseline build was attempted without restore and failed with `NETSDK1004` because package assets were absent; no application code or dependencies are changed by this archive.

## Acceptance review

**Verdict:** Pass with Notes, 2026-12-28. All 307 source entries and the 25 copied blobs were checked; deliberate copied-blob corruption and a duplicate index row were rejected. The archive is outside the solution and its historical names do not activate the old instructions.

**Notes:** The three path-bearing historical texts and protected/generated categories remain local and are not backed up remotely. The marker scan is a precaution, not proof that arbitrary content is free of sensitive information. The no-restore baseline build failed due to missing NuGet assets; application behavior was not modified or retested. These limitations are within the user's explicitly selected archive scope and delegated review decisions.
