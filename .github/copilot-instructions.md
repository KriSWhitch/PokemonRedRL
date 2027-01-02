# Copilot Instructions — PokemonRedRL

These are repository-wide custom instructions for GitHub Copilot / AI coding agents working in this repo. Read this before making changes.

## Standing project delegation

On 2026-12-29 the user requested autonomous, unattended work on this project and
its improvement without repeated direct approvals. This standing project delegation
continues across work items, sessions and coordinator/child handoffs until the user
changes or revokes it. Default to Automated; choose Quick/Full, plan, decompose,
revise scope and hierarchy, review, archive, commit, push and merge upward, select
subsequent work and create justified improvements. Record decisions and their
evidence as agent decisions, never as human approval. A coordinator may decide
and relay within this delegation; a child need not require the user to answer
again. Explicit Manual mode or a narrower current user instruction overrides it.

Higher-priority instructions, actual host permissions, branch protection, explicit
user restrictions and ownership boundaries always prevail. Never bypass approvals
required by the platform; never force-push, discard unrelated work, irreversibly
delete user data, publish ROMs or secrets, fabricate verification, or weaken
success signals merely to pass. Do not promote to `main` under this delegation.
Preserve saves, models and other user data. When a check, permission, conflict or
physical action blocks work, record its evidence and next action and switch to
independent safe work rather than falsely passing or repeatedly retrying. If no
such work exists, stop honestly. This instruction does not create a scheduler or
guarantee that a stopped session restarts. See [legacy ADR-0012](../docs/legacy/adr/ADR-0012-continuous-autonomous-work.md).

## What this project is

This checkout is planning a Rust migration, not delivering Rust behavior yet. The existing C#/.NET solution described below remains in place as the legacy implementation and comparison baseline; no Rust workspace or target architecture is approved. The active migration plan is under `docs/`, while the prior work-item generation and decision records are preserved under `docs/legacy/`.

PokemonRedRL trains a Reinforcement Learning (DQN) agent to play **Pokémon Red** through the **mGBA** emulator. A Lua script running inside mGBA exposes game memory over a TCP socket; a .NET 10 application reads game state, decides actions, executes them back through the socket, and trains a neural network (TorchSharp) from the resulting experience, persisted in Redis.

```mermaid
flowchart LR
    subgraph mGBA["mGBA emulator"]
        Lua["mgba_socket.lua / pokemon.lua\n(reads emulator RAM, exposes TCP server)"]
    end
    subgraph NET[".NET 10 process (PokemonRedRL.Agent)"]
        CM["ConnectionManager + SocketProtocol\n(PokemonRedRL.Core.Emulator)"]
        MGC["MGBAEmulatorClient\n(IEmulatorClient)"]
        EA["ExplorationAgent\n(runs episodes, epsilon-greedy)"]
        SP["StatePreprocessorService\n(GameState -> Tensor)"]
        RC["RewardCalculatorService\n(reward shaping)"]
        DQN["DQNTrainer + PokeDQN\n(TorchSharp neural net)"]
    end
    subgraph Redis["Redis"]
        ER["RedisExperienceRepository\n(prioritized replay, ModelExperience)"]
        PS["ParameterServer / AdaptiveLRScheduler\n(shared hyperparameters across agents)"]
    end

    Lua <-->|TCP, newline-terminated text commands| CM
    CM --> MGC --> EA
    EA --> SP
    EA --> RC
    EA --> DQN
    DQN <--> ER
    EA <--> ER
    DQN <--> PS
```

Multiple `ExplorationAgent` instances can run concurrently (see `NUMBER_OF_AGENTS` in `Program.cs`), each talking to its own mGBA instance/port, sharing experience and hyperparameters through Redis.

## Solution / project layout

Current legacy solution: [src/PokemonRedRL.sln](../src/PokemonRedRL.sln)

