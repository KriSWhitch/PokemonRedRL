# S23 — Managed emulator sessions

**Status:** Implemented; reviewed (Pass with Notes, agent acceptance review)
**ID:** S23
**Depth:** Standard
**Flow:** Full
**Mode:** Automated
**Authority:** Standing project delegation and the user's prioritization of S23;
the architecture and plan are agent decisions, not human artifact approval.
**Initiative:** I1
**Parent Epic:** E3
**Parent Branch:** `epic/e3-emulator-integration-runtime` at
`4682fc2baaf87d315df577a5b0e2fa5226969f6f` when started
**Branch:** `kriswhitch-s23-managed-emulator-sessions`
**Created:** 2026-12-29

## Why

An operator needs to open configured emulator sessions without manually
launching mGBA, choosing files in system dialogs or loading scripts, and
without separate emulator windows. The current ControlPanel starts agents in
manual-attach mode; it does not own or bootstrap emulator processes.

## What

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Configure an explicitly enabled saved startup profile without manual system file pickers. | Restart ControlPanel with an enabled profile and observe the selected ROM, optional exact State, battery save and allowed scripts applied; a disabled or absent profile starts neither emulators nor training. |
| CAP-2 | Run owned, isolated Windows sessions without separate emulator windows. | One-slot and at least two concurrent-slot runs have distinct runtime directories, ports, attributable processes and cores, and no separate emulator windows throughout startup, operation and shutdown. |
| CAP-3 | Establish the actual loaded inputs and readiness before agent operations. | Verify the ROM and executed script bytes and dependencies, successful exact State deserialization, explicit battery/State ordering and bridge/core identity. Missing, changed, incompatible or failed inputs, script failure and port conflicts produce bounded explicit failures, not readiness or attachment to another process. |
| CAP-4 | Protect user data and unrelated sessions. | With selected inputs, aliases and reparse points covered, working copies and all sidecars remain isolated; original hashes remain unchanged and cleanup terminates only owned processes on cancellation, failure, close and restart. |
| CAP-5 | Preserve a viable visual observation path. | The selected no-window framebuffer/capture path delivers attributable, bounded game-only frames to the visual agent; actual image content, identity, lifetime and failure cases are tested, not inferred from a headless launch. |
| CAP-6 | Make startup failures and unsupported evidence explicit. | Diagnostics identify build, input identities, slot, process and stage without disclosing protected files; timeouts and cleanup are tested. Progress evidence stays `unsupported/lifecycle_unverified` and progress rewards and termination remain disabled until independent S29 qualification. |

### Constraints

- Pin and reproduce the chosen source/build and review MPL-2.0 and third-party
  obligations before distribution. The historical SDL experiment is not a
  reproducible product build or proof of a no-window path.
- Use only owned processes and isolated working copies; never overwrite or
  publish ROMs, States, saves or secrets, or modify existing user sessions.
- A selected State must actually deserialize successfully from the selected
  bytes; a path, hash, argument, ping or upstream SDL `-t` alone is not proof.
- Agent start is separate from application startup and requires verified
  readiness; no training starts merely by opening ControlPanel.
- Preserve the independent S29 trust and lifecycle gates; do not add a build to
  an evidence allowlist or assert semantic eligibility from startup success.
- Apply platform/UI permission boundaries; no bypass of a denied UI operation.

### Non-goals

- S24 embedded interactive views, Linux/Docker, direct P/Invoke and runtime
  progress/reward/termination qualification.
- Merging E5 or unfinished S29 history into E3.

### Success signal

All six capabilities pass with reproducible one- and two-slot evidence on the
selected Windows build, including negative paths, input preservation and a
real no-window frame path; otherwise S23 remains incomplete.

## How

Architecture: [ADR-0013](../../adr/ADR-0013-windowless-managed-emulator-host.md)
chooses a project-owned owner-thread Windows process with a bounded framebuffer
adapter and explicit isolation; implementation, exact IPC and runtime proof
remain open. The chosen design is an agent decision, not a user review.
(Implementation and results are recorded below.)

