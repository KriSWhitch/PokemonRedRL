# Pokémon Red Reinforcement Learning Project

![Pokémon Red](https://img.icons8.com/color/96/000000/pokeball--v1.png)

<details>
<summary><b>📺 Demo</b></summary>

https://github.com/user-attachments/assets/f3ee559a-c1e2-43ba-a0c3-421530f84440

</details>

## Project Overview

This project trains and qualifies a Reinforcement Learning (RL) agent for Pokémon Red (Game Boy) using mGBA. The repository includes a legacy memory-based agent and a separate visual/history learning path; their qualification status and remaining gates are documented in [docs/PROJECT_SPEC.md](docs/PROJECT_SPEC.md) and [docs/WORK_ITEMS.md](docs/WORK_ITEMS.md).

The .NET 10 application communicates with mGBA through Lua and TCP. A Windows ControlPanel supports emulator supervision and visual diagnostics. The visual learner uses screenshots and permitted interaction history; RAM-derived evidence is isolated to environment-side progress logic and is not a policy input. Production progress rewards and termination remain disabled until their runtime qualification gates pass.

## Key Features

- 🕹️ Real-time interaction with Pokémon Red game in the mGBA emulator via Lua scripts
- 🧠 Separate legacy memory-based and visual/history DQN learning paths using TorchSharp
- 🔄 Versioned visual replay and supported disabled-reward checkpoints
- 👁️ Windows frame capture and preprocessing for the visual learner
- 📊 Fail-closed progress evidence and candidate milestones; production rewards remain gated
- 🎮 Support for all 8 basic game actions (Up, Down, Left, Right, A, B, Start, Select)  

## Technical Stack

| Component          | Technology             |
|--------------------|------------------------|
| Emulator           | mGBA 0.10.5 baseline; selected runtime builds require qualification |
| Bridge             | Lua 5.4.7 + luasocket  |
| Core Application   | .NET 10.0              |
| Machine Learning   | TorchSharp 0.107.0      |
| Protocol           | Custom TCP             |

See [docs/CODEBASE_MAP.md](docs/CODEBASE_MAP.md) for the current project and file layout.

## Development Workflow

The repository's GitHub Copilot BMAD workflow starts at `/start-flow`. See [docs/BMAD-WORKFLOW.md](docs/BMAD-WORKFLOW.md) for the route from idea to reviewed commit and the commands available in this repository.

## Visual training checkpoints

Checkpointing is opt-in for the S11 visual-learning runtime. Append `--checkpoint-id <id>` to an otherwise valid visual-agent command to create a new checkpoint; startup refuses to replace an existing ID. Resume that checkpoint with `--checkpoint-id <id> --resume`. Checkpoints store compatible CPU learner/optimizer/RNG state under `data/checkpoints`, separately from Redis replay and shared weights; the visual agent saves after 500 successful updates, at episode boundaries, and on graceful shutdown. Docker Compose persists this directory in its own named volume; `docker compose down -v` removes it.
