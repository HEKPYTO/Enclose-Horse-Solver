using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EncloseHorseSolver.Core.Models;
using EncloseHorseSolver.Core.Parsers;
using EncloseHorseSolver.Core.Services;
using EncloseHorseSolver.Core.Solvers;

namespace EncloseHorseSolver.CLI;

public class AutoSolver
{
    private const string SolvedFile = "solved_levels.txt";
    private readonly HorseClient _client;
    private readonly ConcurrentDictionary<string, bool> _solved;
    private readonly object _fileLock = new object();

    public AutoSolver(HorseClient client)
    {
        _client = client;
        _solved = new ConcurrentDictionary<string, bool>();
        LoadSolved();
    }

    private void LoadSolved()
    {
        if (File.Exists(SolvedFile))
        {
            var lines = File.ReadAllLines(SolvedFile);
            foreach (var line in lines)
            {
                var parts = line.Split('|');
                if (parts.Length > 0)
                {
                    _solved[parts[0].Trim()] = true;
                }
            }
        }
        Console.WriteLine($"Loaded {_solved.Count} previously solved levels.");
    }

    private void MarkSolved(string levelId, long localScore, object serverScore, string status)
    {
        string entry = $"{levelId} | Solver: {localScore} | Server: {serverScore} | {status}";
        lock (_fileLock)
        {
            File.AppendAllText(SolvedFile, entry + Environment.NewLine);
        }
        _solved[levelId] = true;
    }

    public async Task RunAsync(int concurrency, string username)
    {
        if (!string.IsNullOrEmpty(username))
        {
            _client.SetPlayerName(username);
        }

        int pageNum = 1;
        int totalProcessed = 0;
        var parser = new MapParser();
        var solver = new SatSolver();

        var options = new ParallelOptions { MaxDegreeOfParallelism = concurrency };

        while (true)
        {
            Console.WriteLine($"Fetching levels page {pageNum}...");
            var page = await _client.FetchCommunityPageAsync(pageNum);

            if (page == null || page.levels == null || page.levels.Count == 0)
            {
                Console.WriteLine($"No more levels found on page {pageNum}. Stopping.");
                break;
            }

            var newLevels = page.levels
                .Where(l => l.id != null && !_solved.ContainsKey(l.id))
                .ToList();

            if (newLevels.Count == 0)
            {
                Console.WriteLine($"Page {pageNum}: all {page.levels.Count} levels already solved.");
            }
            else
            {
                Console.WriteLine($"Page {pageNum}: processing {newLevels.Count}/{page.levels.Count} unsolved levels...");

                await Parallel.ForEachAsync(newLevels, options, async (lvl, ct) =>
                {
                    if (lvl.id == null) return;

                    try
                    {
                        var fullLevel = await _client.FetchLevelAsync(lvl.id);
                        if (fullLevel == null || fullLevel.map == null) return;

                        var levelModel = parser.Parse(fullLevel.map, fullLevel.budget);
                        var solution = solver.Solve(levelModel);

                        if (solution.WallIndices.Count == 0 && solution.Score == 0)
                        {
                            Console.WriteLine($"[{lvl.id}] No solution found");
                            return;
                        }

                        Console.WriteLine($"[{lvl.id}] Solved (Score: {solution.Score})");

                        var result = await _client.SubmitSolutionAsync(lvl.id, solution.WallIndices);
                        if (result != null)
                        {
                            var serverScore = result.score ?? "?";
                            Console.WriteLine($"[{lvl.id}] Submitted as '{_client.PlayerName}'. Server score: {serverScore}");

                            string status = "OPTIMAL";
                            if (serverScore.ToString() != solution.Score.ToString())
                            {
                                status = "DIFF";
                            }
                            MarkSolved(lvl.id, solution.Score, serverScore, status);
                            Interlocked.Increment(ref totalProcessed);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[{lvl.id}] Error: {ex.Message}");
                    }
                });
            }

            if (page.hasMore == false)
            {
                Console.WriteLine("No more pages available.");
                break;
            }

            pageNum++;
        }

        Console.WriteLine($"Done. Processed {totalProcessed} new levels.");
    }
}
