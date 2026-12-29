# Pokémon Red Reinforcement Learning Project

![Pokémon Red](https://img.icons8.com/color/96/000000/pokeball--v1.png)

<details>
<summary><b>📺 Demo</b></summary>

https://github.com/user-attachments/assets/f3ee559a-c1e2-43ba-a0c3-421530f84440

</details>

## Project Overview

This project implements a Reinforcement Learning (RL) agent that learns to play Pokémon Red (Game Boy) using the mGBA emulator. The system consists of three main components:

1. **Lua Script** - Acts as a bridge between the emulator and .NET application
2. **.NET Core 8.0 Application** - Main AI logic and model training
3. **TorchSharp** - Deep learning framework for the RL model

## Key Features

- 🕹️ Real-time interaction with Pokémon Red game in the mGBA emulator via Lua scripts
- 🧠 Custom DQN (Deep Q-Network) implementation using TorchSharp  
- 🔄 Experience replay buffer for stable training  
- 📊 State tracking including player position, HP, and map location  
- 🎮 Support for all 8 basic game actions (Up, Down, Left, Right, A, B, Start, Select)  

## Project Structure

    PokemonRedRL
    ├── PokemonRedRL.Agent      # Main application and RL agent
    ├── PokemonRedRL.Core       # Core emulator interaction logic
    │   ├── Emulator               
    │   └── Enums  
    ├── PokemonRedRL.DAL        
    ├── PokemonRedRL.Models     # Neural network models and training
    ├── PokemonRedRL.Utils      # Helpers
    └── scripts
        └── mgba_socket.lua     # Lua bridge script


## Technical Stack

| Component          | Technology             |
|--------------------|------------------------|
| Emulator           | mGBA 0.10.5            |
| Bridge             | Lua 5.4.7 + luasocket  |
| Core Application   | .NET 10.0              |
| Machine Learning   | TorchSharp             |
| Protocol           | Custom TCP             |

## Development Workflow

The repository's GitHub Copilot BMAD workflow starts at `/start-flow`. See [docs/BMAD-WORKFLOW.md](docs/BMAD-WORKFLOW.md) for the route from idea to reviewed commit and the commands available in this repository.

## Visual training checkpoints

Checkpointing is opt-in for the S11 visual-learning runtime. Append `--checkpoint-id <id>` to an otherwise valid visual-agent command to create a new checkpoint; startup refuses to replace an existing ID. Resume that checkpoint with `--checkpoint-id <id> --resume`. Checkpoints store compatible CPU learner/optimizer/RNG state under `data/checkpoints`, separately from Redis replay and shared weights; the visual agent saves after 500 successful updates, at episode boundaries, and on graceful shutdown. Docker Compose persists this directory in its own named volume; `docker compose down -v` removes it.