| Legacy project | Current responsibility |
|---|---|
| `PokemonRedRL.Agent` | Entry point (`Program.cs`), DI composition root, `ExplorationAgent` (episode loop, epsilon-greedy action selection, experience creation) |
| `PokemonRedRL.Core` | Emulator I/O: `ConnectionManager` (TCP connect/retry), `SocketProtocol` (command/response framing), `MGBAEmulatorClient` (`IEmulatorClient`), `ActionExecutor`, `NetworkConfig(Factory)`, `RewardCalculatorService`, `StatePreprocessorService` |
| `PokemonRedRL.Models` | RL core: `PokeDQN` (TorchSharp `Module`, 3-layer MLP), `DQNTrainer` (training step, action selection, TD-error/priority updates), `AdaptiveLRScheduler`, `ExperienceReplay`, `SumTree` (prioritized replay), `ParameterServer`, `RedisExperienceRepository` (`IExperienceRepository`), `RedisMaintenanceService`, `RedisConfig` |
| `PokemonRedRL.DAL` | Plain data models: `GameState`, `GameStateResponse`, `PokemonData` |
| `PokemonRedRL.Utils` | Cross-cutting helpers: `Enums` (`Buttons`, `ActionType`), `GameStateSerializer`, `TensorExtensions` |
| `src/scripts/mgba_socket.lua`, `src/mGBA-0.10.5-win64/scripts/*.lua` | Lua side of the bridge, loaded inside mGBA (`pokemon.lua` reads party/species/memory, `mgba_socket.lua` runs the socket server) |
| `src/data/` | ROMs, save states, and JSON metadata (`events_data.json`, `map_data.json`) used by the emulator/agent |
| `programs/` | Third-party installers/archives (Lua, LuaRocks, luasocket, mGBA, TDM-GCC) used to set up the local environment — not project source |

A current source/layout map lives in [docs/CODEBASE_MAP.md](../docs/CODEBASE_MAP.md). **Regenerate it (via the `/cartograph` prompt) whenever you add, remove, or move files/projects** — do not let it go stale. The previous detailed map is preserved under `docs/legacy/`.

A narrative "what/why" companion doc — motivation, RL approach, design tradeoffs, and known gaps/inconsistencies — lives in [docs/PROJECT_OVERVIEW.md](../docs/PROJECT_OVERVIEW.md). Read it before making non-trivial changes; update it if you discover a new design-level inconsistency or resolve a listed one.

The **single source of truth for work status, hierarchy, dependencies, branch state, and next actions** is [docs/WORK_ITEMS.md](../docs/WORK_ITEMS.md). **Read it first** when starting or resuming work; update it only at the checkpoints defined by the owning workflow prompt. [docs/PROJECT_SPEC.md](../docs/PROJECT_SPEC.md) is the source for project context, architecture decisions, and risks; do not duplicate its narrative into the work registry or duplicate registry status tables here. Never hand-edit status fields outside the workflow prompts.

Work is organized as **Initiative → Epic → User Story/Bug**. The fresh Rust planning generation starts at I1/E1 and S1, with no Stories allocated. Active IDs are sequential and stable within this generation; prior IDs and records under `docs/legacy/` are historical and do not consume the active sequence or supply current status. `_bmad/config.toml [ids]` and [docs/WORK_ITEMS.md](../docs/WORK_ITEMS.md) define active allocation and parent/child assignment. Initiative records live in `docs/initiatives/`, Epic records in `docs/epics/`, Light/Standard Story plans and canonical Story archive records in `docs/stories/`, and Full-depth specs with companions in `_bmad-output/spec-S<n>-<slug>/`; Epic records contain story intent and acceptance detail. A story belongs to one Epic unless explicitly standalone.

Each new work flow has its own ID-bearing branch: `initiative/i<n>-<slug>` from the configured base, `epic/e<n>-<slug>` from its Initiative branch, `story/s<n>-<slug>` or `bug/s<n>-<slug>` from its Epic branch (or the configured base when standalone). `_bmad/config.toml` is the source of ID prefixes, branch prefixes, and default base; this repository uses `development` as its default base. BMAD merges Initiative roots and standalone work back into `development`; it never promotes to `main`, which the user merges manually when ready. `/start-flow` records the route and authority; the standing delegation defaults to Automated across project work, subject to higher-priority instructions and actual permissions. Explicit Manual mode retains separate approvals. Never stash unrelated work.

**Archiving and merging:** `/bmad-archive` moves an active-generation Light/Standard Story plan to `docs/stories/archive/`; for a Full-depth plan it creates a concise canonical archive record there and leaves the detailed spec and companions in `_bmad-output`. Eligible active Epic/Initiative records move to their level's `archive/` folder; it can also archive a dispositioned brainstorm under `_bmad-output/archive/brainstorms/`. The archive command does not commit. Superseded active ADRs retain their record and status/successor link in `docs/adr/`; prior-generation ADRs remain under `docs/legacy/adr/`. Never archive, overwrite or reactivate historical records as part of active workflow. `/bmad-commit` commits reviewed implementation and prepared work-record archive changes together, including both the Full-depth spec and its canonical record when applicable. `/bmad-merge` verifies the archived record and preserved Full-depth spec, then merges that committed branch into its immediate parent. Each command has one responsibility; apply the item's recorded mode to authorization.

