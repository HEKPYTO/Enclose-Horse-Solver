using System.CommandLine;
using EncloseHorseSolver.CLI;
using EncloseHorseSolver.Core.Models;
using EncloseHorseSolver.Core.Parsers;
using EncloseHorseSolver.Core.Services;
using EncloseHorseSolver.Core.Solvers;

var dateOption = new Option<string>("--date", "Date in YYYY-MM-DD format (default: today)");
var submitOption = new Option<bool>("--submit", "Submit solution to server");
var levelIdOption = new Option<string>("--level-id", "Specific level ID to solve");
var infoOption = new Option<bool>("--info", "Show player info");
var setUsernameOption = new Option<string>("--set-username", "Set player username");
var setPlayerIdOption = new Option<string>("--set-player-id", "Set player ID manually");

var rootCommand = new RootCommand("Enclose Horse Solver");
rootCommand.Add(dateOption);
rootCommand.Add(submitOption);
rootCommand.Add(levelIdOption);
rootCommand.Add(infoOption);
rootCommand.Add(setUsernameOption);
rootCommand.Add(setPlayerIdOption);

var autoSolveCommand = new Command("autosolve", "Batch solve community levels");
var concurrencyOption = new Option<int>("--concurrency", () => 3, "Parallel workers");
var usernameOption = new Option<string>("--username", "Submit under a username");
autoSolveCommand.Add(concurrencyOption);
autoSolveCommand.Add(usernameOption);

autoSolveCommand.SetHandler(async (concurrency, username) =>
{
    var client = new HorseClient();
    var autoSolver = new AutoSolver(client);
    await autoSolver.RunAsync(concurrency, username);
}, concurrencyOption, usernameOption);

rootCommand.Add(autoSolveCommand);

rootCommand.SetHandler(async (date, submit, levelId, info, username, playerId) =>
{
    var client = new HorseClient();

    if (!string.IsNullOrEmpty(username))
    {
        client.SetPlayerName(username);
        Console.WriteLine($"Username set to: {username}");
        return;
    }

    if (!string.IsNullOrEmpty(playerId))
    {
        client.SetPlayerId(playerId);
        Console.WriteLine($"Player ID set to: {playerId}");
        return;
    }

    if (info)
    {
        Console.WriteLine($"Player ID:   {client.PlayerId}");
        Console.WriteLine($"Player Name: {client.PlayerName ?? "Unknown"}");
        return;
    }

    DailyPuzzle? puzzle = null;
    if (!string.IsNullOrEmpty(levelId))
    {
        Console.WriteLine($"Fetching level {levelId}...");
        puzzle = await client.FetchLevelAsync(levelId);
    }
    else
    {
        string d = string.IsNullOrEmpty(date) ? DateTime.Today.ToString("yyyy-MM-dd") : date;
        Console.WriteLine($"Fetching daily puzzle for {d}...");
        puzzle = await client.FetchDailyAsync(d);
    }

    if (puzzle == null || puzzle.map == null || puzzle.id == null)
    {
        Console.WriteLine("Failed to fetch puzzle.");
        return;
    }

    Console.WriteLine($"Level: {puzzle.name ?? "Unknown"} (Day {puzzle.dayNumber}, ID: {puzzle.id})");
    Console.WriteLine($"Budget: {puzzle.budget} walls");
    Console.WriteLine("RAW_MAP_START");
    Console.WriteLine(puzzle.map);
    Console.WriteLine("RAW_MAP_END");
    Console.WriteLine();

    var parser = new MapParser();
    var level = parser.Parse(puzzle.map, puzzle.budget);

    Console.WriteLine($"Grid: {level.Cols}x{level.Rows} ({level.Size} cells)");
    Console.WriteLine($"Horse at index {level.HorseIdx} (row {level.HorseIdx / level.Cols}, col {level.HorseIdx % level.Cols})");

    var solver = new SatSolver();
    Console.WriteLine("Solving...");

    var solution = solver.Solve(level);

    Console.WriteLine($"Status: {solution.Status}");
    Console.WriteLine($"Score: {solution.Score}");
    Console.WriteLine($"Walls placed: {solution.WallIndices.Count}/{puzzle.budget}");
    Console.WriteLine($"Enclosed cells: {solution.EnclosedCells.Count}");
    Console.WriteLine();

    Visualize(level, solution);
    Console.WriteLine();

    if (submit)
    {
        Console.WriteLine("Submitting solution...");
        var result = await client.SubmitSolutionAsync(puzzle.id, solution.WallIndices);
        if (result != null)
        {
            Console.WriteLine($"Server confirmed score: {result.score}");
            if (result.stats != null)
            {
                Console.WriteLine($"Play count: {result.stats.playCount}");
                Console.WriteLine($"Optimal score: {result.stats.optimalScore}");
            }
        }
    }
    else
    {
        Console.WriteLine("Dry run — use --submit to submit.");
    }

}, dateOption, submitOption, levelIdOption, infoOption, setUsernameOption, setPlayerIdOption);

await rootCommand.InvokeAsync(args);

void Visualize(Level level, Solution solution)
{
    var wallSet = new HashSet<int>(solution.WallIndices);
    Console.WriteLine("Solution grid (# = wall, * = enclosed):");
    for (int r = 0; r < level.Rows; r++)
    {
        for (int c = 0; c < level.Cols; c++)
        {
            int idx = r * level.Cols + c;
            char ch = '.';

            if (level.Terrain[idx] == 1) ch = '~';
            else if (wallSet.Contains(idx)) ch = '#';
            else if (level.Walls[idx]) ch = '#';
            else if (idx == level.HorseIdx) ch = 'H';
            else if (solution.EnclosedCells.Contains(idx))
            {
                if (level.Cherries[idx]) ch = 'C';
                else if (level.Gems[idx]) ch = 'G';
                else if (level.Skulls[idx]) ch = 'S';
                else if (level.Portals[idx].HasValue) ch = 'o';
                else ch = '*';
            }
            else
            {
                if (level.Cherries[idx]) ch = 'c';
                else if (level.Gems[idx]) ch = 'g';
                else if (level.Skulls[idx]) ch = 's';
                else if (level.Portals[idx].HasValue) ch = 'p';
                else ch = '.';
            }
            Console.Write(ch);
        }
        Console.WriteLine();
    }
}
