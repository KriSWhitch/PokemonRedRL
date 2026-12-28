# S10 Reusable Experiments

Canonical experiment sources live here, not in Windows TEMP. This directory is ready for version control; no commit or publication is performed automatically.

The supplemental provenance records and T5 endpoint diagnostic copies are indexed in [`tools/s10-research`](../s10-research/README.md). That archive deliberately excludes raw run transcripts/logs, ROM/save/State binaries, emulator binaries, local configuration/databases and generated build caches; the ignored `runs/s10-native/` tree remains local and is not copied or cataloged file by file.

## Storage

| Location relative to repository | Purpose |
|---|---|
| tools/s10-native/reference/ | Preserved authored probes, source-derived includes, ASM/link inputs and native build/observer files. Edit these canonical files. |
| runs/s10-native/archive/reference/ | Complete byte-verified former reference TEMP tree: original archives, extracted reference/upstream sources, tools, ROM copies, evidence, generated symbols and historical binaries/caches. Do not edit or clean this archive. |
| runs/s10-native/archive/lua/ | Complete portable Lua runtime with its DLL sidecar. |
| runs/s10-native/transfer-reference.json, transfer-lua.json | Generated full file/size/SHA-256 transfer inventories. |
| runs/s10-native/relocation-native-smoke.txt, relocation-lua-smoke.txt | Preserved project-drive build/test transcripts, separate from immutable archives. |
| runs/s10-native/work/native-core-prototype/ | Re-creatable active native build tree on the project drive, separate from historical evidence. |

The existing runs/ ignore policy keeps archives, ROM/save copies, third-party trees, tools and generated builds out of Git. They remain local project data, not Git-backed backups. Preserve them with the project's disk backup; do not use git clean on them. Original committed ROM/save/model/replay files and emulator sessions are untouched.

The native experiment sources are not a production sampler or approved progress schema. Current gates and provenance remain in [S10](../../docs/stories/archive/S10-protocol-contract-test.md) and [ADR-0007](../../docs/adr/ADR-0007-native-environment-sampler.md). Extracted mGBA fragments and patch context retain upstream MPL-2.0 obligations; pokered/RGBDS/Lua and other archived material retains its respective licensing. Review redistribution before publishing. No third-party source tree or ROM is added to the canonical directory.

## Run Native Checks

Use PowerShell 7 on Windows with Docker and the already available pinned mgba/windows:w64 image. The launcher never pulls or installs dependencies and runs the container without network access.

```powershell
./tools/s10-native/Invoke-Native.ps1 -Prepare
# Subsequent runs reuse the project-local working tree:
./tools/s10-native/Invoke-Native.ps1
```

Preparation copies pristine source.tar and canonical inputs into a new working tree, then creates source from that archive plus current patches through an explicit --prepare-source build mode. It refuses an existing tree/source. Later runs require exact canonical/mirror hashes and refuse to overwrite working edits. After changing canonical inputs, synchronize only reviewed files into the working tree; preserve any existing edits first. Never run historical re-extracting scripts over edited source.

The build script verifies the pinned archive, applies retained patches in an owned comparison directory, compares the controlling source files without overwriting the working tree, and builds unified/lifetime regressions plus a scripting-enabled core compile profile. Docker still sees /work. The latest strict replay passes 156 unified checks plus 11 CNG fixtures and 12 automatic lifetime checks plus 11 CNG fixtures. Unified coverage includes the owner-thread evidence capture over active ROM bytes and selected RAM facts, source/generation/sequence attribution, reentrant, contended-lock and off-owner refusal and generation-exhaustion reason preservation, plus covered mutation/lifecycle checks. Other tested routes include actual `mCore->loadPatch` ROM mutation, `mCheatRefresh` ROM patch application/removal, raw/bus RAM writes, masked and both writeback forms of savedata restore, oversized memory-only restore, `mCore->loadSave`, `mCore->loadTemporarySave`, MBC3 SRAM/ROM-bank switching, video registers/VRAM/OAM, timer control, direct/repeated board reset, direct cartridge yank and unload/reload, and synchronized owner-thread adoption. These checks do not prove every mutation is covered.

Each successful `Invoke-Native.ps1` run now retains a local `provenance/<run-id>/manifest.json`, copies of all canonical inputs and the launcher, both CMake caches, and the tested executables and scripting-core library. The manifest records source archive and canonical-input hashes, build scripts/image, CMake profiles, producer ID, and exact output hashes. The ID remains self-reported metadata; the manifest binds this local build to its inputs and outputs but does not attest a live TCP peer or authorize managed runtime admission.

