# Enclose Horse Solver

> Optimal solver for the daily puzzle game [Enclose Horse](https://enclosehorse.com), built with .NET 10 and Google OR-Tools CP-SAT.

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)
![Build](https://img.shields.io/badge/build-passing-brightgreen)
![License](https://img.shields.io/badge/license-MIT-blue)

## Overview

Given a grid with a horse, obstacles, collectables, and a wall budget, the goal is to enclose the horse inside the highest-scoring region. This solver uses **Constraint Programming (CP-SAT)** to provably find the maximum-score solution, handling every game mechanic:

| Element | Symbol | Score effect |
|---------|--------|-------------|
| Grass | `.` | +1 |
| Cherry | `C` | +4 (1 + bonus 3) |
| Gem | `G` | +11 (1 + bonus 10) |
| Skull | `S` | −4 (1 − penalty 5) |
| Water | `~` | impassable |
| Wall | `W` / `#` | blocks movement |
| Portal | `0`–`9`, `a`–`z` | teleportation pair |

## Features

- **Provably optimal solutions** via CP-SAT with multi-worker parallel search
- **Full game mechanic support** — walls, water, portals, scoring items, connectivity
- **BFS post-verification** — every solver result is cross-checked against a flood-fill for correctness
- **Daily puzzle solver** — fetches today's puzzle automatically from the API
- **Batch autosolve** — parallel community-level solver with progress tracking
- **Leaderboard submission** — submit solutions directly with a persistent player identity
- **ASCII visualization** — instant visual feedback on the solved grid

## Project Structure

```
EncloseHorseSolver.sln
├── EncloseHorseSolver.Core/       # Solver engine, parser, API client, models
│   ├── Models/                    # Level, Solution, API DTOs
│   ├── Parsers/                   # Map text → Level
│   ├── Services/                  # HorseClient (HTTP API)
│   └── Solvers/                   # SatSolver (CP-SAT + BFS verify)
├── EncloseHorseSolver.CLI/        # Command-line interface
│   ├── Program.cs                 # Root command + options
│   └── AutoSolver.cs              # Batch community-level solver
└── EncloseHorseSolver.Tests/      # xUnit test suite
    ├── Parsers/                   # Map parsing tests
    └── Solvers/                   # Solver correctness tests (21 tests)
```

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Git (for pre-commit hooks)

## Getting Started

**Clone and build:**
```bash
git clone https://github.com/HEKPYTO/Enclose-Horse-Solver.git
cd Enclose-Horse-Solver
git config core.hooksPath .githooks   # enable pre-commit hooks (once)
dotnet build EncloseHorseSolver.sln
```

**Run tests:**
```bash
dotnet test EncloseHorseSolver.Tests/
```

## CLI Usage

```bash
# Solve today's puzzle (dry run — no submission)
dotnet run --project EncloseHorseSolver.CLI/

# Solve and submit to leaderboard
dotnet run --project EncloseHorseSolver.CLI/ -- --submit

# Solve a specific date
dotnet run --project EncloseHorseSolver.CLI/ -- --date 2026-02-10

# Solve a specific community level by ID
dotnet run --project EncloseHorseSolver.CLI/ -- --level-id <id>

# Batch solve all community levels (5 parallel workers)
dotnet run --project EncloseHorseSolver.CLI/ -- autosolve --concurrency 5

# Player identity management
dotnet run --project EncloseHorseSolver.CLI/ -- --info
dotnet run --project EncloseHorseSolver.CLI/ -- --set-username YourName
```

### Solution Visualization

```
. = open grass    ~ = water         # = wall (placed or existing)
H = horse         * = enclosed      o = enclosed portal
C/G/S = enclosed item               c/g/s = open (not enclosed) item
```

Example output for a solved puzzle:

```
~~***~~~***~.
*****~****~~.
~******~~~~..
~~**~~~~~..
...
```

## Configuration

Player identity is stored in `config.json` (auto-created, git-ignored):

```json
{
  "PlayerId": "a1b2c3d4e5f6g7h8",
  "PlayerName": "YourName"
}
```

A random 16-character `PlayerId` is generated on first run if absent.

## Code Quality

```bash
# Format (enforces .editorconfig rules)
dotnet format EncloseHorseSolver.sln

# Verify formatting without changing files
dotnet format EncloseHorseSolver.sln --verify-no-changes

# Full analyzer pass
dotnet build -p:EnforceCodeStyleInBuild=true -p:AnalysisMode=All
```

All three projects compile with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.

### Pre-commit Hook

The `.githooks/pre-commit` hook runs automatically before every commit:

1. **Format check** — `dotnet format --verify-no-changes`
2. **Test gate** — `dotnet test` (all 21 tests must pass)

Enable once after cloning:
```bash
chmod +x .githooks/pre-commit
git config core.hooksPath .githooks
```

## How the Solver Works

1. **Parse** — `MapParser` converts the raw map string into a `Level` with adjacency graph (4-directional + portal teleportation).
2. **Model** — `SatSolver` builds a CP-SAT model:
   - Boolean `wall[i]` — whether to place a new wall at cell `i`
   - Boolean `enclosed[i]` — whether cell `i` is enclosed with the horse
   - Integer `dist[i]` — BFS distance from horse (enforces connected enclosure)
   - Constraints: budget limit, edge cells open, walls block enclosure, tree-rooted connectivity
   - Objective: maximise `Σ enclosed[i] × weight[i]`
3. **Solve** — OR-Tools CP-SAT with 8 workers and a 30 s time limit.
4. **Verify** — `BfsVerify` flood-fills from the horse using the placed walls. If the horse can reach the boundary, score is 0; otherwise the reachable region is the final answer.
