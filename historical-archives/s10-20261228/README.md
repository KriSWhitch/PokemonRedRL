# S10 historical variants

This is a non-executable, historical snapshot, not current project guidance or a runtime. Files under `snapshot/` retain their original relative paths with `.historical.txt` appended. In particular, archived `.github` content is not the repository's active agent configuration.

`inventory.csv` covers every tracked path, including the submodule entry, in source commit `6c843d646170e2bb29813ee3cf0a142bf99db7d8`; `changed_in_source_commit` compares its parent `b41a34cc791fd32f87a8fecb7774f41a1b4e6852`. Its baseline is development commit `a35ae70633c85f639f0efedd634adc171a27a879`. The source commit was local when inventoried and is not guaranteed to be retrievable from the remote. Archived files are byte-for-byte copies of their source blobs; source blob IDs permit checking the copies without that commit.

`comparison` records the relationship to the baseline: `same`, `moved`, `different`, or `absent`. `disposition` records `existing`, `moved`, `archived`, or `excluded`. Protected data and third-party binary distributions are excluded even when an identical path was already present in the baseline; this archive does not add or back them up. Source blob IDs are intentionally omitted for excluded material.

The original versions of the S10 plan, project overview and native research README contain local paths and are excluded rather than published. The current [S10 plan](../../docs/stories/archive/S10-protocol-contract-test.md), [overview](../../docs/PROJECT_OVERVIEW.md), and [native research](../../tools/s10-native/README.md) remain available, but are not identical replacements. The existing [S10 research archive](../../tools/s10-research/README.md) already contains the selected source and bounded evidence described there.

The separate ignored worktree data was not in the source Git tree: its metadata inventory contained 41,097 files / 5,660,998,182 bytes, including raw run logs, game assets, binaries and build outputs. None is backed up by this archive. Raw run logs are excluded by user decision; game assets, saves, databases, local configuration, personal data and build products are not published here. The original worktree and local archive ref remain untouched.

From the repository root, run `pwsh -NoProfile -File historical-archives/s10-20261228/Verify-Inventory.ps1`. It checks the baseline, every included blob, the archive file set and, if the original commit is locally available, full source-tree coverage and source-change flags. Without that commit it explicitly reports that source-tree coverage could not be rechecked.