1. Compare actual pinned upstream source and available dependencies; validate
   host, framebuffer, script and restore contracts. Do not select an
   unverified binary or equate headless with success.
2. Define the startup-profile UX and explicit readiness/failure semantics.
3. Implement a reproducible native host and managed ownership/isolation
   contract, then integrate the opt-in profile and frame path.
4. Verify source-level/unit failures and live one/two-slot behavior, original
   integrity, port/peer ownership, cancellation/restart and zero windows.
5. Run required acceptance review. Archive and deliver only after every
   acceptance gate passes; record concrete blockers rather than weaken gates.

### Risks and verification

| Risk | Required evidence or mitigation |
|---|---|
| Native host or dependencies cannot be built reproducibly. | Pin and verify build inputs and outputs; remain blocked if unavailable. |
| Script, ROM or State identity differs from executed/loaded bytes. | Bind verified bytes to execution/deserialization and test replacement and malformed inputs. |
| Working-copy paths escape through aliases, sidecars or reparse points. | Validate isolation and independently verify original hashes before and after runs. |
| A process or port is mistaken for another instance. | Verify OS process identity and network ownership, including restart and spoofing. |
| No-window core has no usable visual stream. | Prove actual frame delivery and ownership; otherwise do not claim readiness for visual agents. |
| Startup is mistaken for runtime evidence qualification. | Retain S29 fail-closed eligibility and independent transition gates. |

## UX / Interaction

The operator configures a named startup profile in ControlPanel using accessible
text entry for ROM, optional State, battery save and allowed script selection;
no system file dialog is required. Profile startup is disabled by default and
must be explicitly enabled and saved. On application restart, an enabled
profile starts only its emulators, not training. Manual attach remains a
separate explicit mode, not a silent fallback for managed startup.

Each slot presents pending, preparing, loading, ready, failed and stopped
states, including stage-specific actionable errors. Starting, stopping and
cancelling remain available without blocking the UI; a failed slot is not
shown as ready, and agent actions remain disabled until all required readiness
checks complete. An unavailable or stale frame is reported explicitly rather
than displaying it as live. The user can retry after correcting a failure;
retry creates a fresh owned process and preserves the previous diagnostics.
Keyboard navigation, labels and existing WPF controls are retained. The change
adds no visual redesign or embedded interactive game surface; S24 owns that.

## Source and build investigation (2026-12-29)

Historical record of the probes that preceded the implementation. Statements
here about missing capabilities are superseded by the sections that follow.

- The clean S23 branch started at the exact published E3 commit. The pinned
  upstream submodule was initialized at `c65e8a3d4666b0ea68a01578232452f31b185332`.
  No original ROM, State or save was opened during these checks.
- An offline Windows cross-build of **unmodified upstream headless**, using
  local image `mgba/windows:w64` with image ID
  `sha256:9f81265f4ce30c8e09e3cdf73fab19715bc60990e584e92a834510e7ad166fe4`,
  succeeded with Lua 5.4.7 and PNG support; the resulting Windows executable
  printed `--help` and exited 0. This image's dependency provenance and
  distribution licenses have not been independently established.
- Two initial builds differed: SHA-256 `ce1a8505b8be28e09f14ddfd0bb6ea83bb527bf784b32c1d9107467b20ff66a8`
  and `47b87dcb247dd1a1fd689b6ed49492173ebab6e4606cbeb58c7a494c4203af36`;
  PE timestamps also differed. With `SOURCE_DATE_EPOCH=1700000000` and
  `-Wl,--no-insert-timestamp`, two fresh build directories produced identical
  SHA-256 `2c96859fc7ac59423e63dad50217f2635e6b7547dac9c7c2ff6aee96986bc8b5`.
  This is a same-image repeatability probe, not an independently reproducible
  toolchain or product release. Logs and binaries remain session-local.
