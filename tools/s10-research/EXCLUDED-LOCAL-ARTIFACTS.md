# Excluded local artifacts and dependencies

The archive deliberately contains text/source, manifests, hashes, and bounded logs only. It does not distribute emulator executables or binary dependencies, ROMs, saves/States, user-local emulator configuration/databases, generated emulator sidecars, or toolchain/build caches. The C: scratch inventory is `C-SCRATCH-INVENTORY.csv`. D: run outputs are not copied or cataloged file by file in this repository archive.

## C: badge-trace scratch runtime

Source folder: `C:\Users\User\.copilot\repos\copilot-worktrees\PokemonRedRL\kriswhitch-improved-invention\additional_scripts\badge-trace-runtime`. Eligible scripts/docs/evidence were copied under `c-scratch/badge-trace-runtime/`; source files remain in place.

| Excluded item | SHA-256 | Why excluded / future retrieval |
|---|---|---|
| `mGBA.exe` | `5A3C98C2984DD04BD0D7C9378CDFAE937AE0D73A196C880BB2EECF3B254AF247` | Third-party executable. Rebuild/retrieve only from the pinned mGBA revision/build procedure; verify this hash before any controlled reproduction. |
| `mgba-sdl.exe` | `E08D9771033ACD9A518175EF528AD3A54B6D2A2E532C7AAF3AF54B7ED5AF420F` | Third-party executable; not needed for interpreting the Qt endpoint record. |
| `lua/socket/core.dll` | `75128A63668432E47537B1834249012B38E2CD1146F5BD3697B674C209C1ED9A` | LuaSocket native dependency; retrieve/build a compatible LuaSocket binary and verify architecture/version/hash before use. |
| `lua/mime/core.dll` | `7C81D51EBF02E187DD707769FAEA8D94EA40B9E2024496747AE911A36BBFD674` | LuaSocket MIME native dependency; not required by `trace.lua`. |
| `roms/pokemon_red.gb` | `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B` | Copyrighted game asset; never store in this archive. Retrieve only from the user's existing authorized local asset and verify the hash. |
| `roms/pokemon_red.ss1` | `D5311DE75D686850E8BCEAA06A3F5016F3C0C93A27C0B1B75C4C3428AF06F155` | User save-state data; retain only as a protected local working copy. |
| `roms/pokemon_red.ss3` | `5E91C94312D1EBAC109BB0F9B995376EBABC4BCDA1FA7CE26B0DDA3143D63930` | User save-state data; retain only as a protected local working copy. |
| `roms/pokemon_red.ss4` | `01EA82B43FF3713BF3B590B20CEFD901D2D856A35B6BB6FDFDA4D73689E231C1` | User save-state data; retain only as a protected local working copy. |
| `roms/pokemon_red.ss5` | `8E7F2263689287B49FD93CF6BDCBF3D0ADCD995933437C60E7717DE0AD41E095` | User save-state data; retain only as a protected local working copy. |
| `roms/pokemon_red.ss9` | `A0B29F6B9533065C755AB4489D2E2AF1253EA9FADD0DF498572273ABA38DAA39` | User save-state data; retain only as a protected local working copy. |
| `config.ini`, `portable.ini`, `qt.ini` | See `C-SCRATCH-INVENTORY.csv` | Local emulator configuration; preserved in place and not added to Git. Create a separate scratch config with autoload/autosave disabled for any future run. |
| `library.sqlite3`, `nointro.sqlite3` | See `C-SCRATCH-INVENTORY.csv` | Local/user emulator databases; not needed for source review and intentionally excluded. |

The omitted LuaSocket `socket.lua` and `mime.lua` wrapper modules are cataloged with hashes in `C-SCRATCH-INVENTORY.csv`; obtain them from a license-compatible LuaSocket distribution if rebuilding the bridge dependencies. `trace.lua` references the original C: Lua module directory and therefore is preserved as historical source, not a drop-in portable script.

The SQLite databases were in use during the later inventory pass. Their recorded hash values are from the earlier successful read in the initial C: inventory; `HashStatus` in `C-SCRATCH-INVENTORY.csv` identifies any value that was not revalidated after the files became locked. The databases were never copied or modified.

## D: ignored `runs/s10-native/`

The ignored `D:\Programming\PokemonRedRL-I1\runs\s10-native\` tree contained 40,463 files / 2,382,798,528 bytes at the earlier inventory. Raw run transcripts/logs and bulk work outputs are intentionally excluded from this repository archive; the local tree was not changed. Reusable source, patches, tests, and launchers are preserved under `tools/s10-native/`, with compact canonical-source hashes in `CANONICAL-SOURCES-SHA256.csv` and applied-input comparisons in `NATIVE-PROVENANCE-INPUTS.csv`. No full per-file D: run inventory is retained because it would duplicate transient outputs without preserving those outputs.

| Local area | What remains local | Retrieval/rebuild |
|---|---|---|
| `archive/reference/`, `archive/lua/` | Historical source archive, Lua runtime, ROM/State copies, symbols, native tools, and generated artifacts. | Rebuild native probes with `tools/s10-native/Invoke-Native.ps1`; retrieve dependencies only from the pinned source and documented toolchain. Do not assume excluded local files are preserved by Git. |
| `checkpoints/` and `prepare-validation-20261101/` | Historical checkpoint binaries, working inputs, extracted source and build products. | Canonical source/patches are in `tools/s10-native/reference/`; regenerate ignored outputs in a fresh scratch location when needed. |
| `work/frontend-toolchain-*` | Large vendor downloads, configure/build caches, generated frontend executables and libraries. | Re-fetch/rebuild using the pinned revision and documented toolchain inputs; verify generated outputs before use. |
| `work/native-core-prototype/` | Extracted mGBA source, build caches and generated probe executables/libraries. | Recreate from the pinned archive and canonical patch/scripts using the documented `tools/s10-native` launcher; do not overwrite the local working tree. |
| Other `work/` run folders | Emulator executables, ROM/State working copies, saves/sidecars, screenshots, raw transcripts/logs and build outputs. | These are not in the repository archive. Use a fresh isolated scratch folder, authorized local game assets, and current provenance records; originals remain protected. |

The ignored D: folders are not Git-backed; preserve them with the existing local backup process if their generated outputs are still needed.