## Conventions actually used in this codebase

- Target framework: **.NET 10.0**, `Nullable` and `ImplicitUsings` enabled in every `.csproj`.
- Dependency injection via `Microsoft.Extensions.Hosting` `Host.CreateDefaultBuilder` in `Program.cs`. New services should be registered there, following the existing `AddSingleton`/`AddScoped` pattern (services that hold per-agent/per-connection state are `Scoped`; shared infra like `ParameterServer`, `AdaptiveLRScheduler` are `Singleton`).
- Interfaces live in an `Interfaces/` folder next to the code they abstract (`IEmulatorClient`, `IRewardCalculatorService`, `IStatePreprocessorService`, `IExperienceRepository`) and are implemented in a sibling `Services/`/`Emulator/` folder.
- TorchSharp is used directly (`static TorchSharp.torch`, `TorchSharp.Modules`); tensors are created/disposed manually — watch for tensor leaks when editing training code (wrap in `using`/`DisposeScope` where reasonable instead of introducing new leaks).
- The emulator protocol is a simple newline-terminated text command/response over a raw `TcpClient` (`SocketProtocol.SendCommand`). Any new command must be handled on both the C# side and the Lua side.
- Existing code comments/log messages are a mix of Russian and English (the author's working language). Match the surrounding file's language when editing an existing block; new files/comments should default to concise English.
- The legacy solution currently includes `PokemonRedRL.Vision.Tests`; use its focused tests for changes to the existing C# baseline. Choose Rust test tooling only after the migration architecture gate.
- `src/data/roms/` (ROMs, `.sav`/`.ss*` save states) and model backups under `src/data/models/` are **intentionally committed** to this repo as working backups — do not add them to `.gitignore` or untrack them without explicit user confirmation.

## Build & run

### Quick start (Docker Compose — recommended)

```bash
# Start Redis + Agent (backend only; mGBA + ControlPanel still run on Windows host)
docker compose up -d

# Check logs
docker compose logs -f agent

# Stop (preserves training data)
docker compose down

# Nuclear option (deletes all training data)
docker compose down -v
```

The `docker-compose.yml` defines two services:
- **`redis`** — `redis/redis-stack-server:latest` with RediSearch, port 6379, persistent named volume
- **`agent`** — the .NET Agent built from `Dockerfile`, connects to Redis at `redis:6379` and mGBA at `host.docker.internal`

Environment variables for the Agent container:
- `REDIS_CONNECTION` (default: `redis:6379`) — DI singleton connection
- `REDIS_HOST` / `REDIS_PORT` (default: `redis` / `6379`) — `RedisExperienceRepository` connection
- CLI args: `--host host.docker.internal --port 12345 --agent-index 0`

### Manual host-native run (fallback / advanced)

- Requires: .NET 10 SDK, a running Redis instance on `localhost:6379`, mGBA 0.10.5 with `mgba_socket.lua` loaded against a Pokémon Red/FireRed ROM.
- Build: `dotnet build src/PokemonRedRL.sln`
- Run the agent: `dotnet run --project src/PokemonRedRL.Agent`
- Run with custom Redis: `REDIS_CONNECTION=localhost:6379 REDIS_HOST=localhost REDIS_PORT=6379 dotnet run --project src/PokemonRedRL.Agent`
- Run with custom mGBA host: `dotnet run --project src/PokemonRedRL.Agent -- --host 127.0.0.1 --port 12345`
- There is currently no CI workflow in `.github/` — builds/tests are run locally.

## Project Context Sources

Generic Copilot agents must load project-specific facts from this section and the referenced documents; do not copy this project's stack, paths, risks, metrics, or status into reusable persona files. When reusing the agent files in another repository, adapt this section and the repository's instructions only.

`_bmad/config.toml [paths]` is the authoritative document/path map. It covers repository instructions, agents, prompts and skills, project state and overview, codebase/workflow maps, ADRs, Initiative/Epic/Story records and archives, solution entry point, and brainstorm/spec/retrospective/UX artifacts. `[ids]` defines separate stable sequences for work items, ADRs, and brainstorms; `docs/WORK_ITEMS.md` owns ID allocation and `docs/PROJECT_SPEC.md` records decision artifact status. Resolve exact paths and ID policy there rather than duplicating them in reusable agents or procedures. Repository rules, stack, build/test commands, and verified engineering constraints live in this file.

Agents should read only the mapped sources relevant to the request. The configured work-items file is the status source of truth; source code remains authoritative for implementation behavior.

## Agentic workflow for this repo (BMAD-adapted)

This project uses a **BMAD-adapted workflow** (Breakthrough Method for Agile Ai Driven Development) through GitHub Copilot prompts, project skills, and agents. Start or resume work with `start-flow` on a supported surface; the concise end-to-end guide is [docs/BMAD-WORKFLOW.md](../docs/BMAD-WORKFLOW.md). The full VS Code prompts are retained; skills contain the same procedures. After changing a prompt, run `pwsh -NoProfile -File tools/bmad/Sync-Skills.ps1 -Write` and then `pwsh -NoProfile -File tools/bmad/Sync-Skills.ps1` to update and verify all pairs. Review the resulting changes and approval gates. No ForgeAI runtime, `vsdlc`, MCP server, tracker integration, or external BMAD package is required.

The workflow has these phases:

```mermaid
flowchart LR
    S["Start / Resume<br/>start-flow"] --> D["Decompose<br/>bmad-decompose"]
    D -->|"Initiative / Epic children"| S
    S -->|"Quick Story / Bug"| B["🔨 Build<br/>bmad-build"]
    S -->|"Full Story"| P["📋 Plan<br/>bmad-plan"]
    P --> A["Architecture<br/>bmad-architecture"]
    A --> B
    B --> R["✅ Review<br/>bmad-review"]
    R --> AR["Archive record<br/>bmad-archive"]
    AR --> M["💾 Commit<br/>bmad-commit"]
    M --> G["Merge upward<br/>bmad-merge"]
    G --> L["🔄 Learn (optional)<br/>bmad-retrospective"]
```

### Quick Reference

| Phase | Prompt | Agent Persona | Output |
|---|---|---|---|
| Start / Resume | `/start-flow` | Routes to the next phase | Existing plan or next BMAD phase |
| Help / Status | `/bmad-help` | Reads PROJECT_SPEC, branch, and active artifacts | Current phase and one next action |
| Decompose | `/bmad-decompose` | Analyst / PM | Initiative → Epics or Epic → User Stories |
| Brainstorm (optional) | `/bmad-brainstorm` | Mary (Analyst) | `_bmad-output/brainstorm-<topic>.md` for unclear ideas only |
| Plan | `/bmad-plan` | John (PM) / Winston (Architect) | `docs/stories/S<n>-<slug>.md` or `_bmad-output/spec-S<n>-<slug>/` |
| Correct Course | `/bmad-correct-course` | John (PM) / Winston (Architect) | Impact analysis and approved plan revision |
| Test Design (optional) | `/bmad-test-design` | Quinn (QA) | Risk-based verification strategy in the plan |
| UX Design (optional) | `/bmad-ux` | Sally (UX Designer) | Approved WPF interaction contract for material UI changes |
| Build | `/bmad-build` | Amelia (Developer) | Code changes |
| Acceptance Review | `/bmad-review` | Quinn (QA) | Required plan/verification acceptance gate |
| Archive | `/bmad-archive` | — | Archive completed work with the canonical record for its planning depth; do not commit |
| Commit | `/bmad-commit` | Pat (Product Owner) | Commit reviewed implementation plus archive changes |
| Merge | `/bmad-merge` | — | Merge the archived branch into its immediate parent |
| PM slice sync | `/bmad-pm-sync` | — | Synchronize an explicitly user-approved planning checkpoint without closing its Initiative |
| Code Review (optional) | `/bmad-code-review` | Quinn (QA) | Additional correctness/performance/security/testability audit |
| Architecture | `/bmad-architecture` | Winston (Architect) | `docs/adr/ADR-<nnnn>-<slug>.md` |
| Retrospective | `/bmad-retrospective` | — | `_bmad-output/retro-<slug>.md` |

`/bmad-review` is the required plan-acceptance gate. `/bmad-code-review` is an optional additional source-level audit for correctness, performance, security, and testability; it does not replace or automatically repeat the required review.

### Planning Depths

| Depth | When | Prompts |
|---|---|---|
| **Quick Flow** | Well-understood User Story; Bugs always use Quick | `/bmad-build` (spec; optional `/bmad-ux` for unclear UI and `/bmad-test-design` for high-risk verification) → `/bmad-review` → `/bmad-archive` → `/bmad-commit` → `/bmad-merge` |
| **Full Flow** | User Story with requirements/architecture to settle first | `/bmad-plan` → optional `/bmad-ux` for unclear UI → `/bmad-architecture` → optional `/bmad-test-design` for high risk → `/bmad-build` → `/bmad-review` → `/bmad-archive` → `/bmad-commit` → `/bmad-merge` |
| **Initiative/Epic** | Strategic scope or parent-level decomposition | `/bmad-decompose`; child Epics/Stories each start their own branch with `/start-flow` |

### Agent Personas

Load a persona by reading its file from `.github/agents/`:

| Agent | File | Icon | Role |
|---|---|---|---|
| Amelia (Developer) | `.github/agents/amelia-dev.agent.md` | 💻 | Implements code strictly to spec, test-first discipline |
| John (PM) | `.github/agents/john-pm.agent.md` | 📋 | Creates plans, specs, user stories; outcome-driven |
| Winston (Architect) | `.github/agents/winston-architect.agent.md` | 🏗️ | Designs components, data flow, ADRs; trade-offs over verdicts |
| Mary (Analyst) | `.github/agents/mary-analyst.agent.md` | 📊 | Brainstorms, researches, pre-mortems; evidence-based |
| Sally (UX Designer) | `.github/agents/sally-ux.agent.md` | 🎨 | Designs researcher-facing UI/UX for ControlPanel; human-centered |
| Pat (Product Owner) | `.github/agents/pat-po.agent.md` | 📌 | Owns backlog, priorities, scope decisions; value-maximizing |
| Quinn (QA) | `.github/agents/quinn-qa.agent.md` | 🧪 | Verifies quality, catches regressions, designs test scenarios |

### BMAD Configuration

- `_bmad/config.toml` — project configuration (output folders, active initiative, language)
- `_bmad/custom/` — team/personal overrides (survives updates)
- `_bmad-output/` — generated BMAD artifacts (briefs, PRDs, specs, retrospectives, brainstorms)

### Spec Law (applies to all plans)

Every plan (standard/full depth) must satisfy:
1. Each capability has both `intent` (WHAT) and `success signal` (how to verify)
2. Intents describe WHAT, not HOW — implementation goes in Steps
3. Constraints actually bend design decisions — decoration gets removed
4. Non-goals are explicit — at least one
5. Success signal is concrete enough to test against
6. Capability IDs are stable and unique — never reused or renumbered
7. Every load-bearing claim from the input lands in the plan
8. Lean prose — every sentence carries load-bearing content

### Memlog (full depth plans)

Full-depth plans (`_bmad-output/spec-<slug>/`) include a `.memlog.md` — an append-only, chronological decision log. Format: `<timestamp> | <type> | <text>`. Types: `decision`, `constraint`, `capability`, `assumption`, `question`, `direction`, `note`, `event`. Never edit or reorder existing entries — only append.

### Key Rules

1. **Never skip planning** for multi-step or architecturally-risky changes
2. **Build after each step** — `dotnet build src/PokemonRedRL.sln`
3. **Update `docs/CODEBASE_MAP.md`** when files are added/removed/moved
4. **Match existing file language** — Russian comments stay Russian; new files default to English. All docs, specs, plans, and configs are in English.
5. **Tensor safety** — wrap TorchSharp tensors in `using`/`DisposeScope`
6. **Never push without authorization** — the standing delegation covers ordinary child and immediate-parent pushes in Automated mode; Manual mode requires explicit confirmation. Never force-push or override actual permissions.
7. **Self-validate plans** against Spec Law before presenting
8. **Evidence-based retrospectives** — every finding links to a commit, file, or event
9. **Keep `docs/PROJECT_SPEC.md` in sync** — every BMAD phase updates it at its checkpoint (see each prompt's "Update PROJECT_SPEC.md" step). Task statuses use these exact values: `✅ Done`, `🔄 In Progress`, `🔜 Next`, `⬜ Planned`, `⏸️ Blocked`, `❌ Cancelled`. Never reuse or renumber task IDs.
10. **Read `docs/PROJECT_SPEC.md` first** — before any task, check the active Initiative, child Epics/Stories, completed work, and open risks to avoid duplicating work or repeating known mistakes.