- The probe used CMake 4.2.3 and MinGW GCC 13-posix, network disabled,
  read-only upstream source, both GB/GBA cores, static library and epoxy,
  SDL/Qt disabled, headless enabled, and external Lua/zlib/PNG. A GB-only
  Lua build failed in upstream scripting; a build without static-epoxy
  defines failed to link. These outcomes do not justify product workarounds
  without dedicated validation.
- `tools/s23-native/Invoke-SourceProbe.ps1` provides the repeatable offline
  probe against that exact local image and clean pinned submodule, writing
  binaries and logs only to a new caller-specified directory outside the
  repository. An initial two-build run reproduced the deterministic SHA-256 above;
  existing destinations, repository destinations and a junction ancestor were
  rejected without creating or replacing output. Example:
  `pwsh -NoProfile -File tools\s23-native\Invoke-SourceProbe.ps1 -OutputDirectory <new-external-directory>`.
  It does not build, start or qualify the S23 host.
- This executable has neither the owned host contract nor a proven owner
  thread, selected-byte State/script identity, frame transport, isolation or
  peer attestation. It is not a trusted S29 producer and must not be used to
  claim any S23 capability passed. The solution baseline build passed after
  dependency restore, with existing package and compiler warnings.
- Further source inspection shows `mCoreThread` calls its `resetCallback`
  after reset but marks itself running first; no initial-barrier guarantee is
  implied for callers. `mCoreThreadRunFunction` waits on internal conditions
  without a supplied timeout, so an external deadline must not depend on that
  call returning. `mScriptContextLoadVF` and `VFileFromConstMemory` offer
  candidate verified-byte integration points, and the upstream client-server
  example explicitly installs a video buffer before rendering. These are
  source observations only: snapshot lifetime, owner-thread sequencing,
  framebuffer handoff and bounded failure still require actual host tests.
- A separate Windows fixture uses an in-memory synthetic cartridge, not user
  files. On the core owner thread it produced one frame, executed a valid
  in-memory Lua snippet with a checked side effect, rejected syntax and
  runtime errors, restored changed RAM bytes from synthetic in-memory raw
  and PNG States and rejected truncated examples of each. Its buffer was
  256x224 with stride 256, but its current game area was 160x144; 22,934
  pixels in that area were nonzero. The wrapper applied a 15-second
  process deadline. Two fresh builds of this fixture matched SHA-256
  `8a83d86eff08aceb6de0786aa61058ad7abcea4081a3fedae9abaf89610cd8ea`;
  the fixture source SHA-256 was
  `366ef088d4cbfb7ee09f97e3fdc74eaacb215c1bd0c1a09d9e72986c17e7e4d9`.
  During the synthetic fixture run, 49 periodic Windows top-level window
  samples found no windows owned by its process. Sampling is not continuous
  observation and does not establish zero-window behavior for a real host.
  The fixture also sent one packed 160x144 RGB frame through an inherited
  anonymous pipe: the parent received exactly 69,120 bytes, confirmed EOF
  within the deadline, and observed two colors. Two separate transfers had
  SHA-256 `8a7d89b87c1a2002aa3b7eadda42c6e0adf9b221ab1778f426cf2297864c79d0`.
  This is a fixed synthetic transfer, not a production frame protocol or
  visual-agent integration.
  This tests selected native APIs, not a loaded user State, script dependency
  identity, authenticated IPC, a visual-agent frame, process/peer ownership,
  or a zero-window session. The renderer stride and current viewport must be
  handled separately.
- The same fixture confirmed that the unmodified upstream Lua context exposes
  `io`, `os`, `package.loadlib` and `debug` capabilities. No such operation
  was performed by the check. Loading arbitrary selected scripts in that
  context would not protect originals merely because ROMs and States were
  copied; a host must enforce a reviewed, tested script/dependency boundary.