The harness does not prove complete mutation coverage: direct `SM83Core` field and internal `GB` WRAM changes can bypass observers, RTC/other device routes remain unverified, raw-sample attribution is fixture-controlled, and there is no concurrent observer/capture lock or guest-semantic evidence. The native profile compiled the scripting adapter with `ENABLE_SCRIPTING=ON`, `USE_LUA=OFF`, and GB/GBA cores enabled. It is compile-only: no actual Lua backend called the C method. A GBA-disabled profile failed in upstream `luminanceCb` configuration code; no upstream workaround was added. These results are not production eligibility. Build timeout is 210 seconds plus five-second kill grace inside Docker, 230 seconds for the owned client process; each Windows executable has a ten-second guard. The launcher removes only its uniquely named container on failure. No user gameplay, original save restore, training or Redis operation occurs.

For managed tests requiring the portable Lua prerequisite, set POKEMONREDRL_TEST_LUA to the absolute runs/s10-native/archive/lua/lua.exe path. The lua54.dll sidecar must remain beside it. Historical generated symbols/evidence and older binaries remain in the archive; copying them does not create new acceptance evidence.

## Current Evidence Bridge Checkpoint (2026-12-27)

The standalone Lua suite passed 70/70; the configured managed project passed 126/126 with zero skips; and `dotnet build src/PokemonRedRL.sln --no-restore --verbosity quiet` passed with existing NU1902/NU1510 warnings. Preserve the native replay at `runs/s10-native/native-evidence-bridge-green-20261227.txt` (SHA-256 `5BFC16F47F9F73B674E8EC0AC0F1C37AA074016DB4D0E254F59FA419AD8C4F58`). Exact scope and remaining acceptance gates are in the [S10 checkpoint](../../docs/stories/archive/S10-protocol-contract-test.md#native-progress-evidence-bridge-checkpoint-2026-12-27). S10 remains In Progress: build and test a Lua-enabled patched frontend and verify native-method invocation before any live evidence or semantic acceptance claim.

The later [Lua-enabled headless probe](../../docs/stories/archive/S10-protocol-contract-test.md#lua-enabled-frontend-adapter-probe-2026-12-27) verifies native dispatch and two explicit refusals on an isolated ROM copy. This frontend lacks the required owner thread; a valid capture and real bridge/managed-client exchange remain open. Its retained build and probe are ignored local experiment data, not a distributable binary.

The [owner-thread Lua fixture](../../docs/stories/archive/S10-protocol-contract-test.md#owner-thread-lua-capture-probe-2026-12-27) subsequently produced two valid samples with matching source/generation and sequential sequence values. It remains a controlled harness, not a real bridge/managed exchange or production eligibility proof.

The [managed bridge fixture](../../docs/stories/archive/S10-protocol-contract-test.md#managed-to-native-bridge-probe-2026-12-27) subsequently exercised two correlated requests through the actual managed client, LuaSocket bridge and native adapter. This isolated fixture does not establish lifecycle or semantic eligibility.

The [frame callback boundary probe](../../docs/stories/archive/S10-protocol-contract-test.md#frame-callback-execution-boundary-probe) found that both available captures occur inside active `runLoop` depth, unlike the earlier fixture's conservative exclusion. This unresolved safety-model mismatch blocks eligibility; it does not prove either corrupt data or callback atomicity.

The [lifecycle follow-up](../../docs/stories/archive/S10-protocol-contract-test.md#fail-closed-lifecycle-boundary-follow-up) makes the prototype default to unsupported, checks reset/direct-State barriers and rejects named loads conservatively. Only controlled native fixtures enable the unverified lifecycle flag. The actual managed-to-Lua bridge verified refusal alongside an isolated button enqueue; callback atomicity and real progress transitions remain unverified.

The [direct ROM unload follow-up](../../docs/stories/archive/S10-protocol-contract-test.md#direct-rom-unload-follow-up) adds sticky refusal before removing a loaded image after a direct-unload/reload RED. Its current Lua-enabled fixture also verifies the refusal and button path, but not live unload or eligibility.

The [contended capture check](../../docs/stories/archive/S10-protocol-contract-test.md#contended-capture-boundary) replaces an unbounded evidence-mutex wait with a fail-fast refusal in the native prototype. A fresh Lua-enabled fixture confirms the existing unsupported/action path, without injected contention. Neither check proves a hard end-to-end deadline or eligibility.

The later [reentrant capture check](../../docs/stories/archive/S10-protocol-contract-test.md#reentrant-capture-boundary) rejects nested capture on the same thread without consuming sequence. A freshly rebuilt Lua-enabled fixture verifies the unsupported/action path without injecting reentrancy. The guard does not cover all reentrant mutations.

The working tree in D:/Programming/PokemonRedRL-I1 is already prepared; use the subsequent-run command, not -Prepare again. The relocated standalone Lua harness runs from that worktree root:

```powershell
$env:POKEMONREDRL_TEST_LUA = Join-Path (Get-Location).Path 'runs/s10-native/archive/lua/lua.exe'
& $env:POKEMONREDRL_TEST_LUA src/PokemonRedRL.Vision.Tests/LuaBridgeTransportTests.lua src/mGBA-0.10.5-win64/scripts/mgba_socket.lua
```

Relocation smoke passed native 15+11, image-only 12+11 and Lua 58/58. Complete archived payload is 6,522 files, 193,293,607 bytes. Exact manifests/transcripts/fresh binary hashes and cleanup outcome are recorded in the [S10 storage checkpoint](../../docs/stories/archive/S10-protocol-contract-test.md#project-local-experiment-storage-2026-10-31).

The [direct-write](../../docs/stories/archive/S10-protocol-contract-test.md#direct-write-counterexamples-2026-11-01), [byte-write](../../docs/stories/archive/S10-protocol-contract-test.md#native-byte-write-invalidation-2026-11-01), [wide-write](../../docs/stories/archive/S10-protocol-contract-test.md#native-wide-write-invalidation-2026-11-01), [WRAM-alias](../../docs/stories/archive/S10-protocol-contract-test.md#native-wram-alias-refusal-2026-11-01), [ROM-copy/alias](../../docs/stories/archive/S10-protocol-contract-test.md#native-rom-copy-and-alias-refusal-2026-11-01), [memory-block](../../docs/stories/archive/S10-protocol-contract-test.md#native-memory-block-alias-refusal-2026-11-01), [CPU execution](../../docs/stories/archive/S10-protocol-contract-test.md#native-cpu-execution-barrier-2026-11-01), [register](../../docs/stories/archive/S10-protocol-contract-test.md#native-register-write-barrier-2026-11-01), [direct CPU](../../docs/stories/archive/S10-protocol-contract-test.md#native-direct-cpu-barrier-2026-11-01), [IRQ](../../docs/stories/archive/S10-protocol-contract-test.md#native-cpu-irq-barrier-2026-11-01) and [coordinated reset](../../docs/stories/archive/S10-protocol-contract-test.md#native-coordinated-cpu-reset-barrier-2026-11-01) checkpoints preserve preceding evidence. The [direct board reset checkpoint](../../docs/stories/archive/S10-protocol-contract-test.md#native-direct-board-reset-barrier-2026-11-01), [ROM patch invalidation checkpoint](../../docs/stories/archive/S10-protocol-contract-test.md#native-rom-patch-invalidation-2026-11-01), [cheat ROM/RAM mutation checkpoint](../../docs/stories/archive/S10-protocol-contract-test.md#native-cheat-rom-and-ram-invalidation-2026-12-27), [direct CPU-field boundary](../../docs/stories/archive/S10-protocol-contract-test.md#native-sm83-field-boundary-2026-12-27), [savedata restore invalidation checkpoint](../../docs/stories/archive/S10-protocol-contract-test.md#native-savedata-restore-invalidation-2026-12-27), [internal WRAM boundary](../../docs/stories/archive/S10-protocol-contract-test.md#native-internal-wram-mutation-boundary-2026-12-27), [owner/thread audit](../../docs/stories/archive/S10-protocol-contract-test.md#native-owner-adoption-and-thread-publication-audit-2026-12-27), [MBC3 SRAM checkpoint](../../docs/stories/archive/S10-protocol-contract-test.md#native-mbc3-external-sram-mutation-2026-12-27), [owner-thread publication probe](../../docs/stories/archive/S10-protocol-contract-test.md#native-owner-thread-adoption-and-publication-probe-2026-12-27), [MBC3 ROM-bank probe](../../docs/stories/archive/S10-protocol-contract-test.md#native-mbc3-rom-bank-switch-invalidation-2026-12-27) and [video-device probe](../../docs/stories/archive/S10-protocol-contract-test.md#native-video-register-and-memory-write-invalidation-2026-12-27) record identities and limits. Prior inputs/binaries remain under runs/s10-native/checkpoints, including pre-board-reset-barrier, pre-cheat-rom-patch, pre-cheat-ram-write, pre-cpu-field-write, pre-internal-memory-field, pre-mbc3-sram-mutation, pre-mcorethread-publication, pre-mbc3-rom-bank-switch and pre-video-memory-bus-write; full archives remain immutable. Canonical inputs can differ from archived historical versions after reviewed edits.

## Transfer And Cleanup

Move-TemporaryArtifacts.ps1 operates only on the two recorded S10 TEMP directory names. Copy creates a complete SHA-256 inventory, verifies destination and source again, and never removes the source. Verify checks the preserved destination without requiring TEMP. DeleteSource rechecks both complete trees against the inventory before removing exactly that source root. It refuses reparse points, changed file counts/content and an existing destination during Copy.

```powershell
./tools/s10-native/Move-TemporaryArtifacts.ps1 -Kind reference -Mode Verify
./tools/s10-native/Move-TemporaryArtifacts.ps1 -Kind lua -Mode Verify
```

The recorded migration authorizes deletion of those copied TEMP roots only after verification and project-local smoke. It is not a general C: cleanup, automatic cache purge or permission to delete archived project data. New experiment work belongs under this project, not a new Windows TEMP tree. VS Code session logs, installed toolchains and Docker/OS caches are outside this transfer.