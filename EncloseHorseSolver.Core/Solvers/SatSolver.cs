using System;
using System.Collections.Generic;
using System.Linq;
using Google.OrTools.Sat;
using EncloseHorseSolver.Core.Models;

namespace EncloseHorseSolver.Core.Solvers;

public class SatSolver
{
    public Solution Solve(Level level, double timeLimitSeconds = 30.0)
    {
        var model = new CpModel();
        int n = level.Size;

        // Identify toggleable cells (can place wall)
        var toggleable = new List<int>();
        for (int i = 0; i < n; i++)
        {
            if (i != level.HorseIdx && level.Terrain[i] != 1 && 
                !level.Cherries[i] && !level.Gems[i] && !level.Skulls[i] && 
                !level.Portals[i].HasValue)
            {
                toggleable.Add(i);
            }
        }
        var toggleableSet = new HashSet<int>(toggleable);

        // Variables
        var wall = new Dictionary<int, BoolVar>();
        foreach (int i in toggleable)
        {
            wall[i] = model.NewBoolVar($"wall_{i}");
        }

        // Budget constraint
        model.Add(LinearExpr.Sum(wall.Values) <= level.Budget);

        // Enclosed variables
        var nonWater = Enumerable.Range(0, n).Where(i => level.Terrain[i] != 1).ToList();
        var enclosed = new Dictionary<int, BoolVar>();
        foreach (int i in nonWater)
        {
            enclosed[i] = model.NewBoolVar($"enc_{i}");
        }

        // Horse is enclosed
        model.Add(enclosed[level.HorseIdx] == 1);

        // Constraints
        foreach (int i in nonWater)
        {
            // If wall, then not enclosed
            if (toggleableSet.Contains(i))
            {
                 model.Add(enclosed[i] == 0).OnlyEnforceIf(wall[i]);
            }

            // Edge constraints
            if (level.IsEdge(i))
            {
                if (toggleableSet.Contains(i))
                {
                    model.Add(enclosed[i] == 0).OnlyEnforceIf(wall[i].Not());
                }
                else if (i != level.HorseIdx)
                {
                    model.Add(enclosed[i] == 0);
                }
            }
        }

        // Propagation
        foreach (int i in nonWater)
        {
            if (!enclosed.ContainsKey(i)) continue;

            if (level.Adjacency.TryGetValue(i, out var neighbors))
            {
                foreach (int j in neighbors)
                {
                    if (!enclosed.ContainsKey(j)) continue;

                    bool hasWallI = wall.ContainsKey(i);
                    bool hasWallJ = wall.ContainsKey(j);

                    if (hasWallI && hasWallJ)
                    {
                        model.Add(enclosed[j] >= enclosed[i] - wall[j]).OnlyEnforceIf(wall[i].Not());
                        model.Add(enclosed[i] >= enclosed[j] - wall[i]).OnlyEnforceIf(wall[j].Not());
                    }
                    else if (hasWallI)
                    {
                        model.Add(enclosed[j] >= enclosed[i]).OnlyEnforceIf(wall[i].Not());
                        model.Add(enclosed[i] >= enclosed[j] - wall[i]);
                    }
                    else if (hasWallJ)
                    {
                        model.Add(enclosed[j] >= enclosed[i] - wall[j]);
                        model.Add(enclosed[i] >= enclosed[j]).OnlyEnforceIf(wall[j].Not());
                    }
                    else
                    {
                        model.Add(enclosed[j] >= enclosed[i]);
                        model.Add(enclosed[i] >= enclosed[j]);
                    }
                }
            }
        }

        AddConnectivity(model, level, enclosed, wall, toggleableSet, nonWater);

        // Objective
        var objTerms = new List<LinearExpr>();
        foreach (int i in nonWater)
        {
            if (enclosed.ContainsKey(i))
            {
                objTerms.Add(enclosed[i] * level.GetWeight(i));
            }
        }
        model.Maximize(LinearExpr.Sum(objTerms));

        // Solve
        var solver = new CpSolver();
        solver.StringParameters = $"max_time_in_seconds:{timeLimitSeconds},num_workers:8";
        
        var status = solver.Solve(model);

        if (status == CpSolverStatus.Optimal || status == CpSolverStatus.Feasible)
        {
            var placedWalls = toggleable.Where(i => solver.Value(wall[i]) == 1).ToList();
            var enclosedCells = nonWater.Where(i => enclosed.ContainsKey(i) && solver.Value(enclosed[i]) == 1).ToHashSet();
            long score = (long)solver.ObjectiveValue;

            // Verify
            var (verifiedScore, verifiedEnclosed) = BfsVerify(level, placedWalls);
            if (verifiedScore != score)
            {
                Console.WriteLine($"WARNING: Solver score {score} != BFS verified score {verifiedScore}");
                score = verifiedScore;
                enclosedCells = verifiedEnclosed;
            }

            return new Solution(placedWalls, score, enclosedCells, status.ToString());
        }

        return new Solution(new List<int>(), 0, new HashSet<int>(), status.ToString());
    }