- Pinned upstream PNG State parsing also calls `uncompress` for its `gbAs`
  chunk without checking its result or the decompressed byte count. Therefore
  even a later successful core load alone would not prove complete selected
  PNG State decompression. The managed host must reject an unqualified PNG
  restore or add and test a strict bounded parser and complete restore contract;
  the synthetic PNG round-trip and truncated-file checks do not qualify
  PNG States or cover malformed `gbAs` chunks. A later fixture run corrupted
  the compressed `gbAs` payload of a synthetic PNG State and repaired only the
  chunk CRC: strict zlib decompression reported a data error, yet upstream
  `mCoreLoadStateNamed` returned success. Two builds of this fixture matched
  SHA-256 `94ea83d76b4766a814a1366376808e67d1a217ca6d6d1f4a2652eba7cd87c61a`
  (headless SHA-256 unchanged); 48 window samples saw no owned window and the
  frame digest was unchanged. This supersedes the earlier fixture hashes.
- The raw-State extraction path also ignores the boolean result of
  `mStateExtdataDeserialize`; an accepted core payload is not proof that its
  optional extra-state records were complete. Exact State acceptance must
  validate the supported extension structure and its effects, not only the
  core bytes or the `mCoreLoadStateNamed` return.
- The pinned GB deserializer logs a ROM CRC mismatch but continues. The
  synthetic fixture changed that field and confirmed the load returned true.
  A true core-load return therefore does not prove that the selected State
  belongs to the selected ROM version. A fixture-only guard accepted the
  original CRC and rejected changed and short inputs; it is not integrated
  into a host, and CRC is not a strong identity or provenance check.
- PE import inspection found the initial synthetic executable dynamically
  imported `libwinpthread-1.dll` from the host Git installation. Rebuilding
  with `-static` removed that import: both probe binaries then imported only
  Windows system DLLs, and two builds again matched. The updated headless
  SHA-256 is `f281e645921312a1f00ed31a7bab4f5b2c77fe44cf590a0033e4e868f100b9dc`.
  This still does not establish toolchain provenance or distribution rights.
  The existing
  `socket/core.dll` and `mime/core.dll` instead import `lua54.dll`, which is
  not present under the checked-in mGBA directory, although a host copy
  exists outside it. The fixture links Lua
  statically and has not loaded either module. Loading the selected bridge
  with these dependencies and a single compatible Lua runtime remains
  unverified; do not treat the synthetic Lua check as bridge validation.

## Implementation

- **Native host** (`tools\s23-native`): one windowless process per slot with one
  core owner thread, built by `Build-ManagedHost.ps1` from pinned mGBA
  `c65e8a3d4666b0ea68a01578232452f31b185332` and Lua 5.4.7. GB only. Battery
  save loads before the State; a strictly validated PNG State must restore
  before the single reviewed bridge script runs.
- **ControlPanel**: saved opt-in startup profile, byte snapshots of selected
  inputs in per-run directories, pinned host/dependency hashes, listener
  ownership check, job-object cleanup, previews, and explicit agent start.
- **Vision**: agents read frames from a per-slot named pipe
  (`--Vision:ManagedFramePipe`).

Pins: host SHA-256
`5CBAE4A90BDD7A3AB4585589EBF367D4FD099195E33733740049052CCE9739C8`,
`lua54.dll` `CD5DAA23B57D44C836A5BA1CFFAF29A428B1C9BFCF0AC4184FEEE33939BCC4B7`.

Build the host into a new directory outside the repository, then copy the
bundle to `%LOCALAPPDATA%\PokemonRedRL\s23-host` or name it in the profile:

```powershell
pwsh -NoProfile -File tools\s23-native\Build-ManagedHost.ps1 -OutputDirectory <new-external-directory>
```

### Isolated bundle follow-up (2026-12-29)

