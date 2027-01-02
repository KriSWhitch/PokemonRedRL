# S10 - Protocol and RAM Evidence Verification

**Status:** Done
**ID:** S10
**Depth:** Standard
**Flow:** Full
**Initiative:** I1-computer-vision-rl-overhaul
**Parent Epic:** E3-emulator-integration-runtime
**Parent Branch:** `epic/e3-emulator-integration-runtime`
**Branch:** `story/s10-protocol-contract-test-closeout`
**Created:** 2026-10-30
**Plan approval:** 2026-10-30 - user approved the presented plan, architecture and creation of its ADR. This is planning approval, not implementation or live-operation evidence.
**Architecture:** [ADR-0006](../../adr/ADR-0006-bounded-emulator-evidence-protocol.md) is Accepted for bounded transport and the action/environment-evidence contract, complementing [ADR-0005](../../adr/ADR-0005-visual-policy-ram-progress-boundary.md). Actual loaded-ROM verification, read definitions and game-transition evidence remain open gates.
**Native sampler approval:** 2026-10-31 - the user explicitly approved [ADR-0007](../../adr/ADR-0007-native-environment-sampler.md), its creation and a limited isolated-build prototype. This approves the revised runtime/native prototype slice, not a final wire/read-map schema, completion predicate or semantic acceptance.

## User-Approved Course Correction (2026-12-28)

The user authorized a narrow S10 course correction because only user-described save-state endpoints are available and more transition evidence cannot currently be provided: “если чего-то тут для тебя не хватает, то придётся менять требования и дополнять пробелы в будущем” and “в целом давай уже сделаем S10”. On 2026-12-28, the user further authorized completing every T1-T9 in reduced scope: “а мы можем закрыть всё таки все задачи T1-T9 может хоть и где-то в сокращенном объеме чтобы считать S10 выполненной и пойти дальше?” Preserve the originally approved CAP-1..CAP-6 and T1..T9 criteria above as the historical baseline; the following per-task closure contract replaces only their current completion scope and does not reinterpret missing runtime or transition evidence as passed.

This approval supersedes earlier dated statements that missing transitions/lifecycle proof block S10 closure; those entries remain historical evidence of technical gaps, not current closure criteria. The gates themselves remain real prerequisites for any later runtime evidence use.

| Task | Original acceptance (preserved above) | Reduced closure signal and evidence | Deferred residual; not claimed |
|---|---|---|---|
| T1 / CAP-1 transport | Full bounded framing, cancellation, ownership, retry and Lua partial-I/O behavior across the live bridge. | Offline .NET/Lua fixtures cover fragmented UTF-8, exact/over-limit frames, invalid/coalesced/EOF responses, one-owner deadlines, cancellation, disposal, reconnect and management ping. | Production frontend timing, exhaustive socket/device behavior and an end-to-end live deadline bound. |
| T2 / CAP-2 actions | All command outcomes and failure paths with no duplicate or falsely completed action. | Correlated v1 action fixtures cover `NotSent`/`Rejected`/`Accepted`/`Unknown`, partial writes, cancellation, EOF, stale acknowledgements and Lua enqueue/lost-ack behavior. `Accepted` means queued only. | Real gameplay settling, exactly-once semantics across new requests/process restart and a live action matrix. |
| T3 / CAP-3 schema | Complete field/type/range/absence contract without success-shaped defaults. | Managed serializer and actual Lua bridge fixtures cover required wire fields, valid zero/false and positive values, missing/null/duplicate/unknown/malformed/wrong-schema data, representative invalid types/ranges, and cross-language round trips. | Semantic truth of parsed game values; parser success cannot qualify progress. |
| T4 / CAP-3/CAP-4 attribution | Admit evidence only from the independently verified supported build, ROM/read map and complete lifecycle boundary. | Host attestor tests verify/refuse OS-derived listener and accepted-socket ownership, executable identity and session continuity; the native producer defaults to `Unsupported/lifecycle_unverified`, and the managed client rejects unverified builds. This closes only the fail-closed refusal contract. | Production runtime eligibility, complete mutation/concurrency coverage, a trusted available sample and S22 admission. |
| T5 / CAP-5 badges | Prove each real badge identity through an attributed before/after transition and distinguish badges from completion. | Pinned source mapping plus `BadgeMaskDecoderMapsAllByteValuesToPinnedRedIdentities` verifies all 256 masks and eight distinct identities; DTOs retain a raw mask, never a count/completion claim. State4/State5-labeled endpoint samples differ in the Brock bit but cannot attest loaded States and are not a transition. | Eight real award transitions and any claim that all badges imply completion. |
| T6 / CAP-4/CAP-5 selected facts | Prove selected story and post-credits completion facts through attributed positive/negative transitions. | Preserve the independently reviewed raw starter/champion/post-credits candidates and selected post-credits-return stage; strict contracts expose raw facts only and no `is_complete` predicate. | Real starter/post-credits transitions, restore/interruption negatives, durable-save completion and semantic eligibility. |
| T7 / CAP-6 freshness | Reject duplicate, stale, discontinuous or unsupported evidence without inventing playthrough freshness. | Client fixtures exercise source/generation/sequence ordering, stale/duplicate samples, reconnect gaps and invalid identity; host time, request IDs and frame counters do not create freshness. | Cross-process recovery, persistent playthrough ledger and S22 reset/reward accounting. |
| T8 / CAP-3/CAP-6 isolation | Keep privileged RAM out of actor/history/replay and make environment evidence independent of the learner. | The scoped environment consumer preserves valid-zero evidence, refuses non-available outcomes, propagates invalid-data errors and composes with only the evidence client; data-flow review found no new evidence path to `ExplorationAgent`, preprocessing or Models. | Dynamic RAM-perturbation/action invariance, S11 actor/history redesign, S22 ledger/reward behavior and all legacy RAM-path remediation. |
| T9 / CAP-1/CAP-2/CAP-4..6 integration | Run the full isolated live success/failure action/evidence matrix with eligible transitions. | Automated managed/Lua/native contract coverage and the recorded isolated correlated read-only exchange demonstrate the expected `Unsupported/lifecycle_unverified` response; no action is reported complete and ACK remains enqueue-only. | Live success/action matrix, eligible `Available` evidence, gameplay transitions and action-settling proof. |

The available state inventory is insufficient for semantic acceptance. T5 verified source/copy hashes: State 1 `D5311DE75D686850E8BCEAA06A3F5016F3C0C93A27C0B1B75C4C3428AF06F155`; State 3 `5E91C94312D1EBAC109BB0F9B995376EBABC4BCDA1FA7CE26B0DDA3143D63930`; State 4 `01EA82B43FF3713BF3B590B20CEFD901D2D856A35B6BB6FDFDA4D73689E231C1`; State 5 `8E7F2263689287B49FD93CF6BDCBF3D0ADCD995933437C60E7717DE0AD41E095`; State 9 `A0B29F6B9533065C755AB4489D2E2AF1253EA9FADD0DF498572273ABA38DAA39`. These prove copied-file identity only. State 1 has a prior isolated endpoint observation (`D356=00`, starter candidate clear, bedroom scene). State 3/9 retain only user-described roles and have no raw sample. Separate State-4- and State-5-labeled scratch endpoint reads returned respectively `00/00/00` and `01/01/C4` for `D356/D72A/D755`, with the Brock bit respectively clear/set; the bridge cannot attest either loaded State. An older isolated State 4 note reported `D356=FF`; its file hash/lineage is not bound to this current State 4 copy and conflicts with the latest “before Brock” label, so it is not used as verified evidence. The endpoints are not a captured transition. The long-form T5 transition sampler has never run; its parser and negative/safety preflight tests passed. The first State 5 diagnostic setup stopped before connecting because the foreground-only `Load ROM` action was blocked; the later one-shot read returned the State5-labeled endpoint below, still without bridge-level file identity. An earlier attempt against the ordinary user-owned emulator also aborted before connecting because no listener/owner tuple was available. No original asset/session was modified. See [the preserved S10 research archive](../../../../tools/s10-research/README.md) for the copied endpoint records and scripts, C-scratch inventory, and concise native-source/provenance hashes; raw D-run outputs are excluded.

This changes S10 from a progress-evidence qualification deliverable to reduced contract verification across all nine tasks. It does not declare CAP-4 runtime eligibility, CAP-5 actual badge semantics, CAP-5/T6 event transitions, or T9 live action coverage complete. The nine reduced closure signals can be marked complete after the BMAD archive/commit lifecycle; all residuals above remain open and S22 must stay blocked from reward/termination use until future qualification. The legacy badge-mask/count mismatch is separately recorded below. The native lifecycle gate stays closed, and no ordinary emulator session or original asset is operated by this correction.

## Single State4-Labeled Endpoint Diagnostic (2026-12-28)

One bounded diagnostic request was sent to the OS-verified scratch mGBA listener on `127.0.0.1:23459`: exactly one correlated `get_trace,1`, with no ping, retry, input, save/State operation, or UI action. The raw response was `1,3319363,00,00,00,0,2,15,19,0`: frame `3319363`; `D356=00`, `D72A=00`, `D755=00`, Brock event bit `0`; map `2`, coordinates `(15,19)`, direction `0`.

The listener was scratch mGBA PID `983076`; executable SHA-256 `5A3C98C2984DD04BD0D7C9378CDFAE937AE0D73A196C880BB2EECF3B254AF247`. The on-disk ROM and State 4 copy hashes were respectively `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B` and `01EA82B43FF3713BF3B590B20CEFD901D2D856A35B6BB6FDFDA4D73689E231C1`; autoload/autosave were disabled. These are file-copy/config facts only: the bridge does not identify which ROM or State was actually loaded. State 4 remains a user-attested label, not a verified runtime input. No before/after transition occurred, no eligibility or T5 acceptance follows, and the long-form transition sampler remains unrun.

The raw record is preserved in [`State 4 endpoint JSON`](../../../../tools/s10-research/c-scratch/badge-trace-runtime/evidence/state4-endpoint-once-20261228T073833620Z.json), SHA-256 `266C6EE4E274D617529598BC009B2A4FEC890913A0A7A5BB0F11A1147EBCEF4E`. Selected C: scratch sources were copied, not moved; D: run transcripts/logs and bulk outputs remain local and are not included in the research archive. Excluded game assets and runtime dependencies are listed with hashes in the C-scratch inventory.

## State 5-Labeled Endpoint Diagnostic (2026-12-28)

The first State 5 setup attempt verified copied ROM/State/executable hashes but stopped before connecting when the foreground-only `Load ROM` UI action was unavailable. In a later one-shot diagnostic, exactly one correlated `get_trace,2` request was sent to the OS-verified scratch mGBA listener on `127.0.0.1:23459`, with no ping, retry, input, save/State operation, or sampler-driven UI action. The raw response was `2,3313641,01,01,C4,1,2,14,19,0`: frame `3313641`; `D356=01`, `D72A=01`, `D755=C4`, Brock event bit `1`; map `2`, coordinates `(14,19)`, direction `0`.

Scratch listener PID `1006772` matched the pinned executable SHA-256 `5A3C98C2984DD04BD0D7C9378CDFAE937AE0D73A196C880BB2EECF3B254AF247`. The on-disk ROM source/copy hashes matched at `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B`; the State 5 source/copy hashes matched at `8E7F2263689287B49FD93CF6BDCBF3D0ADCD995933437C60E7717DE0AD41E095`; autoload/autosave were disabled. The user-attested State 5 label and matching file hashes do not prove which file was loaded or what scene was visible. Comparing this endpoint with the separate State 4-labeled sample is not a continuous before/after capture, does not establish causality, and is not lifecycle-eligible evidence or a T5 acceptance pass.

The raw record is preserved as [`State 5 endpoint JSON`](../../../../tools/s10-research/c-scratch/badge-trace-runtime/evidence/state5-endpoint-once-20261228T080109068Z.json), SHA-256 `8730732323E2DC9D444916E6493C25A7578F775534203B48C2A7491BD95CF5B5`.

## Frame Callback Execution-Boundary Probe

The managed-to-native fixture was rebuilt with the existing test-only mCore execution observer and a wrapper around the actual native capture. Two correlated requests through the actual managed client, LuaSocket bridge and native adapter returned `Available` with sequences 1 and 2; both native calls reported `S10_CAPTURE_EXECUTION_DEPTH=1 STATUS=0`. The registered frame callback runs synchronously inside `runLoop`; the selected source's frame-end callback runs before the video frame counter increment and interrupt. The prior unified fixture conservatively refuses capture for the entire execution-depth interval. The production prototype does not enforce that fixture barrier.

This is a demonstrated mismatch between the exercised bridge and the earlier fixture's safety model, not proof that these samples are corrupt or that the callback is atomic. Owner-thread execution alone does not establish that the callback is a verified safe observation boundary. In particular, neither this probe nor the preceding successful bridge probe closes ADR-0007's mutation, lifecycle or production-eligibility gates. Before accepting available evidence, establish and test a defensible owner-thread quiescent boundary or fail closed; an architectural or acceptance change requires the applicable BMAD approval. Real badge, starter and post-credits transitions and review remain open.

The isolated ROM copy, native executable, Lua bridge, driver/build inputs and transcript are retained under `runs/s10-native/work/bridge-managed-6fdc581202544a83b7e91d6820d2bccb/`; these are ignored local artifacts, not a distributable runtime. SHA-256: transcript `D46C038023631D0ED20A61D7988A93F523F5918FD8E1AB76C2B4124B2609F8C8`, instrumented fixture source `F72AB2D1650615369F6F801320EB12C010987C61F410278D6D62AE81010815B8`, executable `EA4AC3B8412531796A33D5C220F968AF578521DD33DF3E8B3284EA4C7E97C519`. This controlled diagnostic used a copied ROM, separate loopback port and owned process; it did not alter original saves, train or establish gameplay transitions.

## Fail-Closed Lifecycle Boundary Follow-Up

Focused RED tests demonstrated that the native prototype returned `Available` on the owner thread during reset entry and exit, during both successful and rejected direct State loads, and before and after an early-rejected named State load. Another RED showed `Available` with lifecycle coverage unverified. These are publication failures; they do not prove particular game values were corrupt.

The reproducible native patch now refuses by default with `Unsupported/lifecycle_unverified`: no runtime path sets the internal lifecycle-verification flag. The native harness alone explicitly enables its controlled fixture to test narrower mechanics; this is not production authorization. Under that controlled fixture, a per-core mutation depth refuses capture during nested mCore resets and direct State deserialization, including failed loads; capture after exit preserves the expected generation and does not consume sequence numbers for refused requests. Named State load marks the core sticky unsupported before extraction, including early failure; reset and a subsequent successful named load do not reauthorize it. This conservative policy also applies when rewind uses named load.

Strict pinned-source replay passed **152 unified checks + 11 CNG fixtures**, and the separate lifetime regression passed **12 + 11**. Lua passed **70/70**, managed tests **126/126 with zero skips**, and the solution built with existing NU1902/NU1510 warnings. The Lua-enabled instrumented bridge returned `Unsupported/lifecycle_unverified` for three correlated requests, including after a real `ButtonA` enqueue; the managed action returned `Accepted` in 4 ms and the isolated emulator logged enqueue, press and release. One latency observation is not a bound, an ACK means enqueue only, and the fixture does not establish a gameplay transition. The run used an isolated ROM copy, owned process and loopback port; no original save, existing session, learner or Redis was used.

The nested-reset native transcript has SHA-256 `E444FFA3C3B86D037D50D11B6EE3E65B91EEC6E6A4E2DF01AFF512687C5D23BD`; the isolated bridge/action transcript has `8B6BBC27CD97733395C7F51FCB74FCF1F355F9B4E622B264FE0E1F521E3804B7`. Transcripts and associated sources remain in ignored `runs/s10-native/work/`, including `s10-default-guard-{red,green}.txt`, `s10-nested-guard-green.txt` and `bridge-managed-85c7b9c5547a472fa1cf0c2a3970dcb9/`. The later cartridge-yank checkpoint records the current patch/source hashes.

The guard resolves false availability, not lifecycle proof. Other mutation/alias paths, callback quiescence, real badge/starter/post-credits transitions, T1-T9 acceptance and required BMAD review remain open. Three existing State files and one battery save were inventoried by name and size only; their transition provenance has not been established. No S10 completion, archive, commit, merge or production eligibility is claimed.

An additional instrumented bridge run observed `SM83_CORE_FETCH` for all three refused frame-callback captures at `runLoop` depth 1. The selected source's `_updateFrameCount` reschedules when the CPU is not at fetch, then calls `GBFrameEnded`; that function performs SRAM cleanup, cheat refresh and stream callbacks before invoking frame callbacks, while frame counter increment, interrupt and frame-start work follow. This identifies a potentially useful instruction boundary, but neither proves callback atomicity against every writer/reentrant callback nor authorizes clearing the default guard. Its separate isolated transcript is `runs/s10-native/work/bridge-managed-b335bcefbc3b43a189255a549c7bd743/transcript.txt`, SHA-256 `CAF6CDDA6ECB9522315015C042A3A6B4B4F8B3F7FFC3CB8B5EE44E5F5BD089D2`; it also recorded a `ButtonA` enqueue/press/release and a 3 ms ACK, not a game transition or latency guarantee.

## Direct Cartridge-Yank Follow-Up

The selected Qt frontend's `CoreController::yankPak` directly calls `GBYankROM`, bypassing mCore image callbacks. With lifecycle eligibility enabled solely in the controlled owner-thread fixture, RED observed `image_unavailable` immediately after yank but an incorrect `Available` after reset restored the ROM mapping. The patch now marks the GB core sticky unsupported before the direct yank; reset cannot restore eligibility. This does not certify Qt, other direct memory access or game semantics.

At this checkpoint strict replay passed **153 unified + 11 CNG** and **12 lifetime + 11 CNG** checks; the solution build passed with existing warnings. Historical SHA-256: patch `B67C00BF8B1BCDCD6F29970163D1EC7AD92D5ACB3F9AE31BFF1914B424E6D898`; unified source `4D85A1115F9CC6BE6357B5B8CC9FC42A6C9617757EB7222C1D1F4BD5B41761EA`; `runs/s10-native/work/s10-yank-red.txt` `2127B3CEBE14EBA0815ED8695771A83009509A803F35B5342C640C0B0655C5CF`; `s10-yank-green.txt` `E6DC10A6917211922CAACC43AD473C703B76423918187119762E9FE997877FAD`.

The Lua-enabled isolated frontend was subsequently rebuilt from this patch with PNG support. Its real managed-client/LuaSocket/native exchange returned `Unsupported/lifecycle_unverified` before and after an accepted `ButtonA`; the emulator logged enqueue, press and release. This checks the latest build's refusal and action path, not a live cartridge-yank or gameplay transition. The retained run is `runs/s10-native/work/bridge-managed-719c5c69cac64fb3983d5cfc6245e03b/`; transcript SHA-256 `7C890BBF1CF6D699FB8E29D44EBC7EAD0731E80DC5444C41CCEA338CF2EE8C60`, fixture executable `59BA8777DC707DD83A6646568EB1AB2975E32D622BDAC1ADC4FD321676C641CE`. Runtime eligibility remains unverified.

## Direct ROM Unload Follow-Up

A controlled owner-thread RED showed that direct `GBUnloadROM`, followed by `GBLoadROM` of the same copied image and reset, could return `Available` again without observing the unload through mCore. `GBUnloadROM` now marks a loaded image sticky unsupported under the evidence mutex before unmapping it; an initial empty unload is not treated as removal of a loaded image. This conservative rule also applies to mCore replacement/unload, not just direct calls. It does not prove complete load atomicity, concurrent lifecycle coverage or safe reauthorization.

Strict pinned-source replay passed **154 unified + 11 CNG** and **12 lifetime + 11 CNG**; standalone Lua passed **70/70**, managed tests **126/126 with zero skips**, and the solution build passed with existing warnings. SHA-256: patch `0B19969F3EDA1C947ABEC4957209501E188BD97856705FDCD348BE73C7FD0CFE`; unified source `9F7B0E9C436ECB90852C00FB1792430AEB304B7D007DD85C9E0D5B64F157625D`; `runs/s10-native/work/s10-direct-reload-red.txt` `97A915605BA8B230F7C6DEC6E649C9044B547F2DF08BAD7EA7CEBEF83300C46C`; `s10-direct-reload-green.txt` `A0D37B93301CFB90B67CA5E1BE997E78617267210121F9AAFD7DE1E004FF5878`.

The Lua-enabled isolated frontend was rebuilt again from the current patch. The managed/Lua/native exchange still returned `Unsupported/lifecycle_unverified` before and after an accepted `ButtonA`, with press/release logged. It did not exercise a live unload, reload or gameplay transition. The retained transcript is `runs/s10-native/work/bridge-managed-ed9c9ba21a0047278e20098dcbee957c/transcript.txt`, SHA-256 `D2642FDC8676ACE09A650D6B2E9F5A9559EF61C9BD02FCA9364D9D2CF3C6F065`; fixture executable `459FD7A3ACE3E610C833D8E8981F70BA28E52AE449B470879577367A1B32E3EB`. No original saves or existing sessions were touched.

## Isolated State Inventory

The three existing State files have PNG signatures. An isolated Lua-enabled patched core with `USE_PNG=ON` and `USE_ZLIB=ON`, built from the pinned source with the existing cross-toolchain libraries, loaded one copied State per owned process on separate loopback ports. A first configuration without explicit cross-library paths failed before compilation; the corrected build succeeded without a download. No button commands were sent. The read-only native diagnostic sampled candidate addresses immediately after each named load; the real managed bridge correctly returned `Unsupported/lifecycle_unverified` in every run.

| Copied State | Candidate badge byte | Candidate starter bit | Candidate post-credits bit | Transcript SHA-256 |
|---|---:|---:|---:|---|
| `pokemon_red.ss1` | 0 | 0 | 0 | `948F2E8E38D16498DB7112400C699380570379C82C0E40A485906FA06885361F` |
| `pokemon_red.ss2` | 0 | 1 | 0 | `8941E80FEB17DFFEA6CDF912DB7D8CB894A5C09BABAD49A67BB0FE80E59A8449` |
| `pokemon_red.ss3` | 0 | 1 | 0 | `7EF95D4430281F8043DEBCEFEDCA228DE4CF851C00ED58FF456CF5795B172D26` |

These are raw, ineligible diagnostics, not attributed progress or proof that any two States straddle the actual starter event. No badge or completion transition was observed; none of T4-T6 is passed. The working-copy ROM and copied States, retained scripts and three transcripts are under ignored `runs/s10-native/work/state-inventory-20261227/` and `bridge-managed-{7e40b215a30f44238f68bc6dc15510c6,425a400cebfa4a4099018e9ea8ea9df5,2422925ea1ef401fa8da50917f530da1}/`. Original State hashes matched their copies both before and after the checks. The savedata reported by mGBA came from the isolated State load, not an original battery-save path. Runtime eligibility, loaded-image association and the history/legitimacy of these States remain unverified.

## Isolated Starter Gameplay Diagnostic

Two independent bounded runs loaded a copy of `pokemon_red.ss1` once before observation, then used only emulated button inputs and read-only diagnostic sampling in one owned process. The character left the house, followed Oak, selected Charmander and declined a nickname. A screenshot records “ASH received a CHARMANDER”; the candidate starter bit at `0xD74B & 0x04` changed from 0 to 4 at frame 7736 in Oak's lab in each run. The pinned game source sets `EVENT_GOT_STARTER` after the rival receives a starter, not at the earlier player-received message. No direct RAM write or further State load was issued by the diagnostic script.

This is a real observed raw game transition, but **not eligible S10 evidence**: the copied State's prior lineage is unknown, the diagnostic reads RAM directly rather than through an eligible evidence producer, and the runtime lifecycle guard remains unsupported. It does not pass T4-T6 or establish badge/completion transitions, attribution, or exactly-once progress. The two ignored run directories are `runs/s10-native/work/gameplay-aeaea38b7e844eb8858cd267ffdb9c95/` and `gameplay-01768428e7af48de8d849069a14d6134/`; both transcripts have SHA-256 `D5757748195507D1F772D1B137D39F96F32B2CF207197B3C10B93C293CBABFE4`. The first run retains the script, fixture executable, screenshots and provenance inputs. SHA-256: script `7F80A6B6E895FA83F07227627173A1A7D6225775A360B5B98E4D94B8FB9A0C4C`; fixture `1E15DCD7BB68A95455ADD661A2826A19754F69248D63A0D2955EA626DA8D8585`; transition screenshot `014DB0FC0578919F96AFD86636BE25DCFF173EC80353756437DF5554688F7EDA`; State `D5311DE75D686850E8BCEAA06A3F5016F3C0C93A27C0B1B75C4C3428AF06F155`; ROM `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B`. The original State and both copies had the same hash after the runs.

As a separate negative control, an owned process loaded the copied first State, observed a raw starter bit of 0, and invoked `loadStateFile` on a copy of the second State. The bit changed to 4 without gameplay; the actual Lua/native adapter returned exactly `Unsupported/lifecycle_unverified` with no facts both before and after the restore. This demonstrates that a raw 0-to-1 alone is not newly earned progress. It does not prove continuity handling for an eligible producer: lifecycle was already unverified before the restore. The retained run is `runs/s10-native/work/restore-60cb820924564d6ea8bc0d9f0f77f0d5/`; transcript SHA-256 `3530DF1A3831F1CB24DD82748B9F8A22A5240C2DBE5DD6042321134822D02305`, script `135CF7F608F8EB96ECB173927DE803E9163ABEE4E8555AA8D2706A0161CB1577`, and second State `B5B81A9B67CAB055D59C9F80C1E6CA1D30E010F6E17E70D3E0D71AE1ACBFB826`. Both original States still matched their working-copy hashes afterward.

An additional isolated frontend loaded a working copy of the existing battery save before reset and advanced the title screen with bounded inputs. This run showed a menu with `NEW GAME` and `OPTION`, not `CONTINUE`; it does not establish why the copied save was not offered, or prove that no usable progress exists in other contexts. The core logged savedata synchronization and the working save's hash changed; it is retained, not treated as an unchanged fixture. The original `src/data/roms/pokemon_red.sav` hash remained `C1005FD8AD32468E748A1E7A2FDA8C1FC36DAD708D39E70FB9BAAF7852C62CE3` before and after, while the copied output is `C637FE4C375ED1068335A4CF2506E24CA86B739A7D8A45094D0BE32201143050`. The retained directory is `runs/s10-native/work/battery-9ed5c71d4438499992d3c3ed13efb4b0/`; transcript SHA-256 `6B3EC61DF7E5852E8D49D6C26B5FD88A9416C43A176F8506E4D996C17110CD0B`, title-menu screenshot `826B89A50FBADB649E82F5C93A64DBB23449163E5BDDDC7A6ED659B3D8638FB2`, script `8DCF8BF8C24446DC3E4082D1FFFF21299ACCDD56C7A37D433608C226726FD360`, and fixture `948AAA157B3CD5C5B94C5AA28E16E40C6C5AFDFA588A0E6B95C22D94F4318487`. This supplies no badge/completion evidence.

Two subsequent isolated runs used a copied battery save, selected `NEW GAME` and played through the starter sequence without loading any State. Both observed the raw starter bit change from 0 to 4 at frame 20841 in Oak's lab; the native/Lua adapter returned exactly `Unsupported/lifecycle_unverified` before and after, with no facts. Thus this independently strengthens the raw gameplay observation without relying on the first State's lineage, but still does not establish eligible producer continuity or pass T4-T6. Runs are retained under `runs/s10-native/work/newgame-3ad254b920a042fd95413c0db59102b0/` and `newgame-6a5bb98dd1dc461597856f5900ff6111/`; both transcript SHA-256 values are `E0CBB69F094C0D451C734E1A1B54AF96DFB9D9A846B04C1BCC2F96075C5432FA`. Script SHA-256 `4116E3414D7D961F96FD5794636CBD2E59B99C07FE8C7B4E3C305E692BD0F0E8`; fixture `948AAA157B3CD5C5B94C5AA28E16E40C6C5AFDFA588A0E6B95C22D94F4318487`. The original battery-save hash remained `C1005FD8AD32468E748A1E7A2FDA8C1FC36DAD708D39E70FB9BAAF7852C62CE3`; owned working saves may have changed.

## Unverified Producer Build Admission

The managed client previously accepted the prototype's constant producer ID as a tested build, although different patched/instrumented binaries share that ID and none has passed lifecycle eligibility. A focused RED sent an otherwise well-formed response carrying that ID to the public client and got `Available`; the client now has no publicly authorized build and returns `Unsupported/unsupported_build` instead. An internal constructor allows the test assembly to exercise serialization and continuity against a fixture ID; it does not authorize a runtime build. A string supplied by the producer is not independent binary attestation. Before enabling any runtime build, establish and test its provenance and lifecycle/observation contract and explicitly review its catalog entry.

The focused admission/continuity and cross-language tests passed 8/8; the complete configured managed suite passed 127/127 with zero skips, and the solution build passed with existing NU1902/NU1510 warnings. This conservative guard does not change the required semantic or lifecycle acceptance signals.

## Contended Capture Boundary

A controlled native RED held the evidence mutex on a second thread while the owner requested capture: the previous blocking lock waited for the holder's bounded timeout before proceeding, outside the capture clock. The Windows prototype now starts its capture clock before a non-blocking lock attempt and returns `Unavailable/capture_busy` if the mutex is held. The focused fixture verifies refusal before the holder times out, zeroed facts and a subsequent first sequence of 1 after release. Its lifecycle flag is enabled only for the fixture; the runtime default and managed build admission remain fail-closed.

Strict replay passed **155 unified + 11 CNG** and **12 lifetime + 11 CNG** checks, the configured managed suite passed **127/127** without skips, Lua passed **70/70**, and the solution build passed with existing NU1902/NU1510 warnings. SHA-256: patch `70B97607FF61A056D3848BEF873EB670A96D190D90B87F4B87A93E9FE7468EC5`; unified source `70BB68E1BC2037535A5E892394CDD394608334363728BB47D25595CB4C71165A`; ignored `runs/s10-native/work/s10-lock-red.txt` `A7520123B0CF878D55346DA32AB8081DC0B22DFD61C75F7A8F883F0F8FDDA6FD`; `s10-lock-green.txt` `A81098CEEB8DBADCC2C3D4CCB9370556597E63E9E7B4C4D1AD5D9E93A162B54B`. This removes one blocking wait, not a hard real-time bound or proof that OS scheduling, CNG, transport, mutation and lifecycle paths are preemptible or safe.

A fresh Lua-enabled patched core and isolated owner-thread fixture were built from this patch. Through the actual managed client and LuaSocket bridge, three correlated evidence requests returned `Unsupported/lifecycle_unverified` without facts before and after an accepted `ButtonA`; press/release were logged. No contention was injected in this bridge run, and the 4 ms action ACK is not a bound or gameplay-transition proof. The ROM was copied, the loopback listener was owned by the fixture, and no existing emulator or original save was used. The ignored `runs/s10-native/work/bridge-managed-c6d6702875274ca8b01c05aea0b2952f/` retains the executable, scripts, driver inputs and transcript. SHA-256: transcript `CB3B61A6A9927E8997499C89399B060C20193FF0B618308B57BD76F5B75E0375`; executable `069E0EC8FC78DE0696B8E5988CA9745615F53938B02B38467686E01066D7DC9D`; C fixture `A41ABABCEBB5F70101F7B768E7F337F46CA1A3B82B6ECAF94BD0D1EED0E07AD8`; link script `D74A0FAEF8C716BE886EB730A4DBA04B7406D197CABA97FCEE4BC529C18E5A6D`; driver source `743A5C313FE54B6B2F7705EBCACFBC8EDA79FAF0C31877BE33099188EAF31A94`; build cache `FE2FD96331246ADCA2E7FF645CBA20D0E24CA8AA4D748ED1E891E25CF10F88A6`. The game-transition and acceptance gates remain open.

## Reentrant Capture Boundary

The Windows critical section permits same-thread recursion, so try-lock alone does not exclude nested capture. A controlled owner-thread fixture replaced the core's bus-read callback to request one nested capture while the outer capture was reading facts. RED failed the requirement that the nested request be refused and that the outer and next successful captures use sequences 1 and 2. The prototype now guards active capture under the same mutex: nested capture returns `Unavailable/capture_busy` with zeroed facts and does not consume sequence. This test injects a callback; it does not establish that the normal frontend actually reenters capture.

Strict pinned replay passed **156 unified + 11 CNG** and **12 lifetime + 11 CNG** checks; the solution build passed with existing NU1902/NU1510 warnings. SHA-256: current patch `BAC605BA2E76D075648207950A30EA45A615A648086FBF2BADA25D30A66971E7`; unified source `ADC743B4543BD557F130C66D049399DCC632093800A467AE103DC8F3C5D4C26D`; ignored `runs/s10-native/work/s10-reentrant-red.txt` `F44A0288CE1ED0FD9D12A8271CA659B7AC0CDE480403ECB1DC2D71DF04658CF6`; `s10-reentrant-green.txt` `B2E16CE75D758173C5FED18CCC761733A4ED2536F56C509DA3C13CF8C3F82C31`. This guard does not prevent or prove the safety of reentrant mutation, alias writes or lifecycle operations; default runtime and public managed build admission remain unsupported.

A freshly rebuilt Lua-enabled fixture from this patch again returned `Unsupported/lifecycle_unverified` before and after an accepted `ButtonA` through the managed/Lua/native bridge; press/release were logged. No nested capture was injected into this bridge run, and its 4 ms ACK is neither a bound nor a gameplay transition. The isolated run and build inputs are retained at `runs/s10-native/work/bridge-managed-a39416ca62014167bfd61ce72b733e87/`; transcript SHA-256 `C95C01C7E085EB89ACF62339328E83CB137D91E3D16EE90EBAF3A9782E3B767B`, executable `F59A68E4B9ECFCA84CF2F6ED66D5554CA30072D8DE9F920FEEC70AF817215E53`, link script `D8F02907865205D149C97AD3A3E4819B41559DB8B1A9EF80C6413DB8357CD03D`, and build cache `B632F8C8509E64013C281D13342A2DDFFCAE5D0C403F5BA9BF1BED0AA8CFA273`. The actual transitions, production eligibility and review gates remain open.

## Project-Local Experiment Storage (2026-10-31)

The user explicitly requested relocation of our project-specific C: temporary work for preservation and reuse. Current root is D:/Programming/PokemonRedRL-I1. The two former TEMP trees are fully copied and SHA-256 verified in runs/s10-native/archive/reference (6,519 files, 192,024,624 bytes) and archive/lua (three files, 1,268,983 bytes). Historical TEMP paths and artifact hashes below now refer to those preserved archives, not active locations. Total payload is 6,522 files, 193,293,607 bytes; no generic TEMP, installed toolchain or OS/Docker cache is included.

[Reusable sources and launchers](../../../../tools/s10-native/README.md) retain 29 byte-identical source/input files plus two PowerShell scripts and README. Current builds use the separate runs/s10-native/work/native-core-prototype tree, already prepared; run Invoke-Native.ps1 without -Prepare here. Archives, full upstream/reference trees, ROM copies, tools, binaries and generated evidence are ignored local project data, not Git-backed backups. Preserve them with project disk backups and never git-clean them. No staging, commit or publication is performed.

Fresh D: offline/no-pull build passes unified 15 checks plus 11 CNG fixtures and image-only regression 12 plus 11. Relocated Lua/DLL passes the actual standalone harness, 58/58. Each native/Lua process has a ten-second guard; existing build bounds remain. Both archive inventories were reverified after smoke. Fresh PE hashes differ from historical binaries; the old binaries remain byte-identical in the archive. No managed source changed or .NET suite rerun for relocation, and no production/semantic acceptance gate is closed.

| Project-local evidence under runs/s10-native | SHA-256 |
|---|---|
| transfer-reference.json | 41C232B8FBBEF468CEB99DA4BC83F3ACA407F2EFF43E2710BEE7477E170E4266 |
| transfer-lua.json | 5EA04D7615BBE6A4B38D5B4A8F170447B541E938786F75D95DD384B47AE9DA16 |
| relocation-native-smoke.txt | E52A354CCBA85971312A26A96FF83FC1C3FC678A323C4855B3345D71E6771374 |
| relocation-lua-smoke.txt | 0B1F513B83793CAA860BC8273266A4A2AECDE45BA8A3181D848E73C4FC370F66 |
| checkpoints/pre-write-counterexamples/native_sampler_unified.exe | 5C5869517FF2A76FED3D72F2B990ED0E2CD079C82BEAA4759CD9792FE24CEC74 |
| checkpoints/pre-write-counterexamples/native_sampler_lifetime_unified_regression.exe | DE38B7FA6B3119CEDCE6F965D9404F5A49016946E680DDC93651EF324FD60E46 |

DeleteSource is authorized only for the two recorded TEMP roots after complete destination/source rechecks and these smoke results. Cleanup outcome is recorded separately after execution. Future experiment artifacts belong under the project, not a new Windows TEMP tree. Original ROM/save/State, models/replay/SQLite, sessions, branches and indexes remain protected; native publication, Q1/Q2, real transitions and review remain open.

## Direct-Write Counterexamples (2026-11-01)

The next bounded experiment adds two actual-core negative coverage checks to the existing unified target, without changing native hooks or the fixture matching predicate. Both demonstrate missing invalidation, not a repaired production write boundary:

- After capturing actual RAM 0xD356=0x12 on core C, direct busWrite8 changes it to 0x34. A fresh capture sees 0x34 while the retained owned copy stays 0x12; generation is unchanged and sameImageLifetime still accepts the old copy. Core B is unaffected. Epoch matching cannot certify current RAM after this unobserved write.
- Direct rawWrite8 at ROM 0x150 with XOR 0x80 changes the actual active-image SHA-256 to the independently pinned mutated hash. The old capture retains the pristine digest but still passes sameImageLifetime at the unchanged epoch. This is a counterexample to loaded-image freshness, not support for patched-game achievement semantics.

The target passes 17 checks (the preceding 15 plus these two counterexamples) and 11 CNG fixtures; the unchanged image-only regression passes 12 plus 11. Negative tests deliberately assert the unsafe fixture behavior so changes to that boundary are discriminating. A PASS here means the gap is reproduced, not that write invalidation is implemented. CNG repetitions measured 41.261 ms and 35.414 ms respectively, not emulator/wire latency. No guest instructions, gameplay, original data, managed/Lua source or production eligibility policy changed.

Docker Engine was unavailable on the first attempt, before compilation. The installed Docker Desktop was started with its bounded CLI and the same focused build/check rerun passed using the pinned image, no pulls/network/install. Existing build/native guards and strict four-source comparisons remain. Before synchronization/rebuild, the prior mirror source and both project-drive binaries were SHA-verified into runs/s10-native/checkpoints/pre-write-counterexamples; the relocation table above points to these preserved historical binaries. Full archives remain unchanged.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-write-invalidation/unified-probe.c | 0B866974360C1F629A0C95C3C41FFB45C15527DCCC83AFB855C8C5DFDB9B77FD |
| runs/s10-native/checkpoints/pre-write-invalidation/native_sampler_unified.exe | CDBE9E8800786CF1E4301E7967D9169CAC7C5DA7CA9B6D7099F48CF474F502B0 |
| runs/s10-native/checkpoints/pre-write-invalidation/native_sampler_lifetime_unified_regression.exe | DE38B7FA6B3119CEDCE6F965D9404F5A49016946E680DDC93651EF324FD60E46 |
| runs/s10-native/write-counterexamples-smoke.txt | 1422804B0E94AFC9E9AB7233E4A9923A110E26722177287FE75703EA57E203DB |

Reproduce with tools/s10-native/Invoke-Native.ps1 from the existing prepared worktree. Next establish verified write/patch invalidation or an enforced unsupported-mutation boundary, then thread-owned native/Lua/bridge publication. These two entry paths are not every cheat/alias/guest mutation. Q1/Q2, all five full steps, six CAPs, T1-T9 and required transition/review gates remain open; no status/ID/dependency/fork/Git lifecycle change is implied.

## Native Byte-Write Invalidation (2026-11-01)

This limited test-only follow-up closes the preceding two counterexamples for mCore busWrite8/rawWrite8 while an explicit write observer is registered. The earlier counterexample source/binaries were hash-verified into runs/s10-native/checkpoints/pre-write-invalidation before rebuild; their table above now names the retained copies. It does not introduce production eligibility, instrument all mutation paths or change the official submodule.

First the existing counterexample expectations were changed to require epoch advancement and old-snapshot rejection. On the unchanged native core, compilation and prior checks passed, then RED failed specifically at direct bus RAM invalidation with zero tracked CNG resources. The guarded lifetime patch now exports a separate nullable S10ProbeSetWriteObserver and dispatches it before _GBCoreBusWrite8's store8 and _GBCoreRawWrite8's GBPatch8. Both sites are inside S10_NATIVE_LIFECYCLE_PROBE; the callback is unset in the image-only regression.

The unified callback uses the same automatically bound registry and advances its external epoch at entry. GREEN passes 17 checks plus 11 CNG fixtures, including:

- Actual RAM write 0xD356 0x12 -> 0x34: callback observes 0x12, advances once and rejects the retained snapshot before the store; a fresh fixture capture sees 0x34.
- Actual ROM patch at 0x150 XOR 0x80: callback observes the original byte and rejects the pristine retained snapshot before patching; a fresh fixture capture matches the independent mutated hash.
- Core C's two writes deliver exactly two callbacks, do not invalidate B, and a later write at UINT64_MAX does not wrap or revive eligibility after reset/unload/reload. Detach clears the observer at cleanup.

The rebuilt image-only regression passes 12 plus 11. Current CNG repetition times are 39.762 ms/34.550 ms, not emulator/wire latency. One patch-span count error was detected by the focused diff validator and repaired before strict replay. Patch/source CRLF normalization is mechanical; named/lifetime patches replay with --binary --fuzz=0, with context-only line offsets and four exact native-source comparisons. No existing working source is re-extracted or silently overwritten.

Fresh preparation now uses the pristine pinned source.tar plus current patches, rather than the old archived patched tree. Invoke-Native.ps1 -Prepare passes --prepare-source only for a new tree; the build script refuses an existing source or unexpected arguments, while normal runs retain strict comparisons. Actual preparation/build/tests passed in an owned runs/s10-native/prepare-validation-20261101 fixture containing only current inputs, source.tar and isolated ROM. Its resulting core.c matches the reviewed current source, and a second -Prepare refuses the existing tree. Build/native limits and offline/no-pull image remain unchanged.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-wide-write-invalidation/unified-probe.c | 039E13D3ACFFAB62CD4EEF1409F3626F06E24D70193F5CCEBA1A99F5ED471B67 |
| runs/s10-native/checkpoints/pre-wram-alias-policy/lifetime-observer.h | 30474C32606A93BEA08709B98EEED7BEA6B73BA2AA24CC7134A9A23051614669 |
| runs/s10-native/checkpoints/pre-wide-write-invalidation/lifetime-observer.patch | D6020DA5BA32BDA3EF342B57DDB13656DC0980A1EFACBB613A8BDD40426B79DC |
| runs/s10-native/checkpoints/pre-direct-cpu-barrier/build-unified-probe.sh | A42A35DAC28240CACCF892221840E840ADEB1254D07C3943E4C4D3943FA1C4BE |
| tools/s10-native/Invoke-Native.ps1 | 047AE64F9ADCBE2A07627A6576AE2FDACC7EE27BBA4A98E731A54E5CD13723B9 |
| runs/s10-native/checkpoints/pre-wide-write-invalidation/core.c | 224171F92301CD546B71B0825F1B1FB19038EE4BAFA96DD732514FD6B708C611 |
| runs/s10-native/checkpoints/pre-wide-write-invalidation/native_sampler_unified.exe | 9C11C13D2D327A7F6284C8468387A8CC615D7A166CCAACEFFDB745C50A81762B |
| runs/s10-native/checkpoints/pre-wide-write-invalidation/native_sampler_lifetime_unified_regression.exe | EC462BC90AA148CAFEB813AFC6051095ABCE42D5160278963A32B3529BD01F6E |
| runs/s10-native/write-invalidation-red.txt | 60E7B880D6C886057B479D5D26B1759B8139E6674BB4DC6CB38473A973357331 |
| runs/s10-native/write-invalidation-green.txt | 7B79ADBF080AA026F71CE955F2278C2B4B95A22FB8529ABC8E7C1FCC9E3D7E50 |
| runs/s10-native/write-invalidation-prepare.txt | 0C12269A8A1DFCFF4E997529618F36FB67F53CAA2AA99FAB78C73DC09486E8D3 |

Reproduce normal checks with tools/s10-native/Invoke-Native.ps1. Entry-only byte hooks are not a lock or whole-operation barrier. Bus/raw 16/32-bit functions, lower-level aliases/cheats, failed initialization/adoption, guest Init/New Game/autoload, thread-owned publication and final wire/read definitions remain unsupported/unverified. Fixture fresh capture after a write is not revalidation of patched-game achievements. All five full steps, six CAPs, T1-T9, Q1/Q2 and mandatory transition/review gates stay open. No managed/Lua source/suite, learner/Redis/training, original data/session or Git lifecycle operation occurred.

## Native Wide-Write Invalidation (2026-11-01)

The limited follow-up instruments mCore busWrite16/32 and rawWrite16/32 at entry under S10_NATIVE_LIFECYCLE_PROBE, using the existing nullable write observer and external fixture epoch. These functions perform lower-level byte stores directly, bypassing the covered 8-bit wrappers; each wide call therefore needs one observer before its first byte, not one per constituent byte.

Four actual-WRAM cases first failed on busWrite16 invalidation after the previous byte/lifecycle checks passed. GREEN verifies all four functions: callback sees the complete pre-write word 0x11223344; 16-bit writes produce 0x11227788 and 32-bit writes produce 0x55667788 at 0xD356. Each call advances epoch/notifies exactly once, rejects the retained snapshot at entry, preserves its copied byte 0x44 while fresh fixture RAM is 0x88, and leaves core B current. Each case seeds RAM with the observer deliberately detached before taking its baseline snapshot; this is test setup, not permission for unobserved production mutation. The existing saturation case still rejects capture after the seventh observed write without wraparound.

The unified target passes 21 checks (previous 17 plus four wide cases) and 11 CNG fixtures; the image-only regression passes 12 plus 11. Raw wide writes were exercised on WRAM, not a multi-byte ROM digest oracle or every address/segment. The previous single-byte ROM hash check remains. CNG repetition measurements are 40.207 ms/36.198 ms, not emulator/wire latency. Entry invalidation is not a whole-operation barrier or thread-safety proof.

Before changes, source/patch/core and both prior binaries were SHA-verified into runs/s10-native/checkpoints/pre-wide-write-invalidation; the preceding byte checkpoint table now references those preserved copies. Current mirrors match canonical inputs. Patch spans, strict --binary --fuzz=0 replay and four exact native-source comparisons pass; archive/reference and archive/lua remain immutable. Preparation/build scripts and header are unchanged from the verified fresh-Prepare checkpoint. No new source file/project, official submodule change, managed/Lua suite, game input, original data mutation or Git lifecycle operation occurred.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-retained-alias-counterexamples/unified-probe.c | FACF87F1619CEAC2C277AF953F1F1A6A6A3050EF6C00D39FA5CA93964ADA1A89 |
| runs/s10-native/checkpoints/pre-wram-alias-policy/lifetime-observer.patch | 826138328001204DA33D287DF38DA942A8EDF662717DA57FB9C4A320A6A8065F |
| runs/s10-native/checkpoints/pre-wram-alias-policy/core.c | 559EB492CEE1D055F86DA0D128FD0E2CE609229F9FF1E2FB4722090F060054D3 |
| runs/s10-native/checkpoints/pre-retained-alias-counterexamples/native_sampler_unified.exe | DF8C2C1675737E018EE1C7DD856E9B35672406C41202A868C6DCE2F8C28904E5 |
| runs/s10-native/checkpoints/pre-retained-alias-counterexamples/native_sampler_lifetime_unified_regression.exe | 102F350447D3FC3F670B714E3477D57C59FB2CD6AEDA3FCE180B84ED9AC25DCE |
| runs/s10-native/wide-write-invalidation-red.txt | C7C24F416DEA17CB423808E527D50FC62AC9FB3BCA4D310713BCD21DE6DE6530 |
| runs/s10-native/wide-write-invalidation-green.txt | AEC8A5FE36FDEDBC956E05B849C320E7EDCB928944D13E8D8DCA8E0B85CC4501 |

Reproduce with tools/s10-native/Invoke-Native.ps1 in the prepared worktree, under existing offline/build/native limits. Next investigate lower-level/cheat/alias mutation boundaries and thread-owned publication. The six mCore write wrappers are not all core mutation paths; failed-init/adoption, guest Init/New Game/autoload, final wire/read schema and actual badge/event/completion transitions remain unverified. All five full steps, six CAPs, T1-T9, Q1/Q2 and review gates remain open; no production sampler or patched-game achievement eligibility is delivered.

## Native WRAM Alias Refusal (2026-11-01)

_GBGetMemoryBlock returns gb->memory.wram directly. Two retained-pointer counterexamples proved that an alias obtained before capture changes actual 0xD356, then changes it again after fresh capture, while fixture epochs/notifications stay unchanged and both old snapshots still match. Copied bytes and owner B remain intact. Observing issuance alone cannot observe later pointer stores.

The provisional test-only response is sticky refusal: under S10_NATIVE_LIFECYCLE_PROBE a nullable S10ProbeSetWramAliasObserver runs before returning non-null WRAM. The fixture observer advances the owner's epoch and sets wramAliasExposed; matching/capture reject it until actual deinit removes its binding. Reset, image unload/load and fixture RAM initialization do not clear the flag. The pointer still works, but fixture sampling is refused. This is not an approved production eligibility rule or complete alias/ownership API.

RED failed on alias refusal with registration but no return-site dispatch. GREEN verifies invalidation before return, actual alias mutations, copied-byte immutability, byte-identical full output on refusal, one alias notification/epoch, no invented write notification, reset persistence and owner isolation. The saturation/reload case also verifies sticky exposure. Unified 23+11 replaces two counterexamples with two refusal checks; image-only 12+11 passes with alias observer unset. Final CNG fixture repetitions measured 39.992/36.059 ms, not emulator/wire latency. Initial compilation needed the GB memory header; strict --binary --fuzz=0 replay, spans and four-source comparisons pass after a local span correction.

Prior wide source/binaries are preserved in checkpoints/pre-retained-alias-counterexamples; initial alias source/core/header/library/patch/binaries are in checkpoints/pre-wram-alias-policy. Earlier hash tables now reference those copies where current inputs changed. Full archives and native/prepare scripts are unchanged. No new canonical file/project, official source edit, production API, .NET/Lua source/suite, gameplay, original data or Git lifecycle operation occurred.

| Preserved counterexample artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-wram-alias-policy/unified-probe.c | B8090042E90B79D0D382EFFA33037224F3A4AC2D43D21BB88B23595F3E0D4221 |
| runs/s10-native/checkpoints/pre-wram-alias-policy/native_sampler_unified.exe | 990AE1D4AB2A2D4A9C2CCF883BA8AD2E2C13C6E343859CF8A5C78490D1EBEF24 |
| runs/s10-native/checkpoints/pre-wram-alias-policy/native_sampler_lifetime_unified_regression.exe | BCCD121BE442B23969487E234531D21F81D12C33820BA58CC5047C0633BFBAD2 |
| runs/s10-native/retained-alias-counterexamples.txt | 7B402F2BE9006C0A31F31C006BDDBF03B647FEF94ED9EAEE4A63906095E9EAD5 |

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-rom-alias-counterexamples/unified-probe.c | 52CB31AE811A9421FD5D8B381999B734F0EAAAD43EEEF85718A658CBDB72823E |
| runs/s10-native/checkpoints/pre-rom-alias-counterexamples/lifetime-probe.c | EA7E8FE5B3BB4AA7FEA72DEC302278E994B38640B49FF5763BF75A9F237CD171 |
| runs/s10-native/checkpoints/pre-rom-alias-counterexamples/lifetime-observer.h | FE5C9CC9127B31F10FF63A06B15CC90FC99C98CD78C24EBD336A9EDF903B572E |
| runs/s10-native/checkpoints/pre-rom-alias-counterexamples/lifetime-observer.patch | 7E42EFB9DA87FC95663CC8E9CA63FDDE2B1DAB1B3BE95170459AED1AA4E7A56E |
| runs/s10-native/checkpoints/pre-rom-alias-counterexamples/core.c | 492B1B7F9F795801529A045D2551F2D12EB2D86700170A1F4C469BDCEFB5EB68 |
| runs/s10-native/checkpoints/pre-rom-alias-counterexamples/native_sampler_unified.exe | D953F057B1861A8751EC8B9D6F0D94EED06E308D5DF807255F1D9DE76B9724DF |
| runs/s10-native/checkpoints/pre-rom-alias-counterexamples/native_sampler_lifetime_unified_regression.exe | F1E032CCC9A1F23184BD22D4A93410CB287B13F78470DC17B90A09D682CBFEFA |
| runs/s10-native/wram-alias-refusal-red.txt | 1D4993D997B5D7A2FF3BD40D26EA129FEA5D3B543E3F4B1F5AB0619A5288D4A6 |
| runs/s10-native/wram-alias-refusal-green.txt | 40F6D72E492BB9D9B03C0F9655B53A784327D092FB02C55B92DB7EB4CFF1A0DB |

Reproduce with tools/s10-native/Invoke-Native.ps1 in the prepared worktree under unchanged offline/build/native bounds. Next resolve other mutable blocks (ROM/SRAM/VRAM/OAM/HRAM), lower-level/cheat/CPU stores and thread-owned publication. Exposure before observer adoption and other escape routes remain unsupported. All five full steps, CAP6/T9, Q1/Q2/schema/guest/real-transition/review gates and work statuses remain open.

## Native ROM Copy and Alias Refusal (2026-11-01)

Two actual-ROM counterexamples use one retained getMemoryBlock alias at 0x150: independent pristine/mutated SHA-256 values alternate across two captures while epochs/write notifications stay unchanged and old snapshots still match. This confirmed the same escape as WRAM, but instrumenting ROM access immediately would also taint the sampler's own getMemoryBlock call.

The opt-in S10ProbeCopyRom path instead queries length without returning the source pointer, then copies the complete active cartridge into an exact-capacity caller-owned buffer. Missing core/image or wrong capacity return zero before writes. The caller must provide a valid, non-overlapping owned destination; the API itself does not prove that ownership. Fixture capture checks the supported 1 MiB geometry, allocates its scratch copy, uses the existing CNG capture path and frees scratch on both copy failure and capture completion. Lifecycle image-length inspection also uses the non-alias query. No global bypass switch or temporary observer detachment is used for sampler copying; no production API or deadline/thread guarantee is established.

Two owned-copy checks verify a wrong-capacity destination remains entirely 0xA5, a null core is rejected, and the actual patched digest matches independently without invalidating either owner. The previously copied bytes retain the original independent digest after mutation of the active cartridge. Registration-without-ROM-return-dispatch RED failed on ROM refusal after owned-copy checks passed. GREEN dispatches before non-null ROM return, advances one epoch, marks romAliasExposed and rejects matching/capture with byte-identical full output. No write notification is invented for pointer stores. Actual reset/unload/reload cannot clear refusal; only deinit drops the binding. A new owner receives a fresh attachment and can capture without reviving the old one. The other current core stays valid throughout, then the WRAM refusal checks run independently.

Current unified 27+11 comprises the previous 23 checks plus two owned-copy and two ROM-refusal checks. Image-only 12+11 passes with alias observers unset. Final CNG fixture repetitions are 39.824/37.517 ms, not native copy/emulator/wire latency. Patch spans, strict --binary --fuzz=0 replay and four-source comparisons pass. Prepare/build scripts are unchanged; full reference/Lua archives remain immutable. Prior WRAM inputs/binaries are preserved in pre-rom-alias-counterexamples; pre-rom-owned-copy retains initial ROM counterexamples and pre-rom-alias-refusal retains the owned-copy intermediate stage. No new canonical file/project, official source change, .NET/Lua source/suite, gameplay, original data, training or Git lifecycle operation occurred.

| Preserved stage artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-rom-owned-copy/unified-probe.c | 5D646A1C41B23E0C8801A901B0D666CD7A912FE3ECDF7FA623F9BCAFD2AC8F86 |
| runs/s10-native/checkpoints/pre-rom-owned-copy/native_sampler_unified.exe | 2931EC2D7A75826F7B48F1249222E5AFFD0DE3F592D3EF5CB2DCD5373E15B00E |
| runs/s10-native/checkpoints/pre-rom-owned-copy/native_sampler_lifetime_unified_regression.exe | AF2108239BC81D35070FC3F9ABA648CCB79F9BF6387CCBAEEC333979F2870626 |
| runs/s10-native/rom-alias-counterexamples.txt | 77224C30DC90D24C9CB8C0A6381E5C84B8E45F482E7EAE9EC988FB0217A71453 |
| runs/s10-native/checkpoints/pre-rom-alias-refusal/unified-probe.c | 902E7A7AF87967DCCEEB582E15A1DEA2BF8AD8028AEA96E959B532DF40D27631 |
| runs/s10-native/checkpoints/pre-rom-alias-refusal/native_sampler_unified.exe | EC107AC812C474D5D826B069CB9F8833D01805546BC426826F3C4E2A0E66C5A5 |
| runs/s10-native/checkpoints/pre-rom-alias-refusal/native_sampler_lifetime_unified_regression.exe | 4EA77DF378DCB63D64EDF74E4E8650B847DB1EE310545AAF925781C8F6F2AC77 |
| runs/s10-native/rom-owned-copy.txt | 1CE00C6EEDFF634EF004746A5233AAF2DC69C54E84305D63F997F90D6ADF6F25 |

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-other-block-alias-refusal/unified-probe.c | 1B150E7E6272764145F384A9B89335F0606AB9738BA9EE4C5D0AC23B4F5E1700 |
| runs/s10-native/checkpoints/pre-other-block-alias-refusal/lifetime-probe.c | E412EB3A2CC9B118E51B85712AD3C491B2971AC889A74EF79AD2D834DCCD8AFF |
| runs/s10-native/checkpoints/pre-other-block-alias-refusal/lifetime-observer.h | CE6313E823F8FC6A08C4D1D5C5C0709829464167595893216AE10750541B86DD |
| runs/s10-native/checkpoints/pre-other-block-alias-refusal/lifetime-observer.patch | 13A6751288FD347AC66A455514C2AC9B99F0C3EAC6C0242F1B1963D8CB040191 |
| runs/s10-native/checkpoints/pre-other-block-alias-refusal/core.c | 8BC75671CFAC9854287EE524D784E15F5ACC0E0DE0BC2E207D987B5EA9DF00CA |
| runs/s10-native/checkpoints/pre-other-block-alias-refusal/native_sampler_unified.exe | EF4BECDED795BE6C3FAE0763FCD9CD47CE134690E09660AB542150F704EBAADC |
| runs/s10-native/checkpoints/pre-other-block-alias-refusal/native_sampler_lifetime_unified_regression.exe | 3875B3EA33761B2A13B1B139CB1A397D5B685145297725D123D53FB95F4FE55A |
| runs/s10-native/rom-alias-refusal-red.txt | AA534770F5EDC8C0C7F0B3F33FE142DF23569AA560F6FFD227F144195D88C967 |
| runs/s10-native/rom-alias-refusal-green.txt | B7EB9F5BF7D2CBCE5C079C612D909BB976FBCE02A11C4804191EDEDEF15A35F8 |

Solution build via dotnet build src/PokemonRedRL.sln --no-restore --nologo passes in 5.1 seconds with five existing NU1902/NU1510 warnings. Managed/Lua test suites were not rerun for this native-only change.

Reproduce with tools/s10-native/Invoke-Native.ps1 in the prepared worktree under unchanged offline/build/native limits. Remaining SRAM/VRAM/OAM/HRAM escapes, lower-level/cheat/CPU stores, pre-adoption exposures, thread-owned capture/publication and final wire/read schema remain unsupported. Caller-owned copying is not an ownership lock, and provisional ROM/WRAM refusal is not final achievement eligibility. All five full steps, CAP6/T9, Q1/Q2/guest/real-transition/review gates and work statuses remain open.

## Native Memory Block Alias Refusal (2026-11-01)

_GBGetMemoryBlock also returns actual VRAM, SRAM, OAM and HRAM storage directly. The first eight-case exposure/persistence fixture failed on VRAM refusal after previous ROM/copy checks passed. The opt-in nullable S10ProbeSetMemoryAliasObserver now dispatches before each of those four returns (only non-null dynamically allocated VRAM/SRAM; OAM/HRAM are embedded arrays). The fixture callback records block ID, advances one epoch and sets memoryAliasExposed. Matching/capture reject that owner until actual deinit, without pretending subsequent pointer stores emitted write notifications. This extends provisional fixture refusal, not final production eligibility or an ownership lock.

GREEN verifies two cases per block: invalidation inside the callback before alias return, exact ID and one notification/epoch, full byte-identical output on refused capture, and other-owner isolation; then actual first-byte mutation, restoration, reset/unload/reload persistence and fresh-owner recapture without reviving the old attachment. SRAM mutation is independently observed through savedataClone; VRAM/OAM/HRAM use native rawRead8. No escaped pointer is dereferenced after unload/deinit. A ninth negative check verifies SIZE_MAX returns NULL with unchanged length/epoch/notification count and both owners still valid.

Current unified 36+11 is the previous 27 plus eight block checks and one negative case. Image-only 12+11 passes with exposure observers unset. All six non-null memory-block return branches in this getter now have opt-in exposure dispatch; other native pointer APIs, lower-level/cheat/CPU stores and pre-adoption exposures are not covered. Final CNG repetition measurements are 38.934/36.269 ms, not emulator/wire latency. Exact patch spans, strict --binary --fuzz=0 replay/four-source comparisons and canonical mirrors pass. Solution build --no-restore --nologo passes in 0.6 seconds with four existing NU1902/NU1510 warnings; managed/Lua suites were not rerun.

Prior ROM-stage source/library/header/patch/core/binaries are preserved in checkpoints/pre-other-block-alias-refusal; preceding hash rows now point there. Native/prepare scripts and full reference/Lua archives are unchanged. No new canonical file/project, official source change, production ABI, gameplay, original data mutation, training or Git lifecycle operation occurred.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-cpu-execution-barrier/unified-probe.c | 341652F2B1294FD54F55FF1761C34CD82443D6171DC05FF5738AC968F13A0440 |
| runs/s10-native/checkpoints/pre-cpu-execution-barrier/lifetime-probe.c | 5FDF70D88558BFC0979C98213A5D20391A75C0D9084506532119F623D4A90CCE |
| runs/s10-native/checkpoints/pre-cpu-execution-barrier/lifetime-observer.h | A18A28FCEA193ADD9BA2123CB737757A1C91541BE25AD26835F983ACFB0B82A6 |
| runs/s10-native/checkpoints/pre-cpu-execution-barrier/lifetime-observer.patch | A43FA81D9FCD9CB1F8DE005AF5F16821E009080AFDEDD57791A4E8BA39719184 |
| runs/s10-native/checkpoints/pre-cpu-execution-barrier/core.c | C4F1A51363284E6D3FDE398CB3FC13B651356085B0F3F38FC186318EF57005C7 |
| runs/s10-native/checkpoints/pre-cpu-execution-barrier/native_sampler_unified.exe | 48361684CE7564C10A92396AAD3DC3E356081D4DC73DABB00C78D65F22805BF9 |
| runs/s10-native/checkpoints/pre-cpu-execution-barrier/native_sampler_lifetime_unified_regression.exe | 85843D651AF67F3D7F54191036B251346796D0B72B575DA76D76FF826EA62D84 |
| runs/s10-native/other-block-alias-refusal-red.txt | 9B82AAD36304D5E59246EB0F0BE40220B8BB40BE544A2B2F97547D58E3662F52 |
| runs/s10-native/other-block-alias-refusal-green.txt | B36E2EDF6897577B66551CACD9FC4A1FED1D68A7B28FC3C5A26FF1BD1FC1D954 |

Reproduce via tools/s10-native/Invoke-Native.ps1 under unchanged offline/build/native limits. Next resolve other native escape APIs, lower-level/cheat/CPU mutations, pre-adoption support and thread-owned capture/publication before the native/Lua/bridge boundary. All five full steps, CAP6/T9, Q1/Q2/schema/guest/real-transition/review gates and work statuses remain open. Getter exposure coverage is not a complete mutation set or approved achievement eligibility.

## Native CPU Execution Barrier (2026-11-01)

The owning mCore step/runLoop/runFrame bodies call SM83Tick/Run directly, bypassing write wrappers. A controlled HRAM program (EA 56 D3 18 FE, A=0x67, PC=0xFF80) stores 0x67 into WRAM 0xD356, then loops. Test setup seeds HRAM/WRAM with the write observer detached before baseline capture; no ROM patch, user emulator input or gameplay achievement is involved. Discriminating RED first verifies the actual step store with unchanged wrapper notification count, then fails the missing execution barrier.

The opt-in nullable S10ProbeSetExecutionObserver now brackets all three complete native calls. The fixture increments per-owner executionDepth at entry and advances epoch only for the outermost call. Matching/capture are refused through the exit callback; depth is decremented after its inspection. GREEN checks real stores, immutable old copied RAM 0x12 versus fresh 0x67, one begin/end pair and epoch per normal call, full unchanged output at entry/exit, restored capture after return and other-owner isolation. A nested actual step uses two callback pairs but one epoch and cannot release the outer barrier early. This is a reentrant fixture barrier, not a cross-thread lock or complete CPU API coverage.

SM83Run may return at an already-due event without executing an instruction. The initial runLoop fixture exposed that assumption; it now processes the pending event with the observer active before setting registers/program and capturing its baseline. No emulator execution semantics were changed. Initial compilation also required moving the existing referenceHash declaration before its new observer.

Current unified 44+11 is the previous 36 plus four execution cases with two checks each. Image-only 12+11 passes with execution observer unset. Final CNG repetition measurements are 39.844/36.690 ms, not CPU/emulator/wire latency. Patch spans, strict --binary --fuzz=0 replay and four-source comparisons pass. Required solution build --no-restore --nologo passes in 1.8 seconds with four known NU1902/NU1510 warnings; managed/Lua suites were not rerun.

Six prior inputs/binaries were hash-verified into checkpoints/pre-cpu-execution-barrier before mirror synchronization. The prior core was regenerated by reversing only this turn's four setter lines and verified against its complete previous C4F1A5 SHA-256 before checkpoint write; earlier table rows now reference these preserved artifacts. Native/prepare scripts and full reference/Lua archives are unchanged. No new canonical file/project, official source change, production ABI, original data mutation, training or Git lifecycle operation occurred.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-register-write-barrier/unified-probe.c | 076ADAE1216E449EAC04C7E6AD2E7555D7B738CE75E3CAC36C05FF599E66BDC0 |
| runs/s10-native/checkpoints/pre-register-write-barrier/lifetime-probe.c | 97A8561D194BD56137C60984F071D18D4A78AAE1F80F68D9A9B4246598F49E6B |
| runs/s10-native/checkpoints/pre-register-write-barrier/lifetime-observer.h | E54CD0FD02E944DFAB8008F6E16B40B912AA11713185F2EF2CD8893001C55C79 |
| runs/s10-native/checkpoints/pre-register-write-barrier/lifetime-observer.patch | EFEC4F4D171B13326A3CBD9257609010B9366DBAC6CB35847EE90BCD95CA7DB6 |
| runs/s10-native/checkpoints/pre-register-write-barrier/core.c | DD4CDEAACD00CF93A2EAABE8927C9F499E3C97A44A9F8FC8A9F58C93CF456A3D |
| runs/s10-native/checkpoints/pre-register-write-barrier/native_sampler_unified.exe | B7241518077F694F3CC0D71DDC29367B5614039D75ABC42C2C7F94E41BCB29E0 |
| runs/s10-native/checkpoints/pre-register-write-barrier/native_sampler_lifetime_unified_regression.exe | 16C8E658DF3D1DC686B62919CD7C17CDD533EC6079AAF60BF91D553CBA337AE6 |
| runs/s10-native/cpu-execution-barrier-red.txt | 62FD4047B7EC96A42846AE43670A05C76FF8ED3BF821C3EFC81BD8578BC7E6A4 |
| runs/s10-native/cpu-execution-barrier-green.txt | 8FEF4C4C2639A803EE793315D89F165E2DECDCC08D6638FE2980AC87C1378F48 |

Reproduce via tools/s10-native/Invoke-Native.ps1 under unchanged offline/build/native limits. Direct low-level CPU calls outside these wrappers, cheat/register/other mutation APIs, pre-adoption exposures, cross-thread capture/publication, failure preemption and final native/Lua/bridge schema remain unsupported. Execution barriers do not resolve guest Init/New Game/autoload or actual achievement/completion eligibility. All five full steps, CAP6/T9, Q1/Q2/guest/real-transition/review gates and work statuses remain open.

## Native Register Write Barrier (2026-11-01)

The mCore writeRegister implementation directly assigns CPU registers, including PC active-region selection, without the existing memory-write or execution notifications. RED verifies an actual masked b-register write, then rejects missing epoch/capture barriers. The test uses the isolated core and reference image only; no guest achievement, ROM patch, original emulator session or training is involved.

The existing implementation is now a private _GBCoreApplyRegisterWrite helper, with its masks, case sensitivity, return values and PC handling unchanged. The original _GBCoreWriteRegister entry point brackets the complete attempt with the nullable S10ProbeSetExecutionObserver already used by execution wrappers. Fixture executionDepth blocks matching/capture through the exit callback, advancing epoch only at outer entry. Rejected attempts conservatively invalidate too; this is a test-only choice, not final production eligibility policy. The observer permits setup before an execution witness exists; register tracing is enabled only for these cases.

GREEN adds 35 checks to the previous 44: two each for all 14 supported names (b/c/d/e/h/l/a/f/bc/de/hl/af/pc/sp), two each for unknown/A/empty-name rejection, and one read-only control. Actual register reads verify masks, negative/wide input truncation or unchanged rejected-write value. Entry/exit reads prove dispatch before assignment and after return; each attempt has one balanced pair/epoch, unchanged memory-write count, refused capture with full unchanged output, stale old sample, fresh post-return capture with unchanged copied RAM and other-owner isolation. Lowercase/uppercase register reads agree without notifications or epoch changes. An unrelated hardcoded A value in this control was removed after the 17 write cases passed; no emulator read semantics were changed.

Initial patch fragments lacked a file header; adding it exposed a strict insertion-hunk rejection. Three local retries ended without GREEN and work paused before user-approved continuation. An isolated bounded replay of the actual state/reset/named-patched intermediate source confirmed matching CRLF context. Correcting coordinates alone did not fix rejection; balancing the insertion context to three lines on each side did. Final strict --binary --fuzz=0 replay and all four controlling source comparisons pass. The diagnostic transcript is retained below. The patch uses separate explicit file sections for register and prior lifetime hooks; no fuzzy or source-comparison bypass was introduced.

Final native results are 79 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures with the observer unset. CNG repetition measurements are 37.232/37.743 ms, not register/emulator/wire latency. Required solution build --no-restore --nologo passes in 2.9 seconds with four known NU1902/NU1510 warnings; managed/Lua suites were not rerun. Seven previous controlling inputs/binaries were copied and hash-verified into checkpoints/pre-register-write-barrier before the first register edit; prior CPU table rows now reference them. Native scripts and immutable full archives are unchanged. No new canonical file/project, official source change, production ABI, Git lifecycle action or original data mutation occurred.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-direct-cpu-barrier/unified-probe.c | CB388BA8FD0D239D4E175FA74497AB4748EE26A2A67FBF7B4ABA53C64A0CF3BF |
| runs/s10-native/checkpoints/pre-direct-cpu-barrier/lifetime-probe.c | 97A8561D194BD56137C60984F071D18D4A78AAE1F80F68D9A9B4246598F49E6B |
| runs/s10-native/checkpoints/pre-direct-cpu-barrier/lifetime-observer.h | E54CD0FD02E944DFAB8008F6E16B40B912AA11713185F2EF2CD8893001C55C79 |
| runs/s10-native/checkpoints/pre-direct-cpu-barrier/lifetime-observer.patch | 2EB15C4319DB12FA9D221B96F2464996274D2EF67B2B4CD373365FFDBB9B2E20 |
| runs/s10-native/checkpoints/pre-direct-cpu-barrier/core.c | 1CE2282164E0C35F9B60162C14418AF26ACF9DF93EDB565358AEB473E0C348F9 |
| runs/s10-native/checkpoints/pre-direct-cpu-barrier/native_sampler_unified.exe | 2A06D7163E245C92D1DC33E37EA2CB323860A2E53A190DECD946051F4096C0E0 |
| runs/s10-native/checkpoints/pre-direct-cpu-barrier/native_sampler_lifetime_unified_regression.exe | 6523F7201E5C16FCD4A967B912EE9ACFD27B8A35FAEF18F34E07E525AC6A0D3D |
| runs/s10-native/register-write-barrier-red.txt | 86A13686C6DC461B3ADF175A89C387BBA9A31C7E8B21B42F30F4587A457629FE |
| runs/s10-native/register-write-barrier-green.txt | CF7B77F0191AA588D1EE5807BDD7FB4C5683E54C33111BBFCEFD54832DDA569C |
| runs/s10-native/register-write-replay-diagnostic.txt | 1B5DFA066A0A73DFE26811009C69DE923E18D8046F2A4287C15B687961E8E06D |

Reproduce via tools/s10-native/Invoke-Native.ps1 under unchanged offline/build/native deadlines. Direct CPU/register-field mutation outside mCore writeRegister, cheats, other pointer/mutation APIs, pre-adoption exposures, cross-thread capture/publication and failure preemption remain unsupported. Final native/Lua/bridge schema, guest Init/New Game/autoload, actual achievement/completion eligibility and all five full steps/CAP6/T9/Q1/Q2/real-transition/review gates remain open; S22 baseline/dedup/playthrough work is separate.

## Native Direct CPU Barrier (2026-11-01)

Direct SM83Tick/SM83Run calls bypass mCore execution observers. RED runs the same controlled HRAM store as the wrapper fixture through SM83Tick: actual WRAM changes from 0x12 to 0x67 with no mCore/write notification, then the missing standalone epoch barrier fails. Only the isolated fixture core/image is used; no original session, guest achievement, ROM patch or training occurs.

Under the existing library-wide S10_NATIVE_LIFECYCLE_PROBE macro, nullable S10ProbeSetCpuExecutionObserver brackets the complete Tick/Run bodies, including event processing. The unified observer finds the CPU's existing live owner in the bounded registry and shares one execution-depth implementation with mCore callbacks, retaining separate notification counts. Only outer entry advances epoch; capture stays refused through exit. Unbound CPUs are not adopted or declared eligible by this fixture lookup. This remains synchronous test infrastructure, not thread synchronization or production ABI.

GREEN adds four checks to the previous 79: real stores and barriers for direct Tick/Run. Each case warms the already-due event through the observed mCore path before setup/baseline; direct dispatch is bounded to 128 calls. Every direct callback pair refuses capture with unchanged full output, every standalone call advances one epoch, old copied RAM stays 0x12, fresh post-return RAM is 0x67, mCore/write counts stay unchanged and the other owner stays valid. Existing wrapper/nested-step checks still require one outer epoch even with nested low-level callbacks; all register/mask/rejection/read-only cases pass.

Current results are 83 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures with CPU observer unset. Repeated CNG measurements are 47.755/42.322 ms, not CPU/emulator/wire latency. Strict --binary --fuzz=0 replay now compares five controlling files, adding src/sm83/sm83.c without removing any prior comparison. Required solution build --no-restore --nologo passes in 3.2 seconds with four known NU1902/NU1510 warnings; managed/Lua suites were not rerun.

Nine preceding inputs/binaries, including pristine sm83.c and the prior four-source build script, were copied and byte/hash-verified into checkpoints/pre-direct-cpu-barrier before the first edit. Prior register table rows now reference the seven matching checkpoint artifacts; its three transcripts are unchanged. The native launcher, CMake definitions, official source and immutable full archives are unchanged. Canonical file/project inventory is unchanged; only the retained patch, private header/fixture and existing build check gained CPU support. No Git lifecycle, original data, learner/Redis or native/Lua/bridge production change occurred.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/unified-probe.c | 07CC68D1CF3ACFCFC27DEC0131E67E6AB31B7E1BBFD74DF2517CD285D87FEA4E |
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/lifetime-probe.c | 97A8561D194BD56137C60984F071D18D4A78AAE1F80F68D9A9B4246598F49E6B |
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/lifetime-observer.h | 6F4165E3EF175C35ABAE1E2A141DE3CFF5563012EE288974602D6C59D5FC762A |
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/lifetime-observer.patch | 6A17948BE3239C736F376CCFE2BFD9B009C63186ABAD145DD8AAD401FB50C05A |
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/build-unified-probe.sh | AB5FBA4A6B32DF733208CFFA2BEB79354D15FDBDAD6CA53E39333B71E89DCEE4 |
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/core.c | 1CE2282164E0C35F9B60162C14418AF26ACF9DF93EDB565358AEB473E0C348F9 |
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/sm83.c | 7DFE4D1DD3932F36FDDC8C1610CD2DDC90EDEE965314607F5EB8D45C722022C0 |
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/native_sampler_unified.exe | 1E1C4DB1256A9C18429E6BD8F418D92CAA781FDC71B8395A15927B10B58103CF |
| runs/s10-native/checkpoints/pre-cpu-irq-barrier/native_sampler_lifetime_unified_regression.exe | 91071885897738C24023A8389BCBF83C3D9C253167DF9D51C040BD0A4C6B8033 |
| runs/s10-native/direct-cpu-barrier-red.txt | 3A97778204A6BB85ABA12BCFD6101B3BE6C54D7E73ABFF6E8A303AABF5BDCDD7 |
| runs/s10-native/direct-cpu-barrier-green.txt | 9EC3BEAEB1431867A6CE934984B833F173ED64B923BF1B29B7D1022A22E208A9 |

Reproduce via tools/s10-native/Invoke-Native.ps1 under unchanged offline/build/native deadlines. Direct register-field mutation, reset/IRQ/component/internal-memory APIs outside these entry points, cheats and other pointer/mutation paths remain unverified. Pre-adoption exposures, cross-thread capture/publication, failure preemption, final native/Lua/bridge schema, guest Init/New Game/autoload, achievement/completion eligibility and all five full steps/CAP6/T9/Q1/Q2/real-transition/review gates remain open. S22 baseline/dedup/playthrough work remains separate.

## Native CPU IRQ Barrier (2026-11-01)

SM83RaiseIRQ directly sets irqPending without the prior CPU execution dispatch. RED observes the actual false-to-true flag mutation with no mCore/write notification, then fails the missing epoch/capture barrier after all preceding direct Tick/Run cases pass. CPU Reset remains a separate unresolved path because its board callback and existing mCore reset attribution require coordinated checks; it was not instrumented here.

The existing opt-in S10ProbeSetCpuExecutionObserver now brackets the complete IRQ request, leaving the pending-flag operation unchanged. The unified fixture reuses the same owner/depth logic and separate CPU counts. GREEN adds six checks to the previous 83: flag behavior and barrier for a fresh request, idempotent repeated request, and a controlled nested request from the CPU entry observer. Observed flags are false-to-true, true-to-true, false-to-true. Existing mCore resets seed the first/third case before baseline capture; this is not guest Init/New Game semantics or an actual game interrupt/completion witness.

Each ordinary/repeated request has one balanced CPU pair; nested request has two pairs but one outer epoch. Entry/exit flag reads verify pre/post mutation, every callback refuses capture without altering the full output, old sample becomes stale, post-return capture retains unchanged copied RAM, mCore/write counts remain unchanged and the other owner stays valid. Repeated requests conservatively invalidate even when the flag is already pending; that remains a test-only policy, not final production eligibility. All previous execution/register/alias/state checks pass.

Current results are 89 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures with CPU observer unset. CNG repetition measurements are 44.968/46.040 ms, not IRQ/emulator/wire latency. Strict --binary --fuzz=0 replay and five-source comparisons pass with 13 retained hunks. Required solution build --no-restore --nologo passes in 1.8 seconds with four known NU1902/NU1510 warnings; managed/Lua suites were not rerun.

Nine preceding controlling inputs/binaries were copied and byte/hash-verified into checkpoints/pre-cpu-irq-barrier before the first edit; previous direct CPU table rows now reference those preserved copies. Its two transcripts remain unchanged. Native/build scripts, header, CMake definitions, official source and full immutable archives are unchanged. No new canonical file/project, production ABI, Git lifecycle action, original data/session, training or Redis mutation occurred.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/unified-probe.c | 7412E3B6A182D5570DB7068613C0FBA987990D8960DC971B201129ED9B13E04C |
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/lifetime-probe.c | 97A8561D194BD56137C60984F071D18D4A78AAE1F80F68D9A9B4246598F49E6B |
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/lifetime-observer.h | 6F4165E3EF175C35ABAE1E2A141DE3CFF5563012EE288974602D6C59D5FC762A |
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/lifetime-observer.patch | B45A2B02F6413C58A42AF07AEA1DE868117C919D11EAD67B6DEAA7AE609DD9B3 |
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/build-unified-probe.sh | AB5FBA4A6B32DF733208CFFA2BEB79354D15FDBDAD6CA53E39333B71E89DCEE4 |
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/core.c | 1CE2282164E0C35F9B60162C14418AF26ACF9DF93EDB565358AEB473E0C348F9 |
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/sm83.c | D89E6459A11FD875FC3671185E742319C4F64CFF30427C7E9A89500BBC238FD8 |
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/native_sampler_unified.exe | 15A4807A65AAE42BB9260ECDC65037C8A3A48CF3F519718DDA97E5835438D3B2 |
| runs/s10-native/checkpoints/pre-cpu-reset-barrier/native_sampler_lifetime_unified_regression.exe | BC00F63C442C113DEFFA7601768137F1E1CF24E38AFCC46BA5A258791AAC602D |
| runs/s10-native/cpu-irq-barrier-red.txt | EB5CBF52E2CB7DD4C7D9AA9A21EC1AD99D33E12CF51B4A16EDFEA51851B90F68 |
| runs/s10-native/cpu-irq-barrier-green.txt | 679A9297AD092B67BF6D3F48B19C6FB2C6D2062AB4EE24337B0EB5DC2D4D65F5 |

Reproduce via tools/s10-native/Invoke-Native.ps1 under unchanged offline/build/native deadlines. Direct CPU field/reset/component/cheat/internal-memory/other mutation paths, pre-adoption exposures, cross-thread capture/publication, failure preemption and final native/Lua/bridge schema remain unverified. Guest Init/New Game/autoload, achievement/completion eligibility and all five full steps/CAP6/T9/Q1/Q2/real-transition/review gates remain open; S22 baseline/dedup/playthrough work stays separate.

## Native Coordinated CPU Reset Barrier (2026-11-01)

SM83Reset mutates CPU state and calls the actual GBReset board handler. The mCore reset entry additionally changes state before SM83Reset and after it (including final timing interruption); it has no early return. RED observes real direct CPU/board reset with PC 0x100 and pending IRQ cleared, then fails the missing complete reset barrier after all preceding IRQ cases pass.

The existing nullable CPU execution observer now brackets the complete SM83Reset body, including its board callback. The existing mCore execution observer brackets the whole _GBCoreReset body, before the reset observer and through final timing work. The fixture reset observer retains its count and pre-mutation RAM inspection but advances epoch only when executionDepth is zero. Thus direct/repeated CPU reset gets one CPU pair/epoch; mCore reset gets one core pair plus one nested CPU pair, still one outer epoch. Unchanged source behavior includes BIOS/model reset and timing operations; guest Init/New Game semantics are not inferred.

GREEN adds six checks to the previous 89: actual reset and barrier for direct CPU reset, coordinated mCore reset, and repeated direct CPU reset without reseeding. A scoped fixture wrapper calls the original irqh.reset board handler and restores its pointer afterward. Before/after board-handler inspection requires active depth and refused capture with the full output unchanged. Cases verify cleared pending state, reset fetch state, one actual board call, original reset-observer count (mCore only), balanced core/CPU pairs, capture refusal through exit, one epoch, stale old sample, fresh copied RAM matching actual post-return WRAM and other-owner isolation. No IRQ instruction servicing, achievement or completion witness is claimed.

The initial coordinated patch failed parsing because the CPU reset hunk omitted one declared blank context line; restoring that line resolved the local error. Strict --binary --fuzz=0 replay, 15 hunk spans and all five controlling source comparisons pass without a bypass. Final native results are 95 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures with execution observers unset. Repeated CNG measurements are 42.334/45.150 ms, not reset/emulator/wire latency. Required solution build --no-restore --nologo passes in 3.1 seconds with four known NU1902/NU1510 warnings; managed/Lua suites were not rerun.

Nine prior controlling inputs/binaries were copied and byte/hash-verified into checkpoints/pre-cpu-reset-barrier before the first edit; previous IRQ table rows now reference those preserved artifacts. Its two transcripts remain unchanged. Native/build scripts, header, CMake definitions, official source and immutable full archives are unchanged. Canonical file/project inventory is unchanged; no new ABI, Git lifecycle action, original session/data, training or Redis mutation occurred.

| Current artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/checkpoints/pre-board-reset-barrier/unified-probe.c | 749508DC35C202C6EB188F9A3AD2CAD5E8156DBF611DEF3F6937A960C00047FD |
| runs/s10-native/checkpoints/pre-board-reset-barrier/lifetime-probe.c | 97A8561D194BD56137C60984F071D18D4A78AAE1F80F68D9A9B4246598F49E6B |
| runs/s10-native/checkpoints/pre-board-reset-barrier/lifetime-observer.h | 6F4165E3EF175C35ABAE1E2A141DE3CFF5563012EE288974602D6C59D5FC762A |
| runs/s10-native/checkpoints/pre-board-reset-barrier/lifetime-observer.patch | 0FCEA6EB2EF8621E4182F5E899E520603DC58AEC340B38B91DF8AC714E0C04E4 |
| runs/s10-native/checkpoints/pre-board-reset-barrier/build-unified-probe.sh | AB5FBA4A6B32DF733208CFFA2BEB79354D15FDBDAD6CA53E39333B71E89DCEE4 |
| runs/s10-native/checkpoints/pre-board-reset-barrier/core.c | 6C6E368BA68DDB6D98DA0584E8A2ED2D7B61BC5FCC962616E9FB1948460F557F |
| runs/s10-native/checkpoints/pre-board-reset-barrier/sm83.c | 42B6EC4DD6C47A5C72330BF6644B51FAD085C1D22D78F2FFEC2454707B55B14B |
| runs/s10-native/checkpoints/pre-board-reset-barrier/native_sampler_unified.exe | 7341B84A989B19EE018CF11819B0FDA42EBFC256E504562D05C17C5D83CD297F |
| runs/s10-native/checkpoints/pre-board-reset-barrier/native_sampler_lifetime_unified_regression.exe | C5BD8F5F71C84AA89BCB1F4208D7DE2768632FF7450197425054C25025B5D8EC |
| runs/s10-native/cpu-reset-barrier-red.txt | 9B6D303852AF9DC56F3038C1954FB08E9917B9E4762760D608C53B162B614474 |
| runs/s10-native/cpu-reset-barrier-green.txt | 07E880A2A0AA1CD8D82EE348F59D790EBD38D4323A0CE9346A0886D6977D7630 |

Reproduce via tools/s10-native/Invoke-Native.ps1 under unchanged offline/build/native deadlines. Direct GBReset/CPU field/component/cheat/internal-memory/other mutation APIs remain unverified, as do pre-adoption exposures, cross-thread capture/publication, failure preemption and final native/Lua/bridge schema. Guest Init/New Game/autoload, achievement/completion eligibility and all five full steps/CAP6/T9/Q1/Q2/real-transition/review gates remain open; S22 baseline/dedup/playthrough work stays separate.

## Native Direct Board Reset Barrier (2026-11-01)

Direct GBReset changes actual PC to 0x100, clears seeded cpuBlocked/earlyExit/doubleSpeed and pending IRQ, but bypasses SM83Reset and the mCore reset observer. After preceding coordinated reset checks pass, RED confirms those actual effects then fails capture invalidation. The fixture first needed the full gb.h type declaration; its initial pending-IRQ-preservation oracle was corrected to observed clearing before recording this discriminating RED.

Under the existing probe macro, a test-only S10ProbeDispatchCpuExecution helper forwards to the same nullable CPU observer. GBReset enters before its first assignment and exits after GBSavedataUnmask. No native reset behavior or new registry is introduced. The existing owner mapping does not adopt unknown CPUs. CPU notification counters now count both CPU and board dispatch: standalone GBReset has one pair; SM83Reset has two nested pairs; mCore reset adds one core pair. Shared depth advances one outer epoch, retaining the original mCore-only reset count. The preceding CPU/mCore/repeated reset cases verify this changed pairing without weakening their barrier checks.

GREEN adds four checks to the previous 95 for direct and repeated board reset. A scoped setActiveRegion wrapper invokes the original function near the reset tail and checks active depth, invalid old sample and refused capture with the entire output unchanged before/after that internal callback. Its pointer is restored afterward. Both cases require one internal callback, balanced entry/exit, no mCore/write notification, one epoch, stale old sample, fresh copied RAM matching actual post-return WRAM and other-owner isolation. Repeated invalidation remains a conservative fixture policy, not a production eligibility decision.

Two initial GB diff contexts were rejected despite matching CRLF and declared spans; extending them with exact nonempty neighbors resolved strict replay. --binary --fuzz=0, 18 hunk spans and all five full-source comparisons pass without a bypass. Final native results are 99 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Required solution build --no-restore --nologo passes in 1.4 seconds with four known NU1902/NU1510 warnings; managed/Lua suites were not rerun.

Ten prior controlling inputs/binaries, including gb.c, were copied and byte/hash-verified into checkpoints/pre-board-reset-barrier before the first edit. The preceding coordinated-reset table now names its preserved artifacts; its two transcripts remain unchanged. Launcher/build scripts, private lifetime library, CMake, official source and canonical file/project inventory are unchanged. No production ABI, Git lifecycle action, original session/data, training or Redis change is delivered.

| Current artifact relative to repository | SHA-256 |
|---|---|
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 77C580978D2BC56E2028BFED11CC5243B21E0EDA435AC00BE2190AB944FF9CBB |
| tools/s10-native/reference/native-core-prototype/lifetime-probe.c | 97A8561D194BD56137C60984F071D18D4A78AAE1F80F68D9A9B4246598F49E6B |
| tools/s10-native/reference/native-core-prototype/lifetime-observer.h | AE149FFF274D182EF0535EE506A3B5D2BF80C31E872F02185E180C195334657D |
| tools/s10-native/reference/native-core-prototype/lifetime-observer.patch | 202E73E7DDA473F56F4110C5548358BEBDB0901E41FB87B964D3DB30D9886E94 |
| tools/s10-native/reference/native-core-prototype/build-unified-probe.sh | AB5FBA4A6B32DF733208CFFA2BEB79354D15FDBDAD6CA53E39333B71E89DCEE4 |
| runs/s10-native/work/native-core-prototype/source/src/gb/core.c | 6C6E368BA68DDB6D98DA0584E8A2ED2D7B61BC5FCC962616E9FB1948460F557F |
| runs/s10-native/work/native-core-prototype/source/src/gb/gb.c | 577715377707EAE743DF8F4D8576F2106A8D8462DCF9A376EED711E642FEE205 |
| runs/s10-native/work/native-core-prototype/source/src/sm83/sm83.c | 04C1B0FB983810A0B924C4AFC785106FFF28974C60FCD09B82BFCCE09BBF7B7F |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | A9838093304B152E969D4E19CF24C269C63A52C51E0FB1219EA499BB8FDBE0EC |
| runs/s10-native/work/native-core-prototype/build/native_sampler_lifetime_unified_regression.exe | B3E7C25DA7FFE2964224970BB1839599355AD12706A1119BEE6F12AE6032D60F |
| runs/s10-native/board-reset-barrier-red.txt | A97744A937C11DDF8411B10574DD189436A00C234CF69BA61D2647A923A25088 |
| runs/s10-native/board-reset-barrier-green.txt | DB29F3FB60A25B6BF6D7E3D42A0056EDC469509072CE099FA1FE7C99950C4A41 |

Reproduce via tools/s10-native/Invoke-Native.ps1 under unchanged offline/build/native deadlines. Direct CPU/register fields, components/cheats/internal-memory/other APIs, pre-adoption exposures, cross-thread capture/publication, failure preemption and final native/Lua/bridge schema remain unverified. Guest Init/New Game/autoload and achievement/completion semantics are not native reset semantics. All five full steps/CAP6/T9/Q1/Q2/real-transition/review gates remain open; S22 baseline/dedup/playthrough work stays separate.

## Native ROM Patch Invalidation (2026-11-01)

The next native mutation check covered `mCore->loadPatch`, which changes the active ROM copy through `GBApplyPatch` without changing the backing-file checksum. RED used an actual IPS patch at ROM offset `0x150` (XOR `0x80`): the active byte changed, but the existing image attribution still allowed the stale capture. This was a test-only failure before the new observer hooks.

GREEN adds `S10_IMAGE_PATCH_BEGIN/END` only under `S10_NATIVE_LIFECYCLE_PROBE`. Begin invalidates the owner/image generation before patch parsing or mutation and holds the capture barrier during the call; end balances the barrier but does not reauthorize the image, including on patch failure. A new ROM load/validation is required before fixture capture. The regression verifies the actual active ROM bytes, stale-sample rejection and unchanged output on refusal. This is conservative test-only policy, not production eligibility or proof of a logical playthrough.

The canonical patch now applies with `--binary --fuzz=0`; all five controlling sources compare in the fresh owned source-check directory. The pinned offline native run passes 101 unified checks plus 11 CNG fixtures, and 12 image-only checks plus 11 fixtures. The 64-capture CNG fixture timings (37.954 ms unified, 38.519 ms image-only) are not emulator or wire latency. The preserved archive is unchanged; no live emulator, gameplay, save/restore, training or Redis operation occurred.

| Current artifact relative to repository | SHA-256 |
|---|---|
| tools/s10-native/reference/native-core-prototype/lifetime-observer.h | B2847DF45CD6D72EC537B863EC81630CD14FBB47A4AEBEF944BA093DD04CFF09 |
| tools/s10-native/reference/native-core-prototype/lifetime-observer.patch | 4C9138DB59AB97D88A191F8FFC265A1F526DBE5D528E90865AD1AF9F08A00438 |
| tools/s10-native/reference/native-core-prototype/lifetime-probe.c | 2322EE9009E6E19D6C6B1917CCCE9EDFA7D35334B3F4924E7952318FB04E8086 |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | DE3A3DEB546D49EE2FABABD8CF4B769DDE50E624DFFC188320A782CBBD9ABE93 |
| tools/s10-native/reference/native-core-prototype/build-unified-probe.sh | AB5FBA4A6B32DF733208CFFA2BEB79354D15FDBDAD6CA53E39333B71E89DCEE4 |
| runs/s10-native/work/native-core-prototype/source/src/gb/core.c | 0A4CB6BB1913270F5549F70FDDA0CDBA6F7AAA9655FFA521F301E14BC744E40C |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 085717AA846CD23A9BE7CD4A386289D1C05A7FB6178580EC6350F2A7928FB9E3 |
| runs/s10-native/work/native-core-prototype/build/native_sampler_lifetime_unified_regression.exe | 4359F0853B892424F49D003B2165B9F12A5D4C7F35BA422100077606E791B1A6 |
| runs/s10-native/rom-patch-invalidation-green.txt | C86E933BB8627300785A3BBD1D70C365CF61FD4644F287F12E25A44FF17E303F |

The next bounded native investigation is direct CPU/register-field, component/cheat and internal-memory mutation, followed by adoption and thread-owned native/Lua/bridge publication. Remaining mutation paths and concurrency are not claimed complete. All five full implementation steps, CAPs, T1-T9, Q1/Q2, semantic transitions and required review remain open.

## Native Cheat ROM and RAM Invalidation (2026-12-27)

This follow-up exercised the real mGBA cheat-device API rather than another synthetic raw write. On a freshly loaded ROM, the probe creates one cheat set and ROM patch at `0x150`, with `check=false` and `segment=-1` so `_patchROM` avoids memory-block lookup and tests the `rawWrite8` route directly.

RED confirmed `mCheatRefresh` changes the actual active ROM byte, then failed the expected invalidation assertion with the write observer disabled: the previous sample still appeared current. GREEN re-enables the existing test-only raw-write observer. Applying and removing the cheat each notify before mutation, advance the owner generation exactly once and invalidate the retained sample; the active byte is verified both changed and restored.

The companion RAM case uses a separate `CHEAT_ASSIGN` set at `0xD356`; `_writeMem` reaches the ordinary `busWrite8` path. RED confirmed the byte changes but the retained sample remains current without the observer. GREEN observes before the write, checks the previous RAM byte, one notification and one generation increment, and invalidates the retained sample.

The strict pinned offline replay passes 106 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. The five controlling-source comparisons pass; the source archive and existing observer patches remain unchanged. Before the ROM case, 27 files were copied to `runs/s10-native/checkpoints/pre-cheat-rom-patch/`; before the RAM extension, 26 files were copied to `runs/s10-native/checkpoints/pre-cheat-ram-write/`. Their saved probes preserve the immediately preceding versions. No live emulator, gameplay, save/restore, training, Redis, production or Git lifecycle operation occurred. All Story lifecycle/status fields and semantic/review gates remain open.

| Artifact relative to repository | SHA-256 |
|---|---|
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 63510E47306934DCC806CE96047D346250F164DFCD8E224004E2CD4051020CB6 |
| tools/s10-native/reference/native-core-prototype/build-unified-probe.sh | AB5FBA4A6B32DF733208CFFA2BEB79354D15FDBDAD6CA53E39333B71E89DCEE4 |
| runs/s10-native/checkpoints/pre-cheat-rom-patch/canonical/unified-probe.c | DE3A3DEB546D49EE2FABABD8CF4B769DDE50E624DFFC188320A782CBBD9ABE93 |
| runs/s10-native/checkpoints/pre-cheat-ram-write/canonical/unified-probe.c | D955DD41F1C18C7F53BBA16367890C9BB33CCC9CEC7A7FA5779DC0AF28EB9850 |
| runs/s10-native/work/native-core-prototype/source/src/core/cheats.c | 3C88D362C05B7860B7301E8A50B2BD833E0DE6EE4BBE0D1096078710F93B8214 |
| runs/s10-native/work/native-core-prototype/source/src/gb/core.c | 0A4CB6BB1913270F5549F70FDDA0CDBA6F7AAA9655FFA521F301E14BC744E40C |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 543AD8AEFADADBA243823518897D13B52A4D8FBB7D527CAE20F57227B199024F |
| runs/s10-native/work/native-core-prototype/build/native_sampler_lifetime_unified_regression.exe | 4359F0853B892424F49D003B2165B9F12A5D4C7F35BA422100077606E791B1A6 |
| runs/s10-native/cheat-ram-write-invalidation-red-confirmed.txt | 9C2ABE49339630433CE424F5BA0EC16398555E99293919DD316277087DAAA8D0 |
| runs/s10-native/cheat-ram-write-invalidation-green-confirmed.txt | 228BBE656BEA4B11FC5A88552D7F5C6EA42B7B26F28EDE36C91E53880F85EEA9 |

Next investigate the remaining direct CPU/register-field, other component/cheat and internal-memory routes, then adoption and thread-owned native/Lua/bridge publication. Each coverage boundary remains explicit; no total-mutation-set or thread-safety claim is made.

## Native SM83 Field Boundary (2026-12-27)

A test-only diagnostic directly changed `SM83Core.a` after a valid fixture capture. The register changed, while no mCore register/write/execution observer ran, generation stayed constant and `sameImageLifetime` still accepted the previous ROM/RAM sample. The source shape explains the gap: `struct mCore::cpu` is `void*`, while `SM83Core` exposes register fields through an internal header. `mCore->writeRegister` and instrumented CPU execution are covered, but arbitrary field assignments bypass them.

This is an explicit unsupported boundary, not an accepted mutation path or production fix. A generic C observer cannot intercept arbitrary writes to struct fields. Any native consumer used for attributable sampling must not expose raw internal CPU pointers to code that can mutate them, or the access contract/architecture must be changed before eligibility is claimed. The diagnostic does not increase the 106 assertion count; pinned replay still passes 106 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. All five controlling-source comparisons pass.

| Artifact relative to repository | SHA-256 |
|---|---|
| tools/s10-native/reference/native-core-prototype/unified-probe.c | DECB9E846C3364755F28AAD9DC785182EC3F29A0684FF6613A3C21E063157DCE |
| tools/s10-native/reference/native-core-prototype/build-unified-probe.sh | AB5FBA4A6B32DF733208CFFA2BEB79354D15FDBDAD6CA53E39333B71E89DCEE4 |
| runs/s10-native/checkpoints/pre-cpu-field-write/canonical/unified-probe.c | 63510E47306934DCC806CE96047D346250F164DFCD8E224004E2CD4051020CB6 |
| runs/s10-native/work/native-core-prototype/source/include/mgba/core/core.h | 38ABCB49DC22171E060A9A23B59AA0C68A370752A9B3C060B46098CC07625434 |
| runs/s10-native/work/native-core-prototype/source/include/mgba/internal/sm83/sm83.h | B726789FCAA40E79799BFBC722E0F27DD31A86722E56DC7F4CCD868C1D74B4DC |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | F4B4E8801891DFE4CA5050BD088CBE3791809371FD727DAEEB595DE18A1A1979 |
| runs/s10-native/work/native-core-prototype/build/native_sampler_lifetime_unified_regression.exe | 4359F0853B892424F49D003B2165B9F12A5D4C7F35BA422100077606E791B1A6 |
| runs/s10-native/native-cpu-field-limit-green-confirmed.txt | 65A97A84297CA0D379DFD3AD40FB98BD9797A025F494DB35406308D521131C35 |

The next work is to resolve which code may own or access internal CPU pointers, then continue other component/internal-memory, adoption and thread-owned native/Lua/bridge publication checks. No total mutation-set or thread-safety claim is made.

## Native Savedata Restore Invalidation (2026-12-27)

The test-only follow-up covers `_GBCoreSavedataRestore`, which can change SRAM through restore paths that do not emit raw-write notifications. RED confirmed the actual SRAM bytes changed while the prior sample remained attributable when the restore observer was disabled.

GREEN brackets every savedata-restore path with begin/end observer events. A standalone restore advances its owner generation once, blocks capture during the mutation, invalidates the retained sample and permits a fresh capture after completion. Nested restore preserves the enclosing operation's barrier and does not double-advance its generation. The actual bytes are checked before and after; no raw-write notification is expected.

Strict pinned offline replay passes 109 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Canonical/mirror synchronization, all five controlling-source comparisons and owned comparison-directory cleanup pass. This remains test-only single-threaded evidence, not production invalidation or proof of all restore/mutation paths; internal-memory, component/device, adoption and thread-owned publication checks remain open. S10 acceptance, lifecycle/status fields, semantic and review gates are unchanged.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/savedata-restore-invalidation-red-confirmed.txt | B9B5E4FA83DAF7A3F6BBF7D8866DE08C435153894D0CA7E7164333F034B26C6D |
| runs/s10-native/savedata-restore-invalidation-green-confirmed.txt | 193D62638F8F3812DDB6E7FD517B7E27AA7FC7F70433D1AFD09252ADD8FC9FC3 |
| tools/s10-native/reference/native-core-prototype/lifetime-observer.patch | 90507E2FF5CB9E81FA8D7931352ACAEB85812ADB2E48601DDC153F3DB37FAC5F |
| tools/s10-native/reference/native-core-prototype/lifetime-probe.c | D7E94F5C5247B0E1754E2FBFB84E28F05A3DCA89505A5339B93B7424FDF86120 |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 9BFA79943F02123508CF478238395680D81C3C2E8C929B653DF4B2498D5F4E74 |

Next investigate internal-memory mutations and remaining component/device paths, then owner adoption and thread-owned native/Lua/bridge publication. No production, live-emulator, gameplay, save-data or Git lifecycle operation occurred.

## Native Internal WRAM Mutation Boundary (2026-12-27)

A test-only boundary probe captured the current sample, then directly changed `gb->memory.wramBank[0x356]`, the physical byte read through bus address `0xD356`. The subsequent bus read confirmed the actual byte changed and differed from the captured RAM sample, while no raw-write notification or generation change occurred and the old sample still passed `sameImageLifetime`.

This confirms that direct internal `GB` memory access bypasses the mCore observer boundary just as direct `SM83Core` field access does. It is not a supported mutation route or production fix; native integration must keep such internal pointers away from attribution consumers or otherwise constrain/observe access. The diagnostic does not increase the 109 unified assertion count. Strict offline replay still passes 109 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; canonical/mirror synchronization, five controlling-source comparisons and cleanup pass. S10 status and acceptance gates remain unchanged.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/internal-wram-field-limit-confirmed.txt | 062A5DC41AC1ED4A7CF315DAA776970FC616FE840623A2E321E2CA92E63C316D |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 0990F276673AC3FFD45854D1AB94506B767142AB90DFB6395F21EFFF559689E7 |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | F657E4523F6087F79C1E94729B863F26214A0A5BB5C17FDA8F06FAE77EF3C3AA |

The prior probe and binaries are preserved in `runs/s10-native/checkpoints/pre-internal-memory-field`. Next investigate remaining component/device routes, owner adoption and thread-owned native/Lua/bridge publication. No production, live-emulator, gameplay, save-data or Git lifecycle operation occurred.

## Native Owner Adoption and Thread Publication Audit (2026-12-27)

The pinned mGBA thread source accepts an existing `mCore*` through `mCoreThread::core`; its worker attaches core callbacks and sync state, resets that core, then records the same pointer in its thread context. `mCoreThreadRunFunction` provides a queued callback handoff while coordinating on the thread context's state mutex. The S10 fixture registry instead binds and looks up owners by `mCore*` in file-static arrays and has no synchronization or thread-identity field. The thread-context mutex is not used by the fixture registry/capture path.

This source audit does not establish safe core adoption, thread transfer, atomic sample publication or cross-thread observer ordering. `mCoreThreadRunFunction` is a possible owner-thread execution boundary if integrated, not a verified sampler contract. No thread was started and no guest frames were executed. Actual adoption and thread-owned native/Lua/bridge publication remain open; acceptance/status fields are unchanged.

| Pinned source/artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/work/native-core-prototype/source/src/core/thread.c | 488A47B5F4A9E5CBFCC53BA81920FCE8A0F93B2332AFE4295C2936CB238A5797 |
| runs/s10-native/work/native-core-prototype/source/include/mgba/core/thread.h | 916D24DB5A9D3113FE202DCA9D0702070F750BB9E10412BA07AD2973D2846E02 |
| tools/s10-native/reference/native-core-prototype/lifetime-probe.c | D7E94F5C5247B0E1754E2FBFB84E28F05A3DCA89505A5339B93B7424FDF86120 |

## Native MBC3 External SRAM Mutation (2026-12-27)

The pinned ROM header identifies Pokémon Red as cartridge type `0x13` (MBC3 with RAM and battery). This follow-up enables SRAM, selects MBC3 RAM bank 0, and performs a bus write at `0xA000`; it verifies both the banked SRAM storage byte and the bus-visible value actually change.

RED passes the actual-storage mutation check, then fails the attribution check when the write observer is disabled: the previous sample remains current. GREEN routes the same write through the observer, which invalidates before mutation and advances the owner generation exactly once. This exercises the selected Pokémon Red MBC3 external-RAM path, not RTC registers or every mapper/device implementation.

Strict pinned replay passes 111 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. The two MBC3 assertions raise unified coverage from 109 to 111; five controlling-source comparisons, canonical/mirror synchronization and owned cleanup pass. The test uses the isolated native core's memory-backed SRAM, not an original save file. S10 acceptance, status and semantic/review gates remain unchanged.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/mbc3-sram-invalidation-red-confirmed.txt | 86F5AB21C988CE7FCB2DFB2A2A4FE4A04C66840BA3165A73ECAD4211106CB840 |
| runs/s10-native/mbc3-sram-invalidation-green-confirmed.txt | A00E7AB9714E23F1EC7D50C93EED39297515BBB9FA20CC15559899C458D9D936 |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 070ADE655C1F088108DC1FB3DDE05E485D937DADB30F83C51C744E18F1BE9985 |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | F4E99855FFABD4B6BA4FF943EDD7F4164089AC9DEB16BA6EC48CD08722955875 |

The pre-change inputs and binaries are preserved in `runs/s10-native/checkpoints/pre-mbc3-sram-mutation`. Next investigate remaining device routes and the approved owner-thread/publication boundary; no production, live-emulator, gameplay, original-save or Git lifecycle operation occurred.

## Native Owner-Thread Adoption and Publication Probe (2026-12-27)

The unified native harness now passes the existing `mCore*` to `mCoreThreadStart`, pauses the worker, and calls `mCoreThreadRunFunction` to reload the pinned ROM and capture a fresh sample on that worker. The callback verifies its `mCoreThreadGet()` identity, observes that thread startup invalidated the prior sample, and confirms the fresh sample remains current when the synchronized callback returns.

Strict replay passes 113 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the two owner-thread assertions raise unified coverage from 111 to 113. Five controlling-source comparisons, canonical/mirror synchronization and owned cleanup pass. The test exercises serialized ownership only: the fixture registry remains unsynchronized, concurrent observer/capture races are not tested, and no Lua/.NET publication or production sampler integration is established. The isolated native core uses the preserved test ROM and no original save. S10 acceptance, status and semantic/review gates remain unchanged.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/owner-thread-publication-green.txt | 054EEEAB027930650AA68FF1EE33A73EE4308CD8A98B0272AB4E2E00D29FC6CF |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 2600902BA32E5580A254A3CBC8932820AC5EE0911ECAF83CFA3E67ECCE0111E8 |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 048C6B26759FB2B3926FEB444C886DDDC032A5FC86B99CE7BAB315E0D6C73085 |

The pre-change inputs and binaries are preserved in `runs/s10-native/checkpoints/pre-mcorethread-publication`. Next continue with remaining component/device mutation routes and distinguish supported serialized ownership from unsupported concurrent access; do not infer final native/Lua/bridge eligibility from this probe.

## Native MBC3 ROM-Bank Switch Invalidation (2026-12-27)

The Pokémon Red cartridge-type `0x13` probe now also writes the MBC3 ROM-bank register at `0x2000` and verifies the mapped `romBank` pointer and `currentBank`. RED changes the actual active mapping while the observer is disabled, with no generation advance and the prior sample still attributable. GREEN switches to another valid bank through `mCore->busWrite8`; the observer invalidates before remapping and advances exactly one generation.

Strict pinned replay passes 115 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the two mapper assertions raise unified coverage from 113 to 115. Five controlling-source comparisons, canonical/mirror synchronization and owned cleanup pass. This exercises MBC3 ROM-bank selection on the pinned ROM, not MBC3 RTC registers (the cartridge has no RTC) or other mapper/device implementations. S10 acceptance, status and semantic/review gates remain unchanged.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/mbc3-rom-bank-switch-green.txt | 6933E9ADE93B668A05D7F0184781C4569CBA23DD1F1A026D96A15DC420A04447 |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | D8B6E42077F1630EFBF7BFB37B74408393C820B8802D51AACAAF17A334229937 |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | DF10715839675008B635EDEFA132C7AF3C57A14BC3A1AD0D9E81C79FAF36645D |

The pre-change inputs and binaries are preserved in `runs/s10-native/checkpoints/pre-mbc3-rom-bank-switch`. Continue with remaining supported component/device routes without generalizing this MBC3 result; native/Lua/bridge eligibility and semantic gates remain open.

## Native Video Register and Memory Write Invalidation (2026-12-27)

The native probe exercises Game Boy video I/O registers (`SCY`/`SCX`) through `mCore->busWrite8`. RED changes the actual scroll register with the observer disabled while leaving the prior sample attributable; GREEN changes the other scroll register with the observer enabled and invalidates before mutation. It then disables the LCD, writes actual VRAM and OAM bytes through the same core bus, and checks both the memory-backed byte and bus-visible value. VRAM RED leaves stale attribution current without the observer; OAM GREEN invalidates the retained sample before changing storage.

Strict pinned replay passes 119 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the four register/video-memory assertions raise unified coverage from 115 to 119. Five controlling-source comparisons, canonical/mirror synchronization and owned cleanup pass. This covers the selected video-register, VRAM and OAM routes only; it does not establish every I/O/device route, concurrent access safety or production sampler integration. S10 acceptance, status and semantic/review gates remain unchanged.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/video-memory-invalidation-green.txt | 26461647AEF62EF71E3BD59D55F44750BB870362EA852FDE3AA790B5223C6A32 |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | E696AE0001716D5AA96DAA3AF45ABC5DB5E1377F213B7A77048D2BFE02A1A0E9 |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 35523963094C4EB757AC0F8CE8AD30341BD686D32D80D1A2FE316CF3A4B49057 |

The pre-change inputs and binaries are preserved in `runs/s10-native/checkpoints/pre-video-memory-bus-write`. Continue with still-unverified component/device routes and maintain the serialized-only boundary; no production, live-emulator, gameplay, original-save or Git lifecycle operation occurred.

## Native Game Boy Timer Control Invalidation (2026-12-27)

The unified probe exercises the TAC timer-control register at `0xFF07` through `mCore->busWrite8`. It first establishes a known enabled baseline (`0x04`, `timaPeriod == 64`). RED changes TAC to `0x05`, verifies the actual timer period becomes 1 with the observer disabled, and confirms the retained sample and fixture generation remain current. GREEN changes TAC to `0x06`, verifies the actual period becomes 4, and confirms the observer invalidates the retained sample before the mutation with exactly one notification and epoch advance.

Strict pinned replay passes 121 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the two TAC assertions raise unified coverage from 119 to 121. Five controlling-source comparisons, canonical/mirror synchronization and owned cleanup pass; the preserved archive is unchanged. This covers TAC through the core bus only, not other timer registers or device paths. It does not establish production eligibility, concurrency safety, Lua/.NET publication, semantic evidence or the separate live LuaSocket smoke. S10 acceptance, status and semantic/review gates remain unchanged.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/timer-tac-invalidation-green.txt | 275906E3C862ED72AB7562FA163310A6534B8C3F1C046B84F7EE2EAC063120CB |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 1319C5EA88B922F2B3356C0FCCDC0A9755376A7E0087D5843EEE7E439C6A66CD |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 6435782CD7B328B16C0AD37C3BA956382A53D78134A840D7317711782B8A4994 |

The pre-change probe and binaries are preserved in `runs/s10-native/checkpoints/pre-timer-tac`. No production source, live emulator command, gameplay input, save/restore, training, commit, push or merge occurred.

## Native mCore Save-Load Invalidation (2026-12-27)

The unified probe calls `mCore->loadSave` with an in-memory save and verifies that the selected cartridge's actual SRAM byte changes. The RED check passed the SRAM mutation but showed that the retained sample generation stayed current. GREEN adds a test-only observer boundary around `_GBCoreLoadSave`: capture is refused at load entry before SRAM mutation, the generation advances exactly once, begin/end events pair, no raw/bus-write observer fires, the old sample remains stale after the barrier ends, and a fresh post-load sample succeeds.

Strict pinned replay passes 124 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the three save-load assertions raise unified coverage from 121 to 124. Canonical/mirror synchronization, five controlling-source comparisons, owned build cleanup and the preserved archive check pass. This covers `mCore->loadSave` only; it does not establish complete savedata restore coverage, production eligibility, concurrency safety, Lua/.NET publication, semantic evidence or S10 acceptance. Status and open gates remain unchanged.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/savedata-load-invalidation-red.txt | DF27FB9BEBA8E18B486E077B59F0C2D6BFE07DB38C74B7FC2D8A20136B791309 |
| runs/s10-native/savedata-load-invalidation-green.txt | A809FDF81652EA0185951B035397351333E229C1C407117CA1E46690F77CFD71 |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 3DA9ADC014954C8789C9DDF91725C1A0A90DA225A230A4DE9AA133F81B783E8E |
| tools/s10-native/reference/native-core-prototype/lifetime-observer.patch | 0029E34F53DDF3DDA2648AECDA91D972A90A524B1C40547709D55810A9CBBB2C |
| tools/s10-native/reference/native-core-prototype/lifetime-probe.c | 37E4B37EC51B8B434290B3CEBC2BAE872B66F5887F0246F4E93EB0243757605A |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 1FCDF95A43C8DF6DBC2668CD5FBC93259211474F590515A1452FA5941CF7C9B9 |

The RED/GREEN transcripts and working binaries are project-local evidence; the immutable reference archive was not modified. No production source, live emulator command, gameplay input, original save operation, training, commit, push or merge occurred.

## Native mCore Temporary-Save Invalidation (2026-12-27)

The unified probe calls `mCore->loadTemporarySave` with a distinct in-memory save and confirms through `savedataClone` that the actual masked SRAM mapping exposes its changed byte. RED showed the old sample generation remained current after the mapping changed. GREEN wraps `_GBCoreLoadTemporarySave` with the existing test-only savedata-load events: capture is refused at entry, generation advances exactly once, begin/end events pair, no raw/bus-write observer fires, the old sample stays stale after the barrier ends, and a fresh post-load sample succeeds.

Strict pinned replay passes 127 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the three temporary-save assertions raise unified coverage from 124 to 127. Canonical/mirror synchronization, five controlling-source comparisons, owned build cleanup and the preserved archive check pass. This covers temporary-save mapping only; other save/restore/device routes, production eligibility, concurrency, Lua/.NET publication, semantic evidence and S10 acceptance remain open.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/savedata-temporary-load-invalidation-red.txt | 0054D10D82378F06295DD3B219B9E86C03FB0BCC9F7805C47DF9FC93A02C9CAA |
| runs/s10-native/savedata-temporary-load-invalidation-green.txt | E0507AB477254D7025BD6877710376518D1380A556EBF583824718ACA7E8D821 |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 0B64B57E5423B3D1E8A53617BC90846DB2FE1D9F0D85DD796A3E1686DFF7B3A6 |
| tools/s10-native/reference/native-core-prototype/lifetime-observer.patch | 1E17CA032F1EF6EB86745346E1B95EB0CD484238658B4CABC0C2B465DE6D998C |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | DD7F47E830A1E83443808D4F7292A3B1213F6DC99E5D94959E32B87E9F224575 |

The transcripts and working binaries are project-local evidence. No production source, live emulator command, gameplay input, original save operation, training, commit, push or merge occurred.

## Native Savedata Restore Writeback (2026-12-27)

The unified probe separately exercises the `writeback=true` branch of `mCore->savedataRestore` against the in-memory save VFile installed by `mCore->loadSave`. It verifies the call changes both the active save file and cloned SRAM. The test-only begin/end observer advances the generation once, blocks capture before the write, emits no raw/bus-write notification, leaves the prior sample stale after the barrier ends and permits a fresh post-restore sample.

Strict pinned replay passes 130 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures; the three writeback assertions raise unified coverage from 127 to 130. Canonical/mirror synchronization, five controlling-source comparisons, owned build cleanup and the preserved archive check pass. This covers the active VFile writeback branch only; other save/restore/device routes, production eligibility, concurrency, Lua/.NET publication, semantic evidence and S10 acceptance remain open.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/savedata-restore-writeback-green.txt | 5F85B8BEE9E14E259FEDEA94DFA6A22055A510E8E95E5674E00CBDD1BF8D10BA |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | C476A09CEA0C9C03A2FFE967EB13264B7F73E6AE70A02EC26C110924DA836E9D |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 67A28B39343E4E97EF00096B7F50FBDFFAD8B1D428245CD63D93773489F8808D |

The transcript and working binary are project-local evidence. No production source, live emulator command, gameplay input, original save operation, training, commit, push or merge occurred.

## Native Memory-Only Savedata Restore Writeback (2026-12-27)

The unified probe now separately covers `mCore->savedataRestore(..., true)` with `gb->sramVf == NULL` and allocated memory-backed SRAM, before any save VFile is loaded. It verifies the actual SRAM bytes change, the test-only begin/end barrier advances generation once and refuses capture before mutation, no raw/bus-write notification is emitted, the previous sample becomes stale, and a fresh sample succeeds afterward. The fixture asserts the no-VFile precondition so it cannot silently exercise the existing file-backed route.

Strict pinned replay passes 134 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. The four new checks establish the memory-only precondition and verify mutation, invalidation/barrier behavior and fresh capture; the active-VFile writeback branch remains covered separately. Canonical/mirror synchronization, five controlling-source comparisons, owned build cleanup and the preserved archive check pass. This remains test-only single-threaded evidence; other save/restore/device routes, production eligibility, concurrency, Lua/.NET publication, semantic evidence and S10 acceptance remain open.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/savedata-restore-memory-only-green.txt | 9C39108E3D9498BB53EB456A8B24F9AA2FC2127DA8BFBE02481F132AB8725554 |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | 2A7F1866B6D8A40AEE117E830F74DB0C9DA715D76DAC08FF00D63D55F5D0BDBA |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 1D3767056F5B31C0ED9959E7B6B96260C54812CDB2BA78150A3D418945BA15B3 |

No production source, live emulator command, gameplay input, original save operation, training, commit, push or merge occurred.

## Native Oversized Memory-Only Savedata Restore (2026-12-27)

The unified probe adds an isolated fresh-core check for `savedataRestore(..., true)` with no backing VFile and an input of `0x20001` bytes. The observer-disabled RED verifies that the core mutates SRAM while retaining the old attribution, and that the resulting SRAM is clamped to `0x20000`. The observed GREEN verifies the trailing input byte is excluded, the begin/end barrier advances generation once and refuses capture before the write, no raw/bus-write notification occurs, the prior sample becomes stale, and a fresh sample succeeds.

Strict pinned replay passes 139 unified checks plus 11 CNG fixtures and 12 image-only checks plus 11 fixtures. Canonical/mirror synchronization, five controlling-source comparisons, owned build cleanup and the preserved archive check pass. This remains test-only coverage of the savedata size clamp; production lifecycle coverage, concurrency, Lua/.NET publication, semantic evidence and S10 acceptance remain open.

| Artifact relative to repository | SHA-256 |
|---|---|
| runs/s10-native/savedata-oversized-memory-only-green.txt | 9C5389DBA4E868CA4A9DE8526CD32D9B584B3CDA0D96CB266CA3453867CB3ACF |
| tools/s10-native/reference/native-core-prototype/unified-probe.c | E47A84C5D15C6671012A2C1FD2A23AE886FBCA1756D339F65CFB6F9E28968EB2 |
| runs/s10-native/work/native-core-prototype/build/native_sampler_unified.exe | 88EF4EB71258B63B9A12D9DBA33F07D8A929FF9357469F47B3FB9C1E5881A0BC |

No production source, live emulator command, gameplay input, original save operation, training, commit, push or merge occurred.

## Approved Course Correction (2026-10-31)

The user approved changing the work structure and affected records after permitting live access and a custom mGBA build/fork when useful. mGBA 0.10.5 and manual attachment are historical integration baselines, not permanent product constraints. Prefer a suitable upstream build; use minimal frontend/core changes when they provide a simpler verifiable lifecycle or observation boundary. Record the selected source revision, build identity and exercised capabilities rather than extrapolating from a different source tree.

This revision includes bounded runtime/build investigation and the minimal lifecycle integration needed by S10. It does not choose an unverified proof schema, certify restore coverage or resolve the completion-stage decision. The structure correction initially returned the plan to Planned; the subsequent explicit native-sampler approval above resumes the limited prototype slice. The 2026-10-30 approval and executed transport checkpoints remain historical evidence, not native runtime or semantic verification.

Managed ControlPanel startup/bootstrap and embedded interactive emulator views are separate follow-on work under E3, not new S10 acceptance gates. Existing S3/S9 delivery is not reopened. The permission change below supersedes older permission statements in dated research/checkpoints; their observed results and technical limitations remain unchanged.

## Why

S22 needs trustworthy environment evidence to reward achievements rather than parser defaults or incorrect RAM reads. The policy must learn from images and its own history, not receive privileged game facts. S10 establishes the button/observation bridge and its evidence contract; it does not implement a learner or choose reward weights.

Pre-implementation inspection found an unbounded/EOF-unsafe SocketProtocol, blocking connect without the declared TimeoutMs, snake_case binding gaps, default-valued absent fields and ignored button responses. The managed transport checkpoint below repairs and tests the first two findings; producer/schema/action validation remains open. Historical implausible party values and stale battle flags make independent RAM validation necessary; legacy code is not an acceptance oracle.

## Capabilities

| ID | Intent | Success Signal |
|---|---|---|
| CAP-1 | Complete or reject each bridge operation within declared finite resource limits. | Tests cover fragmented lines, EOF, no newline, slow partial replies, extra lines and oversized responses. A whole-operation deadline and byte bound hold, including connect, retries, write and read; failures cannot spin or leave a stale reply attached to the next request. |
| CAP-2 | Report command outcomes without duplicating game actions after ambiguous failures. | A command/response table covers supported wire commands, button acknowledgements and server errors. Fake-server tests distinguish confirmed success, rejection and unknown execution outcome after send; an uncertain button is not automatically resent. An acknowledgement is not proof that the animation/action has completed. |
| CAP-3 | Preserve the difference between valid values and absent, malformed or unsupported evidence. | Explicit JSON names bind actual Lua keys. Table-driven tests cover zero/false, missing/null fields, wrong types, ranges and malformed/null payloads. Invalid evidence never becomes a valid zero-valued progress record; legacy keys are either covered or explicitly outside the verified progress contract. |
| CAP-4 | Refuse to promote game facts unless ROM, read-map, runtime identity and lifecycle attribution are verified. | Offline tests preserve explicit unsupported/unavailable outcomes; an unverified producer is not publicly admitted; native default and lifecycle regressions remain `Unsupported/lifecycle_unverified`. This is a fail-closed pre-qualification signal, not proof of an eligible runtime or sample. |
| CAP-5 | Preserve source-defined badge identities as a raw mask, distinct from counts and completion. | Pinned independent source definitions and all 256 input masks prove exact decoding of eight distinct bits. No real badge/event/completion transition is claimed; missing transitions are an explicit future qualification gate under the approved course correction above. |
| CAP-6 | Expose validity, ordering and recovery limits without leaking RAM into policy observations. | Tests distinguish valid, unavailable, invalid, stale/duplicate and unsupported records under the approved evidence schema. Host request IDs, time, reconnect and frame counters do not independently certify fresh emulator state or a new playthrough. The environment-side contract is usable without a learner/Redis and does not add RAM to actor/history inputs. Screen and RAM reads remain explicitly non-atomic. |

## Constraints

- Follow ADR-0005: RAM is for environment reward/termination and access-separated research metrics. S10 neither changes actor tensors nor introduces privileged critic or auxiliary labels.
- Preserve original ROMs, saves/State, models, replay, runtime SQLite and backups. Live diagnostics and bounded S10 verification are authorized. Use isolated emulator instances, separate ports and working copies for startup, reset, state/battery-save restore and necessary transition/gameplay checks; do not overwrite originals or mutate an existing user session without explicit approval. Do not start training or migrate data.
- Start from the existing mGBA Lua/C# bridge, without fixing the product to 0.10.5 or manual attachment. An upstream upgrade or minimal project-owned build/fork/native lifecycle integration is permitted when needed for a verifiable contract; record reproducible build provenance, licensing obligations and regression evidence. Any wire/schema/read repair changes producer and consumer together and requires regression tests plus a real-mGBA smoke. FireRed assets do not establish support for that different ROM.
- Every new test/live command finishes below five minutes. Use external 120/240-second limits and shorter internal transport deadlines; no unbounded retry, background polling or sleep-based test orchestration.
- Reuse the now-available Vision.Tests project for focused contracts and existing dependencies. Justify a different test project before adding one; S14 is not a substitute for S10 tests. No new production package is proposed.
- Treat legacy HP/party/money/battle fields as unverified until individually validated. Unneeded legacy defects need not be repaired for their own sake, but cannot be exposed as verified achievement evidence.

## Non-goals

- S22 milestone selection policy, reward weights, signed penalties, payout limits or once-per-playthrough ledger.
- S11 network, temporal replay, training/evaluation loop or final policy action-space selection; S13 checkpoint persistence.
- S12 novelty, game-specific image recognition/OCR, a walkthrough, ControlPanel redesign, headless mGBA or P/Invoke.
- Universal ROM support, cleanup of every legacy RAM field, MessagePack remediation, data conversion or a claim that the agent can complete the game.

## Success Signal

Approved transport/schema tests and offline source-map/decoder tests pass, and bounded isolated integration demonstrates that unqualified runtime evidence remains explicitly unsupported without constructing the learner or Redis. Record exact versions, provenance, test evidence and deferred qualification gates. No badge, event, completion or production lifecycle eligibility is inferred or handed to S22 until the future qualification passes.

## Architecture Notes (Approved Boundary)

ADR-0006 defines one scoped serial owner and one request in flight per connection, a 5,000 ms total deadline, a 1,024-byte command-line bound and a 65,536-byte response-line bound, including LF. The deadline covers ownership admission, connection/retry delays, write and complete read. EOF, timeout, framing/correlation error or uncertain cancellation invalidates and disposes the connection; no response suffix is reused by a later command.

New action/progress consumers opt into correlated v1 JSON-line requests/responses with matching version and request_id. Legacy ping/pong and diagnostic get_state remain, with no silent fallback to them as verified progress. Action outcomes are NotSent, Rejected, Accepted and Unknown; Accepted confirms enqueue only, and Unknown never triggers automatic button resend. Lua retains bounded partial receive/send state across callbacks. Core transport, the factory ping path and ControlPanel ping probe share bounded framing/deadline behavior without redesigning the UI or port-selection policy.

Use a distinct environment-side progress DTO/interface, explicit wire names and presence/type/range checks. Keep data models in DAL, parsing at the serialization boundary and semantic/source eligibility in Core. Do not extend the actor's observations with legacy DTO values or change nullability without auditing consumers. Unsupported versions/read definitions remain ineligible rather than becoming default-valued progress.

Separate host receipt/order metadata from emulator evidence of identity/freshness. A host sequence number can identify duplicate requests, not prove that the game advanced. Define source-session identity and validity semantics, with producer metadata only where supported and verified. Do not promise atomic image/RAM snapshots or derive freshness from nonuniform pixels.

S10 establishes supported raw evidence and documented limitations. S22 selects and weights milestones from that verified set and owns achievement deduplication/baselines. If S22 needs an unverified field later, return to evidence verification rather than invent a mapping or trust a default.

## Approved Native Sampler Slice (2026-10-31)

ADR-0007 selects opt-in native capture of actual cartridge bytes and selected raw RAM under a verified core owner, Windows CNG SHA-256 over an owned copy, and one compact correlated environment response under ADR-0006's existing limits. The earlier 64-chunk/compound-lease draft remains historical and unapproved, not the selected path. Keep source generation outside savestate and prove mutation/observation coverage before eligibility; guest Init/autoload and the completion-stage decision remain separate.

A source-extracted current-checksum probe passed seven checks: SHA-1/MD5 prefer romVf, CRC32 returns stored data and fileless non-pristine SHA-1 selects an empty buffer. It uses recording hash stubs, not mGBA runtime or cryptographic verification. Source: mGBA c65e8a3d4666b0ea68a01578232452f31b185332, src/gb/core.c blob 32fe3ed4a3e42e0897fd3ca8b28b631c29d1c874. Extracted function SHA-256: 217FC8ECFF50CFCE9B52742E33BC909C743667113A12E774C6590D8B2F9C6B8F; probe source: 4E8584184FD88BE73E8280A441918BF2CD50DFE091BF3CA828E903CD9F89B8A0.

The initial Windows CNG prototype compiled with gcc -std=c11 -O2 -Wall -Wextra -Werror and -lbcrypt, and passed 11 mechanical checks. An isolated 1 MiB ROM copy matched the independent host SHA-256; changing active byte 0x150 by XOR 0x80 matched independent hash BAE055F1971577195D29440E18E90FC8631913E6C023728E8FDA35F5DFFDC93C while the backing file remained unchanged. Owned image/RAM copies survived later source mutation; changed generation, unknown lifecycle support, bad geometry, cancellation and expired deadlines emitted no capture. All tracked image/provider/hash resources were released, including 64 repeated captures, measured at 39.100 ms total. This is fixture/CNG latency, not emulator/wire latency or a hard native-call deadline.

RAM/generation and the controlled clock in that first prototype are fixtures. It does not establish actual core association, automatic lifecycle coverage, native Lua ABI, production framing or eligible achievements. Retained TEMP artifacts are checksum-source-probe.c, checksum-source-current.inc, native-sampler-probe.c/.exe and native-sampler-input.gb under PokemonRedRL-S10-reference-44bd7cba43224a46826ea3a1d222c414. Native prototype source SHA-256: A640DFE464AE6C91F42844334B2AAB673F91D4ADBFA0F4927A4D0D861CA26CAC. No emulator process, existing session, original save/State, learner or Redis was used.

The fresh actual-core prototype below completes the limited build/capture experiment. Next are separately implemented automatic lifecycle coverage and native/Lua/bridge integration, not another blanket live-permission request. Do not equate any prototype result with T4-T6/T9 completion. All five implementation steps remain open.

### Actual-Core Prototype Checkpoint (2026-10-31)

A fresh Windows GB-only static core was built from git archive of c65e8a3d4666b0ea68a01578232452f31b185332, not the pre-existing unknown-provenance cache. The existing mgba/windows:w64 image was pinned by content ID and used with network disabled, two CPUs, 2 GiB and a 210-second internal timeout with a five-second kill grace; the command had a 240-second external limit. No download, installation, source-checkout change or production emulator patch occurred. The standalone PE executed on Windows against the isolated native-sampler-input.gb; Qt/SDL, scripting, GBA and optional data libraries were disabled. This is a core test executable, not S16 headless delivery or a new ControlPanel runtime.

The executable passed all 11 CNG fixture checks and six actual-core checks:

- The cartridge block-0 accessor returned the full active image and CNG matched the independently pinned pristine SHA-256. Four controlled bytes written/read through the actual bus were captured in the same single-threaded, non-running core. These are fixture values in real RAM, not earned game progress or independent semantic transitions.
- Actual rawWrite8 at 0x150 changed the active-image digest to the independent mutated hash while the read-only backing ROM stayed unchanged. The actual core's SHA-1 checksum remained unchanged, confirming the backing-file mismatch with real core execution, not only source stubs.
- Actual native saveState/loadState restored the controlled RAM, and reset still captured the patched active image rather than the pristine backing file. The harness explicitly supplied external generations; no automatic epoch/reset/restore observer was implemented or proved.
- Unknown lifecycle support rejected capture even with accessible actual core bytes. No frontend, LuaSocket, TCP response, emulator thread, screen synchronization, guest progression or eligible progress catalog was exercised.

The final core-linked fixture repetition took 39.603 ms for 64 captures, distinct from the earlier standalone 39.100 ms; neither is actual core/wire latency or a hard native-call bound. Deadline/cancellation use the controlled fixture clock, not a production monotonic-clock integration. Native allocation/CNG error injection, asynchronous ownership, real hook coverage including failed loads/rewind/image changes, guest lifecycle and all required badge/event/completion transitions remain open.

Three reproduced local harness/build defects were corrected without changing the independent oracle: standalone CMake mode required epoxy, resolved with the existing EXCLUDE_FROM_ALL library-only mode; an incompatible PATH libwinpthread DLL prevented startup, resolved by statically linking the test executable's MinGW runtime; rawWrite8 argument order was corrected to address, segment, value after the actual-ROM mutation check failed. The same build and checks then passed. Upstream CMake policy/unused-parameter/SHA-1 optimizer warnings were recorded, not silently fixed.

| Retained Artifact / Provenance | Value |
|---|---|
| Builder image ID | sha256:9f81265f4ce30c8e09e3cdf73fab19715bc60990e584e92a834510e7ad166fe4 |
| Source archive SHA-256 | 679CD118A152446139624934636182C904F3DADAA0D3479756ACA7A9AC752252 |
| CMakeLists.txt SHA-256 | FF4A537AD80984FE52F4A3D1CC7AB7DA2F8D4C7498BC46D86EC4C631C355887E |
| build-probe.sh SHA-256 | 4727146DCB2F53900B068836347F30B4F0F7E222566843CF6E30979F88B95F35 |
| core-probe.c SHA-256 | E277D93A14E878100DE2367354AAE8DE9AA51B90A38A0480DF43F89C187E6C19 |
| native_sampler_core.exe SHA-256 | 4D013CACA7AB68309B0811C3F860F483E25DFB9E2713FBC3BEE21ECA99164404 |

Historical artifacts now reside in archive/reference/native-core-prototype, including capture-probe.c, source archive and old cache. Use the current launcher below, not the historical re-extracting build-probe.sh over edited source. These project-local aliases also replace TEMP in later dated recipes; older scripts may intentionally fail closed against expanded current source:

```powershell
$scratch=Join-Path (Get-Location).Path 'runs/s10-native/archive/reference'
$work=Join-Path (Get-Location).Path 'runs/s10-native/work/native-core-prototype'
$imageId='sha256:9f81265f4ce30c8e09e3cdf73fab19715bc60990e584e92a834510e7ad166fe4'
./tools/s10-native/Invoke-Native.ps1
```

No .NET/Lua source changed or suite was rerun for this native/TEMP slice; 119 managed/58 standalone Lua remain historical transport results. Original saves/State, user emulator sessions, replay/models/Redis and Git index/branches are not changed by the prototype. S10 remains Approved/In Progress with CAP-5, Q1/Q2, native bridge integration and mandatory review unmet.

### Native Load Observer Checkpoint (2026-10-31)

The next limited experiment adds a test-only observer to the extracted source copy's _GBCoreLoadState, before GBDeserialize, enabled only by S10_NATIVE_LIFECYCLE_PROBE. A registered callback maintains a test-owned, single-core sidecar outside native savestate. This is not a production API, full source-session implementation, thread-safe per-agent registry or change to the official external/mgba checkout.

Test-first execution on the unmodified core passed the 11 CNG fixtures and initial capture/save checks, then failed specifically because a rejected native load left the retained capture current. The zero-filled full-size State buffer was actually rejected by GBDeserialize; invalid-version/game/execution-state logs were expected negative-test output. The hook then produced GREEN: six load-observer checks plus the same 11 CNG fixtures. Generation advances now originate from the instrumented native entry, not manual increments at each load call.

| Check | Executed Evidence |
|---|---|
| Initial capture | Actual cartridge/bus RAM yields the independent pristine digest; the retained fixture starts at generation 1. Initial support and generation are still explicitly seeded by the harness. |
| Native save | Saving the controlled core State does not invoke this load observer or advance its generation. This does not claim that every save implementation is observationally pure. |
| Rejected native load | A malformed full-size State is rejected, RAM remains 0x12, the native callback advances generation to 2 and marks the retained sample invalid before returning. Rejection does not preserve eligibility. |
| Successful restore ordering | Callback observes 0xEE before native restore returns RAM to 0x12; generation advances to 3 rather than restoring the saved value, and the old sample stays invalid. |
| Repeated restore | Reusing the same valid State advances generation to 4; neither repeated load nor restored RAM revives the original sample. |
| Exhaustion | A deliberately seeded UINT64_MAX generation remains saturated and sticky-invalid/exhausted rather than wrapping during the next real load. |

The source observer is registered/detached by the harness, and invalidation remains sticky: successful native deserialization alone does not reauthorize progress. No fresh-session/revalidation policy is selected. The fixture's 64 CNG repetitions took 41.473 ms total, not actual load-observer/core/wire latency. Clock/deadline/support, RAM writes, observer attachment and overflow setup are still controlled fixtures. The sidecar is global to this one non-running core and is not a supported multi-core or threaded design.

First patch reproduction stopped before compilation because GNU patch stripped CRs while both the source archive member and patch used CRLF; the final patch context also lacked a newline. Preserving CRLF with --binary and terminating the context line repaired the build procedure, without changing the test oracle. The identical lifecycle test then passed. The pinned network-disabled builder and 210-second internal/240-second external build limits are unchanged; the Windows test process is guarded at 10 seconds. No outstanding native build/test failure remains.

| Artifact in native-core-prototype | SHA-256 |
|---|---|
| lifecycle-probe.c | E058AD24A538F904A305A5BD0400138C93E808D1EC68B396C6F876DE37E82C3C |
| state-load-observer.patch | 42E65DB10C384CCF9F54A195ABDFAE37333D4F2DDAA083E7DACA9250D00EE930 |
| build-lifecycle-probe.sh | D821C7F1D7626AEA664B4C7352644F463E313DEF86E21D5BAF44E71712A640E1 |
| Expanded CMakeLists.txt | 38DB88AD8BA897082D3465AAF6808E545057C15DDB6E373993AA86FB0CD7FFEF |
| Patched source/src/gb/core.c | BE66F455DC028329F5314E16710C7AB520DC4CC2944A054CAE258064860E2C33 |
| build/native_sampler_lifecycle.exe | 788E04F543FF2BE028AEFCE4A1E16EA4ADDB914CB65FF9AF0185A69F2EC6CB17 |

The prior CMake content is preserved as CMakeLists.core-baseline.txt with its original FF4A537AD80984FE52F4A3D1CC7AB7DA2F8D4C7498BC46D86EC4C631C355887E hash. The pristine source.tar and earlier native_sampler_core.exe retain their preceding checkpoint hashes. The shared extracted source/cache now belongs to this patched experiment; do not describe it as unchanged upstream or equate it with the preserved archive. Artifacts remain under the preceding TEMP root; no relocation or cleanup was performed.

Reproduction uses the preceding scratch/work/imageId variables and unchanged pristine/mutated oracle arguments. The script re-extracts the pristine archive, checks/applies the retained patch, configures the same GB-only build and builds only the lifecycle executable:

```powershell
docker run --rm --init --network none --cpus=2 --memory=2g --entrypoint /usr/bin/timeout --mount "type=bind,source=$work,target=/work" $imageId --signal=TERM --kill-after=5s 210s /bin/sh /work/build-lifecycle-probe.sh
& "$work/build/native_sampler_lifecycle.exe" "$scratch/native-sampler-input.gb" 5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B BAE055F1971577195D29440E18E90FC8631913E6C023728E8FDA35F5DFFDC93C
```

This proves only observer delivery/order for the exercised native loadState entry. Partial mutation failures, alternate/direct deserialize paths, rewind execution, reset, core/image changes, patches/cheats/writes, guest Init/New Game/autoload, concurrency and Qt/Lua delivery remain open. Next extend the verified mutation boundary, then native/Lua/bridge and final wire/read eligibility. Six CAP IDs, T1-T9, all five full implementation steps, Q1/Q2 and actual badge/event/completion transitions remain unchanged/unmet. No .NET/Lua suite rerun, fork creation, remote/pin change, training, original session/data mutation or Git lifecycle operation occurred.

### Native Reset Observer Checkpoint (2026-10-31)

Before editing the reported changed TEMP core.c, its reset/loadState regions were reread and its full SHA-256 still matched the preceding BE66F455DC028329F5314E16710C7AB520DC4CC2944A054CAE258064860E2C33 baseline. No new user changes were overwritten. This experiment adds a separate test-only reset observer at the beginning of _GBCoreReset under the existing opt-in compile flag; it does not alter the load observer or the official submodule.

Test-first registration without dispatch compiled, then failed specifically at retained-sample invalidation during an actual native reset. Adding entry dispatch produced GREEN: six reset-observer checks plus 11 CNG fixtures. The loadState executable was also rebuilt against the combined patched core and passed its six observer checks plus 11 CNG fixtures. These are two separate test sidecars, not a unified per-core generation/session implementation.

- An actual-image capture starts with explicitly seeded generation 1. Setting the fixture CPU PC to 0x4567 then resetting makes the callback observe 0x4567 before native reset changes PC; generation becomes 2 and the retained sample is invalidated.
- Restoring a previously saved native State restores its CPU PC, not the external reset-sidecar generation. This reset-only probe does not register the load observer, so the unchanged reset counter is not proof that restore is generally safe or observationally inert.
- A repeated reset advances generation to 3 and keeps the old sample invalid. Deliberately seeded UINT64_MAX saturates with sticky exhaustion rather than wrapping. Detaching the observer prevents its invocation on the next actual reset.
- No guest instruction/frame was executed: CPU writes, initial support/generation, observer attachment and deadlines remain controlled fixtures in a single non-running core. CNG repetitions took 40.592 ms in the reset executable and 38.319 ms in the load regression, not reset/restore/wire latency or a hard native-call bound.

The new build-reset-probe.sh verifies the unchanged source archive hash, applies the saved load/reset patches with --binary to a newly created comparison directory, and byte-compares its core.c with the current source. It never re-extracts over the current source; comparison failure stops the build rather than replacing edits. Only that owned comparison directory is removed on exit, and cleanup was checked. This comparison covers core.c, not a new whole-tree provenance audit. The pinned network-disabled builder, two-CPU/2-GiB limits, 210-second internal/240-second external build guards and 10-second guard per Windows test are unchanged.

| Current Artifact in native-core-prototype | SHA-256 |
|---|---|
| reset-probe.c | 9D07C0D3AA000801CE323B4A52D33A099D4DAF32430CFF8BE9A499D660B0D408 |
| reset-observer.patch | F7B5F2C2416FACADD1D382A3B40E80C8E40F5FCB5B7477CCF6C16A86D91DFF72 |
| build-reset-probe.sh | FB26DF30AAEFB76C241107DAFAED9722F05353BD952CF3B87503494D97520447 |
| Expanded CMakeLists.txt | AC188A1C5EA02D41C4D77FD20EC7FAD91C93276836D715A278CE427600F5C795 |
| Combined patched source/src/gb/core.c | 898FAB181E819310DFAF4F54F16169B83DD0409AEFDAE051C2609932C5AD8AEC |
| build/native_sampler_reset.exe | 1E3996C6608817AA866A99EEE7F363294F4C9A4E117E5FBBCA00EB8615419304 |
| Rebuilt build/native_sampler_lifecycle.exe | 1CCC46F49D63A682FF968689169C55AADDBC9E9199CD9857F5871D869B97008E |

CMakeLists.load-baseline.txt preserves the preceding CMake content/hash 38DB88AD8BA897082D3465AAF6808E545057C15DDB6E373993AA86FB0CD7FFEF. The original core-only executable/archive hashes remain unchanged. Earlier load-executable and current-source hashes describe their historical checkpoint; the shared paths now contain the rebuilt/combined versions above. No TEMP relocation or general cleanup occurred.

With the preceding scratch/work/imageId variables and the current matched source, reproduce the build with build-reset-probe.sh, then run both native_sampler_reset.exe and native_sampler_lifecycle.exe using the unchanged pristine/mutated digest arguments. For a fresh isolated copy, initialize source from the recorded archive and apply state-load-observer.patch followed by reset-observer.patch before invoking the non-overwriting build script. Do not run the older re-extracting lifecycle script over source with unreviewed edits.

Next combine/reset-load attribution into a verified per-core boundary and exercise actual rewind and remaining mutation paths. Direct deserialize/reset aliases, partial failures, core/image lifetime, patches/writes/cheats, guest Init/New Game/autoload, thread ownership and Qt/Lua/bridge delivery remain open. No production ABI/schema, eligibility/revalidation policy, completion predicate or acceptance gate is selected by these probes. All five full steps, CAP-1 through CAP-6, T1-T9 and Q1/Q2 remain unchanged; no .NET/Lua source or suite, fork/remote/pin/Git lifecycle, original runtime/session, training or Redis operation occurred.

### Native Per-Core and Rewind Checkpoint (2026-10-31)

A new TEMP target connects both existing native reset/load observers to one bounded two-slot test registry keyed by core pointer, attachment identity and external generation. With only reset wired, the test first failed specifically because the subsequent actual load did not advance the shared sequence. Wiring load into the same registry produced GREEN: ten per-core/rewind checks plus 11 CNG fixtures. Existing source hooks are unchanged; core.c remains at the preceding combined reset/load hash.

The ten checks exercise two distinct actual cores and attachment captures; owner-only reset; one shared reset/load sequence; actual synchronous rewind restore; empty history; corrupted-State rewind; direct rejection of that same named State; same-pointer detach/rebind; generation exhaustion; and unbound-core rejection. Exact observations:

- Core A reset advances its generation 1 -> 2, then native load advances it to 3; Core B stays at 1 with its separate attachment. Duplicate attachment of the same core is refused.
- mCoreRewindContextInit/Append/Restore run the actual non-threaded rewind implementation over two in-memory snapshots. Core A's 0xD356 changes from controlled 0x34 back to 0x12; the native load callback observes 0x34 first and advances A to generation 4. Exhausted history returns false without another native load or epoch increment.
- The stored version word in Core B's previous in-memory State is replaced with four zero bytes, not by altering ROM or a disk save. mCoreRewindRestore returns true although native deserialization rejects that State, B's controlled RAM remains 0x78, its load observer advances/invalidate its epoch and the retained sample no longer matches. Direct mCoreLoadStateNamed on the same buffer returns false, confirming that rewind's true is not load success.
- The reviewed rewind code discards the named loader's return value. The named loader also processes extra-state/savedata/RTC after native load failure; corresponding savedata/RTC logs followed rejection in this run. These logs do not prove a particular SRAM/RTC value changed, nor that all failed/partial loads have been covered. Do not use a successful rewind return as evidence revalidation or assume rejected loads have no side effects.
- Manual detach/rebind of the same core pointer issues a different attachment identity, so generation reseeding to 1 does not revive its old sample. This is not allocator reuse, automatic deinit/replacement observation, a cross-process session ID or a new logical playthrough. UINT64_MAX exhaustion is sticky and local to A; an unbound B is not auto-attached or accepted.

matchesEpoch is only a predicate over this fixture registry, not production validity/freshness. Initial support/generation, attachment operations, clock and RAM writes are controlled; those direct writes are outside the watched mutation set. No guest instruction/frame executes. The registry has no thread synchronization, automatic lifetime binding or complete mutation coverage; capacity is two test cores, not a deployment limit. There is no eligible progress DTO, revalidation policy or S22 ledger reset/payout behavior. The final reproduction run's 64 CNG repetitions took 36.975 ms total, distinct from the first GREEN's 40.861 ms and unrelated to actual rewind/wire latency.

| Current Artifact in native-core-prototype | SHA-256 |
|---|---|
| per-core-probe.c | E5E6EE60543F5C315044EF49EC5033F511A429C672BF3095D243BE8FCBA8BAE7 |
| build-per-core-probe.sh | B25A8955739757E8DEFB92DC84605C99C9D291AD87BC39C4A70CA2D0B75483D7 |
| Expanded CMakeLists.txt | AA2510B69A93FFBA1C3E32BFC9AB76FB878587A4D2D1EBE955F49CEAC411CD83 |
| source/src/core/rewind.c | AAAD23F5BE834677695B6B90FC4FFFF5B93A5CF29620B4C32E9DD2AC20313D6A |
| source/src/core/serialize.c | D0D03D5D4950B6022A6239B263BDBC7E14AEEDC893115328BC16F50C5BE77B32 |
| Existing patched source/src/gb/core.c | 898FAB181E819310DFAF4F54F16169B83DD0409AEFDAE051C2609932C5AD8AEC |
| build/native_sampler_per_core.exe | 602DE6C99C8D4B3B2C745ECB069B162184CCCA5C5633E41607B02A5837BAF196 |

The script verifies the pinned archive, applies the existing load/reset patches only in a fresh owned comparison directory, and byte-compares core.c, rewind.c and serialize.c with the current tree. It does not overwrite source or audit every other file; only its owned comparison directory is removed, and cleanup passed. No new core/rewind/serialize patch or source revision is selected. Earlier CMake hashes describe their historical checkpoints; the current wrapper adds only the new target. The pinned builder, network-disabled limits and 210-second internal/240-second external build guards are unchanged; executed Windows child processes have a 10-second guard.

With the preceding scratch/work/imageId variables, reproduce the checked build and executable arguments below; apply the same 10-second child-process guard when running the executable:

```powershell
docker run --rm --init --network none --cpus=2 --memory=2g --entrypoint /usr/bin/timeout --mount "type=bind,source=$work,target=/work" $imageId --signal=TERM --kill-after=5s 210s /bin/sh /work/build-per-core-probe.sh
& "$work/build/native_sampler_per_core.exe" "$scratch/native-sampler-input.gb" 5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B BAE055F1971577195D29440E18E90FC8631913E6C023728E8FDA35F5DFFDC93C
```

Next verify earlier named-State extraction failures and post-load/partial side-effect boundaries, automatic core/image lifetime and other mutation paths, then thread-owned native/Lua/bridge publication. Guest Init/New Game/autoload, final wire/read/completion choices and actual badge/story/completion transitions remain open. This is a limited prototype checkpoint, not S10 acceptance: all five steps, six CAPs, T1-T9 and Q1/Q2 remain unchanged. No production C#/Lua, official submodule/fork/pin, original runtime/session, training, Redis or Git lifecycle change occurred; main artifacts remain in TEMP.

### Native Named-Load Boundary Checkpoint (2026-10-31)

The existing TEMP per-core harness now passes 14 native checks plus 11 CNG fixtures. Four added cases cover early extraction rejection, actual post-rejection SRAM restoration, successful named load and actual rewind with the named observer active. The earlier ten checks still run first using the reset/native-load hooks; registration of the new observer precedes the four boundary cases. No guest instructions or frames execute.

Test-first RED: an empty in-memory State returns false from mCoreLoadStateNamed before core->loadState is called, leaving the old sample's generation unchanged under the existing hooks. The failure was specifically the early-extraction invalidation check, with tracked capture resources at 0/0/0. An initial compile error from a nonexistent cleanup helper was corrected: Capture contains only value fields and capture() already releases its image/CNG resources.

GREEN uses a S10_NATIVE_LIFECYCLE_PROBE-guarded callback around the entire named loader in extracted TEMP serialize.c. Entry invalidates before extraction; both early rejection and the normal return dispatch a paired exit. Probe-only early rejection also deinitializes extdata. The registry tracks active named depth and callback result; native loads nested in that operation still record their entry but do not advance the epoch twice. Neither success nor exit clears invalidation. This is test instrumentation, not a production cancellation/exception-safe ABI, lock or complete publication protocol.

- After manual reattachment, Core A starts at generation 1 with a fixture capture. Empty-State rejection advances it to 2, records one paired named attempt, records zero native loads and leaves Core B at 3. The old capture no longer matches; active depth is zero after return and the exit result is false.
- Actual core savedataClone/savedataRestore create a controlled SRAM first byte of 0x42, saved into an in-memory named State. The live byte is changed to 0x99 and only that State's version word is corrupted. Named load returns false, but the actual native savedataRestore changes SRAM from 0x99 back to 0x42. A temporary wrapper delegates to that native function rather than replacing restoration with a stub; it observes depth 1 and invalid sample status during the mutation. Generation advances once to 3, native load count is 1, both exits are paired, and Core B is unchanged. This is concrete partial-side-effect evidence, not only the earlier savedata log.
- Repairing the same State's version word makes named load succeed. Controlled RAM changes from 0x7A back to 0x12, generation advances once to 4 and the paired exit result is true. Invalidation remains sticky; no sample is automatically reauthorized.
- A fresh synchronous rewind context with the named observer registered restores controlled RAM from 0x7B to 0x12. Both named and native hooks execute, but generation advances once to 5. Four named attempts/exits, three native loads, zero residual active depth and unchanged B verify the nested routing. This positive case does not change the earlier finding that rewind's true can conceal native rejection.

Direct SRAM/RAM writes and the explicit invalidation clear used to construct the second fixture capture are controlled setup, not watched production mutations or an approved revalidation policy. No original disk save is opened or restored; State buffers are in memory and cores use the isolated ROM copy. The final run's 64 CNG repetitions took 41.360 ms total; this is not load/rewind/wire latency.

| Current Artifact in native-core-prototype | SHA-256 |
|---|---|
| Updated per-core-probe.c | C33E1F1A380373BF964ABC0A797275820161552F7461EBA4E0F7B78DBE50D895 |
| named-load-observer.patch | F0E528F375224B967D69FD5A80AFF298722FCB4FAA0689D25D5FFCE26BE88F48 |
| Updated build-per-core-probe.sh | 9FAD7E1901510A660421A9A2F18BE1AAD815487C13674BBFCB869CE877FBE27E |
| Patched source/src/core/serialize.c | DFB4DDCA25723E8110F3E70468E94D6D7F135421E7A5A43D052FA20B215B50DC |
| Unchanged source/src/gb/core.c | 898FAB181E819310DFAF4F54F16169B83DD0409AEFDAE051C2609932C5AD8AEC |
| Unchanged source/src/core/rewind.c | AAAD23F5BE834677695B6B90FC4FFFF5B93A5CF29620B4C32E9DD2AC20313D6A |
| Unchanged CMakeLists.txt | AA2510B69A93FFBA1C3E32BFC9AB76FB878587A4D2D1EBE955F49CEAC411CD83 |
| Rebuilt build/native_sampler_per_core.exe | 6DD30A04E48EF19E0CC88ABEC9EB43864A4079DEED90B75BDB6954479C9559EA |
| Preserved build/native_sampler_per_core-baseline.exe | 602DE6C99C8D4B3B2C745ECB069B162184CCCA5C5633E41607B02A5837BAF196 |

The preceding per-core probe/script/serialize/executable hashes are historical; its executable was copied to the baseline path before rebuilding. The current script verifies the same pinned archive, applies load/reset plus the new CRLF named-load patch only in an owned comparison directory, and byte-compares core.c, rewind.c and serialize.c without overwriting current edits. The new patch is required to apply with --binary --fuzz=0; strict application, all three comparisons and owned-directory cleanup passed. An asymmetric final hunk initially failed strict reproduction and was corrected to balanced context, not accepted with fuzz. CMake and the source revision/builder image are unchanged. Prior core/load/reset executables are not rebuilt by this target.

Reproduction uses the preceding build command and executable arguments, now producing 14 native checks plus 11 fixtures. The Docker build remains offline, internally bounded to 210 seconds with a five-second kill grace; its process was guarded at 230 seconds and the external call at 240. The Windows executable retains its 10-second child-process guard. No .NET/Lua code changes require a new managed/Lua suite result in this slice; their prior results remain historical, not native integration evidence.

Next verify automatic core/image lifetime and remaining mutation paths, then thread-owned native/Lua/bridge publication. Other extraction variants, allocation failure, post-load RTC/cheat/screenshot/loadExtraState failures, direct aliases, nesting/reentrancy and concurrent publication are not certified by these four cases. Guest Init/New Game/autoload, final wire/read/completion decisions, actual badge/story/completion transitions and required review remain open. All five full steps, six CAPs, T1-T9, Q1/Q2 and registry statuses/IDs/dependencies are unchanged. No official submodule/fork/pin, Git lifecycle, original runtime/session, training or Redis operation occurred. Main artifacts remain in TEMP; relocation and fork publication are not performed.

### Native Automatic Core/Image Lifetime Checkpoint (2026-10-31)

A separate TEMP lifetime harness passes 12 automatic core/image checks plus 11 CNG fixtures. Successful native init binds an owner without manual attach; loadROM entry invalidates before GBLoadROM, paired exit records success/failure, unload invalidates before memory removal, and deinit drops the owner before freeing CPU/board/core. These dispatches exist only in extracted gb/core.c under S10_NATIVE_LIFECYCLE_PROBE. The earlier named-load patch was reread after an editor change notification; its contents/hash still matched the preceding checkpoint and were not overwritten.

Test-first RED with observer registration but no native dispatch failed specifically at automatic init binding, with capture resources at 0/0/0. After dispatch wiring, GREEN exercised:

- Two actual initialized cores receive distinct attachment identities/generation 1; a missing ROM cannot be captured. Reference load advances only its owner to generation 2 and the active full-image hash matches the independent pristine SHA-256. A third actual core exceeds the two-slot test registry, remains unbound and cannot evict or acquire the existing owners.
- NULL loadROM returns false while old native ROM bytes remain present. Entry observes that old 1 MiB image but invalidates its sample before the call; paired failure leaves A at generation 3 with no permitted image capture, while B is unchanged. Physical presence is not enough to retain attribution after a rejected attempt.
- An in-memory replacement copy has the controlled XOR at 0x150. Actual load/reset yields generation 4 and the independently expected changed-image SHA-256, not the old sample. Unload observes the 1 MiB pre-mutation image, invalidates at generation 5, and actual getMemoryBlock then reports NULL/length 0.
- After pristine reload at generation 6, a replacement VFile's map method is deliberately fault-injected to return NULL. Actual GBLoadROM first unloads the old ROM and then fails its mapping: image becomes NULL/length 0, A reaches generation 7, entry/exit counts match and no prior sample survives. This is real native mutation under a controlled VFS failure, not an unmodified filesystem failure or semantic game transition. Both the retained-image NULL rejection and destructive replacement failure are covered.
- Actual deinit removes A's owner before native free; B's sample still matches its independent image lifetime. A newly created core receives a different attachment. The final run reported allocator address reuse: yes; even this same-address reuse did not revive A's sample.
- UINT64_MAX generation exhaustion remains saturated/unsupported across actual unload and reload; it does not wrap or affect B. Actual deinit of all owned cores leaves both registry slots empty.

sameImageLifetime is only an image-lifetime fixture predicate, not RAM freshness or progress eligibility. Its capture uses copied actual image bytes but fixture RAM/support/deadline metadata. This registry is separate from the reset/named-load epoch registry and does not watch those mutations; reset called during setup does not establish a new playthrough. Registration occurs before core creation; failed init, late adoption of preexisting cores, nested/reentrant operations, direct GB aliases, patches/writes/cheats, guest Init/New Game/autoload and concurrency are not certified. Image-ready after a successful load is not evidence-ready. The callbacks/header are test-only, global and non-thread-safe, not a production ABI.

A separate executable built from unchanged per-core-probe.c against the combined source passed its 14 reset/load/rewind/named-boundary checks plus 11 fixtures. Its lifetime observer is unregistered: this is regression of the earlier hooks with the new patch present, not simultaneous registry integration. Previous core/load/reset/per-core binaries were not rebuilt or overwritten. Final CNG fixture timings were 39.793 ms for lifetime and 36.680 ms for regression (64 repetitions each), unrelated to emulator load/rewind/wire latency.

| Current Artifact in native-core-prototype | SHA-256 |
|---|---|
| lifetime-probe.c | DE8781668562BDD89CA119AE7A6288E18139875B0ED9EB1251D4D235A5EB8968 |
| lifetime-observer.h | 09964BDF4DFB1FB51D8529317F3B1F2371604B8B91AF1A4E57D91523F5F043C8 |
| lifetime-observer.patch | 574FA4735B21E858CD31FED29789258F80B8CCAC0099938928114C609F840BB4 |
| build-lifetime-probe.sh | 2F8294D383427C0682AED0D36F25520BFEE5B0CCA1B5D9FAC77F402349318674 |
| Expanded CMakeLists.txt | 7471BC400515693CBDB1A98385423B412400438143FA22EAA9C6258EB0D64ACE |
| Patched source/src/gb/core.c | A067A9181C0004C9A0543B7F7326F999D751D0A3D0C40655339425AD351519C5 |
| Unchanged source/src/gb/gb.c | 57F0B42F6DBAA18D885AC95C748B47F640E8FA9A4E7C0C0A6614526439333394 |
| Unchanged source/src/core/serialize.c | DFB4DDCA25723E8110F3E70468E94D6D7F135421E7A5A43D052FA20B215B50DC |
| Unchanged source/src/core/rewind.c | AAAD23F5BE834677695B6B90FC4FFFF5B93A5CF29620B4C32E9DD2AC20313D6A |
| Unchanged named-load-observer.patch | F0E528F375224B967D69FD5A80AFF298722FCB4FAA0689D25D5FFCE26BE88F48 |
| Unchanged per-core-probe.c | C33E1F1A380373BF964ABC0A797275820161552F7461EBA4E0F7B78DBE50D895 |
| build/native_sampler_lifetime.exe | CC3CA4E6B180B36D2ABF4AD26F65DEA88CF07EE33FCEC04C75F02559BC64774F |
| build/native_sampler_per_core_lifetime_regression.exe | 982A0CFE895900DF800F9756AF826FFD163C463E6E26715B7E509CD9A6A0EABF |
| Preserved build/native_sampler_per_core.exe | 6DD30A04E48EF19E0CC88ABEC9EB43864A4079DEED90B75BDB6954479C9559EA |

The new script verifies the same pristine archive, applies the existing load/reset/named patches plus the new CRLF lifetime patch in a fresh owned comparison directory, and compares core.c, gb.c, rewind.c and serialize.c without overwriting edits. New/named patches apply with --binary --fuzz=0. A combined init/deinit hunk initially lacked trailing context and failed strict reproduction; adding the missing context corrected it without weakening the check. All four comparisons and owned-directory cleanup passed. This is not whole-tree/dependency provenance auditing. Earlier gb/core.c and CMake hashes are historical; the preceding per-core build script intentionally fails its core comparison on this expanded tree rather than silently accept new source. Use the new script for the current targets; do not rerun old re-extracting scripts over edits.

With the preceding work/scratch/imageId variables and the same process guards, reproduce:

```powershell
docker run --rm --init --network none --cpus=2 --memory=2g --entrypoint /usr/bin/timeout --mount "type=bind,source=$work,target=/work" $imageId --signal=TERM --kill-after=5s 210s /bin/sh /work/build-lifetime-probe.sh
& "$work/build/native_sampler_lifetime.exe" "$scratch/native-sampler-input.gb" 5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B BAE055F1971577195D29440E18E90FC8631913E6C023728E8FDA35F5DFFDC93C
& "$work/build/native_sampler_per_core_lifetime_regression.exe" "$scratch/native-sampler-input.gb" 5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B BAE055F1971577195D29440E18E90FC8631913E6C023728E8FDA35F5DFFDC93C
```

Build guards remain 210 seconds plus five-second internal kill grace, 230-second owned Docker process guard and 240-second external call limit; each native executable has its own 10-second guard. No guest instruction/frame, original save/session, training/Redis or .NET/Lua source/suite operation occurs. MPL/distribution, production schema/API, source-order eligibility and semantic gates are unchanged. Main artifacts remain in TEMP; relocation/fork creation/publication is not performed.

Next combine verified automatic image lifetime with reset/named-load attribution, cover remaining mutations, then establish thread-owned native/Lua/bridge publication. All five full implementation steps, six CAPs, T1-T9, Q1/Q2, actual badge/story/completion transitions and required review remain open; registry statuses/IDs/dependencies and official submodule/URL/pin/Git lifecycle are unchanged.

### Native Unified Attribution Checkpoint (2026-10-31)

The new TEMP unified target passes 15 attribution/readiness checks plus 11 CNG fixtures. It includes the existing lifetime harness in private library mode and routes the already verified image, reset, native-load and named-load callbacks to that one automatically bound owner/attachment/epoch registry. No native source patch is added or changed. The editor-notified lifetime patch was reread; its contents/hash still matched the preceding checkpoint and were preserved.

Test-first RED with only image callbacks routed failed specifically because reset left the automatic registry's retained RAM sample current. An earlier setup run exited with 0xC0000005 after a premature RAM write before ROM load/reset; removing that write restored the discriminating RED. RAM reads/writes are now performed only after test-owned initialization. GREEN routes all four callback families to the shared registry, with these observations:

- Actual images and 0xD356 RAM bytes from two dormant cores are captured independently: A=0x12, B=0x56, both at generation 2 with distinct attachments. Support/clock and the other three capture RAM bytes remain fixtures; this is not a final read schema or semantic evidence.
- Native reset advances only A to 3 and observes its pre-reset 0x12. Direct State restore advances A to 4 and restores controlled RAM 0x22 -> 0x11; rejected direct State advances it to 5 even though RAM stays 0x44. Retained samples fail matching while B remains at 2. External epoch is not deserialized from State.
- Empty named extraction advances A to 6 without a native load, with paired false exit and zero active depth. Corrupted named State advances it to 7 once, despite nested native entry; actual savedata restoration still changes 0x99 -> 0x42 after rejection. A temporary wrapper delegates the native restore and confirms both stale-sample rejection and refusal of a fresh capture while named depth is 1.
- Successful named load advances A to 8 once, restores RAM to 0x44 and invalidates its retained snapshot. Actual synchronous rewind advances it to 9 once through the same named/native routing and restores 0x77 -> 0x44. Four named entries/exits and five native loads are counted; callbacks leave no active named depth. Rewind's return is still not general restoration-success proof.
- NULL image load advances A to 10 and disables capture despite retained physical bytes. Pristine reload and its reset advance the same epoch to 12, not a separate image/reset sequence. Controlled VFS map failure then unloads that image and advances A to 13 without retaining its attribution.
- A newly created replacement core gets a fresh attachment. Actual image load before its first completed reset is explicitly unavailable for unified raw capture, not a successful RAM=0 sample. A subsequent test-owned reload/reset reaches generation 4 and permits a fresh fixture snapshot; allocator address reuse was observed: yes, without reviving A's old snapshot.
- Shared UINT64_MAX exhaustion remains unsupported through reset, unload and reload while B is unaffected. Actual deinit removes every automatic registry binding.

The raw-mode readiness gate is a harness flag set after the test-owned loadReference reset returns and cleared on image mutation. It is not automatic native post-reset completion, frame freshness or a new playthrough. Image-only mode keeps its historical fixture contract; unified mode rejects unavailable RAM before copying/hashing rather than substituting zero. Fresh fixture recapture after an operation is not a production revalidation/payout policy. The named barrier was exercised during actual savedata mutation; reset/native-load hooks still invalidate at entry only and do not hold a lock across their whole operation. No concurrent/reentrant capture, guest instruction/frame or screen/RAM atomicity is certified.

The shared lifetime helper's image-only regression passes 12 checks plus 11 fixtures in a separate new executable. Previous lifetime, per-core and earlier binaries are not rebuilt or overwritten. Final 64-repeat CNG timings are 36.468 ms for unified and 36.485 ms for image-only regression, unrelated to emulator/wire latency.

| Current Artifact in native-core-prototype | SHA-256 |
|---|---|
| unified-probe.c | D244CA3A3E11DCFFFB8BEA185AE3343FEC16449098E3E9E35EFFBFBF57B4F995 |
| Updated lifetime-probe.c | AB94956C2990E4E402DF5C53BED3AA8AD370B805625B8FA09B50BB9FA95426E0 |
| build-unified-probe.sh | FE45D5013FFD535031454082DE6AC0F4FF724E357DB926A590700E8C31B44FB2 |
| Expanded CMakeLists.txt | 18519E8EDA5947A63F7D8390E0485E39335D6E260EA84AC0C8316E9C443862F3 |
| Unchanged lifetime-observer.patch | 574FA4735B21E858CD31FED29789258F80B8CCAC0099938928114C609F840BB4 |
| Unchanged lifetime-observer.h | 09964BDF4DFB1FB51D8529317F3B1F2371604B8B91AF1A4E57D91523F5F043C8 |
| Unchanged named-load-observer.patch | F0E528F375224B967D69FD5A80AFF298722FCB4FAA0689D25D5FFCE26BE88F48 |
| Unchanged source/src/gb/core.c | A067A9181C0004C9A0543B7F7326F999D751D0A3D0C40655339425AD351519C5 |
| Unchanged source/src/gb/gb.c | 57F0B42F6DBAA18D885AC95C748B47F640E8FA9A4E7C0C0A6614526439333394 |
| Unchanged source/src/core/serialize.c | DFB4DDCA25723E8110F3E70468E94D6D7F135421E7A5A43D052FA20B215B50DC |
| Unchanged source/src/core/rewind.c | AAAD23F5BE834677695B6B90FC4FFFF5B93A5CF29620B4C32E9DD2AC20313D6A |
| build/native_sampler_unified.exe | C74BC6F6A25506CB9BCB5A261530118C7DE4A9588065DF76A09240A3AD8E123F |
| build/native_sampler_lifetime_unified_regression.exe | 796055B6AAC06865A013819A13D57B614F8FFA2C2EDF58A21F93546D6B692A01 |

The new script verifies the same pinned archive and four patches in an owned comparison directory, compares core.c, gb.c, serialize.c and rewind.c without overwriting current edits, and builds only the two new targets. Named/lifetime patches still apply strictly with --binary --fuzz=0; all comparisons and owned-directory cleanup passed. Prior lifetime source/CMake hashes are historical, while native source/patches and builder/source revision are unchanged. Earlier scripts may overwrite their named outputs using the now-edited helper; do not use them expecting historical binary identities or re-extract over current edits.

Reproduce with the preceding work/scratch/imageId variables and process guards:

```powershell
docker run --rm --init --network none --cpus=2 --memory=2g --entrypoint /usr/bin/timeout --mount "type=bind,source=$work,target=/work" $imageId --signal=TERM --kill-after=5s 210s /bin/sh /work/build-unified-probe.sh
& "$work/build/native_sampler_unified.exe" "$scratch/native-sampler-input.gb" 5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B BAE055F1971577195D29440E18E90FC8631913E6C023728E8FDA35F5DFFDC93C
& "$work/build/native_sampler_lifetime_unified_regression.exe" "$scratch/native-sampler-input.gb" 5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B BAE055F1971577195D29440E18E90FC8631913E6C023728E8FDA35F5DFFDC93C
```

The offline Docker build retains 210-second internal timeout/five-second kill grace, a 230-second owned-process guard and 240-second external limit; every native executable has a separate 10-second guard. Only TEMP harness/config/script and existing docs change; main artifacts remain in TEMP, without relocation or cleanup. No original save/session, official submodule/fork/URL/pin/Git lifecycle, .NET/Lua source/suite, learner/training or Redis operation occurs.

Next cover remaining mutation boundaries and establish thread-owned native/Lua/bridge publication. The unified fixture registry is not a production sampler ABI, complete lifecycle/readiness/eligibility policy or approved wire schema. Direct aliases, patch/write/cheat paths, other partial/failed-init/late-adoption cases, guest Init/New Game/autoload, Q1/Q2, required actual badge/story/completion transitions and review remain open. All five full implementation steps, six CAPs, T1-T9 and registry statuses/IDs/dependencies remain unchanged.

## ROM Evidence Research (Offline Only)

On 2026-10-30, read-only inspection of the local pokemon_red.gb in both worktrees produced identical values. These are local-file facts, not an observation of the running emulator or a semantic transition test.

| Attribute | Observed Value |
|---|---|
| Length | 1,048,576 bytes |
| Header | POKEMON RED; revision 0; destination 1; cartridge type 0x13; ROM size code 0x05; header checksum valid |
| SHA-1 | EA9BCAE617FDF159B045185467AE58B2E4A48B9A |
| SHA-256 | 5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B |
| Independent reference | pret/pokered commit 171e2c204f9c1ff8e577ca387a4bbb009e130843; its [roms.sha1](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/roms.sha1) matches the observed SHA-1 for pokered.gbc |

The host executable's file version is 0.10.5.0. Upstream mGBA tag 0.10.5 resolves to commit 26b7884bc25a5933960f3cdcd98bac1ae14d42e2. Its [Lua checksum binding](https://github.com/mgba-emu/mgba/blob/26b7884bc25a5933960f3cdcd98bac1ae14d42e2/src/core/scripting.c) and [GB core checksum implementation](https://github.com/mgba-emu/mgba/blob/26b7884bc25a5933960f3cdcd98bac1ae14d42e2/src/gb/core.c) support CRC32 here, not SHA-1. The binding returns four raw bytes with big-endian CRC32 ordering, not a hex digest. A newer vendored source tree exposing SHA-1 is not proof that the host executable supports it; do not design against that assumed capability. The later authorized runtime check below observes four-byte checksum output and a full cart0 snapshot; it does not validate every API/patch/lifecycle behavior.

At this offline checkpoint, loaded-ROM attribution had not been observed; the separate authorized runtime check below subsequently confirms one captured image. Title, length, configured path/local SHA-1 and a runtime CRC32 must not be relabelled as a full loaded-image SHA-1 match. A candidate stronger route is a bounded read-only export of the actual cartridge ROM domain, hashed on the host against the pinned file. The pinned source exposes emu.memory.cart0:readRange(offset, length): domain offsets are translated into segment/rawRead8 access, and [GBView8](https://github.com/mgba-emu/mgba/blob/26b7884bc25a5933960f3cdcd98bac1ae14d42e2/src/gb/memory.c) distinguishes explicit ROM segments from the currently selected switchable bank. This source review alone was not proof from the host instance. Generic bus-space reads across banked addresses are not interchangeable with full cartridge offsets.

Any such attestation must check complete expected length and host hash, reject gaps/overlaps/truncation, remain bounded under ADR-0006, and invalidate incomplete/cached proof when the source/core/game or image changes. Patch behavior and stable-image/session guarantees during multi-part collection, the precise wire representation and full runtime validation remain to be established. This remains an investigation option for a production exchange, not an approved new wire command; the later direct-console snapshot does not implement that exchange. Until supported identity acquisition and its association with sampled RAM are verified, progress evidence remains ineligible.

### Physical-Domain Source Probe

On 2026-10-30, a temporary standalone C probe exercised the exact CALCULATE_SEGMENT_INFO/CALCULATE_SEGMENT_ADDRESS macros and mScriptMemoryDomainReadRange function mechanically extracted from the pinned mGBA scripting.c. The harness supplies controlled string allocation and a rawRead8 backend, not a Lua engine or a running emulator. The backend checks the requested physical offset independently before returning bytes from the read-only local reference ROM. GCC compiled it with -std=c11 -O2 -Wall -Wextra -Werror; the executable completed within the external 120-second limit.

For cart0, the pinned [_GBMemoryBlocks definition and reset-time size update](https://github.com/mgba-emu/mgba/blob/26b7884bc25a5933960f3cdcd98bac1ae14d42e2/src/gb/core.c) give start 0, end 0x8000 and segmentStart 0x4000; reset copies memory.romSize into the domain's size. The macros therefore use 0x4000-byte segments. Offset 0..0x3FFF maps to segment 0 at the fixed-bank address; offset 0x4000 onward maps to an explicit segment at 0x4000 + offset modulo 0x4000. The backend model follows GBView8's ROM branch, not the current switchable-bank selection. This is a source-specific mapping, not permission to assume it for other versions/cartridge types.

| Probe Check | Executed Result / Limit |
|---|---|
| Full source-domain traversal | 64 chunks of 16,384 bytes reconstructed all 1,048,576 reference bytes; every physical offset was checked, not just matching byte values. |
| Boundary cases | Reads beginning at 0, 0x3FFF, 0x4000, 0x7FFF, 0x8000, 0xFFFF, 0x10000 and 0xFFFFF passed, including crossing reads where in bounds. A single whole-image read used the same mapping. |
| Out-of-image request | A one-byte read at offset 0x100000 reached the controlled core and returned its 0xFF sentinel; the extracted domain function did not reject it. The bridge must enforce its own expected-image bound before allocation/read. |
| Exact extracted C fragment SHA-256 | 5D053BF463BEEF63B0B2EFB76417EB964D10F258EFCF47B79D9FD7CE7773E4F4 |
| Probe source SHA-256 | 04B93204142603DDBAB9FE55BDA2CF472A3FA870115C4D4E6980AF119115CE95 |

The probe and generated include remain only in the same TEMP reference directory as the symbol tools. Its reproducible compile/run arguments are below; pinned-domain-read.inc is the unchanged macro pair plus readRange function extracted from pinned scripting.c, and referenceRom denotes the verified local ROM path.

```powershell
gcc -std=c11 -O2 -Wall -Wextra -Werror -o "$scratch/domain-read-probe.exe" "$scratch/domain-read-probe.c"
& "$scratch/domain-read-probe.exe" $referenceRom
```

This checks source-level offset translation and range handling with controlled dependencies only. It does not execute the host binary, actual Lua/string ABI, GBView8, patching, core lifetime/reset callbacks or concurrent memory access, and does not satisfy T4/T9. In particular, _GBCoreROMSize returns the backing ROM file size or pristineRomSize, while the domain size derives from memory.romSize at reset. Do not equate these measures or infer loaded patched-image size/stability without runtime evidence. Patch/lifetime guarantees remain unresolved; the probe cannot certify a stable snapshot.

### Loaded-Image Proof Draft (Not Approved)

The following is a bounded implementation proposal for Q1, not a new approved command/schema, a satisfied implementation step or permission for live access. It does not change plan order or the Accepted ADR. The user was asked about beginning transport before the unresolved evidence definitions; the tool returned autonomous delegation while unavailable, not an explicit option selection. Keep the existing gates and record this draft rather than treat that response as reordered-build approval.

| Proposed Part | Required Contract / Failure Behavior |
|---|---|
| Supported scope | Only the pinned 1,048,576-byte Red reference. A different/missing image, absent domain capability or unknown lifecycle support is Unsupported, not an empty or zero-valued proof. CRC32/title/configured file paths remain diagnostic only. |
| Snapshot acquisition | Candidate begin/chunk/release exchange within opt-in correlated v1; names/fields are not frozen here. Capture one immutable image string from cart0 in a single non-reentrant producer callback, only after validating lengths and capability. Never re-read mutable chunks independently and call their concatenation a snapshot. Whether the actual API/lifecycle makes this snapshot claim sound still needs verification. |
| Image size checks | Require the expected length and supported domain geometry, comparing romSize and domain:size as distinct measurements. A mismatch fails closed pending investigation; agreement alone does not establish identity or patch safety. Validate offset and length using length <= expected_length - offset before allocating or reading. |
| Bounded storage/framing | At most one retained image of 1,048,576 bytes per bridge and one pending response, not an image per queued request/client. Serve at most 16,384 raw bytes per chunk, encoded as at most 32,768 hex characters; encoded response metadata must still fit the 65,536-byte LF-inclusive limit. Reject oversize commands before decoding under the 1,024-byte command limit. |
| Host collection | Collect exactly offsets 0, 0x4000, ... 0xFC000 in order on one connection/proof generation; require a matching request ID and image token, exact per-chunk lengths, even valid hex and exact final byte count. Gaps, duplicates, overlaps, truncation, surplus bytes or mismatched metadata invalidate the entire attempt. Only the complete host-computed SHA-256 matching the pinned value can establish image content for that captured generation. |
| One total deadline | The entire proof attempt shares one original deadline no longer than ADR-0006's 5,000 ms, including admission, acquisition, all chunks and hashing; chunks/retries do not reset it. Do not silently substitute 64 independent five-second budgets. Exceeding it invalidates/releases the attempt; measure feasibility before proposing a different approved bound. |
| Lifetime and cleanup | Bind the retained image to one connection and producer generation, never a cached hash supplied by configuration. Release it on success, explicit release, disconnect, error, deadline or verified core/image/reset invalidation. If reliable invalidation or stable acquisition cannot be established, identity stays unsupported. Correlation tokens and equal pre/post CRC32 do not prove source lifetime or immutable content. |
| RAM association | A proved image generation does not automatically attest later RAM samples. The exact source-lifetime relationship between image proof and the sampled game state must be verified before eligibility; otherwise samples stay unsupported. Sequential image/RAM access is not an atomic snapshot, and matching a historical image cannot certify a newly loaded game. |
| Raw candidate contract | Independently defined candidates remain badges_mask, hof_teams, starter_event, pokedex_event and champion_event; decoding uses the four source bytes at 0xD356, 0xD5A2, 0xD74B and 0xD867. This is not S22 milestone selection. Do not emit is_complete from hof_teams or champion_event; the completion stage/predicate remains Q2. |
| Eligibility and metadata | Producer/schema success cannot self-certify semantics. Core separately checks supported versions/read-map, attributed source/order and per-field transition evidence; unverified fields remain ineligible. Require explicit presence/types/ranges, not default false/zero. Unsupported frame/lifetime metadata must remain unavailable, never be replaced with host timestamps/request IDs. No actor/history/replay fields are added. |

#### Compound Ownership Clarification (Proposed, 2026-10-31)

Source inspection of SocketProtocol.ExchangeAsync confirms that each call creates its own timeout, acquires Ownership and releases it in finally. Therefore 64 ordinary SendCommandAsync calls do not implement this draft's single-operation guarantee: they renew the budget and permit another scoped consumer to interleave commands. Acquiring Ownership outside ExchangeAsync and then calling it would instead wait on the same non-reentrant semaphore. This is a composition constraint, not a defect in the approved single-action exchange.

If the proof draft is approved, use one internal compound-operation lease acquired under one original deadline. Begin/capture, ordered chunks, decoding/full hash and successful release acknowledgement must all fit that same budget and connection; each frame still has its own request ID and existing byte/schema checks. The already-owned frame path must neither create another timeout nor acquire the semaphore again. No action may interleave on that owner; other callers retain their own admission deadlines and may return NotSent without disturbing it. Do not expose a caller-managed raw stream or change legacy/public single-action semantics merely to compose this operation.

Release is not an extra five-second cleanup operation. On failure or expiry, invalidate the connection and discard host proof state rather than attempting an unbounded/new-budget release. The producer needs a separate retained-image lifetime bound established before capture, not a timeout renewed for every chunk. It releases on disconnect/expiry/lifecycle invalidation when callbacks can run; this is not immediate cleanup or preemption while mGBA is paused. At most one bounded image may remain pending. A successful image hash still does not make later RAM eligible without verified source-lifetime association.

Planned discriminating checks, not executed tests: expire the manual clock across successive chunks and final hashing/release; prove a waiting action cannot write between chunks; cancel that waiter without invalidating the proof owner; reject nested admission; and show failure never starts cleanup/reconnect under a new budget. These belong to T1/T2/T4 after schema/lifecycle decisions and explicit implementation approval. No compound API, wire command or proof handler is implemented by this clarification.

#### Pinned Callback Coverage Audit (Offline, 2026-10-31)

The exact mGBA 0.10.5 commit 26b7884bc25a5933960f3cdcd98bac1ae14d42e2 is available in the local external/mgba Git object store. Immutable git show/grep inspection did not checkout, fetch, change the submodule or execute an emulator. This avoids inferring old-host API guarantees from the newer checked-out source.

| Pinned Source Surface | Observed Coverage / Boundary |
|---|---|
| src/core/thread.c _mCoreThreadAddCallbacks | Forwards frame, crashed, sleep, stop, keysRead, savedataUpdated and alarm. No dedicated load-state callback is in this table. |
| Thread startup, mTHREAD_REQ_RESET and shutdown | Explicitly trigger start/reset/shutdown at those thread lifecycle sites. Coverage of those sites is not coverage of every guest-game reset/load. |
| src/core/scripting.c mCore and mScriptCoreAdapter reset bindings | The raw mCore.reset documentation explicitly says it does not invoke reset; the adapter reset wrapper calls core->reset then triggers reset. Do not assume every caller goes through the wrapper. |
| Script loadStateSlot/loadStateBuffer/loadStateFile bindings and src/core/serialize.c | Route into core state-loading functions. The reviewed callback table does not establish a Lua notification for every such load; generic load-state functions are not proof that evidence generation is invalidated. |
| src/platform/qt/CoreController.cpp stateLoaded signal | Qt emits a frontend signal after selected successful state loads. Its name is not a Lua callback registration or proof that the current Lua bridge receives it. |
| Pokemon Red SoftReset/HoF jp Init and main-menu save autoload | Guest ROM instructions execute these paths without requesting the emulator thread's reset operation. An emulator reset callback alone cannot distinguish the previously documented in-game clear/restore counterexamples. |

References: pinned [thread callback owner](https://github.com/mgba-emu/mgba/blob/26b7884bc25a5933960f3cdcd98bac1ae14d42e2/src/core/thread.c), [script adapter](https://github.com/mgba-emu/mgba/blob/26b7884bc25a5933960f3cdcd98bac1ae14d42e2/src/core/scripting.c), [state serialization](https://github.com/mgba-emu/mgba/blob/26b7884bc25a5933960f3cdcd98bac1ae14d42e2/src/core/serialize.c) and [Qt controller](https://github.com/mgba-emu/mgba/blob/26b7884bc25a5933960f3cdcd98bac1ae14d42e2/src/platform/qt/CoreController.cpp). These source observations do not verify the running executable's build options, actual callback registration/delivery, script retention, rewind or image replacement/patch behavior.

Consequently, a generation incremented only on reset/start/shutdown would not yet make the proposed proof or post-credits evidence eligible. Frame/host counters, TCP reconnection and savedataUpdated are not substitutes for verified attribution; a savedata change is not by itself a credits, restore or durable-save event. Keep unknown lifetime unsupported rather than invent a Lua stateLoaded callback or claim exhaustive invalidation. The remaining producer/frontend/state-loading path audit and separately authorized runtime tests must establish the actual coverage before a lifecycle policy is approved or implemented.

#### Restore Wiring and Decision Gate

Further inspection of the same pinned blobs traces the primary restore path. mCoreLoadStateNamed calls core->loadState; the GB implementation returns GBDeserialize. mCoreRewindRestore calls mCoreLoadStateNamed directly with savedata/RTC flags. The mCoreCallbacks interface has frame-start/end, crash, sleep, shutdown, keys-read, savedata-updated and alarm members, not a dedicated state-load member. In Qt, the inspected successful load paths emit stateLoaded, but ScriptingController.setController connects stopping to clearController, not stateLoaded to a Lua trigger. Its explicit scripting reset tears down/reinitializes the context; that separate operation must not be assumed to run for each state restore.

This establishes an uncovered distinction in the inspected source surface, not an exhaustive audit of every frontend, scripting engine, patch/write API or running build. Rewind/load may change game state while the Lua context and TCP association provide no verified new generation. Guest ROM save autoload and jp Init remain a separate bypass of emulator-level reset handling. A frame-counter decrease may be a useful rejection signal, but a counter that does not decrease cannot prove no restore occurred. Neither context retention nor a reconnect proves logical-playthrough identity.

**Required decision before implementation:** retain unsupported lifetime for now. A Lua-only reset callback is not an adequate universal invalidation mechanism. A future design must either establish an enforced, audited mutation/observation boundary covering state loads, rewind, image/core changes and the relevant guest lifecycle, or introduce separately approved frontend/core lifecycle integration and prove its coverage. An operator promise or a new source token alone is not enforcement. Updating/replacing mGBA, changing frontend behavior, disabling operator controls or adding a lifecycle observer is not authorized by this source audit. Such a choice does not waive independent RAM transitions, completion-stage approval or S22 accounting.

| Pinned Source Path | Git Blob ID |
|---|---|
| src/core/scripting.c | e68c3aab86d5a31ab177cc486e0e75df2c35b7de |
| src/core/thread.c | 4a0f17e36b317ddb129714ce6a151b60aa2313c0 |
| src/core/serialize.c | 19b322503d2a8af37d57fdf72f490a876f8ab8b9 |
| src/core/rewind.c | 95ac03df423ad3f7f52ec0cd443d56e2a3cca78f |
| src/gb/core.c | 0d1e185225691edeef8a3a579d5cf96d88a44d37 |
| include/mgba/core/interface.h | 9046d1a4f48ad345551e37e06deb8b9e74cfff7c |
| src/platform/qt/CoreController.cpp | f6281d51d8affb5de9fae983c5edfc7895378045 |
| src/platform/qt/scripting/ScriptingController.cpp | 05fdac14c78bcf82bd23773ef4d24ab0168db1da |

These Git blob IDs identify reference source, not a running executable, loaded game image or RAM sample. With mgbaRepo denoting the existing local checkout that contains the pinned commit, source retrieval is reproducible without checkout or fetch:

```powershell
git -C $mgbaRepo show 26b7884bc25a5933960f3cdcd98bac1ae14d42e2:src/core/thread.c
git -C $mgbaRepo show 26b7884bc25a5933960f3cdcd98bac1ae14d42e2:src/core/rewind.c
git -C $mgbaRepo rev-parse 26b7884bc25a5933960f3cdcd98bac1ae14d42e2:src/platform/qt/scripting/ScriptingController.cpp
```

Focused source/callback-set/wiring/blob checks passed within the 120-second command limit. No production/test code, hook registration, state load, rewind, reset, Lua/emulator command, download or Git worktree/index change occurred. No .NET/Lua suite was rerun; the prior 119/58 results are historical transport checks, not lifecycle acceptance. Q1 remains unresolved for production eligibility.

Before implementation approval of this draft, verify the host Lua capabilities, size/patch behavior, single-callback capture/lifecycle guarantees, bounded work/memory and reliable image-to-RAM association. Required automated failures include malformed/extra/duplicate chunks, wrong token/session, invalid hex, mismatched sizes/hash, capture failure, timeout across chunk boundaries, disconnected collector and reset/image change. The source probe supplies none of those producer/live results. S22 field selection, the completion predicate and all required actual badge/event/completion transitions remain independent acceptance gates.

### Source-Backed Field Candidates

All pret references below use the pinned commit above. These definitions are independent of the legacy bridge; the numeric addresses/indices were subsequently derived by the RAM-only build below. They are source-linked candidates, not a runtime-validated read-map, selected S22 catalog or executed transition evidence. [WRAM declarations](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/ram/wram.asm), the [flag_array macro](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/macros/ram.asm) and [linker layout](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/layout.link) ground the definitions; numeric addresses were not copied from legacy Lua.

| Candidate | Source Definition / Width | Meaning and Limitation |
|---|---|---|
| wObtainedBadges | 0xD356; flag_array NUM_BADGES: one byte, unsigned 0..255; bit order below; endianness not applicable. | Eight distinct identities, not an achievement count and not game completion. Numeric definition is source-linked; a real transition for each badge is still required. |
| wNumHoFTeams | 0xD5A2; db: one unsigned binary byte, 0..255; endianness not applicable. [AnimateHallOfFame](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/engine/movie/hall_of_fame.asm) increments it with saturation at 255. | Candidate evidence of entering Hall of Fame registration, distinct from badges. The increment occurs near the start of that animation, so a positive value alone does not certify the end of credits or save completion. It is not limited to the number of stored team slots. Completion-stage selection and real before/after validation remain Q2. |
| EVENT_GOT_STARTER | Compiled index 0x22: 0xD74B bit 2, mask 0x04, within wEventFlags; endianness not applicable. Named in [event constants](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/constants/event_constants.asm); [OaksLab](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/scripts/OaksLab.asm) sets it in the rival-chooses-starter sequence. | Candidate early-story marker, later than AddPartyMon and the separate BIT_GOT_STARTER at wStatusFlags4, 0xD72E bit 3. The two similarly named flags must not be conflated or labelled as the same sampling instant. |
| EVENT_GOT_POKEDEX | Compiled index 0x25: 0xD74B bit 5, mask 0x20; endianness not applicable. OaksLab sets it after the Pokedex dialogue sequence. | Candidate early-story marker; source-linked timing/bit definition is not an observed transition. Selection for S22 and actual before/after evidence remain open. |
| EVENT_BEAT_CHAMPION_RIVAL | Compiled index 0x901: 0xD867 bit 1, mask 0x02; endianness not applicable. Set by [ChampionsRoom](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/scripts/ChampionsRoom.asm). [HallOfFame](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/scripts/HallOfFame.asm) resets the encompassing 0x8E0..0x907 Indigo Plateau event range before SaveGameData. | Transient champion-battle evidence, unsuitable by itself as a permanent completed-playthrough flag. A false value after the reset must not erase a separately validated completion record or generate a new S22 baseline. |

### Completion Stage Proposal (Not Approved, 2026-10-31)

No explicit next-scope option was selected while the user was unavailable; autonomous delegation was used for this offline source/design work only. It is not approval for native/live execution, the proof implementation or a final evidence catalog. Q1/Q2 stay open.

The retained pinned sources reveal a more precise order than treating Hall of Fame, credits and saving as one event:

| Source Stage | What It Establishes / Does Not Establish |
|---|---|
| AnimateHallOfFame increments wNumHoFTeams, saturating at 255. | Registration started, not credits completion. At saturation a later completion need not change the counter. |
| AnimateHallOfFame calls SaveHallOfFameTeams before returning. | HoF team archival precedes credits; it is not the later main SaveGameData completion signal. |
| HallOfFamePC tail-jumps to Credits; Credits.showTheEnd draws THE END and tail-jumps to FadeInCredits, whose ret returns to the caller. | The end screen/credits return occurs before the remaining HallOfFameResetEventsAndSaveScript work. The end screen alone cannot prove the main save completed. |
| After predef HallOfFamePC returns, HallOfFameResetEventsAndSaveScript sets BIT_UNUSED_BEAT_ELITE_4 in wElite4Flags, resets Indigo Plateau events and calls SaveGameData. | The unused Elite 4 bit is a candidate post-credits-return marker on this path, not a save-completion marker. The reset script index and transient champion flag are also not substitutes for save completion. |
| SaveGameData returns; the script then delays, waits for input and jumps to Init. | Durable-save or restart-stage acceptance would require separate evidence; no current candidate certifies it. |

References: the existing [HoF animation source](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/engine/movie/hall_of_fame.asm), [credits source](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/engine/movie/credits.asm) and [map script](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/scripts/HallOfFame.asm). These are static source relationships, not observed emulator transitions or save-integrity verification.

**Recommendation for Q2:** define completion as reaching the post-credits-return stage, separately from all eight badge identities; report save durability separately rather than assume it. Investigate the unused Elite 4 bit as raw evidence of that stage, without reading it at runtime yet. Its name is not an eligibility argument: independently derive its address/bit, audit writes/reset/load behavior and exercise approved before/after transitions, including interruption before credits return. An already-set bit is an initial baseline, not a newly earned event; S22 owns accounting. If the required target is instead durable main-save completion or restart, this recommendation is insufficient and that stronger predicate remains unavailable pending independent evidence. Do not silently downgrade that target.

#### Candidate Numeric and Reset Evidence

The existing independently linked RAM symbols place wElite4Flags at 0xD734, within wMainDataStart..wMainDataEnd. A new TEMP-only completion-constants.asm exports BIT_UNUSED_BEAT_ELITE_4 and BIT_STARTED_ELITE_4 from the actual pinned constants. The already verified RGBDS 1.0.4 assembler/linker evaluated them as 0 and 1, respectively: candidate unsigned byte 0xD734, post-credits mask 0x01, distinct started-challenge mask 0x02. No comment/string enum parser or legacy Lua address was used. This is a proposed additional source byte, not an approved change to the preceding four-byte raw contract or a runtime-eligible read.

A recursive direct-symbol search found the setter in HallOfFame.asm, adjacent-byte clearing in PrepareTitleScreen, bit-1 set in LoreleisRoom and bit-1 clear/test in IndigoPlateauLobby. PrepareTitleScreen clears wStatusFlags6, wStatusFlags7 and the full adjacent wElite4Flags byte; the proposed completion bit therefore need not survive title entry. Its disappearance does not prove a new playthrough or authorize clearing S22's ledger. Direct-symbol search is not an exhaustive audit of bulk initialization, range copies, save/load, alias writes or reset races; those lifecycle checks remain open. Being inside the main-data range alone does not prove what a specific save/load operation persisted.

The existing scratch directory named in the authorized runtime record holds the new completion-constants.asm/.sym and object/bin outputs; existing artifacts were not overwritten. From its reference/pokered-171e2c204f9c1ff8e577ca387a4bbb009e130843 directory, the executed commands were:

```powershell
& "$scratch/tools/rgbasm.exe" -Q8 -P includes.asm -D _RED -o "$scratch/completion_constants_red.o" "$scratch/completion-constants.asm"
& "$scratch/tools/rgblink.exe" -d -n "$scratch/completion-constants.sym" -o "$scratch/completion-constants.bin" "$scratch/completion_constants_red.o"
```

| Retained Evidence | SHA-256 |
|---|---|
| completion-constants.asm | BE1C76CFB8CD47527E2A6153A9E83A977FB921027F280508DD5C8FE6AD1B3016 |
| completion-constants.sym | 107B611D6528C53EF905E484AE9A5AEA57DFA9ADE60EE070C7E34CF86B555B6E |
| scripts/HallOfFame.asm | 78041082C2263AD00E6F29D065E54C31922335A85E6606DBF4DB3083B1CBAFC4 |
| engine/movie/credits.asm | 7FAE92241CAD85B33F60E49541513851C33506C333E548D5D427E219D889F589 |
| engine/movie/hall_of_fame.asm | DD0E29C1F9968E2934A9ABD96A5881B85727BB37D7A92DF6E96977C340AA8E0B |
| engine/movie/title.asm | 741B604CA21581360B7FDE4630A369672EC5026EB7078CC57AB500A91BA93BA3 |
| scripts/IndigoPlateauLobby.asm | DAAF965BC81B08A0694C16AD1E27C67D84774848E8041F615C9CC0689B0807FF |
| scripts/LoreleisRoom.asm | A756E967CD24D778713A4BE654059D7C8C08BCC122AF5DF07F0DC354AA4E6FC1 |

Source-order checks and actual assembler evaluation passed within the 120-second command limit. These were offline reference/tool checks, not new managed/Lua runtime tests or a complete ROM build. No installation, download, native LuaSocket/mGBA operation, game RAM read, gameplay or save/load occurred. Existing 119 managed/58 standalone Lua results remain historical results of the prior code checkpoint; no production/test source changed here.

#### Save/Load Lifecycle Audit (Offline, 2026-10-31)

Inspection of the pinned [save implementation](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/engine/menus/save.asm) resolves the main-range copy question, not all lifecycle/alias or runtime gates:

| Source Path | Consequence for the Proposed Marker |
|---|---|
| SaveMainData copies wMainDataStart..wMainDataEnd to sMainData before computing/storing sMainDataCheckSum. | The candidate byte participates in the main-data save image; source order does not prove a running emulator finished that save or flushed durable host storage. |
| LoadMainData checks the saved checksum before copying sMainData back to the full main-data range. | A previously saved set bit can be restored without any new credits execution. Checksum validity is not semantic freshness, save provenance or proof of current-session achievement. |
| SaveGameData sets wSaveFileStatus=2 before calling SaveMainData, SaveCurrentBoxData and SavePartyAndDexData. | The status value is not a completion-of-save marker and must not be substituted as a stronger termination predicate. |
| TryLoadSaveFile calls main, box and party/dex loads in order, and reports a later failure. | Main data may already have been copied before a subsequent component fails; merely seeing the candidate in RAM cannot prove a complete accepted save load. |
| PrepareTitleScreen clears the byte; a subsequent successful main-data load restores its saved value. | Even an observed 0-to-1 transition can be a restore, not fresh post-credits progress. The bit is neither monotonic in RAM nor an exactly-once event source. |

The linked addresses place 0xD734 at offset 0x43D within the 0x789-byte half-open main-data range [0xD2F7, 0xDA80). These are source/symbol relationships, not an actual save-file parse or a new SRAM read definition. A concrete negative scenario for future verification is: a completed old main-data image contains bit 1; title initialization clears the live byte; loading that old image changes the observed bit from 0 to 1 without credits. This is a source-derived counterexample, not an executed game transition or a passing T6 test.

Required future checks must distinguish a legitimate post-credits transition from saved-state restoration, initial already-set evidence, title/reset, failed multi-component load and discontinuous observations. An unknown source-lifetime association stays ineligible even with a correct ROM hash, matching request ID or increasing host sequence. A source-session token alone does not detect in-process load/reset; S22's logical-playthrough identity and ledger are not reset or paid by reconnect/bit changes. Detection and eligibility mechanisms remain undecided, not an implemented guarantee.

#### Initialization and Menu Counterexamples

The [Init routine](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/home/init.asm) explicitly zeroes the whole WRAM0 region; SoftReset falls through to it, and the HoF script eventually jumps to Init. The [main menu](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/engine/menus/main_menu.asm) calls TryLoadSaveFile after its save-name check, before menu input and before choosing Continue. Thus restored completion-like data can appear while still in the menu; choosing Continue is not required for this source path. Neither a positive byte nor its 0-to-1 transition establishes new playthrough progress.

New Game reaches [OakSpeech/PrepareOakSpeech](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/engine/movie/oak_speech/oak_speech.asm). PrepareOakSpeech zero-fills [wPlayerName, wBoxDataEnd), then separately restores wStatusFlags6/options/text settings, not wElite4Flags. Independently linked bounds are [0xD158, 0xDEE2), which include 0xD734. In contrast, the smaller [wGameProgressFlags, wGameProgressFlagsEnd) cleared by [InitPlayerData](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/engine/movie/oak_speech/init_player_data.asm) is [0xD5F0, 0xD6B8) and does not include the candidate. Do not attribute its New Game reset to that smaller clear or use a cleared byte as proof that the operator started a new logical playthrough.

| Source-Derived Negative Scenario | Required Future Behavior / Limit |
|---|---|
| Init/title clears the live bit, then main-menu autoload restores an old set bit without Continue or credits. | Do not accept the transition as a newly reached stage; verified source-lifetime/restore attribution is required. |
| Main-data checksum/copy succeeds, then a later box/party load fails. | Candidate presence alone is not evidence that the game accepted the whole save. |
| A post-credits marker is visible before main SaveGameData returns. | Do not claim completed main save or durable host persistence. |
| New Game's broad initialization clears the bit, or reset clears all WRAM. | Do not infer logical-playthrough identity, clear accounting or pay again from the byte transition alone. |
| The host misses a reset/restore interval or reconnects while the same logical playthrough continues. | Matching hashes/request IDs/source tokens do not reconstruct the missing transition or create a new playthrough. |

These are static test-design inputs, not executed emulator tests, lifecycle hooks or evidence of exclusive writers. Bulk-copy/save/load/main-menu/New Game paths above are now source-traced; exhaustive aliases, external/save-state restoration, source identity/invalidation and all actual transitions remain open. No actor, reward ledger or eligible evidence contract is changed.

| Additional Retained Source | SHA-256 |
|---|---|
| engine/menus/save.asm | 54F98D6E16733C593376DA81D4BEBE2FAD7D4408B4A93AA163E167C09D5FA6FB |
| home/init.asm | 6F7A06D955B067F807370F9637F0FCF78F8B785AAAA92332D1ADEE68A484B08C |
| engine/menus/main_menu.asm | 2B43E179DDBCFD4E345EED359F97918F1FCBD3AACD2791824613C173E1A7AA50 |
| engine/movie/oak_speech/oak_speech.asm | C41BC3CFD25612D683EAE8B95F6E9BA2EF37792C2BFE28CCFBADB15AEE8F7B77 |
| engine/movie/oak_speech/init_player_data.asm | 57293A3865B842621D69429577B22CC272062EE4A66384ACB05A6C5BBBC3F1E3 |

Focused source-order/range/digest checks passed within the 120-second limit. No .NET/Lua suite was rerun for this documentation-only audit; the prior 119/58 results are unchanged historical checks, not new lifecycle tests. No native LuaSocket/mGBA operation, actual RAM/save read beyond the established protected-file hash check, save/load, gameplay, training, install/download or Git mutation occurred.

No is_complete field/predicate, new RAM read or selected S22 milestone is implemented. The proposed marker remains unverified at runtime; all required actual transitions and source-lifetime attribution remain acceptance blockers.

[Badge bit definitions](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/constants/ram_constants.asm) give the following decoder oracle. This table is source review, not execution of T5 or confirmation of RAM addresses.

| Bit | Badge Identity | Single-Bit Mask |
|---|---|---|
| 0 | Boulder | 0x01 |
| 1 | Cascade | 0x02 |
| 2 | Thunder | 0x04 |
| 3 | Rainbow | 0x08 |
| 4 | Soul | 0x10 |
| 5 | Marsh | 0x20 |
| 6 | Volcano | 0x40 |
| 7 | Earth | 0x80 |

### Reproducible RAM-Only Symbol Evidence

RGBDS was initially absent from PATH. On 2026-10-30, the official [RGBDS 1.0.4 portable Windows release](https://github.com/gbdev/rgbds/releases/tag/v1.0.4) and pinned pret source archive were extracted only under a temporary directory, without a new Git worktree, system/PATH changes or production dependency. The tool ZIP matched its published SHA-256 bd1d7e386f290afd57f4ea9a7353bfcd4ae10884a94c5c1f2fc42a75db7f97e6 before execution. Git blob hashes for ram.asm, ram/wram.asm, macros/ram.asm, layout.link and includes.asm matched the pinned source tree.

The temporary wram-only.link copies exactly the original layout.link WRAM0 block through the line before VRAM, retaining section order and explicit origins. Source assembly uses the [Makefile](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/Makefile)'s Red definition/preinclude and its -d DMG linker mode. An initial link without -d failed against RGBDS's default 4 KiB WRAM0 limit; repeating with the reference's -d passed without changing addresses/layout. No complete game image was assembled or run.

The temporary event-constants.asm contains only EXPORT declarations for EVENT_GOT_STARTER, EVENT_GOT_POKEDEX, EVENT_BEAT_CHAMPION_RIVAL, INDIGO_PLATEAU_EVENTS_START, INDIGO_PLATEAU_EVENTS_END, BIT_GOT_STARTER, NUM_EVENTS and NUM_BADGES. RGBDS evaluates the actual source macros; no handwritten enum parser is used. Constant symbols in RGBDS 1.0.4's output have a plain hex value rather than the bank:address format of RAM labels.

The following arguments were executed from the extracted pinned source directory; scratch denotes the temporary artifact root and tools are the verified portable executables. All commands completed below the 120-second external limit after the linker-mode correction.

```powershell
& "$scratch/tools/rgbasm.exe" -Q8 -P includes.asm -D _RED -o "$scratch/ram_red.o" ram.asm
& "$scratch/tools/rgblink.exe" -d -l "$scratch/wram-only.link" -n "$scratch/pokered-ram.sym" -m "$scratch/pokered-ram.map" -o "$scratch/ram-only.bin" "$scratch/ram_red.o"
& "$scratch/tools/rgbasm.exe" -Q8 -P includes.asm -D _RED -o "$scratch/event_constants_red.o" "$scratch/event-constants.asm"
& "$scratch/tools/rgblink.exe" -d -n "$scratch/event-constants.sym" -o "$scratch/event-constants.bin" "$scratch/event_constants_red.o"
```

| Produced Evidence | SHA-256 / Result |
|---|---|
| RAM symbols | 6E56435A57FA16C3936A9904775F27DA894E08962EFE5E2399453B3280A3CA42 |
| Evaluated constant symbols | 7F8DC30DAB67141D0A1322B7F797C18DF4D8D0E544BFD7E2C3B223650CD202A8 |
| Linked WRAM anchors | wMainDataStart 0xD2F7; wMainDataEnd 0xDA80; wEventFlags 0xD747 |
| Event array extent | NUM_EVENTS 0xA00 bits = 320 bytes; byte addresses 0xD747..0xD886 |
| Event derivation | byte address = 0xD747 + floor(index / 8); bit = index modulo 8; mask = 1 shifted left by bit |

This establishes reproducible source-linked numeric definitions for the listed candidates, not a full reference-ROM rebuild, T1-T9 execution, actual host loaded-image attribution or validation that the bridge reads those addresses correctly. Temporary artifacts are not production fixtures or extra repository files.

**Remaining evidence work:** settle the exact evidence schema, selected fields and completion stage with S22's candidate needs; verify loaded-image attribution and all required before/after transitions under separately authorized scope. Any newly selected field needs the same independent numeric/provenance work. No candidate above is currently eligible for rewards/termination. Initial already-present achievements remain unpaid and logical-playthrough accounting remains S22's responsibility.

## Authorized Read-Only Runtime Check

**Permission:** On 2026-10-30, the user replied "продолжай" directly to the explicit request for a read-only ROM/Lua API check of the running mGBA, up to 120 seconds, without buttons, reset, save-state load or training. This authorizes this bounded diagnostic only, not the proof draft, reordered Build, gameplay, RAM transition collection, new wire handlers or future live access.

The existing process was selected by executable path and its original window, not title alone: PID 139728, process start UTC ticks 639289649259620366, HWND 7474676, mGBA 0.10.5.0. OS metadata showed its listener at 127.0.0.1:12345. The current bridge has no ROM-read/evaluation command; no TCP commands were sent. UI Automation opened Tools -> Scripting and set the exact Lua prompt/Run controls, without keyboard/game input. Scripting remains open; no bridge reload, callback registration, settings change or emulator launch was performed.

Exactly two Lua commands were executed: a capability query reading 16 ROM bytes/size metadata/checksum length, then one complete 1,048,576-byte cart0 read to a new TEMP file. The capture command checked emu:romSize(), domain:size(), base and bound before reading, held the returned bytes in a local string and wrote only that string to TEMP. It read no game RAM and called no write/setKeys/reset/save/load API. The exact command and observed outputs are retained in the generated JSON record below.

| Observation | Executed Result |
|---|---|
| Capability output | S10_READONLY_CAPABILITY true rom_size=1048576 domain_size=1048576 base=0 bound=32768 read_len=16 checksum_len=4 io_open=function |
| Capture output | S10_READONLY_IMAGE true bytes=1048576 frame_before=9851572 frame_after=9851572 |
| Capture artifact time | 2026-10-30T21:00:28.8699829Z; file timestamp, not game freshness metadata. |
| Capture budget observation | File completed 75.067432 seconds after the runtime UI probe began, within the authorized 120 seconds. This includes UI/setup delays; it is not the read's latency or an ADR-0006 five-second proof benchmark. No further Lua commands were sent. |
| Actual captured SHA-1 | EA9BCAE617FDF159B045185467AE58B2E4A48B9A |
| Actual captured SHA-256 | 5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B |
| Exact transcript/metadata JSON SHA-256 | 1BD0EF8D8CB7A580D8982BCBD8D9ED92AE7160010FCF53F6663FB15DA4478693 |

Artifacts are runtime-rom-8383278f23f4493eb365bbaa427981a6.bin and its .bin.evidence.json companion under the existing TEMP PokemonRedRL-S10-reference-44bd7cba43224a46826ea3a1d222c414 directory. The JSON preserves the exact Lua capture command, instance identifiers, capability/capture outputs, size, hashes, timestamps and limits. It was generated from observed records, parsed back and checked against the actual binary. No runtime image/manifest was added to the repository or substituted for a production fixture.

Host SHA-1/SHA-256 of the entire actual Lua-returned image match the independently pinned local Red reference, not merely its title/path/CRC32. This verifies the content of this one snapshot in the selected Lua context. Equal before/after frame counters are only observed values: they do not prove an atomic snapshot, absence of patches/reset races, progress freshness, lifecycle invalidation or attribution of any later RAM sample. This diagnostic bypasses the proposed wire protocol; it does not test its bounds/chunks, prove every semantic read, or pass T4/T9 in full. No badge/story/completion transition was exercised, and no completion predicate or S22 milestone catalog was selected.

During host bookkeeping, MainWindowHandle changed because Scripting became the foreground/top-level window; the correct check uses the original HWND's owning PID and process start UTC ticks. Comparing local StartTime.Ticks with a UTC record was also corrected. Neither correction resubmitted the ROM command. Subsequent work was offline artifact/hash/identity bookkeeping, not additional Lua operations. Protected original save/SQLite SHA-256 remained unchanged against the established baseline.

**Remaining gates at this runtime checkpoint:** settle/approve the production evidence schema and proof mechanism, verify lifecycle/patch behavior and image-to-RAM association, resolve producer/management test prerequisites and Q2's selected completion stage/actual transitions. The read-only permission is consumed; all additional live commands/actions/restores require new explicit scope. S10 was then Planned/Active with Build not started; the later transport approval/checkpoint below supersedes that execution state, not the live or semantic gates.

## Implementation Steps

**Initial execution approval (2026-10-31, historical):** The user replied "делай" directly to the proposal to begin bounded transport and automated tests under ADR-0006 before finishing RAM research. The executed checkpoints below record that transport-first work, not completion of step 1 or steps 3-5. Its original offline-only permission and Approved/In Progress state are superseded by the course correction above; the loaded-image wire draft remains unapproved. No completed transport result is discarded, and no new native/proof implementation is claimed by this revision.

- [x] 1. Resolve evidence-specific definitions and risk-based verification inputs under the 2026-12-28 course correction.
  - **Files:** this plan, ADR-0006 and the relevant protocol/DTO definitions listed below; a justified ROM/read-map companion only when evidence requires it.
  - **What:** apply the approved transport/action boundary; pin the existing source/build and read-map evidence; record field definitions and risk. Keep lifecycle/runtime evidence unavailable unless independently qualified. No production runtime is admitted by this step.
  - **Verify:** offline schema, mapping, host-attestor and native fail-closed checks are recorded. Q2's post-credits-return stage remains a raw candidate, not a completion predicate. Complete loaded-ROM/RAM association, mutation/concurrency coverage and actual transitions are deferred to the qualification gates above; no RAM policy features, unsupported freshness promise or guessed addresses.
- [x] 2. Bound the transport and make command outcomes explicit.
  - **Files:** `src/PokemonRedRL.Core/Emulator/ConnectionManager.cs`, `SocketProtocol.cs`, `MGBAEmulatorClient.cs`; `src/PokemonRedRL.Core/Helpers/NetworkConfig.cs`, `NetworkConfigFactory.cs`; `src/PokemonRedRL.ControlPanel/Services/EmulatorPingProbe.cs`; necessary interfaces/callers, coordinated Lua framing/command handlers and focused cases in Vision.Tests.
  - **What:** reproduce EOF/deadline/framing defects with loopback/fake transport tests, implement the approved finite connection lifecycle and acknowledgement handling, and dispose failed connection resources. Add no automatic button resend after an ambiguous failure.
  - **Verify:** T1/T2 pass, including disposal, slow partial reads and loss after send. Build the solution after the step.
- [x] 3. Make wire parsing and evidence validation explicit within the fail-closed contract.
  - **Files:** `src/PokemonRedRL.Utils/Helpers/GameStateSerializer.cs`, `src/PokemonRedRL.DAL/Models/GameStateResponse.cs`, necessary evidence models/client mappings and tests in Vision.Tests.
  - **What:** bind real Lua names, retain presence/validity and reject unsupported identities/versions. Audit DTO consumers so invalid records do not become trusted zero/false progress. Use System.Text.Json directly for fixture serialization; the helper currently exposes only Deserialize.
  - **Verify:** strict T3 fixtures distinguish explicit zero/false from absent/invalid data; T4 rejects unverified sources; T7 preserves duplicate/stale/discontinuous outcomes; T8 consumer tests remain independent of learner/Redis and actor data-flow.
  - **Verification boundary:** passing these offline contracts does not prove eligible producer samples or actual game semantics.
- [x] 4. Validate selected ROM read definitions and raw badge decoding; defer runtime transitions.
  - **Files:** `src/mGBA-0.10.5-win64/scripts/mgba_socket.lua`, affected C# evidence definitions/tests; reference and trace tables in this plan or a justified companion.
  - **What:** identify the pinned ROM/read-map and source-ground badge/event/completion candidates; keep badge evidence as a raw mask, separate from legacy counts and completion. Repair producer and consumer together only for verified necessary fields; record unverified candidates as unsupported.
  - **Verify:** pinned source references and all 256 badge-mask decoder inputs are recorded and tested. The user-described State roles and file hashes are inventory provenance only; States 4/5 have no sampler capture and the old State 4 observation is unbound/conflicting. Actual attributed badge/starter/post-credits transitions remain deferred exactly as listed in the course correction; they are not passed by this step.
- [x] 5. Exercise the bridge independently and record the course-corrected acceptance evidence.
  - **Files:** focused Vision.Tests cases and a minimal existing/new diagnostic route only if architecture justifies it; this plan, E3, PROJECT_SPEC, PROJECT_OVERVIEW and CODEBASE_MAP as relevant.
  - **What:** run automated regression checks and bounded real-mGBA checks within Q4; inventory supported button commands, acknowledgement timing and the selected build's actual native/Lua compatibility. Hand off verified evidence/limits to S22 and action vocabulary/settling limits to S11. Do not make managed startup or embedded UI delivery a prerequisite.
  - **Verify:** bounded tests and the existing isolated correlated read-only managed exchange demonstrate the expected explicit unsupported outcome; the final required bmad-review and exact verification results/deferred evidence gates are recorded below. No action/transition matrix or full-game success claim.

## Verification

**Design decision:** 2026-10-30 - after presentation of the proposed matrix and single-file edit scope, the user delegated autonomous decisions while unavailable. Record this strategy under that delegation, not as a separate explicit selection of an approval option. The plan/ADR approvals remain unchanged; that design checkpoint neither started build nor authorized live operations. The later separately authorized runtime check records partial identity evidence only; no T1-T9 row is claimed passed.

### Setup and Execution Boundaries

- **A - Managed automation:** reuse net10.0 Vision.Tests, xUnit 2.9.3 and its existing SDK/adapter. Use controlled streams, a controllable monotonic clock and counted writes/disposal for deterministic failure timing, plus loopback peers on dynamically allocated ports for actual TCP framing. Introduce only the minimal test seam needed during build; no new package is selected here. Cover ownership wait, connect, retries/delays, write and read under one original deadline, including shorter caller/probe limits. Real scheduling variation is not permission to renew that deadline. Tear down clients, listeners and tasks in finally/Dispose; use bounded cancellation, not sleeps, fixed ports or an unreachable public host as a timeout oracle.
- **B - Producer and management coverage:** exercise the actual Lua bridge callbacks with controlled emulator/socket stubs and partial receive/send results; a C# peer alone cannot prove Lua behavior. An available compatible Lua interpreter and this harness are unverified build prerequisites, not existing tests. No emulator/RAM access occurs in that harness. Test both NetworkConfigFactory and the actual EmulatorPingProbe through the shared bounded implementation. Vision.Tests currently source-links selected ControlPanel files; use that established pattern for the non-WPF probe as needed rather than adding a Windows-only test project. Do not copy the probe or framing algorithm into a fake implementation. Preserve discovery policy; range-arithmetic repair is not part of this test design.
- **C - Independent semantic fixtures:** pin the proven runtime ROM identity and a versioned independent reference/read-map. Record each field's address, width, endianness, decoding, range and reference location. Expected values are independently derived, not serialized by the decoder being tested or copied from legacy Lua. A configured/local file hash, plausible values and synthetic fixtures do not establish which ROM is loaded or validate an address.
- **D - Authorized runtime evidence:** the 2026-10-31 correction permits live diagnostics and bounded S10 checks. The implementer records the selected process/core/build, isolated runtime directory, separate port and working-copy ROM/State/battery-save inputs before startup or mutation. Reset, restore and necessary transition/gameplay checks use those isolated copies, not an existing user session; preserve original files and stop only processes created by the check. Mutating an existing session, overwriting originals, training and data migration require separate approval. Record bridge/schema/read-map versions, runtime identity proof, command/response transcript, latency, outcomes and before/after coverage. Screen/RAM samples remain non-atomic. Missing legitimate checkpoints or a technically viable isolated setup still blocks the required evidence.
- Every test/live command has an external 120- or 240-second limit and finishes below five minutes; test-internal limits are shorter. Normal managed tests use no ROM, live emulator, learner, Redis, GPU, working save, replay or model data. Keep temporary fixtures isolated and clean only resources created by the test. Lua and live procedures are explicit separate gates, never silently skipped passes. During build, run focused changed-slice tests, the existing S9 regression suite for affected shared behavior and the required solution build; record commands/results only after execution.

### Risk Matrix (Planned Scope; Partial Managed Execution Below)

Likelihood describes the current baseline risk, not a measured incident rate. High-priority rows require their stated evidence or an explicit approved course correction; a missing prerequisite cannot be waived by a successful build.

| ID / Requirement | Risk: Impact; Likelihood; Priority | Scenario | Evidence and Boundary | Observable Oracle | Setup |
|---|---|---|---|---|---|
| T1 / CAP-1 | Hung bridge, resource leak or stale reply consumed by another request; High likelihood from unbounded baseline paths; High priority. | Positive fragmented UTF-8/lines; exact LF-inclusive limits and one-byte overflow for 1,024-byte commands and 65,536-byte responses; raw newline injection, invalid UTF-8, coalesced extra lines, EOF, endless partial input, partial Lua RX/TX, cancellation before/during ownership or I/O, reconnect and disposal. | Deterministic clock/stream tests plus loopback integration across Core, factory and ControlPanel probe; actual Lua callback harness for retained fragments/offsets. | One total budget includes all phases without reset; shorter caller limits win. One in-flight owner, bounded retained bytes, exactly one complete frame, no stale/late suffix reuse after failure, disposal of failed connections and no write by cancelled waiters. Fragmented pong succeeds; incomplete/malformed/oversized replies fail explicitly. Lua retains exact partial bytes/offsets across callbacks without duplication or an unbounded pending queue. | A, B; the producer harness and management-source linkage must be implemented, not assumed. |
| T2 / CAP-2 | A lost/mismatched acknowledgement duplicates a game action or falsely confirms completion; Medium likelihood; High priority. | Command/outcome table; valid/rejected action; cancel before any write, during partial write and after enqueue; wrong/missing request_id, version/kind or malformed reply; disconnect after possible submission; unsupported v1 and legacy ping regression. | Counted client sends and producer enqueue calls under controlled failures; Core-to-Lua protocol integration. | NotSent only when submission could not start; trustworthy correlated rejection before enqueue gives Rejected; confirmed enqueue gives Accepted, never settled action. Possible submission without a trustworthy outcome gives Unknown and no automatic resend/downgrade. One request does not create duplicate enqueue. No future/old reply confirms a different request; read-only retry remains within the original deadline. Correlation is not exactly-once execution across new requests. | A, B; fixtures from the approved versioned command table, no real button presses. |
| T3 / CAP-3 | Defaults or incorrect JSON binding become false progress; High likelihood from legacy parser/DTO behavior; High priority. | Table-driven actual keys, including legacy in_battle/in_trainer_battle/battle_won true/nonzero and legitimate false/zero diagnostics; missing/null fields, wrong types/ranges, malformed/null JSON and unsupported schema. Declare every verified field or explicit diagnostic-only exclusion. | Parser/DTO unit tests and consumer contract fixtures, separate from semantic eligibility. | Explicit wire names bind intended values. Valid zero/false survives; missing/invalid/unsupported data never produces an eligible default-valued achievement. Diagnostic legacy binding success never promotes an unverified field. Each required field has a discriminating non-default fixture and a missing-field negative. | A; hand-authored expected wire fixtures and pinned schema. Exact progress fields remain subject to Q1/Q2. |
| T4 / CAP-3, CAP-4 | Correctly parsed bytes describe the wrong ROM or address; High likelihood while the read-map is unverified; High priority. | Supported runtime identity versus unknown/mismatched ROM, schema/bridge/read-map versions, malformed metadata; byte-order/width boundaries and independent field decoding. Contrast a configured file hash with proof from the loaded instance. | Decoder/eligibility tests plus reviewed runtime identity/read-map provenance; semantic integration boundary. | Only the independently pinned supported runtime/read-map contract is eligible. Every selected field has C's reference details and independently expected decoding; unknown/unverified identities or definitions stay unsupported, never valid zero. A local file hash alone cannot pass runtime attribution. | A, C, and D within Q4; Q1 blocks semantic approval, not a substitute synthetic identity. |
| T5 / CAP-5 | Badge bits are swapped or eight badges falsely imply game completion; Medium likelihood; High priority. | All 256 byte masks, each distinct single bit, mixed/all/zero masks and invalid out-of-range input; actual before/after evidence for each of eight badge identities. All badges with completion false is a negative case. | Exhaustive pure decoding fixtures plus independently attributed real-transition records; decoder and game-semantics boundary. | Every mask yields exactly the expected badge set from independent definitions; no identity aliasing or extra bits. Each required real badge transition matches its definition. Eight badges alone never assert completion. Synthetic exhaustiveness does not satisfy the transition gate. | A, C, D; Q1/Q2/Q4, with required checkpoints/transition records supplied lawfully and explicitly authorized. |
| T6 / CAP-4, CAP-5 | False story/completion predicates reward the wrong event or terminate early; Medium likelihood; High priority. | Each selected event and distinct completion predicate before/after its actual triggering transition; negative states that must not assert it. Review predicate/reset limitations where applicable. | Field-level independent reference review and versioned actual transition evidence; environment-semantic boundary. | Each selected predicate has an independent definition and matching attributed before/after values. Fabricated JSON, an all-zero early-game state, another ROM or eight badges cannot prove completion. Missing any required transition keeps CAP-5 unmet. | C, D; Q2 settles the selected fields with S22 candidate needs before a test can claim coverage. No reward weights/ledger implemented here. |
| T7 / CAP-6 | Duplicate/stale or discontinuous evidence is accepted as new progress; Medium likelihood; High priority. | Repeat samples, changed request IDs/host times without new source evidence, out-of-order/missing source identity, unsupported version, unavailable frame metadata, disconnect/reconnect and source/order resets. | Stateful eligibility/recovery unit and fake-transport tests; source-session boundary. | Valid, unavailable, invalid, unsupported, duplicate/stale and discontinuous observations remain distinguishable. Old-session data cannot appear current; absent freshness proof is not invented. Host time/IDs and equal/changed emulator counters alone certify neither useful progress nor a new playthrough. Reconnect does not direct S22 to reset its ledger. | A, C's approved source/order definitions; no claim of atomic screen/RAM samples. |
| T8 / CAP-3, CAP-6 | Privileged RAM leaks into actor/history or evidence requires the learner/Redis; Medium likelihood; High priority. | Standalone consumer receives valid-zero, invalid and unsupported records; inspect actual new environment versus button/actor/history/replay contracts and changed preprocessing call sites. | Learner-/Redis-free consumer integration plus dependency/API/data-flow review of the S10 diff. | New environment access remains separate, no dependency cycle or new RAM field/path to actor/history/replay observations, no privileged critic labels, no memory fallback or removal of S9's learning guard. Invalid evidence does not assert an achievement. Full fixed-visual-history RAM-perturbation/action invariance is an explicit S11 handoff, not claimed executed here. | A; no learner/model/Redis construction. Preserve existing S9 platform/capture/ownership guards. |
| T9 / CAP-1, CAP-2, CAP-4, CAP-5, CAP-6 | Mocks pass but the coordinated real bridge fails or is overclaimed; Medium likelihood; High priority. | Read-only smoke first; button/transition/restore operations use Q4's isolated execution boundary. Exercise success/failure paths and record exact field coverage rather than infer it. | Bounded real-mGBA integration procedure with recorded target, copied inputs, build provenance and implementer transcript; host/emulator boundary. | Versions and loaded identity are attributable; requested/completed operations, outcome/latency and failures are recorded. An ACK is enqueue only and a paused/unresponsive emulator is infrastructure failure, not completion. Scope/time/resource limits hold. Smoke cannot substitute for T4-T6, training convergence or full-game success. | D; Q4 permission is granted, but instance isolation and legitimate checkpoint availability must be established before execution. Missing setup/evidence is Blocked, not Pass. |

### Coverage and Residual Gates

- **Acceptance coverage:** CAP-1 -> T1/T9; CAP-2 -> T2/T9; CAP-3 -> T3/T4/T8; CAP-4 -> T4/T6/T9; CAP-5 -> T5/T6/T9; CAP-6 -> T7/T8/T9. T1/T2 cover finite ownership, failure cleanup, producer framing and uncertain submission; T4-T6 cover provenance/semantic truth; T7/T8 preserve source limits and the actor/environment boundary. No CAP or T ID is renumbered.
- **High-risk evidence:** every High risk has a planned oracle and evidence path, but none has been executed by this design. Missing semantic/live evidence is an explicit acceptance blocker, not an accepted residual risk. The S10 implementer owns fixture/harness/provenance collection; required acceptance review checks the recorded results. The user owns live/restore permission and checkpoint availability. Material scope reductions require explicit course correction.
- **Environment blockers:** Q1 selected-build lifecycle/identity/read-map contract; Q2 selected predicates and all required badge/event/completion transitions; Q4 isolated target/checkpoint availability, not a missing blanket live permission. Existing offline Lua harness/source-linked probe evidence is retained; native LuaSocket/build compatibility still needs live verification. No new package, native capability or semantic test pass is assumed.
- **Delivery evidence:** record exact commands, test counts/failures, deadline/resource observations, schema/read-map versions, provenance references and actual transition coverage at execution time. Keep automated, producer-harness and live results separate; build success alone proves none of the semantic gates. S22 receives only supported facts/limits; S11 receives action/settling limits and the outstanding full leakage regression, not RAM policy features.

## Managed Transport Checkpoint (2026-10-31)

**Delivered slice:** async Core ownership/connect/retries/write/read under one original deadline capped at 5,000 ms; strict UTF-8 and LF-inclusive 1,024/65,536-byte bounds; failure invalidation and explicit-next-request reconnect without automatic resend. Synchronous public wrappers remain. Factory discovery and the source-linked actual ControlPanel probe share this implementation through independent short-lived connections; discovery arithmetic/UI are unchanged. Factory probes use 500 ms total; ControlPanel preserves its shorter caller budget with a five-second cap. No production package was added.

**Executed evidence:** SDK 10.0.401/runtime 10.0.12, xUnit 2.9.3/VSTest adapter 3.1.4. Core's coalesced-extra-line regression failed before repair and passed afterward. Both actual management paths failed the unterminated-pong regression before repair (2/2 failures), then all management cases passed. The final transport filter passed 37/37; the complete project passed 67/67 (existing S9 30 plus new 37), zero skipped, 6.5 seconds test phase. The eight-project solution build, including WPF, passed. Existing MessagePack NU1902 and System.Drawing.Common NU1510 warnings remain deferred; Blame reported no hang/sequence file because tests completed.

```powershell
dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore --filter FullyQualifiedName~SocketProtocolTests --verbosity minimal --blame-hang-timeout 20s
dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore --verbosity minimal --blame-hang-timeout 30s
dotnet build src/PokemonRedRL.sln --no-restore --verbosity quiet
```

Every command completed within its external 120-second test / 240-second build limit. Controlled streams cover fragmented multibyte UTF-8, strict decoding, exact response limit/overflow, CRLF and coalesced suffix rejection. Loopback/manual-clock cases cover command byte limits/injection, pre-cancellation, EOF/reconnect, no resend, partial replies without deadline renewal, shared ownership admission, cancelled waiters, retry delays, shorter deadlines/five-second cap, disposal of owner/waiter, and both management paths' fragmented/incomplete/silent replies. The invalid-surrogate fixture is constructed inside Fact because xUnit2 theory serialization altered invalid UTF-16; production encoding was not weakened. An init-only configuration fixture compile error was corrected and the same filter rerun successfully.

**Not delivered/claimed:** Lua still discards timeout partial receive/send results; its actual callback harness/interpreter prerequisite is unresolved. Correlated v1 requests, explicit NotSent/Rejected/Accepted/Unknown outcomes, stale/late reply attribution, DTO/evidence validation and the production ROM proof are not implemented. Current pre-request buffered-byte/coalesced-frame rejection is not a correlation guarantee against an arbitrarily delayed old reply. No Lua/action/RAM semantic/live test was run, no game input/save/restore/training occurred, and no data or commit was created. Step 2 and T1/T2 remain unchecked; T3-T9, CAP-5's actual transitions, completion-stage selection and mandatory acceptance review remain open. Next continue producer transport and v1 outcomes within the approved boundary; further live work requires separate explicit permission.

## Lua Producer Checkpoint (2026-10-31)

The user's subsequent "продолжай" continued the approved transport-first slice. This supersedes the earlier managed-only checkpoint's unresolved Lua harness/interpreter/framing prerequisite, not its v1, evidence, semantic or live gates. No new command vocabulary, evidence fields, RAM definitions or action outcomes were introduced.

**Delivered:** the actual bridge polls nonblocking sockets once per frame instead of once per 60 frames. Input queue updates still run each frame with the existing 15-frame press duration; polling is not an action-settling guarantee. Numeric bounded receives retain partial bytes up to the 1,024-byte LF-inclusive command limit. One pending response is bounded to 65,536 bytes including LF; LuaSocket's absolute last-byte index controls continuation without duplicating prefixes. No further command is read while that response is pending. UTF-8/CRLF/coalesced suffix/overflow errors retire and clear the client. A partial disconnect BYE is flushed before closing. Already-enqueued input is not undone or duplicated after ACK loss.

**Timing boundary:** one five-second budget starts with the first observed command fragment and spans retained receive plus send, without renewal on progress. socket.gettime supplies observed wall time; detected backwards movement fails closed. This is not a monotonic-clock or paused-callback preemption guarantee. The managed caller's original deadline remains the host-side safety bound; an idle persistent connection has no producer exchange in flight. These timing/cadence changes have not been tested inside real mGBA.

**Offline evidence:** LuaBridgeTransportTests.lua loads the actual production script in an isolated environment with controlled socket/clock/emulator/callback/JSON stubs, no real bind/connection/emulator/RAM. The initial fragmented receive and partial send regressions both failed against the old script (UNKNOWN_COMMAND instead of pong; truncated po) and passed after repair. A backwards-clock regression also failed before repair and passed afterward. The final separate Lua suite passed 28/28. It covers partial UTF-8, strict invalid encodings, CRLF/extra lines, exact limits/overflow, RX/TX deadline sharing, nonblocking callbacks, pending-response serialization, lost ACK without re-enqueue, input queue completion, partial BYE, failure/reconnect cleanup and fresh budgets after completion.

The compatible runtime originally came from local programs/lua-5.4.7_Win64_bin.zip into TEMP, without installation, PATH changes, download or a production dependency. The ZIP SHA-256 is BC4E0763ADB7D80748C9CD4A8EEC478A7D2A6D666DB8D3D33CA2007948CFD8B5; lua.exe reports 5.4.7. Its complete runtime now resides in the verified project-local archive. Reproduce from the S10 worktree root without extracting over that archive:

```powershell
$luaTools = Join-Path (Get-Location).Path 'runs/s10-native/archive/lua'
if (-not (Test-Path "$luaTools/lua.exe")) { throw 'Preserved Lua runtime is missing; see tools/s10-native/README.md' }
& "$luaTools/lua.exe" src/PokemonRedRL.Vision.Tests/LuaBridgeTransportTests.lua src/mGBA-0.10.5-win64/scripts/mgba_socket.lua
```

Each case has a ten-million-Lua-instruction guard and each step is capped at 600 fake frames; the command completed below its 120-second external limit. This suite is not automatically run by dotnet test and is not native LuaSocket/mGBA ABI or game-semantic evidence. The existing managed command above was rerun: 67/67, zero skipped, 6.5-second test phase; the required eight-project solution build passed with existing NU1902/NU1510 warnings. The map includes the new harness. No actual emulator API, RAM sample, gameplay, save/restore, training or Git commit was performed.

**Remaining:** correlated v1/explicit action outcomes and delayed-reply attribution are the next transport work; exact evidence/proof/read eligibility, selected completion stage, actual transitions, coordinated authorized live smoke and required review remain open. Step 2 and T1/T2 remain unchecked; the plan stays Approved and registry In Progress. Passing the producer harness does not certify Accepted/Rejected/Unknown semantics or supply progress evidence to S22.

## V1 Action Checkpoint (2026-10-31)

The next "продолжай" continued step 2's approved action boundary. This checkpoint supersedes earlier notes that action v1 was unimplemented, not the remaining evidence/proof/read-map or live gates. The new [IButtonCommandClient](../../../../src/PokemonRedRL.Core/Interfaces/IButtonCommandClient.cs) is an opt-in button-only async interface; [ButtonCommandResult](../../../../src/PokemonRedRL.DAL/Models/ButtonCommandResult.cs) carries Outcome, nullable RequestId and a bounded diagnostic Error code. Program registers the scoped API, sharing the scoped SocketProtocol/connection owner. Legacy IEmulatorClient/void buttons and the obsolete learner are not silently migrated or treated as verified action consumers.

### Wire and Outcomes

Each frame is strict UTF-8 plus LF under the existing limits. Managed request creation/serialization, ownership wait, connect/retries, write/read and response validation share the original deadline. Validation finishes before releasing ownership; failures invalidate the owned connection. Each new operation generates a fresh 32-character lowercase hexadecimal request_id. Example request (the ID is illustrative):

```json
{"version":1,"request_id":"0123456789abcdef0123456789abcdef","kind":"action","payload":{"button":"ButtonA"}}
```

| Request / Failure | Response or Managed Result | Boundary |
|---|---|---|
| Supported v1 action, one of the eight existing Button names | Same request_id, version 1 and kind action; payload exactly {"outcome":"accepted"}. | Enqueue only, not key release, settled frame or progress. |
| Attributable request with unsupported version/kind/button or invalid fields | Correlated payload {"outcome":"rejected","error":"code"}; reply version is 1 and kind echoes the request. Codes are unsupported_version, unsupported_kind, unsupported_button or invalid_request. | Prepared before enqueue; no button is queued on rejection. No progress/evidence handler is implied by unsupported_kind. |
| Unattributable/malformed/duplicate/depth-invalid JSON | Producer retires the client without ACK or enqueue. | No fabricated correlation or trusted rejection. |
| Caller cancellation, invalid local enum, connect/admission failure before write could start | NotSent, with a nullable/known RequestId and bounded local error code. | No submission by this operation. |
| Write could start, then cancellation/deadline/EOF, malformed/mismatched ACK or legacy reply | Unknown; socket invalidated; no resend/downgrade. | Uncertainty is not rejection or proof that an action was undone. |
| Valid correlated rejection | Rejected, preserving its bounded alphanumeric/underscore error code. | A trustworthy pre-enqueue refusal, not a transport exception. |
| Existing ping/get_state/button/disconnect text | Existing pong/diagnostic JSON/OK/BYE replies remain. | Legacy raw ACKs are not accepted as correlated v1; get_state remains unverified. |

The C# parser requires exact fields/types and rejects duplicates, missing/extra/null metadata, wrong version/ID/kind, invalid payload outcomes and invalid error codes. Lua uses the bundled lunajson SAX/decode APIs for duplicate/depth checks and preserves null with a sentinel so unknown null-valued fields cannot disappear before validation. Nesting is capped at eight. A bounded ACK is encoded and checked before enqueue; an exception after possible enqueue closes without claiming Rejected. Input queue/15-frame duration and partial-send retention are unchanged. IDs correlate a response, not deduplicate independently submitted requests or guarantee exactly-once execution across reconnects; S11 still owns recovery/settling.

### Executed Checks

- The first managed action test was compile-RED for the absent API, then GREEN for correlated Accepted. The final action filter passed 33/33: correlated success/rejection, malformed/wrong/duplicate metadata, pre-/post-submission cancellation, total deadline, EOF, cancelled waiter preserving a legacy owner, fresh ID/reconnect and an old ACK unable to confirm a new request. Counted fake peers showed no automatic resend or legacy fallback.
- The initial two producer v1 cases were RED while the existing 28 framing cases passed. The final separate Lua suite passed 58/58, loading the actual script and actual bundled lunajson with socket/emulator/clock stubs and controlled encoder failures. New cases cover all eight buttons, pre-enqueue rejection, duplicate/null/depth/trailing-JSON failures, fragmented request/ACK, deadline during encode, after-enqueue exception and ACK loss without re-enqueue.
- Two local defects were repaired and the same slices rerun: InvalidDataException needed an explicit catch alternative because it is not derived from IOException; default lunajson null-to-nil behavior required a null sentinel for strict field presence. Neither fix weakened validation.
- The complete managed project passed 100/100, zero skipped, 6.6-second test phase (30 existing S9 + 37 framing + 33 action). The eight-project solution build and editor diagnostics passed. Existing NU1902/NU1510 and pre-existing nullable warnings remain deferred. No new framework/package or production dependency was introduced.

```powershell
dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore --filter FullyQualifiedName~SocketProtocolTests.Action --verbosity minimal --blame-hang-timeout 20s
dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore --verbosity minimal --blame-hang-timeout 30s
& "$luaTools/lua.exe" src/PokemonRedRL.Vision.Tests/LuaBridgeTransportTests.lua src/mGBA-0.10.5-win64/scripts/mgba_socket.lua
dotnet build src/PokemonRedRL.sln --no-restore --verbosity quiet
```

The preceding producer checkpoint defines the existing portable Lua archive, digest and TEMP setup for luaTools. Tests used external 120-second and build 240-second limits. Lua remains a separate explicit gate, not part of dotnet test. No actual emulator API, RAM sample, gameplay, save/restore, training, staging or commit occurred.

**Still open:** deterministic partial-write failure injection and direct source-wired Core-to-Lua integration have not been executed; current C# fake-peer and actual Lua/codec tests are complementary, not that combined proof. Native LuaSocket/mGBA ABI and coordinated live behavior also remain unverified. Therefore step 2/T1/T2 stay unchecked, plan Approved and registry In Progress. Evidence/proof/read eligibility, selected completion stage, all required actual transitions, T3-T9 and required review remain open; no new progress facts are eligible for S22. Continue the remaining transport verification before claiming T1/T2 complete; any live work needs separately explicit permission.

## Offline Write and Cross-Language Checkpoint (2026-10-31)

The next continue request authorized the remaining bounded offline transport verification, not live operations or the unapproved loaded-image proof draft. This checkpoint supersedes the preceding partial-write and source-wired integration gaps only. No file/project/package was added; the existing test files and SocketProtocol were extended.

### Deterministic Write Failures

Six ActionPartialWriteIsUnknownAndNeverResent cases first reproduced compile-RED for the absent injection seam, then passed after adding an internal writer constructor. The unchanged public constructor delegates to NetworkStream.WriteAsync; the possible-write marker, owner, original deadline and invalidation path are unchanged. The injected writer sends an exact prefix over a real loopback socket and fails before completing the operation. Cases cover zero bytes, one byte, 16 bytes, the entire command except LF, caller cancellation after a prefix and the original five-second deadline after a prefix. The receiver observes exactly that prefix then EOF, no complete frame; every result is Unknown with the appropriate diagnostic, one write invocation, no queued reconnect and an invalidated stream. Zero-byte failure after entering the writer is deliberately conservative, not proof of NotSent.

### Connected Source Verification

ActionCrossLanguageRoundTrip passed 13/13 with Category=LuaIntegration and an explicit POKEMONREDRL_TEST_LUA executable. Actual MGBAEmulatorClient/SocketProtocol/ConnectionManager exchange bytes over loopback; a test relay forwards the unmodified normal command to the one-shot --stdio mode of the existing Lua harness. That mode loads the actual production bridge and bundled lunajson, fragments command delivery at byte 17, exercises absolute partial-send offsets, advances 23 fake frames and reports exact reply bytes, closure, enqueue and key-call counts. The real C# parser validates the returned producer ACK. Socket/clock/emulator/callback APIs remain stubs; the relay is not a native LuaSocket TCP server or real mGBA.

All eight buttons returned Accepted with exactly one enqueue and two key calls. Controlled wire mutations produced correlated unsupported_version/unsupported_button/extra-null rejection without enqueue. A bad ID closed without enqueue and yielded Unknown; lost ACK closed after one enqueue and yielded Unknown without resend. Each case used one request and a fresh guarded Lua process; this does not add an exactly-once or multi-session lifecycle guarantee. The first ButtonDown case was RED for the absent stdio handshake, then GREEN after the mode was implemented. The final relay preserves normal raw commands rather than reserializing them; only intentional request-fault cases alter JSON.

The integration theory is explicitly skipped when POKEMONREDRL_TEST_LUA is absent. Such a run is not acceptance of this required gate; set the variable to the verified local Lua 5.4 runtime and require zero skips. The existing portable archive/TEMP setup is documented in the producer checkpoint. Child startup, I/O and cleanup have five-second guards; the Lua mode checks job/wire lengths, uses an instruction limit and bounded fake-frame work. No runtime is installed/downloaded or made a production dependency.

### Executed Checks and Remaining Gates

- Focused deterministic writes passed 6/6; connected source scenarios passed 13/13, zero skipped.
- Full configured managed project passed 119/119, zero skipped, 6.9-second reported duration: 30 S9 + 37 framing + 33 original action + six writes + 13 connected cases. Standalone actual-script/codec Lua remained 58/58. Required solution builds after both slices passed; editor diagnostics were clean. Existing NU1902/NU1510 warnings remain deferred.
- No production Lua change was needed in this slice. No actual emulator API, RAM sample, gameplay, save/restore, training, staging, commit, push or merge occurred.

```powershell
$env:POKEMONREDRL_TEST_LUA = "$luaTools/lua.exe"
dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore --filter FullyQualifiedName~ActionPartialWrite --verbosity minimal --blame-hang-timeout 20s
dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore --filter Category=LuaIntegration --verbosity minimal --blame-hang-timeout 20s
dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore --verbosity minimal --blame-hang-timeout 30s
& $env:POKEMONREDRL_TEST_LUA src/PokemonRedRL.Vision.Tests/LuaBridgeTransportTests.lua src/mGBA-0.10.5-win64/scripts/mgba_socket.lua
dotnet build src/PokemonRedRL.sln --no-restore --verbosity quiet
```

External command limits remain 120 seconds for tests/Lua and 240 seconds for build. Native LuaSocket/mGBA ABI and coordinated live smoke still require separately explicit permission. Step 2/T1/T2 remain unchecked because the approved progress/evidence contract and native/live gates are not complete; plan remains Approved and registry In Progress. Loaded-image proof and RAM association/read eligibility, selected completion stage, real badge/event/completion transitions, T3-T9 and required review remain open. Do not treat source-wired action compatibility as RAM semantic evidence, approve the proof draft implicitly, or hand unverified facts to S22.

## Isolated Live LuaSocket Ping Smoke (2026-12-27)

An isolated mGBA 0.10.5 working copy under `runs/s10-native/work/live-mgba-12983-20261227` loaded the copied ROM and the script configured for port 12983. The mGBA executable hash was `5A3C98C2984DD04BD0D7C9378CDFAE937AE0D73A196C880BB2EECF3B254AF247`, the copied ROM hash was `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B`, and the copied script hash was `D61F033EA3FA0DE68A2160E1C24D3B64256F8EDDC54377330418BBFA94C478DE`.

The Scripting log showed `Server started at 127.0.0.1:12983`, `Client connected` and `Received command:ping`. A single local TCP connection sent exactly `ping\n` and received exactly `pong`; no retry was made. Before cleanup, the only listener on ports 12345/12983 was `127.0.0.1:12983`, owned by this isolated mGBA process (PID 232848). No gameplay input, RAM/state read, reset, state-load or training command was issued. This verifies only the basic native LuaSocket request/reply path, not the C# transport, action outcomes, evidence schema, RAM eligibility, timing guarantees or semantic transitions.

The test-created mGBA window was closed through its UI; PID 232848 exited and neither port remained listening. The copied ROM retained the hash above. An isolated `native-sampler-input.sav` already existed before the ping (32,768 bytes; creation time 2026-12-27 10:38:10 UTC). Its last-write time advanced from 11:16:14.149 UTC before shutdown to 11:16:23 UTC after shutdown; the post-close SHA-256 is `B8C7BFEF57D85B9D8422C7652FCB8FB3BF410F22068C104918A0EC6CB64A1EF5`. It was preserved, not deleted. No pre-close content hash was available because mGBA held the file open, so unchanged save contents are not claimed. The original ROM was not targeted by the live command.

## Delegated Evidence Contract and Q2 Decision (2026-12-27)

The user explicitly asked that S10 continue to completion and delegated the remaining decisions. This freezes the evidence contract and resolves Q2's stage selection; it does not mark implementation, runtime eligibility or acceptance complete.

### Wire and Capture Contract

Use one correlated v1 `kind: "evidence"` request with payload `schema: "mgba.progress-evidence.v1"` and `read_map_id: "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"`. The producer returns one compact response; do not transfer the ROM in chunks or renew ADR-0006's single 5,000 ms total deadline.

A valid payload contains exactly:

- `schema`, `status: "valid"`, `producer_build_id`, 32-character lowercase-hex `source_id`, positive non-wrapping `generation` and `sequence`;
- `rom_size: 1048576`, actual active-image `rom_sha256: "5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B"`, and the exact `read_map_id`;
- `facts` with exactly `badges_mask` (unsigned byte), `hof_team_count` (unsigned byte), and Boolean `event_got_starter`, `event_got_pokedex`, `event_beat_champion_rival`, and `post_credits_return`.

The request ID must match exactly. Every object rejects missing, duplicate and unknown properties; values require exact JSON types and ranges. `unavailable` or `unsupported` carries an explicit bounded reason and no facts. Malformed data is a schema/transport failure; stale, duplicate and discontinuous observations are host-derived rejections, not success-shaped producer defaults. Do not include host time or frame metadata as a freshness substitute.

Native code must hash the actual active ROM bytes with Windows CNG SHA-256 and read the selected facts in one owner-thread callback. Bind that sample to a random per-core source ID and a generation advanced before observed lifecycle/source mutations; advance sequence for each emitted valid sample and fail closed at exhaustion. The host only admits the exact ROM, producer build and read-map catalog. Different/patched ROMs, unknown aliases/lifecycle, unavailable owner thread, active mutation, failed hashing, or mismatched identity produce Unsupported/Unavailable. Source/generation changes invalidate transition continuity but never establish a new logical playthrough. A first positive sample is an initial baseline, not newly earned progress.

### Selected Semantic Targets

Select `EVENT_GOT_STARTER` (`wEventFlags`, compiled index `0x22`, address `0xD74B`, bit 2/mask `0x04`) as S10's required story transition. Keep the other raw fields available only as candidates until each field's source, mapping and eligibility are independently verified. All eight `wObtainedBadges` bits remain distinct required before/after transitions.

Select **post-credits return** as the completion stage. The raw candidate is `wElite4Flags` at `0xD734`, bit 0/mask `0x01`, after the credits routine returns. Do not expose `is_complete` and do not claim durable main-save completion. The audited title/Init/New Game and save-load paths can clear or restore the byte; a pre-set/first sample is a baseline. CAP-5 still requires a real uninterrupted before/after completion-stage transition plus negative restore/interruption checks. S22 owns first-baseline and exactly-once accounting.

No runtime probe, actual game transition, production schema handler or native lifecycle integration is claimed by this decision. See [ADR-0006](../../adr/ADR-0006-bounded-emulator-evidence-protocol.md#delegated-evidence-contract-decision-2026-12-27) and [ADR-0007](../../adr/ADR-0007-native-environment-sampler.md#delegated-capture-contract-decision-2026-12-27).

## Dependencies and Handoffs

- S1 is Done. S9/Vision.Tests is available from the approved interim I1 integration; S10 starts at E3 checkpoint `b41a34c`, not the dirty S12 worktree. Follow-on runtime/UI IDs are tracked in WORK_ITEMS; they do not block S10 or change its identity.
- S22 consumes supported evidence and owns event selection, reward accounting and compatibility versions. S11 consumes the button/observation timing contract, not RAM policy features; review its currently six-action mapping for full-game needs without expanding S10 into learner design.
- ADR-0006 protocol/schema changes must be coordinated; no datastore migration or package addition is assumed. The legacy learner is neither the new target nor the oracle for evidence validity. Do not silently route old clients through an incompatible response.
- Original transport, structure correction and subsequent native-sampler/prototype approvals are recorded above. The evidence schema/read-map and completion-stage selection are now decided; implementation, runtime eligibility, actual transitions and Q4's isolated live boundary remain open gates. Story execution status remains owned by WORK_ITEMS. S23/S24 consume the resulting contract but are not core learner prerequisites.

## Open Questions and Blocking Inputs

| ID | Decision/Input Needed | Gate |
|---|---|---|
| Q1 | ADR-0007's isolated prototype is approved on source c65e8a3d4666b0ea68a01578232452f31b185332; the delegated compact wire/read-map contract is recorded above. Implement and verify automatic mutation/observation coverage, owner-thread native/Lua/bridge integration, actual active-image proof and fail-closed source continuity. Guest Init/save autoload remain distinct from emulator reset; external generations do not alone identify a logical playthrough. | Before semantic RAM acceptance; single-threaded test instrumentation is not concurrent production ownership or exhaustive restore/patch/guest coverage. |
| Q2 | Resolved by the delegated decision: S10's completion stage is post-credits return, with `wElite4Flags` 0xD734 bit 0/mask 0x01 only as a raw candidate. Durable main-save completion is explicitly not claimed. Source audits show title/Init/New Game can clear and save autoload can restore it; alias/external-restore/lifetime attribution and actual uninterrupted before/after/negative transitions remain open. | Design selected; CAP-5 remains blocked until actual runtime transitions establish eligibility and reject restore/interruption counterexamples. |
| Q3 | Resolved boundary in ADR-0006: total deadline/byte bounds, correlated v1, separate progress DTO/interface and four action outcomes. The evidence schema, pinned read-map, selected story event and completion stage are now selected; implementation/identity and semantic proof remain open under Q1/Q2. | Accepted architecture and contract decision; no production or semantic-proof claim. |
| Q4 | Live access and bounded S10 checks are authorized by the 2026-10-31 correction. The 2026-12-27 isolated mGBA run verified one `ping\n`/`pong` exchange on 127.0.0.1:12983; a later isolated action-smoke instance reached its ROM picker but the computer-use service returned Windows error 233 for both mGBA windows. No ROM was loaded and no command/input was sent in that attempt. Retry only through computer-use UI; preserve the open instance and all working-copy data. | Basic native listener exchange passed; C# client, correlated live action, proof/read eligibility, mutation/lifecycle coverage and actual transitions remain open. |

## Risks and Edge Cases

| Risk | Mitigation |
|---|---|
| A button executes but its reply is lost. | Unknown outcome, no blind resend; S11 must handle observation recovery without duplicating input. |
| Partial responses evade per-read timeouts or pollute a later reply. | Whole-operation deadline, byte bound, one owner/in-flight command and approved connection invalidation rules. |
| Valid JSON contains wrong or stale game facts. | Separate parsing from semantic eligibility; pin ROM/read-map and validate actual transitions. |
| Endgame/badge transition evidence is unavailable. | Keep the required gate unmet; obtain approved checkpoints or seek explicit course correction, never relabel fixtures as live proof. |
| Presence/schema changes break old DTO consumers. | Audit affected callers and fail explicitly on unsupported versions; no compatibility requirement to preserve false progress. |

## Native Progress-Evidence Bridge Checkpoint (2026-12-27)

This checkpoint implements the selected evidence contract across the managed client, Lua bridge and a reproducible patch against the pinned mGBA source. It advances the approved implementation slice but does not establish live eligibility or close S10.

### Delivered and verified

- The canonical [native-core patch](../../../../tools/s10-native/reference/native-core-prototype/progress-evidence.patch) adds a bounded native capture API and JSON adapter. On the emulation owner thread it copies/hashes the active 1 MiB ROM with Windows CNG SHA-256, reads the fixed Pokémon Red map, and emits raw candidate facts with per-core source ID, generation and sequence. Core lifecycle, image and covered mutation paths invalidate attribution; owner-thread refusal, unsupported identity, active mutation and counter exhaustion fail closed.
- The production [Lua bridge](../../../../src/mGBA-0.10.5-win64/scripts/mgba_socket.lua) exposes correlated evidence requests, validates the bounded response shape/status and spends only the remaining original operation budget. It retains the native JSON payload as text so Lua floating-point numbers cannot round-trip 64-bit generation/sequence values. Missing native API responds `unsupported_build`, never fabricated valid facts.
- The managed strict evidence contract/client and the .NET-to-actual-Lua-script `--stdio` round-trip are covered by the test project. With `POKEMONREDRL_TEST_LUA` set to the retained local Lua 5.4.7 executable, the configured managed project passed **126/126, zero skipped**; the standalone Lua bridge suite passed **70/70**.
- The [native replay transcript](../../../../runs/s10-native/native-evidence-bridge-green-20261227.txt) records **146 unified checks + 11 CNG fixtures**, **12 lifetime checks + 11 CNG fixtures**, and a scripting-enabled mGBA core build. The transcript SHA-256 is `5BFC16F47F9F73B674E8EC0AC0F1C37AA074016DB4D0E254F59FA419AD8C4F58`. The eight-project solution build also passed with existing NU1902 MessagePack and NU1510 System.Drawing.Common warnings.

Reproduce the managed/Lua checks from the S10 worktree root:

```powershell
$env:POKEMONREDRL_TEST_LUA = Join-Path (Get-Location).Path 'runs/s10-native/archive/lua/lua.exe'
dotnet test src/PokemonRedRL.Vision.Tests/PokemonRedRL.Vision.Tests.csproj --no-restore --verbosity minimal
& $env:POKEMONREDRL_TEST_LUA src/PokemonRedRL.Vision.Tests/LuaBridgeTransportTests.lua src/mGBA-0.10.5-win64/scripts/mgba_socket.lua
dotnet build src/PokemonRedRL.sln --no-restore --verbosity quiet
```

### Findings requiring follow-up

- The successful native build used `ENABLE_SCRIPTING=ON` with `USE_LUA=OFF` and both GB/GBA cores enabled. It compiles the adapter but does **not** prove that a real Lua runtime can call it. The GBA-disabled profile failed in upstream `luminanceCb` configuration code, so the working build profile enables both cores; no unrelated upstream fix was made.
- An owner-thread probe exposed a deadlock when treating mGBA's Windows `MutexLock`/`MutexUnlock` wrapper results as success codes. Those wrappers return `GetLastError()` after critical-section operations, not a reliable boolean; the code now treats them as void operations and the owner/off-owner checks pass.
- The installed mGBA binary predates this native method. The bridge explicitly returns `unsupported_build`; a patched frontend/Lua-enabled runtime and managed-client live round-trip have not been tested.
- Direct `SM83Core` field and internal `GB` WRAM mutations remain known observer-bypass risks, alongside unverified mutation/device paths and concurrent publication. Confirm fail-closed behavior or explicitly narrow supported execution before admitting evidence.
- No real `EVENT_GOT_STARTER`, badge or post-credits transition was observed. Those semantic gates, the isolated live T9 checks, and required review remain open. No gameplay, save/restore, training, Redis, commit or merge occurred.

## Lua-Enabled Frontend Adapter Probe (2026-12-27)

An isolated Windows headless frontend was built from the existing patched source with the pinned Docker image `sha256:9f81265f4ce30c8e09e3cdf73fab19715bc60990e584e92a834510e7ad166fe4`, GCC 13-posix, `ENABLE_SCRIPTING=ON`, `USE_LUA=5.4`, GB/GBA enabled, static Lua 5.4.7 and static epoxy. `PKG_CONFIG_LIBDIR=/opt/win64/lib/pkgconfig` and `-DEPOXY_STATIC_LIB` were necessary for Windows epoxy; no upstream source was changed. A `LIBMGBA_ONLY` build silently disabled dependencies and is not Lua evidence. The successful executable SHA-256 is `3B91B95275FFE299ECF8319A6AF80EF57540AFAFCBEA49EF0D5EE247CFD6A322`; its retained CMake cache SHA-256 is `0457C850F28746B20629F170EC9D05BE1418B86BACF3CCAC7C8752DA80060169`. Lua archive SHA-256 is `8787DF0853F18544EB14B7D2320DF70014B020D70265A9EDA28B573CB5132BCA`; epoxy archive SHA-256 is `9A28E9C87642541D06D86521B3A5F3417F787915CEB93B80D3B5F001EB40232D`. A subsequent strict native replay compared the patched source and passed the existing unified and lifetime regressions.

The real Lua engine invoked `emu:progressEvidence` on an isolated working-copy ROM. An invalid map returned `unsupported_read_map`; the selected map returned `lifecycle_unverified`, not valid facts. The headless frontend does not establish the `mCoreThread` ownership required by this prototype. The probe deliberately raises a success-marker error after both assertions, so frontend exit 1 is expected; a three-second process guard handles hangs. The [retained probe and transcript](../../../../runs/s10-native/work/lua-adapter-probe-3bcb5717ddc14c10bed006c2516ba1ea) have SHA-256 `49533599170908B5EDAFC539F55E119B0047A7CD68B2B636541532B2EB131CC1` and `5BFF0202DB61C13C62991B5C069E690905D3BD697854F7125923856657017A58`, respectively. The ROM copy was checked against the selected image hash; config and working directory were isolated. No original save or existing emulator session was used.

This proves Lua-to-native dispatch and these two refusal paths only. It does not exercise the production LuaSocket bridge, managed-client exchange, owner-thread valid capture, comprehensive lifecycle coverage or game transitions. The configured managed suite passed 126/126 with no skips and the solution build passed with existing warnings. S10 remains In Progress; a suitable owned-thread frontend and full correlated exchange are still required before semantic evidence.

## Owner-Thread Lua Capture Probe (2026-12-27)

An isolated experimental C harness started the patched `mCoreThread`, paused it and ran the real Lua engine and native adapter on the owner thread. Two consecutive `valid` payloads reported the selected ROM hash and read-map, one source and generation, and sequences 1 then 2. A host-side JSON check independently checked those identities and sequence values. This used an isolated ROM copy, not a restored game or a verified transition.

The harness was linked both to the image's static Lua archive and to the retained Lua 5.4.7 DLL through a generated import library. The shared-DLL run, source and transcript are retained under [owner-lua-dynamic-de53d823bc164387a738868057a44c0d](../../../../runs/s10-native/work/owner-lua-dynamic-de53d823bc164387a738868057a44c0d). SHA-256: executable `DF04262D0C7AAD71590154DA468A30D772F596D439549EB6C2FB88D22FD4EE2C`, transcript `5D04EFAFC83B7F4D043F77584B1192EFAC185D1E54E37B40466DAE250803612C`, C harness `F5DADE55CA322F37E3C041540E60FC19EB509B5AA029C14422D90216C395E45D`, Lua probe `8F476A3C62070375BA6318A18FF0BD2725824FA3CA19A49605472A676C9A7BA7`, build script `F746F47E7AED1FDCD913E1707E3AB54BDC70E9416480B573306D1047AB2D8D43` and Lua DLL `9C4F664672729AFAD22ACB83EADDE200F4B1AA1EA8E28AF9781978E43FEFBCB3`. The retained build script assumes the preceding frontend build and scratch-source mount; it is not a standalone launcher. A first harness build crashed with incomplete frontend compilation defines; matching the frontend definitions fixed the probe. No upstream or production source was changed.

This is a controlled owner-thread capture, not a supported frontend, LuaSocket bridge/managed-client round trip, complete mutation or concurrency proof, or semantic eligibility. Those gates and the required review remain open.

## Managed-to-Native Bridge Probe (2026-12-27)

An isolated experimental Windows frontend combined the patched core, real `mCoreThread`, shared Lua 5.4.7, the existing LuaSocket bridge and the actual `MGBAProgressEvidenceClient`. On an OS-selected loopback port, the launcher confirmed the listener belonged to the owned fixture process before the client connected. Two correlated requests returned `Available`, first `Initial` sequence 1, then `Continuous` sequence 2. The working ROM copy matched the pinned SHA-256. The fixture used its own config directory, terminated normally within its seven-second runtime and ten-second process guard, and did not use an original save, existing emulator session, learner or Redis.

The [retained run](../../../../runs/s10-native/work/bridge-managed-8b48faeca593415c814465cfc2977bfa) includes the copied bridge and dependencies, fixture and driver sources, launcher and output. SHA-256: transcript `420BD67E5D1ED2160F7783EE1CB38984E47D4979BDF31F51B457FB360FB988A8`, fixture executable `1C24EE2C033C325891EBDCDC11815757D9E7F16966924CBAA9B3038F627A49FE`, fixture C source `F937811B914784312C794A7D34218FFB7C6E4B8651D9595C010B70E9632C7D5B`, bridge script `4EA66E5B43E1A2A62A567434DAC4D7353082038103ADCFCC370B8E08D24F0FBA`, managed driver source `D7DE6ADF14D23F11CDD41B36EAA177DB8190C0E7750B170FD00F3FE8C62DEF3D`, and launcher `6BFE5BED194D100404FCF04BAC7B8EA849E5D2506483EDA0A272FD0A8BD24CB8`. The launcher and build inputs assume the current worktree/build layout; this is experimental local evidence, not a distributable frontend or standalone regression suite.

This demonstrates one end-to-end available-response path, not complete lifecycle, deadline, mutation/concurrency, transition or semantic eligibility. In particular, receiving a valid raw candidate must not be interpreted as a verified achievement. The S10 CAP/T1-T9 gates and required review remain open.

## Native Reentrant Capture Publication Guard (2026-12-28)

The baseline native regression exposed a fail-open publication race: a bus-read callback could reentrantly mutate RAM after the candidate generation was recorded, yet capture could still return `Available`. The canonical pinned-source patch now rechecks sticky unsupported state, active mutation depth, and candidate-versus-current generation after sampling and before publishing; unsupported state preserves its reason, while a mutation or generation mismatch returns `Unavailable/capture_busy` without consuming sequence.

The pinned native replay passed: 156 unified checks plus 11 CNG fixtures, 12 core/image lifetime checks plus 11 fixtures, including `nested observed RAM mutation refuses capture without consuming sequence`. The full solution build succeeded with zero errors; the Lua-enabled managed suite passed 137/137 with no skips, and the standalone Lua bridge suite passed 70/70. Existing NU1902 MessagePack and NU1510 System.Drawing.Common warnings remain. These are offline fixture and contract results, not production lifecycle eligibility or game-transition evidence; S10 remains In Progress and T5/T6/T9 plus required review remain open.

The native runner now enforces that the embedded producer ID matches the pinned source revision and that both reviewed CMake profiles are used. Each successful run preserves its source archive, all canonical inputs, launcher/build script, both CMake caches, and exact tested outputs under `runs/s10-native/work/native-core-prototype/provenance/`. The current [manifest](../../../../runs/s10-native/work/native-core-prototype/provenance/20261227T220533021Z-75b446cb/manifest.json) has SHA-256 `D998A68FDCAA8A347B81BA3E04099E423E91667D3B506DD2323D12A45DC66CF1`; independent checks matched the archive, all 22 canonical/preserved inputs, both caches, launcher/build script, and three copied artifacts. The unified executable is `559368D3A923815B61A182CE0CE45FC788D9CD64186A3AC05400D89F5D3246CE`, lifetime executable `18F1042B67AB07DF4BAA216C1B6EF6FC36807C57518225B53504D75BA0C51FC7`, and scripting core library `9153EB57AB7D913B567673F0200CF680E0682319304BA0B73D0B3F82442506B8`. The manifest explicitly records `not-trusted-for-runtime`: its protocol build ID remains self-reported and does not authenticate a live peer. Native source/build identity is more reproducible, but runtime binary attestation and complete eligibility are still open.

## Pinned Lua-Enabled Frontend Build Gate (2026-12-28)

The existing pinned offline Windows cross-build cannot produce the actual Lua-enabled mGBA frontend. Its reusable runner deliberately configures `BUILD_QT=OFF`, `BUILD_SDL=OFF`, and `USE_LUA=OFF`, and builds native regression executables plus a static scripting core. A no-pull/no-network configure probe using the same pinned image with `BUILD_SDL=ON`, `ENABLE_SCRIPTING=ON`, and `USE_LUA=5.4` stopped at CMake's `Windows requires epoxy module` error; package queries found no Qt6, SDL2/3, or Lua development packages in the image. Host/cache inventory found Lua 5.4.7 executable, headers, source, and DLL, but no `.lib`, `.a`, or `.dll.a` linker artifact; no Qt6, SDL2/3, or epoxy development artifacts were found in the inspected locations. The older `src/mGBA-0.10.5-win64/mGBA.exe` is not the pinned patched frontend. No dependency was installed or fetched. Consequently there is no eligible integrated executable hash to pin, and a local OS PID/hash/listener verifier cannot yet bind evidence to a trusted runtime. The narrow prerequisite is a pinned offline Windows frontend toolchain containing the required development dependencies, followed by a retained/reproducible Lua-enabled frontend build; lifecycle eligibility remains fail-closed and T4/T5/T6/T9 remain open.

## Lua-Enabled Frontend Build and Host Trust Audit (2026-12-28)

The missing frontend-toolchain prerequisite is now resolved locally. A Windows x64 `mgba-sdl.exe` with SDL2 2.32.10, Lua 5.4.9, scripting enabled, and libepoxy 1.5.10 was built from pinned mGBA revision `c65e8a3d4666b0ea68a01578232452f31b185332` and the retained S10 patches. The container image was pinned by digest and ran without network access; downloaded dependencies were checked against published SHA-256 values. The initial bounded build invocation timed out after partial compilation; the retained incremental resume completed the remaining 63/63 Ninja steps. The [frontend provenance manifest](../../../../runs/s10-native/work/frontend-toolchain-20261228-bf193735db2c48888eb406aea2af3ab2/provenance/frontend-build-manifest.json) records inputs, toolchain, profile, logs, and output hashes. It records executable SHA-256 `55846721bfdf931236b2fbff3d82b2129f0db4c50725d4b4e217a4673ca342c7` and producer ID `mgba-s10-evidence-v1+c65e8a3d4666b0ea68a01578232452f31b185332`. The emulator runtime was not launched; the later `--version` CLI smoke exited before SDL initialization, and the manifest correctly labels runtime admission `not-trusted-for-runtime`.

The host-side audit found no existing authority that can bind this executable to the evidence connection and runtime session. `AgentProcessManager` launches and records the .NET Agent process, not mGBA; `AgentSlot.EmulatorProcessId` is persisted metadata, while window enumeration supplies a selected window PID/name without executable-hash or listener-owner verification. The public `MGBAProgressEvidenceClient` also has no trusted build ID and rejects otherwise-valid samples as `unsupported_build`. The external Lua bridge script's loaded identity is not bound to the executable or session, so the embedded producer ID and unsigned manifest cannot authenticate a live peer. Adding only PID/hash lookup would therefore leave a spoofable producer/script path. Keep T4 eligibility fail-closed; do not add partial attestation.

The precise prerequisite is an approved host-owned runtime binding that launches/owns the pinned frontend with a canonical hash-pinned bridge script, obtains process identity from the OS, associates the exact accepted TCP connection/listener with that process, and passes a per-runtime session binding into Core that expires on restart or process replacement. Focused negative tests must cover PID, executable/script hash, connection owner, spoofed peer, and restart. This host/session architecture is distinct from the existing S10 transport contract and must be planned/approved before implementation. T4, T5, T6, T9, and required `/bmad-review` remain open; no transition evidence or runtime eligibility is claimed.

## Frontend Provenance and Lua Bootstrap Smoke (2026-12-28)

An independent read-only hash pass matched all 20 manifest references for build inputs, outputs, profiles, and logs; the executable contains the pinned producer ID. Running the executable with `--version` exited 0 with no captured output. This exits before SDL initialization and verifies only the executable's command-line path, not emulator or protocol behavior.

Source inspection found that this SDL profile compiles scripting/Lua (`ENABLE_SCRIPTING=ON`, `USE_LUA=5.4`) but disables debuggers and Python. `platform/sdl/main.c` creates an empty legacy script bridge and gates its only SDL engine-install call behind `ENABLE_DEBUGGERS`; the new Lua engine is registered through `mScriptContextRegisterEngines`, which this SDL path does not call. No ROM was loaded, Lua script started, socket listener opened, or native evidence request exercised. Thus the built frontend does not yet provide a verified Lua bridge bootstrap for the focused integration smoke. The next safe step is an approved minimal SDL Lua-context/script-loading integration with a canonical script identity, followed by a bounded no-input smoke on isolated working-copy assets; the separate process/session trust binding remains required. No S10 gate is closed by the hash or CLI smoke.

## SDL Debugger and Qt Script-Host Check (2026-12-28)

Enabling the pinned SDL build's debugger option would not provide Lua bridge loading. Its guarded `CLIDebuggerScriptEngineInstall` registers the CLI debugger script engine, which accepts only `.mrc` files and dispatches their lines as debugger commands; the SDL entry point never registers `mSCRIPT_ENGINE_LUA` or creates a Lua `mScriptContext`.

The existing Qt frontend does register engines through `mScriptContextRegisterEngines` and its `ScriptingController` can load a script path through the active engine. However, its autorun settings retain only filename and active state, and `loadFile` opens that path without content-hash verification. Qt therefore offers a supported Lua execution route but does not establish the exact bridge-script identity needed for trust.

A no-network configure probe in the pinned `mgba/windows:w64` image requested `BUILD_QT=ON`, `BUILD_SDL=OFF`, scripting enabled, and Lua 5.4. CMake could not find either `Qt6Config.cmake` or `Qt5Config.cmake` and warned `Cannot find Qt modules`; `BUILD_QT=ON` remained only a cache value, with no `mgba-qt` target generated. The bounded `cmake --build ... --target mgba-qt` attempt failed with `ninja: error: unknown target 'mgba-qt', did you mean 'mgba'?`. The verified dependency bundle contains SDL2, epoxy, Lua, Meson, and Ninja, but no Qt development SDK. The failed probe cache is retained at `../../runs/s10-native/work/frontend-toolchain-20261228-bf193735db2c48888eb406aea2af3ab2/build/mgba-qt-probe-20261228/CMakeCache.txt`; the successful SDL build/profile were not changed, and no dependency was downloaded or installed.

Next safe prerequisite: obtain an approved, pinned Qt6 Windows cross-development SDK (or an approved SDL Lua-context/script-bootstrap design), and add a host-enforced canonical script hash before relying on the Qt manager. Only then run the no-ROM/read-only bridge smoke in an isolated runtime after verifying process/config/port ownership. T4-T6/T9 and runtime admission remain open.

## Historical Verification Checklist (Original Full CAP/T Scope)

The unchecked items below record the original full runtime/semantic gate. The 2026-12-28 course correction above supersedes them as blockers for the current S10 closure; they remain deferred prerequisites for any later runtime evidence use.

- [x] Detailed plan and transport/evidence boundary architecture approved on 2026-10-30; ADR-0006 Accepted. This is not test-execution evidence.
- [x] Risk-based Verification strategy recorded on 2026-10-30 under the user's autonomous-decision delegation after presentation; T1-T9 are planned, not executed.
- [x] Revised runtime/native sampler prototype slice explicitly approved on 2026-10-31 with ADR-0007; the delegated 2026-12-27 evidence schema/read-map and completion-stage decisions are recorded above.
- [x] Implement the strict managed evidence contract and bounded native/Lua producer path; exercise native capture through the patched-core harness and cross-language protocol offline.
- [ ] Original-scope runtime qualification: verify complete native lifecycle and active-ROM/RAM association through an eligible runtime. Deferred; no eligible capture is claimed.
- [ ] Original-scope T1-T8 semantic acceptance: independently observe required badge/story/completion transitions. Deferred; offline contracts are accepted only under the revised scope.
- [ ] Original-scope T9 live success/action matrix. Deferred; the recorded read-only exchange is intentionally unsupported and is not an action/transition pass.
- [x] The solution build, configured managed project (126/126, zero skipped), standalone Lua suite (70/70), and retained native replay (146 unified; 12 lifetime, each with 11 CNG fixtures) pass on their documented profiles.
- [x] Current managed run: PowerShell set `POKEMONREDRL_TEST_LUA` to the installed Lua 5.4.7 executable at `C:\Lua\lua.exe`; `dotnet test src\PokemonRedRL.Vision.Tests\PokemonRedRL.Vision.Tests.csproj --no-restore --verbosity minimal` passed 137/137 with zero skipped, including actual Lua snake_case state fields and invalid-response rejection. The run also exercised `BadgeMaskDecoderMapsAllByteValuesToPinnedRedIdentities` over all 256 masks; this is partial T5 decoder coverage only, and the eight independently attributed real badge transitions remain unverified. Lua integration used the stdio/loopback fixture; no mGBA, native probe, or emulator UI attempt ran in this checkpoint.
- [x] Current solution build (2026-12-27): `dotnet build src\PokemonRedRL.sln --no-restore --verbosity minimal` succeeded with zero errors; existing NU1902 MessagePack and NU1510 System.Drawing.Common warnings remain.
- [x] Resource lifetimes, connection disposal and actor/environment separation reviewed for the S10 diff: the scoped `IProgressEvidenceClient` is not consumed by `ExplorationAgent`, and `ConnectionManager` owns and disposes socket resources. The legacy `GameState.Badges` actor input predates this diff; this review does not establish the S11 visual-history RAM-invariance gate.
- [x] Codebase map and relevant technical/contract documentation reflect the delivered offline slice and its limits.
- [x] Required course-corrected bmad-review completed before archive/commit/merge; result is Pass with Notes below.
- [x] Primary-worktree snapshot inventory (2026-12-27; filenames and metadata only): `src\data\roms\pokemon_red.ss1` (12,736 bytes; user-reported before-TV state), `pokemon_red.ss2` (16,394 bytes; not characterized), `pokemon_red.ss3` (15,142 bytes; user-reported after obtaining Squirtle), and `pokemon_red.ss4` (23,366 bytes; user-reported after all eight badges). During metadata inventory, no state contents were read or loaded and no ROM was opened; subsequently, copies were made only in the isolated runtime listed below, leaving primary files untouched. These filenames and metadata alone establish artifact presence, not endpoint contents; subsequent visual observations are recorded below. T5 remains open: endpoint snapshots do not establish eight independently attributed badge transitions.
- [x] Isolated UI handoff prepared under `runs\s10-native\work\primary-snapshots-ui-20261227-2318\`: `mGBA.exe`, copied I1 `pokemon_red.gb`, and copies of primary `pokemon_red.ss1` through `.ss4` are colocated under `rom\`. The runtime has its own zero-byte `portable.ini`, fresh `config.ini` and `qt.ini`; the local config disables autoload/autosave and directs save/state paths and the file picker to the isolated `rom\` directory. Dirty I1 `config.ini`/`qt.ini`, primary configs, primary ROM/states/saves, and the 20-instance `launch_agents.bat` were not used or changed during preparation. No launch or probe occurred during preparation; the later UI attempt is recorded below and establishes no endpoint contents or T4/T5/T9 pass.
- **Historical UI attempt, blocked (2026-12-27):** the isolated copy opened a native file picker and Computer Use timed out. The later T5 scratch attempt also stopped before ROM load pending foreground-permission; neither is a current acceptance gate under the course correction.
- **Historical user-operated UI continuation (2026-12-27):** the copied ROM was selected, but attempts to select a State were interrupted. Later read-only observations are recorded below; they are endpoints, not transition evidence.
- [x] Coordinator-operated CUA state-load observations (2026-12-27; reported by coordinator): in the isolated mGBA runtime, the read-only Memory viewer at CPU/System Bus address `0xD356` showed State 1=`0x00` (early bedroom scene), State 2=`0x01` (outside a building), State 3=`0x01` (Oak's lab), and State 4=`0xFF` (Trainer Card showed all eight badge icons). The pinned `pret/pokered` source commit `171e2c204f9c1ff8e577ca387a4bbb009e130843` defines `wObtainedBadges:: flag_array NUM_BADGES` in `ram/wram.asm:1767`, `Main Data`/`WRAM0`; `constants/ram_constants.asm:54-64` maps bit 0 to Boulder and bits 0-7 to the eight distinct badges, so `0xFF` means all eight badge bits are set. State 2 and State 3 both read `0x01`; these endpoint bytes do not establish a badge transition. User-provided labels for State 1 (before the TV), State 3 (after obtaining Squirtle), and State 4 (after all eight badges) are provenance claims, not independently verified lineage or event timing. This earlier badge-only observation captured no starter-event value or transition; the later read-only candidate-byte endpoint values are recorded below. Uninterrupted transitions or lifecycle evidence remain unverified; T5's eight separate badge transitions remain unproven and T4-T7/T9 remain open. No files were written in the primary worktree, and `mgba_socket.lua` was not run.
- [x] Coordinator-reported isolated active-ROM identity evidence (2026-12-27): mGBA ROM Info showed “Pokemon - Red Version (USA, Europe) (SGB Enhanced),” internal title `POKEMON RED`, size 1,048,576 bytes and CRC32 `9f7fdd53`. The SHA-1 reported for the loaded isolated ROM path and its primary copy was `EA9BCAE617FDF159B045185467AE58B2E4A48B9A`, matching `pokered.gbc` in the pinned `pret/pokered` commit `171e2c204f9c1ff8e577ca387a4bbb009e130843` [`roms.sha1`](https://github.com/pret/pokered/blob/171e2c204f9c1ff8e577ca387a4bbb009e130843/roms.sha1). This strengthens only the ROM-identity evidence for the isolated runtime. It does not establish that the approved evidence producer/build lifecycle attributed the `0xD356` sample to this active image, nor source-generation continuity or complete RAM-read eligibility; T4 remains open. No primary ROM file was modified.
- [x] Existing observation workflow review (read-only): `src\mGBA-0.10.5-win64\scripts\pokemon.lua` creates a `Party` console buffer and displays party species/HP from reads; it contains no game-memory writes, but it does not inspect badges or `EVENT_GOT_STARTER`. The built-in Trainer Card is the direct visual badge view. `mgba_socket.lua`'s legacy `get_state` reads raw badge byte `0xD356`, while the same script also exposes button enqueue and routes evidence requests to `emu.progressEvidence`; it is not a safe read-only/eligible substitute. Lowest-risk follow-up, after the user signals readiness, is passive Trainer Card/party-screen observation; `pokemon.lua` may help identify party species, but cannot prove the starter-event contract. No script was loaded and no new instrumentation or native probe was used.
- [x] Pinned event-source semantics and isolated endpoint reads (2026-12-27; read-only CUA): the retained `event-constants.sym` and `pokered-ram.sym/.map` outputs corroborate the existing [Reproducible RAM-Only Symbol Evidence](#reproducible-ram-only-symbol-evidence) section; no build was rerun. They place `wEventFlags` at `0xD747` and `wElite4Flags` at `0xD734`, with `NUM_EVENTS=0x0A00`; the pinned `flag_array` macro therefore allocates 320 bytes (`0xD747..0xD886`), not 320 bits/40 bytes. The pinned `SetEvent` macro derives byte `index / 8` and bit `index % 8`: `EVENT_GOT_STARTER=0x22` maps to `0xD74B` bit 2/mask `0x04`, and `EVENT_BEAT_CHAMPION_RIVAL=0x0901` maps to `0xD867` bit 1/mask `0x02`. Source sets the starter marker after the rival-received-mon text; the champion marker is set only after a win and is reset with the `0x08E0..0x0907` Indigo Plateau event range before `SaveGameData`. `wElite4Flags` bit 0/mask `0x01` is set after `HallOfFamePC` returns, before the later reset/save calls; it remains only the approved post-credits-return candidate, not proof of durable save completion. `EVENT_HALL_OF_FAME_DEX_RATING` is index `0x03`, set during Hall of Fame stats and consumed/reset by `CheckAndResetEventA`; it is ancillary/transient, not a completion marker, and the pinned event constants define no `EVENT_CREDITS`.

  A fresh Memory Viewer opened from the active loaded-ROM window was used for endpoint-only reads of the isolated copied slots; the pre-existing second Memory Viewer was not used because its owner was not verifiable. The visible scenes were State 1 (bedroom), State 3 (Oak's Lab), and State 4 (Trainer Card with all eight badges). Raw byte reads were State 1: `0xD734=0x00`, `0xD74B=0x00`, `0xD867=0x00`; State 3: `0xD734=0x01`, `0xD74B=0x00`, `0xD867=0x00`; State 4: `0xD734=0x07`, `0xD74B=0x01`, `0xD867=0x00`. Thus the candidate `wElite4Flags` bit 0 is present in States 3 and 4, the starter event mask `0x04` is absent from the State 1/3/4 bytes, and the champion event mask `0x02` is absent from those three. The observed slot numbers and scenes are recorded above; user-reported progression descriptions ("before the TV," "after obtaining Squirtle," and "after all eight badges") and save-state lineage remain unverified. These snapshots do not establish event transitions, chronology, lifecycle, or candidate eligibility. In particular, the State 3 byte does not validate the post-credits interpretation of `wElite4Flags`; T5 and the independent lifecycle/eligibility gates remain open. Only the isolated copied snapshots were loaded; no gameplay input/transition or save-state write, script, probe, test, or build occurred, and no original ROM or save-state was modified.
- [x] Coordinator-reported State 2 endpoint read (2026-12-28): the isolated copied slot showed the outside-building scene; the active Memory Viewer opened from the loaded-ROM window reported `0xD734=0x00`, `0xD74B=0x8F`, and `0xD867=0x00`. Together with the previously recorded State 2 badge byte `0xD356=0x01`, these are endpoint observations only: the starter candidate mask `0x04` is present in `0xD74B`, while the post-credits candidate bit and champion-event mask are absent. This differs from State 3 (`0xD734=0x01`, `0xD74B=0x00`), but progression labels, lineage and order are not independently established; the difference is not a verified transition and does not close T5 or lifecycle/eligibility gates.
- [x] Isolated manual State 1 CUA checkpoint (2026-12-28; user-reported load, independently observed scene and memory): the `mGBA.exe` process ran from `runs\s10-native\work\primary-snapshots-ui-20261227-2318`; its `config.ini` disables autoload/autosave and directs save/state paths to that instance's `rom\` directory, while `qt.ini` points to the copied `pokemon_red.gb`. The scratch ROM copy SHA-256 `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B` and `pokemon_red.ss1` copy SHA-256 `D5311DE75D686850E8BCEAA06A3F5016F3C0C93A27C0B1B75C4C3428AF06F155` match their primary-file copies. mGBA ROM Info showed Pokemon Red USA/Europe, internal title `POKEMON RED`, 1,048,576 bytes and CRC32 `9f7fdd53`. The displayed bedroom-before-TV scene and read-only selected bytes were `D356=0x00`, `D72A=0x00`, `D755=0x00` (bit 7 clear). After supported `Down`/`ArrowDown` input attempts produced no visible movement, the coordinator's read-only viewer reported `D361=0x06` and `D362=0x03`, unchanged from its baseline; no game transition occurred. The manually loaded State 1 designation remains user provenance, and matching file hashes/scene/endpoints do not prove eligible producer lifecycle or source-generation attribution. No first-Badge/post-credits before/after trace was obtained; T5/T6/T9 remain open. No save/state was written and no original asset was modified.
- [x] Native reentrant-capture publication guard verification (2026-12-28): the canonical patch and working-source mirror matched; the pinned native runner built the unified sampler, lifetime regression and scripting-enabled core, then passed 156 unified checks plus 11 CNG fixtures and 12 lifetime checks plus 11 fixtures. The nested RAM-mutation regression now refuses publication without consuming sequence. `dotnet build src\PokemonRedRL.sln --no-restore` succeeded with zero errors; with the pinned Lua 5.4 runtime configured, managed tests passed 137/137 with zero skips and the standalone Lua bridge suite passed 70/70. Existing package warnings remain. No emulator interaction or transition evidence was produced; all S10 acceptance and review gates remain unchanged.

### Offline T1-T3, T7, and T8 Audit (2026-12-28)

- The approved T3 checklist requires missing-field negatives for required fields. Added focused cases that remove each legacy game-state root/party field and each progress-evidence envelope, valid-payload, and fact field. Existing positive true/nonzero and explicit false/zero fixtures remain unchanged.
- Verification after this addition: `dotnet test src\PokemonRedRL.Vision.Tests\PokemonRedRL.Vision.Tests.csproj --no-restore --verbosity minimal` with `POKEMONREDRL_TEST_LUA=C:\Lua\lua.exe` passed **138/138, zero skipped**; the standalone production Lua bridge harness passed **70/70**; `dotnet build src\PokemonRedRL.sln --no-restore --verbosity minimal` succeeded with zero errors. Existing NU1902 MessagePack and NU1510 System.Drawing.Common warnings remain.
- T1/T2 offline contract paths include bounded UTF-8 framing, invalid/coalesced response rejection, action correlation, partial writes, cancellation/deadline handling, no blind resend, and Lua enqueue/ack failure cases. T7 fixtures distinguish duplicate/stale samples, gaps, generation/source changes, and reconnect gaps; malformed schema data remains an explicit exception rather than an eligible sample. These are test results, not full acceptance or runtime eligibility.
- The initial T8 code-flow review confirmed `IProgressEvidenceClient` was scoped and not consumed by `ExplorationAgent`, with no learner/Redis dependency in the evidence client; at that point the standalone downstream consumer integration was missing. The legacy `GameState.Badges` actor input predates this S10 diff and is not claimed as compliant with ADR-0005's future S11 visual-history invariance gate.
- **T8 consumer follow-up (2026-12-28):** added a scoped `EnvironmentProgressEvidenceConsumer` over `IProgressEvidenceClient`, registered independently in the Agent composition root and not injected into `ExplorationAgent`. It forwards the existing DTO without parsing or eligibility logic. Focused tests verify valid zero-valued facts remain `Available`, unavailable/unsupported/duplicate/stale outcomes stay non-available, malformed evidence exceptions propagate, a minimal DI container with only the evidence client and consumer can resolve and read, and the real managed client can be consumed over loopback without constructing mGBA. Data-flow inspection found no consumer/evidence references in `ExplorationAgent`, `StatePreprocessorService`, or Models. The managed/Lua-enabled suite passed **145/145, zero skipped** before the latest test-only additions; the solution build succeeded with zero errors and existing NU1902/NU1510 warnings.
- This satisfies only the standalone consumer/composition slice; invalid semantics still surface through the existing client’s explicit schema exception and unsupported status. It does not provide S22 ledger/reward behavior, runtime trust, loaded-image lifecycle, or actual transitions, so composite T8 and S10 remain open.

#### T1-T3 and T7 Requirement-to-Test Mapping

| Approved checklist oracle | Evidence and current boundary |
|---|---|
| T1: fragmented UTF-8/lines succeed; exact LF-inclusive command/response limits succeed; one-byte overflow, newline injection, invalid UTF-8, coalesced lines and EOF fail. | `SocketProtocol.ValidFrames`/`InvalidFrames`, `ReadsBoundedUtf8Fragments`, `RejectsInvalidFrames`, `RejectsInvalidCommandsBeforeConnecting`, `RejectsInvalidUtf16BeforeConnecting`, `AcceptsExactUtf8CommandByteLimit`, `RejectsCoalescedExtraResponseLine`; Lua `fragmented_receive`, `fragmented_utf8`, `exact_command_limit`, `exact_response_limit`, `command_overflow`, `response_overflow`, `receive_eof`. The fixtures cover exactly 1,024 command bytes and 65,536 response bytes including LF, then one byte over. |
| T1: one original deadline spans phases; shorter configured/caller limits win; there is one owner, bounded input and one complete frame; no stale suffix/reply is reused after failure. | `DeadlineDoesNotRenewAfterPartialReplies`, `DeadlineIncludesOwnershipAdmissionAcrossProtocolInstances`, `DeadlineIncludesRetryDelay`, `DeadlineUsesShorterConfigurationOrFiveSecondCap`, `EofInvalidatesAndNextRequestReconnectsWithoutResending`, and `RejectsCoalescedExtraResponseLine`; implementation boundary is `SocketProtocol.ExchangeAsync` plus `ConnectionManager`. These deterministic/loopback tests do not establish a live frontend deadline bound. |
| T1: cancellation before/during ownership or I/O, reconnect and disposal fail explicitly; a cancelled waiter does not write or invalidate the active owner. | `PreCancelledRequestDoesNotConnect`, `CancellationAfterSendInvalidatesConnection`, `CancelledWaiterDoesNotInvalidateActiveOwner`, `DisposalCancelsOwnerAndWaiterWithoutAnotherWrite`; the action-specific partial-write/cancel cases are listed under T2. Lua `receive_deadline_does_not_renew`, `deadline_includes_response`, `backward_clock_invalidates_pending_exchange`, `disconnect_flushes_partial_bye`, and `new_client_drops_partial_state` cover bridge-side timeout/disconnect state. |
| T1: the actual management factory/probe share bounded behavior; fragmented pong succeeds, while silent or unterminated pong fails. | `ManagementDeadlineBoundsSilentPeer`, `ManagementRejectsPongWithoutTerminator`, and `ManagementAcceptsFragmentedPong` exercise both `NetworkConfigFactory` and `EmulatorPingProbe` through the shared protocol path. These are loopback checks, not evidence from a production mGBA instance. |
| T1: Lua retains exact partial RX/TX bytes/offsets without duplication or unbounded pending work. | Lua `fragmented_receive`, `fragmented_utf8`, `partial_send_offset`, `v1_fragmented_request_partial_ack_enqueues_once`, and `v1_evidence_partial_send_does_not_recapture`; `v1_lost_ack_does_not_reenqueue` covers a lost acknowledgement. These are controlled callback/socket stubs, not live transport verification. |
| T2: command/outcome table distinguishes pre-submission `NotSent`, correlated pre-enqueue rejection, enqueue `Accepted` (not settled), and uncertain `Unknown`; version/kind/request correlation and malformed replies are checked. | `MGBAEmulatorClient.SendButtonCommandAsync`; `ActionCrossLanguageRoundTrip`, `ActionAcceptsOnlyCorrelatedV1EnqueueAcknowledgement`, and `ActionValidatesReplyWithoutFallbackOrResend`; Lua `v1_malformed_json_never_enqueues`, `v1_fragmented_request_partial_ack_enqueues_once`, and `v1_lost_ack_does_not_reenqueue`. |
| T2: cancel before/during partial write or after possible enqueue, disconnect after send, and old/future replies never confirm another request; uncertain submission is never blindly resent/downgraded. | `ActionNotSentBeforeSubmission`, `ActionPartialWriteIsUnknownAndNeverResent`, `ActionUnknownAfterSubmissionOnCancellationOrDeadline`, `ActionEofAfterSendIsUnknownWithoutResend`, `ActionOldAcknowledgementCannotConfirmNewRequestAfterReconnect`, and `ActionCancelledWaiterIsNotSentAndPreservesLegacyOwner`; Lua lost-ack and partial-ack cases above. `DeadlineIncludesRetryDelay` covers the retry budget, but no test equates an ACK with completed gameplay. |
| T3: actual legacy wire names and every required field bind; non-default true/nonzero and legitimate false/zero values survive; each required field has a missing-field negative. | `GameStateSerializerBindsActualLuaSnakeCaseFields`, `GameStateSerializerPreservesExplicitLuaZeroAndFalseValues`, and `GameStateSerializerRejectsInvalidOrIncompleteLuaResponses` cover root and party keys/values and remove each required root/party field in turn. Numeric wrong-type/range and boolean-type/null examples are included; those invalid-type permutations are representative, not exhaustive for every individual field. |
| T3: progress envelope/payload/facts are strict; missing, malformed, wrong-schema, wrong-type/range and unsupported data cannot become eligible defaults; independent nonzero facts survive. | `SerializerAcceptsPresentZeroAndFalseValues`, `SerializerPreservesTrueAndNonzeroEvidenceValues`, `SerializerRejectsUnknownDuplicateAndMalformedFields`, `SerializerRejectsUnsupportedSchemaAndHostFreshnessMetadata`, `SerializerRejectsEveryMissingRequiredEnvelopePayloadAndFactField`, `SerializerRejectsNullAndMalformedDocuments`, `SerializerRejectsInvalidSourceAndOrderingMetadata`, plus `EvidenceCrossLanguageRoundTrip`. The strict serializer throws on invalid data; the separate evidence consumer does not accept legacy `GameState`. The pre-existing RAM-backed badge actor input is not removed or certified by this audit. |
| T7: duplicates, stale/out-of-order samples, missing/unsupported identity, source/generation changes and reconnect remain distinguishable; host time/frame IDs do not create freshness or a new playthrough. | `MGBAProgressEvidenceClient.ValidateResponse`; `ClientPreservesExplicitNonValidOutcomes`, `ClientValidatesCatalogAndTracksSourceContinuity`, `ClientRejectsDuplicateAndUnsupportedImage`, `ClientRejectsUnsupportedBuildAndReadMap`, `ClientRejectsStaleOrderingAndReportsSourceChanges`, `ClientPreservesSourceContinuityAcrossSocketReconnect`, and `SerializerRejectsUnsupportedSchemaAndHostFreshnessMetadata`. Changed request IDs do not legitimize duplicate sequence data. This validates the client’s offline continuity outcomes, not a cross-process/playthrough ledger or independent S22 reset policy. |
| T8: a learner-/Redis-free environment consumer accepts valid-zero without promoting invalid/unsupported records or leaking into actor/history/replay. | `EnvironmentConsumerPreservesValidZeroEvidence`, `EnvironmentConsumerDoesNotPromoteNonAvailableOutcomes`, `EnvironmentConsumerDoesNotConvertInvalidEvidenceIntoAResult`, `EnvironmentConsumerComposesWithOnlyTheEvidenceClient`, and `EnvironmentConsumerReadsTheManagedClientOverLoopback`; prior data-flow inspection confirmed no consumer/evidence reference in `ExplorationAgent`, preprocessing, or Models. |

The latest targeted run, including the added numeric/schema/freshness negatives and managed-client-through-consumer loopback, passed **25/25** relevant tests with zero skips. The earlier complete managed/Lua-enabled run passed **145/145** before the two new test cases; it was not repeated because implementation code did not change. These mappings establish offline test coverage only: lifecycle/runtime trust, source-session eligibility, S22 ledger behavior, real frontend transport and actual semantic transitions are not proved here.
- This audit does not close T1-T8 or any CAP: runtime trust/lifecycle and loaded-image association, real badge/story/post-credits transitions, T9 live evidence, and required `/bmad-review` remain open. S10 and WORK_ITEMS remain In Progress; acceptance criteria are unchanged.

## Acceptance Review (2026-12-28)

### Findings

- **HIGH — T4/CAP-3/CAP-4 runtime attribution is not eligible.** The pinned Lua-enabled SDL frontend and canonical hash-pinned bridge now build and run, and one isolated request was correlated to its observed loopback listener. The producer still returned `unsupported/lifecycle_unverified`; the manually observed PowerShell PID/listener association is not a production host-owned process/session binding, and complete active-image/RAM lifecycle association is not established. **Action:** implement and verify the approved host/session binding and complete supported mutation/lifecycle boundary without weakening fail-closed behavior; obtain an eligible owner-thread capture before accepting runtime evidence.
- **HIGH — T5/T6/CAP-5 semantic transition evidence is incomplete.** The exhaustive 256-mask decoder fixture is only pure decoding evidence; no eligible producer trace proves each of the eight badge transitions, and the selected story/completion predicates lack required attributed before/after and negative transition records. Raw candidate bytes or uncontrolled State endpoints are not eligible evidence. **Action:** after T4 is established, use isolated working-copy checkpoints and the supported input/producer path to record all eight badge transitions plus the selected story and post-credits-return transitions and required restore/interruption negatives, with independent read-map references.
- **HIGH — T9 isolated integration acceptance is incomplete.** The basic ping and one direct read-only evidence exchange are partial; the latter correctly returned `unsupported/lifecycle_unverified`. Neither establishes a supported, attributable runtime across the required action/evidence success and failure cases or satisfies T4-T6. **Action:** after trusted runtime admission and an approved isolated checkpoint/input path are available, execute and retain the bounded T9 matrix with exact identity, request/response, outcome, latency and failure evidence; keep ACK as enqueue-only.

### Verdict and verification

**Verdict: Blocked.** The required full managed/Lua verification and solution build pass, but the approved high-priority runtime and semantic acceptance signals above remain open. No implementation, acceptance criteria, or WORK_ITEMS status was changed by this review; S10 remains **In Progress**, and the Story's review/acceptance gate is not passed.

- PowerShell set `$env:POKEMONREDRL_TEST_LUA='C:\Lua\lua.exe'` and ran `dotnet test src\PokemonRedRL.Vision.Tests\PokemonRedRL.Vision.Tests.csproj --no-restore --verbosity minimal` with a 240-second process limit — **147 passed, 0 failed, 0 skipped**; Lua runtime reported 5.4.7.
- PowerShell ran `dotnet build src\PokemonRedRL.sln --no-restore --verbosity minimal` with a 240-second process limit — **succeeded, 0 errors**; 4 existing package warnings (three NU1902 MessagePack advisories and one NU1510 System.Drawing.Common reference warning).
- No live emulator interaction, additional ROM/state mutation, commit, archive, merge, or push was performed for this review.

## SDL Lua Bootstrap and Isolated Read-Only Exchange (2026-12-28)

The approved SDL bootstrap slice registers mGBA's supported Lua engine and loads only the executable-relative `scripts\mgba_socket.lua` bytes after checking the pinned SHA-256 `4EA66E5B43E1A2A62A567434DAC4D7353082038103ADCFCC370B8E08D24F0FBA`. The loader passes those same verified bytes to the engine, binds the configured numeric port as the script argument, and attaches the script context to `mCoreThread` before it starts. It fails closed on missing context/engine, invalid port, hash failure/mismatch, file failure, or script-load failure. A bounds-check defect in path assembly and a transcription error in the embedded bridge hash were found during this verification and corrected before the final rebuild.

The final offline rebuild used the pinned, network-disabled Windows x64 toolchain and produced `mgba-sdl.exe` SHA-256 `D2B39EF6F8B6D8990F1DA1209A629C35230417B3DCDC99F108EE7C3143753785` and `mgba-sdl-bootstrap-test.exe` SHA-256 `7349630B43790A4E0A91566934F8445127B554700B3B5BB935FF48E687D6C224`. The focused no-ROM test passed (exit 0), including missing context/engine, mismatched source identity, verified Lua source execution, and canonical bridge loading; its log reports the script bound `127.0.0.1:23457`.

For a separate bounded integration check, the frontend ran as PID `836668` from the isolated `runs\s10-native\work\sdl-lua-bootstrap-20261228-0220` directory with only a copied `pokemon_red.gb` (SHA-256 `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B`) and a `portable.ini` routing configuration into that directory's `state\` folder. OS process metadata matched the copied frontend and ROM paths; the only listener on port 23457 was `127.0.0.1`, owned by PID 836668. One correlated read-only evidence request (`request_id=1d2c7e4a127b418f9a9939c7c42b4a41`) returned `status: "unsupported", reason: "lifecycle_unverified"`. The process was stopped afterward; the port closed, the ROM copy hash remained unchanged, and no save/state file appeared in the isolated runtime. No gameplay input, state load/restore, or original save/State use occurred.

This is evidence of hash-pinned Lua bootstrap and an isolated live socket exchange, **not** eligible progress evidence. The explicit `lifecycle_unverified` refusal (rather than `unsupported_build`) shows the bridge reached the native progress method, which correctly fails closed. The OS PID/listener observation was manual and does not provide production host-owned process/session attestation; the request used a direct local `TcpClient`, not the managed evidence client. No badge, story-event, or post-credits transition was attempted. T4-T6/T9 and the required `/bmad-review` remain open, acceptance criteria are unchanged, and S10 remains **In Progress**. Full final source/output/runtime hashes and the request response are in the [supplemental bootstrap provenance record](../../../../runs/s10-native/work/frontend-toolchain-20261228-bf193735db2c48888eb406aea2af3ab2/provenance/sdl-lua-bootstrap-verification.json); the no-ROM test transcript is [here](../../../../runs/s10-native/work/frontend-toolchain-20261228-bf193735db2c48888eb406aea2af3ab2/provenance/sdl-lua-bootstrap-smoke.log).

## Local Windows Runtime Attestation Follow-Up (2026-12-28)

The managed evidence-client composition now registers a Windows-only attestor for the pinned SDL frontend. It requires the configured IPv4 loopback endpoint, derives the listener owner PID from the OS TCP owner table before writing, and verifies the exact established TCP tuple after the response. For that OS-derived owner it rechecks PID, process start time, full executable path and SHA-256 against the pinned frontend hash `D2B39EF6F8B6D8990F1DA1209A629C35230417B3DCDC99F108EE7C3143753785`; the host-generated runtime-session GUID must remain unchanged throughout the exchange. No producer/client-asserted PID or unsigned manifest value grants trust. Non-Windows, non-loopback, missing-owner, PID/path/hash change, and process restart all fail closed. The pinned frontend, canonical bridge, copied ROM and parent provenance-manifest hashes were revalidated before the attempt.

Focused attestor tests and the full Lua-enabled `Vision.Tests` suite passed **152/152**, and `dotnet build src\PokemonRedRL.sln --no-restore --verbosity quiet` succeeded with zero errors (existing NU1902/NU1510 warnings remain). The tests cover the OS TCP-owner lookup against a real local listener with an unpinned executable, expected-hash binding, real listener and accepted-connection ownership, changed peer PID, restart/start-time change, and session rotation during a correlated exchange.

The repeated isolated managed-client smoke did **not** reach the bridge: the byte-verified frontend PID `852148` stayed running but did not open `127.0.0.1:23457` within 12 seconds; stdout/stderr were empty, so no evidence request was sent. The owned process was stopped, the port closed, and the fresh scratch state directory remained empty. The pre-existing mGBA PID `645348` and its `127.0.0.1:12345` listener were left untouched. No game input, State load/restore, save, or original asset was used. The exact attempt is recorded in [managed runtime-attestation smoke provenance](../../../../runs/s10-native/work/managed-attestor-47981e77bc934eda86320429291bacc6/provenance/managed-runtime-attestation-smoke.json).

The native producer remains fail-closed independently of the host binding: the pinned source initializes `progressEvidenceLifecycleVerified` to `false` (`source/src/gb/core.c:513`), and no production source path assigns it `true`; direct cartridge yank sets sticky Unsupported (`source/src/gb/gb.c:251-253`). Existing native evidence explicitly leaves direct `SM83Core` field changes, internal GB WRAM writes, RTC and other device mutation routes unverified. Do not enable `Available` or treat the host attestor tests as lifecycle evidence. T4 still lacks a successful managed exchange through the live attested frontend; T5/T6 transition traces, T9's full integration matrix, and required `/bmad-review` remain open. S10 stays **In Progress** with unchanged acceptance criteria.

## Acceptance Review Follow-Up (2026-12-28)

### Findings

- **HIGH — T4/CAP-3/CAP-4 runtime eligibility remains unverified.** The managed client now binds a loopback listener/accepted connection to the OS-derived PID, process start time, executable path/hash and host session; offline Windows owner-table tests pass. However, the repeated isolated pinned-frontend run opened no bridge listener, so the production managed exchange was not exercised, and native lifecycle eligibility still defaults false with no production reauthorization path. **Action:** diagnose the supported isolated frontend startup and finish independent lifecycle coverage; keep the producer fail-closed until both are verified.
- **HIGH — T5/T6/CAP-5 transition evidence remains incomplete.** No eligible attributed before/after trace proves the eight separate badges, selected story event or post-credits return, including restore/interruption negatives. **Action:** after T4 is eligible, gather the approved transition traces from isolated working copies using the supported producer.
- **HIGH — T9 isolated integration acceptance remains incomplete.** The latest managed exchange attempt sent no request because the endpoint was absent; prior direct socket refusal and ping evidence do not cover the required action/evidence success/failure matrix. **Action:** after an attested eligible runtime is available, execute and retain the bounded T9 matrix without treating ACK as completed input.

### Verdict and verification

**Verdict: Blocked.** The local host-attestation slice is implemented and its offline tests/build pass, but T4-T6/T9 acceptance evidence and the complete native lifecycle boundary remain open. The approved criteria and WORK_ITEMS status are unchanged; S10 remains **In Progress**, and this review does not authorize archive, commit, or merge.

- Full Lua-enabled `Vision.Tests`: **152 passed, 0 failed, 0 skipped**.
- `dotnet build src\PokemonRedRL.sln --no-restore --verbosity quiet`: succeeded, **0 errors**; existing NU1902/NU1510 warnings remain.
- The isolated frontend was stopped after its 12-second no-listener check; no managed request, game input, State load/restore, save, or original asset operation occurred. The pre-existing port-12345 mGBA process was untouched.

## IPv4-Mapped TCP Owner Matching Follow-Up (2026-12-28)

The accepted-connection owner check now canonicalizes IPv4 and IPv4-mapped IPv6 endpoint addresses before comparing the exact local/remote tuple with Windows TCP owner rows. Other address families, wrong ports or tuples, and ambiguous owners remain rejected. The mapped-endpoint regression failed before this change; the focused runtime-attestor tests then passed **9/9**. The full Lua-enabled `Vision.Tests` suite passed **157/157**, and `dotnet build src\PokemonRedRL.sln --no-restore --verbosity quiet` succeeded with zero errors (existing NU1902/NU1510 warnings remain).

One isolated managed-client exchange ran the pinned frontend (PID `869568`, SHA-256 `D2B39EF6F8B6D8990F1DA1209A629C35230417B3DCDC99F108EE7C3143753785`) with the verified bridge and ROM copies on `127.0.0.1:23458`. The OS-derived listener owner and accepted-connection tuple both matched that PID; the attestor retained the expected process identity with no rejection, and `ProgressEvidenceSerializer` confirmed response correlation. The native result remained `unsupported/lifecycle_unverified`. No game input or State load/restore was sent, no original asset was used, and no ROM sidecar was created. The owned process was stopped and port 23458 closed; the pre-existing PID `645348` on port 12345 remained untouched. Detailed evidence, including the prior failed tuple observation, is in the [managed attestation port-fix record](../../../../runs/s10-native/work/managed-attestor-portfix-evidence-20261228.json).

This verifies the host-side address-family normalization and one managed process/connection binding only. It does **not** establish native lifecycle eligibility or T4 acceptance: the producer remains fail-closed, and T5/T6 transition evidence, T9 integration coverage, and the required `/bmad-review` remain open. S10 stays **In Progress** and the approved acceptance criteria are unchanged.

## T4 Native Lifecycle Fail-Closed Regression (2026-12-28)

The pinned native audit confirms that `progressEvidenceLifecycleVerified` initializes false and no production source path sets it true. The unified fixture already exercises reset, successful/rejected native State loads, rejected/successful named State loads, actual rewind through the named-load path, direct unload/reload, direct cartridge yank followed by reset, owner-thread handoff, off-owner refusal, bus/raw writes, aliases, cheats, mapper/device writes and savedata restoration. Direct `SM83Core` field changes and retained internal `GB` WRAM pointers demonstrably bypass the observer hooks; concurrent observer/capture safety is also unverified. These boundaries therefore remain blockers, not cases to authorize.

A separate owner-thread regression was added without setting the lifecycle flag in the test: it confirms the default `Unsupported/lifecycle_unverified` response (with zeroed output) persists after direct CPU/WRAM mutation, reset, successful and rejected native State restore, rejected and successful named State load, rewind, unload/reload and yank/reset. The pinned replay passed **157 unified checks + 11 CNG fixtures** and the image-lifetime regression passed **12 + 11**; the scripting-core compile also passed with `USE_LUA=OFF`. The network-disabled build manifest and exact input/output hashes are in [native provenance](../../../../runs/s10-native/work/native-core-prototype/provenance/20261228T064359016Z-a0523a40/manifest.json). This is fixture and source evidence only, not a live-runtime lifecycle proof or permission to return `Available`.

No production reauthorization path was added: direct mutable CPU/GB access, incomplete mutation coverage and unsynchronized/concurrent publication still prevent lifecycle eligibility. T4/CAP-3/CAP-4 remain open pending a supported trust root and complete verified observation/mutation boundary; T5/T6 transition evidence, T9, and `/bmad-review` also remain open. S10 remains **In Progress** with unchanged acceptance criteria.

## Legacy Badge-Mask Semantics Review (2026-12-28)

Source and consumer tracing confirms the legacy `get_state` path does not provide a badge count: `src/mGBA-0.10.5-win64/scripts/mgba_socket.lua` reads `0xD356` with `read8` and documents it as a bitmask; the serializer/model preserve the integer unchanged. `ExplorationAgent` copies that value to `GameState.Badges`, but `StatePreprocessorService.NormalizeBadges` divides it by 8 and `RewardCalculatorService.GetBadgeReward` subtracts integer values as if their difference were a count. Those consumers therefore interpret bit weights as a count/scale; e.g. `0xFF / 8` is not an eight-badge count, and a one-bit award can change the numeric value by 1, 2, 4, ... 128.

This is a pre-existing legacy-path semantic mismatch, not a T4/T5 capture fix. No conversion or policy/reward behavior change is made here: the S10 `ProgressEvidenceFacts.BadgesMask` remains explicitly a raw mask and isolated from `ExplorationAgent`; ADR-0005 assigns visual actor inputs to S11 and validated milestone/reward semantics to S22. Keep all eight badge identities distinct and do not treat a raw mask or its arithmetic delta as a badge count. This finding does not alter acceptance criteria or close any gate.

## Current Revised Closure Checklist

- [x] T1: bounded transport/framing, deadline, ownership, cancellation, reconnect and partial-I/O contracts pass offline .NET/Lua tests.
- [x] T2: correlated action outcomes and no-blind-resend contracts pass offline managed/Lua tests; Accepted remains enqueue-only.
- [x] T3: legacy field binding and strict progress schema positive/negative contracts pass managed/cross-language tests; parsing is not semantic eligibility.
- [x] T4: host owner/session checks and runtime-default native refusal preserve fail-closed behavior; no unverified producer is admitted.
- [x] T5: source mapping and exhaustive 256-mask decoding preserve all eight distinct badge identities; no award transition is claimed.
- [x] T6: selected source-backed candidates remain raw, with no completion predicate; actual transitions and negative lifecycle evidence remain deferred.
- [x] T7: source/generation/sequence ordering rejects stale, duplicate and discontinuous samples; no playthrough ledger is claimed.
- [x] T8: learner-free environment consumer preserves explicit outcomes and remains outside actor/history/replay paths.
- [x] T9: bounded managed/Lua/native contract exchange returns the expected `Unsupported/lifecycle_unverified`; no game action or eligible sample is claimed.
- [x] Full Lua-enabled Vision.Tests **157/157, zero skipped**; solution build **zero errors**; native source/provenance regressions are recorded and hash-matched.
- [x] Required acceptance review: **Pass with Notes** under the explicitly revised T1-T9 scope below.

All nine reduced closure signals are met. Original-scope runtime/lifecycle qualification, real badge/story/completion transitions, playthrough accounting and the T9 live action matrix remain deferred prerequisites for any later progress-evidence use; they are not S10 passes.

## Course-Corrected Acceptance Review (2026-12-28)

**Verdict: Pass with Notes** against the user-approved closure contract above; this is not a claim that the original full runtime/transition criteria passed.

- **T1/CAP-1 — Pass for deterministic transport contract.** Managed/Lua tests cover bounded framing, byte limits, deadline ownership, cancellation, invalidation/reconnect, fragmented management replies and partial RX/TX behavior. Production mGBA timing and exhaustive platform socket behavior remain deferred.
- **T2/CAP-2 — Pass for correlated enqueue outcomes.** Tests cover the action outcome table, partial/uncertain submissions, correlated acknowledgements and no blind resend, including Lua lost-ack behavior. No action is claimed complete merely from an ACK; live gameplay settling and process-restart semantics remain deferred.
- **T3/CAP-3 — Pass for strict binding/schema.** Required legacy and progress fields preserve explicit false/zero and reject missing, malformed, duplicate, unknown and unsupported data; the managed/Lua cross-language fixtures pass. Parsing does not validate game semantics.
- **T4/CAP-4 — Pass for refusal behavior only.** The native default and lifecycle regression return `Unsupported/lifecycle_unverified` with no evidence payload; the public managed client admits no unverified producer. Pinned native replay passed **157 unified checks + 11 CNG fixtures**; the separate lifetime regression passed **12 + 11**. Production lifecycle completeness, concurrent safety, owner/source association and any eligible `Available` sample remain deferred.
- **T5/CAP-5 — Pass for source mapping/decoding only.** The pinned source defines eight distinct badge bits; `BadgeMaskDecoderMapsAllByteValuesToPinnedRedIdentities` checks all 256 byte masks. No real badge transition is claimed. The State4- and State5-labeled endpoint reads differ consistently in the Brock bit, but the bridge cannot attest loaded-State identity and the separate reads are not a captured transition. The long-form transition sampler has not run.
- **T6/CAP-4/CAP-5 — Pass for candidate-only contract, with semantic transitions deferred.** The selected starter and post-credits-return fields are source-backed raw candidates; the contract exposes no derived completion predicate. No eligible transition, restore/interruption negative or durable completion claim is established.
- **T7/T8/CAP-6 — Pass for offline contract/isolation.** The managed suite exercises explicit invalid and discontinuous outcomes and the environment-only consumer; data-flow review found no evidence path into `ExplorationAgent`, preprocessing or Models. This is not cross-process freshness or S22 ledger evidence.
- **T9 — Pass for bounded refusal exchange, with full live matrix deferred.** The isolated correlated managed exchange reaches the producer and returns `Unsupported/lifecycle_unverified`; loopback tests cover managed/Lua contract paths. No State4-to-State5 transition, live success/action matrix or action-settling result is claimed; an acknowledgement only confirms enqueue.
- **Source inventory limitation.** T5 verified working-copy hashes for States 1/3/4/5/9, but only State 1 has a prior scene-attested isolated endpoint reading. State4- and State5-labeled diagnostics each captured one endpoint; neither is bound to the loaded State, and no raw values were captured for States 3/9. The old State 4=`0xFF` observation is not bound to the current State 4 hash and conflicts with its newly described “before Brock” role. The port-23459 long-form transition sampler did not run. No ordinary emulator session was touched.

**Verification:** The latest Lua-enabled `dotnet test src\PokemonRedRL.Vision.Tests\PokemonRedRL.Vision.Tests.csproj --no-restore --verbosity minimal` run passed **157/157, zero skipped** with the retained Lua 5.4.7 executable; the standalone Lua bridge suite passed **70/70**. `dotnet build src\PokemonRedRL.sln --no-restore --verbosity minimal` succeeded with **zero errors**; existing NU1902 MessagePack and NU1510 System.Drawing.Common warnings remain. Canonical source and applied-input hash comparisons are summarized in the [S10 research archive](../../../../tools/s10-research/README.md); raw local D-run manifests/logs are deliberately excluded.

The notes are accepted by the user's explicit course correction, not silently waived. The follow-up qualification gates are: independently attest a supported runtime and complete native lifecycle/mutation/concurrency boundary before enabling any producer; capture attributable real badge transitions (including the proposed Brock 0→1 transition only when supported and safe), starter-event and post-credits-return transitions with restore/interruption negatives; and complete the T9 live action/evidence matrix. **S22 remains blocked from using these candidates for rewards or termination until those gates pass.** The reduced T1-T9 acceptance criteria are fully verified, and the Story is archived at `docs/stories/archive/S10-protocol-contract-test.md`. S10 is **Done at the user-approved reduced contract scope**; no original full-scope runtime/lifecycle or semantic transition pass is claimed. The original dirty checkout remains untouched.