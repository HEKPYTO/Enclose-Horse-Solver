# Enclose Horse Solver

A Practice of .NET 9.0 solver for the daily puzzle game [Enclose Horse](https://enclosehorse.com).

This project ports the original logic to C# using Google OR-Tools CP-SAT solver, offering type safety, performance, and cross-platform compatibility.

## Features

*   **Optimal Solutions**: Uses Constraint Programming (CP-SAT) to provably find the maximum scoring solution.
*   **Complete Game Support**: Handles all mechanics:
    *   Walls, Water, Grass
    *   Cherries (+3), Gems (+10), Skulls (-5)
    *   Portals (teleportation)
    *   Connectivity constraints (Horse must reach all enclosed cells)
*   **Robust CLI**:
    *   Solve today's puzzle automatically.
    *   Batch solve community levels (`autosolve`).
    *   Submit solutions directly to the leaderboard.
*   **Visual Output**: ASCII-based grid visualization of the solution.

## Project Structure

*   **`EncloseHorseSolver.Core`**: Business logic, API client, Parser, and Solver engine.
*   **`EncloseHorseSolver.CLI`**: Command-line interface.
*   **`EncloseHorseSolver.Tests`**: Comprehensive unit tests ensuring correctness.

## Requirements

*   .NET 9.0 SDK
*   Git (for pre-commit hooks)

## Usage

Build the project:
```bash
dotnet build EncloseHorseSolver.sln
```

Run the CLI:
```bash
# Solve today's puzzle (dry run)
dotnet run --project EncloseHorseSolver.CLI/EncloseHorseSolver.CLI.csproj

# Solve and submit
dotnet run --project EncloseHorseSolver.CLI/EncloseHorseSolver.CLI.csproj -- --submit

# Solve specific date
dotnet run --project EncloseHorseSolver.CLI/EncloseHorseSolver.CLI.csproj -- --date 2026-02-10

# Batch solve community levels (e.g., 5 concurrent workers)
dotnet run --project EncloseHorseSolver.CLI/EncloseHorseSolver.CLI.csproj -- autosolve --concurrency 5
```

## Testing & Quality

Run the test suite:
```bash
dotnet test EncloseHorseSolver.Tests/EncloseHorseSolver.Tests.csproj
```

Format code:
```bash
dotnet format EncloseHorseSolver.sln
```

### Pre-commit Hooks

This project uses Git hooks to ensure code quality before every commit.

To enable the hooks (run once):
```bash
chmod +x .githooks/pre-commit
git config core.hooksPath .githooks
```

The pre-commit hook will automatically run:
1.  **Code Format Check**: Ensures code follows the `.editorconfig` rules.
2.  **Unit Tests**: Validates that all tests pass.

If any check fails, the commit will be aborted. You can skip checks (not recommended) with `git commit --no-verify`.