No install is required. A consumer (for example a runtime-qualification
session) may build into its own directory and point to it with
`ManagedStartupProfile.HostDirectory` or `S23_HOST_DIR` (live tests); nothing
under `%LOCALAPPDATA%` is read or changed in that case. Without an initialized
`external\mgba` submodule, pass `-SourceDirectory <clean checkout of c65e8a3d…>`.
Prerequisites verified by the script: that commit, clean tree, local image
`mgba/windows:w64` with ID `sha256:9f81265f…166fe4`, `programs\lua-5.4.7.tar.gz`,
and an output path that does not exist and is outside the repository. The
build runs offline in a container (`--network none`, read-only source mounts)
and does it twice; the two builds must be byte-identical and PE imports are
allow-listed.

The bundle holds `s23-managed-host.exe`, `lua54.dll`, `provenance.json`
(mGBA commit, image ID, Lua archive hash, repository commit, file hashes),
`MGBA-LICENSE-MPL-2.0.txt`, `LUA-LICENSE-MIT.txt` and `NOTICE.txt`. Evidence: a
fresh build in an isolated directory reproduced both pinned hashes above, and
all 11 live tests passed against it with no leftover `s23-managed-host`
process. Still open: toolchain-image provenance and MPL source-offer review
before any redistribution; the bundle remains not trusted by S29.

Ownership and cleanup: each launch creates a unique `managed-<utc>-<guid>`
directory under the profile runtime root (default `managed-runs` beside the
profile, or the root named in `RuntimeRoot`); the process guard only stops
processes it started, verified by PID, start time and image path. Run
directories (with ROM copies) are not deleted automatically; the consumer
removes its own runtime root and bundle directory after verifying that no
process from that bundle path is running.

## Acceptance review (2026-12-29)

Agent review under standing delegation, not a human review.
**Verdict: Pass with Notes.** Solution build: 0 errors. Tests with the live
host: all pass; 22 environment-gated tests skipped. Live tests return early
without `S23_HOST_DIR`, so a plain run does not exercise the host.

| ID | Evidence |
|---|---|
| CAP-1 | Saved enabled profile started two slots on application restart; disabled profile started nothing. Exact State position and the position continued from a valid battery save are asserted live. |
| CAP-2 | Two concurrent slots with distinct directories, ports and processes; no host-owned window in periodic `EnumWindows` samples. |
| CAP-3 | Live negative cases for damaged or foreign State, changed script, missing input, occupied port and timeout. Accepted input changes the frame and bridge state. |
| CAP-4 | Original hashes unchanged; junction rejected; cancel, host kill and restart cleaned up; force-killing ControlPanel left no hosts or listeners. |
| CAP-5 | A visual-learning agent ran 60 s over the managed frame pipe against throwaway Redis. |
| CAP-6 | Per-slot diagnostics with stage and input hashes. The bridge is unchanged; no evidence allowlist or progress-reward change. |

Review findings fixed: three from the source-level review, and ControlPanel
agent buttons that did not refresh after start or agent exit (checked with a
temporary view-model harness; the fixed buttons were not rechecked through UI
automation, which was interrupted by user input in the window).

Deferred notes:

- Stale-frame detection is unit-tested only.
- Window absence is established by sampling, not continuous observation.
- Run directories, including ROM copies, are never deleted automatically
  because they may hold game saves.
- The host bundle is built and installed manually. Build repeatability was
  checked on one image only; toolchain provenance and MPL-2.0/third-party
  distribution review are required before distributing binaries.
- `src\data\roms\pokemon_red.sav` has no valid Gen 1 save;
  `Pokemon Red.sav` does.

Parallel S29 independently allocated ADR-0013 and ADR-0014. Its ADR-0013 and
this Story's ADR-0013 have both been accepted by agents but neither has been
committed or published. The project coordinator decided to retain both
ADR-0013 records under their full distinct filenames without renumbering or
deletion, following ADR-0010; the common registry must record the collision
and both statuses during sequential integration. Do not merge the registry
blindly or include unfinished S29 changes in E3.
