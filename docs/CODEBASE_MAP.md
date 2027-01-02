# PokemonRedRL — Active Codebase Map

> Generated 2027-01-02. This map describes the current checked-in tree, not the proposed Rust architecture. Regenerate after code, project or structural changes.

## Architecture status

The existing source is the **legacy C#/.NET implementation**. No Rust workspace exists and the migration design is not approved. The prior detailed source map and its historical progress context are preserved at [`legacy/CODEBASE_MAP.md`](legacy/CODEBASE_MAP.md).

```mermaid
flowchart LR
    Emulator["mGBA process\nLua socket bridge"]
    Agent["PokemonRedRL.Agent\n.NET 10 episode and visual-agent loops"]
    Vision["PokemonRedRL.Vision\nframe capture and preprocessing"]
    Core["PokemonRedRL.Core\nemulator TCP client and services"]
    Models["PokemonRedRL.Models\nTorchSharp trainers and Redis repositories"]
    DAL["PokemonRedRL.DAL\nstate and evidence contracts"]
    Utils["PokemonRedRL.Utils\nserialization and tensor helpers"]
    UI["PokemonRedRL.ControlPanel\nWindows operator/diagnostic UI"]
    Tests["PokemonRedRL.Vision.Tests\nmanaged, contract and fixture tests"]
    Redis[("Redis")]
    Emulator <-->|"Lua/TCP"| Core
    Core --> Agent
    Agent --> Vision
    Agent --> Models
    Agent --> DAL
    Agent --> Utils
    Models <--> Redis
    UI --> Agent
    Tests -.-> Vision
    Tests -.-> Core
    Tests -.-> Models
```

Current runtime wiring, UI integration and emulator/progress qualifications are described by the source and the [current-state evidence](CURRENT_STATE.md); this diagram is a repository-level overview, not a claim that every path is production-qualified. The proposed future system separates a host-native UI from an emulator/trainer worker and restricts policy input to images plus permitted own-action history; those are product constraints, not implemented Rust components.

## Solution and project layout

Root solution: [`src/PokemonRedRL.sln`](../src/PokemonRedRL.sln).

| Project/path | Current responsibility |
|---|---|
| `src/PokemonRedRL.Agent/` | `Program.cs` composition root; `ExplorationAgent` and visual-agent episode loops, runtime configuration and diagnostics. |
| `src/PokemonRedRL.Core/` | Emulator connection/protocol/client, action helpers, configuration and service interfaces. |
| `src/PokemonRedRL.Models/` | TorchSharp models/trainers, replay experience, checkpoints, reward/progress contracts, Redis repositories and maintenance. |
| `src/PokemonRedRL.Vision/` | Frame models/bindings, managed/Windows capture, preprocessing and visual novelty utilities. |
| `src/PokemonRedRL.Vision.Tests/` | Existing .NET test project for frame, configuration, capture, bridge, progress, replay and checkpoint boundaries. |
| `src/PokemonRedRL.ControlPanel/` | Windows operator/diagnostic application, run manifests, managed emulator startup, view models and views. |
| `src/PokemonRedRL.DAL/` | Game-state, action result and progress-evidence data models. |
| `src/PokemonRedRL.Utils/` | Button/action enums and serialization/tensor helpers. |
| `src/scripts/` | Lua emulator socket and game-state bridge scripts. |
| `src/mGBA-0.10.5-win64/` | Checked-in mGBA distribution and scripts; preserve user/runtime data and licensing notices. |
| `src/data/` | Game metadata, ROMs, saves, save states and other user data; do not move or mutate during planning. |
| `programs/` | Local third-party installers/archives used by the legacy environment; not application source. |
| `external/` | External repository/submodule material. |
| `tools/` | BMAD maintenance, link/synchronization checks and bounded native research tools. |
| `runs/` | Runtime and ignored experiment outputs; not an active planning source. |
| `docs/` | Active I1 migration proposal and workflow; previous planning and evidence are in `docs/legacy/`. |
| `_bmad/` | Repository BMAD configuration and local overrides. |
| `.github/` | Repository instructions, prompts, skills and agent personas. |
| `docker-compose*.yml`, `Dockerfile*` | Existing legacy build/runtime definitions; not proof of the future Rust Compose target. |

## Active planning and navigation

- Product outcome and status: [`PROJECT_OVERVIEW.md`](PROJECT_OVERVIEW.md), [`PROJECT_SPEC.md`](PROJECT_SPEC.md), [`CURRENT_STATE.md`](CURRENT_STATE.md).
- Active hierarchy and identifiers: [`WORK_ITEMS.md`](WORK_ITEMS.md), [`initiatives/I1-rust-platform-migration.md`](initiatives/I1-rust-platform-migration.md), and `epics/E1-*.md` through `epics/E10-*.md`.
- Requirements and gates: [`PRD.md`](PRD.md) and [`MIGRATION_PLAN.md`](MIGRATION_PLAN.md).
- No active Story or architecture decision is allocated. [`docs/stories/`](stories/README.md) and [`docs/adr/`](adr/README.md) explain those gates.
- Prompt/skill parity uses `tools/bmad/Sync-Skills.ps1` and `tools/bmad/Test-SyncSkills.ps1`. The repository-wide Markdown link check is `tools/bmad/Test-DocumentationLinks.ps1`; it includes `docs/legacy/`.

## Proposed structure, not present

After PM review and architecture/proof-of-fit approval, place the new Rust implementation in a top-level `rust/` workspace with an explicit README/navigation and small, justified crate boundaries. Candidate boundaries and required decisions are in [`MIGRATION_PLAN.md`](MIGRATION_PLAN.md). Do not create the directory or treat candidate emulator, training, desktop or storage technologies as selected before that gate.
