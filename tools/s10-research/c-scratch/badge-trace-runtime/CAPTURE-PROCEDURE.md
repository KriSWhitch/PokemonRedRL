# First Badge capture procedure

This is a diagnostic procedure for one actual Brock/Boulder Badge transition using the copied State 4 as its starting point. It does not satisfy the current eight-Badge T5 criterion by itself.

## Exact readiness prerequisite

Do not start the sampler merely because the user reached Brock in the primary emulator. The user must first reach the pre-award point in a separate mGBA process running the copied scratch ROM and copied State 4, with this read-only bridge listening on port `23459`. The user should then send: **“Изолированный scratch mGBA загружен из State 4, стою перед наградой Брока; можно начинать read-only capture.”** Only after that signal may the sampler connect to the process on `23459`.

## Before starting

1. Use a separate mGBA process from the primary/user emulator. Its executable must be `additional_scripts\badge-trace-runtime\mGBA.exe`; never connect to port 12345 or the user's active instance.
2. Start a new isolated Qt mGBA process and load only the copied ROM with:

```powershell
$runtime = (Resolve-Path .\additional_scripts\badge-trace-runtime).Path
& "$runtime\mGBA.exe" --port 23459 --script "$runtime\trace.lua" 23459 "$runtime\roms\pokemon_red.gb"
```

3. Load only `additional_scripts\badge-trace-runtime\roms\pokemon_red.ss4` through that isolated instance's UI. The copied ROM and State 4 were verified by SHA-256. Scratch config must keep `autoload=0` and `autosave=0`; the capture script checks those settings and the known ROM/State 4/emulator hashes.
4. Confirm in the isolated emulator UI that the expected Pokémon Red ROM and the isolated copy of State 4 are loaded. Play only in this isolated process until just before the Brock battle's badge award; do not import, copy, or overwrite an original save/state.
5. The read-only Lua bridge accepts only `ping`, `get_trace`, and `disconnect`; it has no button-input implementation and binds only `127.0.0.1:23459`. Record what is visibly on screen immediately before the award and keep the isolated game at that point.
6. From the repository root, start the sampler before confirming Brock's award/badge message:

```powershell
$runtime = (Resolve-Path .\additional_scripts\badge-trace-runtime).Path
& "$runtime\capture-readonly.ps1" `
  -LoadedRomPath "$runtime\roms\pokemon_red.gb" `
  -LoadedStatePath "$runtime\roms\pokemon_red.ss4" `
  -PreSceneDescription "Describe the isolated emulator's visible pre-award scene"
```

The path parameters are operator attestations; the sampler does not independently query which ROM or state the UI loaded. Request IDs are echoed and checked for each bridge response so raw samples are correlated with their individual `get_trace` requests.

7. Let the player (or an already-authorized controller in the isolated process) finish the real battle. Do not issue input through the capture tool. The sampler verifies that the listener is owned by the isolated scratch mGBA executable, that the first sampled badge byte is `00` and `D755.7` is clear, then polls only `get_trace`. On observing both `D356=01` and `D755.7=1`, it records the raw samples and asks for the visible post-transition scene description. No save operation is made by the sampler.
8. Preserve the generated JSONL under the ignored scratch `evidence` folder. Keep its original bytes and record its SHA-256. Treat it as diagnostic raw evidence until producer/build identity and lifecycle/eligibility are independently established.

The bridge samples frame, raw `D356`, `D72A`, raw `D755`, the `D755.7` Beat Brock bit, map, coordinates, and direction. It does not capture a screenshot, prove the UI scene, or establish native evidence eligibility; the scene descriptions are operator attestations.

## One-shot endpoint diagnostic

For a single, non-transition snapshot after verifying the listener PID/path/hash, run `capture-endpoint-once.ps1`. It sends exactly one correlated `get_trace,<id>` command without ping or polling, enforces a bounded timeout, saves the raw response and provenance under `evidence`, and refuses a busy/mismatched listener. The recorded State 4 file hash is copy provenance only; mGBA does not expose which saved-state file was loaded through this bridge. Such a snapshot is not proof of a transition or lifecycle eligibility.

## Stop conditions

Do not proceed if the separate process, ROM, State 4, listener owner, config, or baseline cannot be verified. In particular, do not redirect the port to an existing emulator, infer ROM/state identity from a memory response, or load any original/user save or state. Retain partial sampler logs as diagnostics; a timeout or missing lifecycle proof is not a successful transition capture.
