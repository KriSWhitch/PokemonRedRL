# S10 Research Archive

This directory preserves reproducible S10 research material and bounded diagnostic records that previously existed only in local scratch folders. It is an evidence/source archive, not a production runtime, a complete binary backup, or a change to S10 acceptance.

## Contents

- `c-scratch/badge-trace-runtime/` contains copied PowerShell capture tools, the read-only Lua bridge, procedure/proposal notes, two one-shot endpoint JSON records, and both the pre-State5 and updated state manifests. The copied `trace.lua` retains its original scratch-machine package path; see [dependencies and exclusions](EXCLUDED-LOCAL-ARTIFACTS.md) before attempting a reproduction.
- `COPIED-FILES.csv` records the source path, byte length, and verified SHA-256 of each selected C: scratch artifact, including both raw endpoint JSON records.
- `CANONICAL-SOURCES-SHA256.csv` hashes all 33 reusable source, patch, test, and launcher files in `tools/s10-native/`.
- `NATIVE-PROVENANCE-INPUTS.csv` records the comparison against the latest native manifest: all 22 applied inputs and the launcher match their recorded SHA-256.
- `C-SCRATCH-INVENTORY.csv` catalogs the C: scratch runtime files, classifying each as copied or intentionally excluded, with size and SHA-256.
- `EXCLUDED-LOCAL-ARTIFACTS.md` explains exclusions, provenance, and retrieval/rebuild guidance.

The preserved C: folder had 25 files / 50,109,092 bytes: 8 text/source/evidence files were copied, while 17 executables, native dependencies, protected game assets, and local configuration/database files remain excluded. The ignored D: `runs/s10-native/` tree had 40,463 files / 2,382,798,528 bytes at inventory time. No D-run transcripts, logs, or bulk run outputs are included; reusable native sources and their compact hash/provenance records are kept under `tools/s10-native/` and in the two source manifests above. The original ignored run tree remains local and was not changed.

The canonical native source, patch set, and bounded build launcher remain under [`tools/s10-native`](../s10-native/README.md). This archive links their related evidence rather than duplicating them.

## Reproduction boundary

The PowerShell scripts are retained for source review and future controlled reproduction; they were not run as part of archiving. They expect a separately staged scratch runtime with a hash-verified mGBA executable, legitimate copied ROM/State inputs, compatible LuaSocket binaries, and `autoload=0` / `autosave=0`. Never point them at an ordinary/user emulator or original save/State. `capture-endpoint-once.ps1` produces an endpoint diagnostic only. The long sampler requires the pre-award setup and explicit authorization described in its procedure; neither endpoint snapshots nor source/hash records prove a transition or lifecycle eligibility.

The currently preserved T5 records are two unqualified endpoint responses: the bridge cannot attest which State file was loaded. They must not be presented as State-bound observations, a transition, an acceptance pass, or `Available` evidence.

## Verification and lifecycle

Recheck copied files from the repository root with:

```powershell
$root = (Resolve-Path .\tools\s10-research).Path
Import-Csv .\tools\s10-research\COPIED-FILES.csv | ForEach-Object {
    $path = Join-Path $root $_.Path
    $actual = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    if ($actual -ne $_.SHA256) { throw "SHA-256 mismatch: $($_.Path)" }
}
```

The selected C: scratch sources were copied, not moved or deleted. Raw D: run outputs and ignored local binaries/caches remain outside this archive and should be backed up separately if needed; their absence from Git does not preserve them.

See the [S10 Story](../../docs/stories/archive/S10-protocol-contract-test.md#single-state4-labeled-endpoint-diagnostic-2026-12-28) for the raw endpoint values and explicit evidence limits. S10 is Done under its approved reduced closure; the deferred runtime/lifecycle and real-transition gates remain closed, and the research endpoints are not eligible evidence.