    private void AddConnectivity(CpModel model, Level level, Dictionary<int, BoolVar> enclosed, Dictionary<int, BoolVar> wall, HashSet<int> toggleableSet, List<int> nonWater)
    {
        int horse = level.HorseIdx;
        int maxDist = level.Size;

        var dist = new Dictionary<int, IntVar>();
        foreach (int i in nonWater)
        {
            if (enclosed.ContainsKey(i))
            {
                dist[i] = model.NewIntVar(0, maxDist, $"dist_{i}");
            }
        }

        model.Add(dist[horse] == 0);

        foreach (int i in nonWater)
        {
            if (!dist.ContainsKey(i) || i == horse) continue;

            if (level.Adjacency.TryGetValue(i, out var neighbors))
            {
                var validParents = neighbors.Where(j => dist.ContainsKey(j)).ToList();
                
                if (validParents.Count == 0)
                {
                    model.Add(enclosed[i] == 0);
                    continue;
                }

                var parentVars = new List<BoolVar>();
                foreach (int j in validParents)
                {
                    var p = model.NewBoolVar($"par_{i}_{j}");
                    parentVars.Add(p);

                    model.Add(enclosed[j] == 1).OnlyEnforceIf(p);
                    model.Add(dist[i] == dist[j] + 1).OnlyEnforceIf(p);

                    if (toggleableSet.Contains(j))
                    {
                        model.Add(wall[j] == 0).OnlyEnforceIf(p);
                    }
                    if (toggleableSet.Contains(i))
                    {
                        model.Add(wall[i] == 0).OnlyEnforceIf(p);
                    }
                }

                model.Add(LinearExpr.Sum(parentVars) == 1).OnlyEnforceIf(enclosed[i]);
                model.Add(LinearExpr.Sum(parentVars) == 0).OnlyEnforceIf(enclosed[i].Not());
            }
        }
    }

    public (long Score, HashSet<int> Enclosed) BfsVerify(Level level, List<int> wallIndices)
    {
        var wallSet = new HashSet<int>(wallIndices);
        var queue = new Queue<int>();
        queue.Enqueue(level.HorseIdx);
        var visited = new HashSet<int> { level.HorseIdx };
        bool escaped = false;

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            if (level.IsEdge(current))
            {
                escaped = true;
            }

            if (level.Adjacency.TryGetValue(current, out var neighbors))
            {
                foreach (int neighbor in neighbors)
                {
                    if (!visited.Contains(neighbor) && !wallSet.Contains(neighbor) && level.Terrain[neighbor] != 1)
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }
        }

        if (escaped)
        {
            return (0, new HashSet<int>());
        }

        long score = 0;
        foreach (int cell in visited)
        {
            score += level.GetWeight(cell);
        }

        return (score, visited);
    }
}
