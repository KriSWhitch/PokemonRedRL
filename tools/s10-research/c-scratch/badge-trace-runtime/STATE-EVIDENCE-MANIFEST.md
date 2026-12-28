# Provided-state evidence inventory

This inventory distinguishes verified file-copy provenance from user-described slot contents and measured game state. It is not a Badge-transition record and is not eligible production evidence.

## Asset provenance

Source files were read and copied from `D:\Programming\PokemonRedRL\src\data\roms` into this ignored scratch runtime. Source and scratch SHA-256 matched at copy time. Originals were not written.

| Asset | SHA-256 | File verified | Slot contents |
|---|---|---|---|
| `pokemon_red.gb` | `5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B` | Yes | Pokémon Red ROM; source and scratch hashes match. UI-loaded identity is not independently observable. |
| `pokemon_red.ss1` | `D5311DE75D686850E8BCEAA06A3F5016F3C0C93A27C0B1B75C4C3428AF06F155` | Yes | User says beginning; historical baseline below |
| `pokemon_red.ss3` | `5E91C94312D1EBAC109BB0F9B995376EBABC4BCDA1FA7CE26B0DDA3143D63930` | Yes | User says possibly after receiving Squirtle and delivering Oak's Parcel |
| `pokemon_red.ss4` | `01EA82B43FF3713BF3B590B20CEFD901D2D856A35B6BB6FDFDA4D73689E231C1` | Yes | User says before the Gym with Brock |
| `pokemon_red.ss5` | `8E7F2263689287B49FD93CF6BDCBF3D0ADCD995933437C60E7717DE0AD41E095` | Yes | User says after defeating Brock |
| `pokemon_red.ss9` | `A0B29F6B9533065C755AB4489D2E2AF1253EA9FADD0DF498572273ABA38DAA39` | Yes | User says end of game with eight Badges |

The labels for slots 1/3/4/5/9 are user descriptions, not independently verified scene identities. State 2 was not included in the requested T5 inventory and is not used by this capture.

## Per-state evidence outcome

| Slot | User-described role | Raw `D356` | Raw `D72A` | `D755.7` / Brock event | Scene/result |
|---|---|---:|---:|---|---|
| 1 | Start of game | Historical observation `00` | Historical observation `00` | Historical observation `0` | Historical note: bedroom before TV; `D361=06`, `D362=03`. Not re-read from this copy in this run. |
| 3 | Possibly after Squirtle and Oak's Parcel | Not sampled | Not sampled | Not sampled | User description only |
| 4 | Before Brock's Gym | `00` | `00` | Raw `D755=00`, bit 7=`0` | One correlated endpoint read only: frame `3319363`, map `2`, X=`15`, Y=`19`, direction=`0`. User-reported State 4 label; loaded file identity and visible scene were not independently verified. Not a transition. |
| 5 | After defeating Brock | `01` | `01` | Raw `D755=C4`, bit 7=`1` | One correlated endpoint read only: frame `3313641`, map `2`, X=`14`, Y=`19`, direction=`0`. User-attested State 5 load; the bridge cannot verify the loaded file or visible scene. Not a transition. |
| 9 | End of game, eight Badges | Not sampled | Not sampled | Not sampled | User description only; endpoint, not a transition |

## Runtime/capture status

- Scratch ROM and State 1/3/4/5/9 copies are hash-verified. Scratch config has `autoload=0` and `autosave=0`.
- For the State 4 read, the slot label was user-reported and the bridge could not verify the loaded ROM/state file. For the later State 5 read, the user reported loading State 5 and enabling the bridge in the isolated scratch mGBA; the file identity and visible scene remain unverified by the bridge.
- The long award-transition sampler has never been run. The State 4 endpoint used exactly one `get_trace,1` request; the State 5 endpoint used exactly one `get_trace,2` request. Neither capture used ping, polling, game input, save, or state operations by the sampler.
- Raw reply: `1,3319363,00,00,00,0,2,15,19,0` (request ID, frame, D356, D72A, D755, Brock bit, map, X, Y, direction). The one-shot record is `evidence\state4-endpoint-once-20261228T073833620Z.json`; SHA-256 `266C6EE4E274D617529598BC009B2A4FEC890913A0A7A5BB0F11A1147EBCEF4E`.
- Raw reply: `2,3313641,01,01,C4,1,2,14,19,0` (request ID, frame, D356, D72A, D755, Brock bit, map, X, Y, direction). The one-shot record is `evidence\state5-endpoint-once-20261228T080109068Z.json`; SHA-256 `8730732323E2DC9D444916E6493C25A7578F775534203B48C2A7491BD95CF5B5`.
- The State 4 listener PID `983076` and State 5 listener PID `1006772` were the scratch `mGBA.exe`, matching pinned executable SHA-256 `5A3C98C2984DD04BD0D7C9378CDFAE937AE0D73A196C880BB2EECF3B254AF247`. The State 5 record includes ROM and State 5 source/scratch hashes, script-on-disk hash, request correlation, and response validation.
- Endpoint comparison: State 4 sample `D356=00`, `D72A=00`, `D755=00`/Brock bit `0`; State 5 sample `D356=01`, `D72A=01`, `D755=C4`/Brock bit `1`. This is consistent with the user-described endpoints, but separately sampled endpoints do not prove a 0→1 transition or causality.
- The ordinary user-owned emulator and the original source files were not modified.
- Neither endpoint proves which state file was loaded, a before/after transition, or native lifecycle eligibility. Earlier T4 diagnostics for this path reported `unsupported/lifecycle_unverified`; the later revised BMAD Pass with Notes/native replay does not turn these endpoint snapshots into transition evidence. State 5/9 remain endpoints only.
