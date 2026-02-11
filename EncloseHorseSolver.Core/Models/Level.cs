using System.Collections.Generic;

namespace EncloseHorseSolver.Core.Models;

public class Level
{
    public required int Cols { get; init; }
    public required int Rows { get; init; }
    public required int[] Terrain { get; init; }
    public required bool[] Walls { get; init; }
    public required bool[] Cherries { get; init; }
    public required bool[] Gems { get; init; }
    public required bool[] Skulls { get; init; }
    public required int?[] Portals { get; init; }
    public required int HorseIdx { get; init; }
    public required int Budget { get; init; }
    public Dictionary<int, List<int>> Adjacency { get; set; } = new();

    public int Size => Cols * Rows;

    public bool IsEdge(int idx)
    {
        int col = idx % Cols;
        int row = idx / Cols;
        return col == 0 || col == Cols - 1 || row == 0 || row == Rows - 1;
    }

    public bool IsBlocked(int idx)
    {
        return Terrain[idx] == 1 || Walls[idx];
    }

    public bool IsGrass(int idx)
    {
        return Terrain[idx] == 0 && !Walls[idx];
    }

    public int GetWeight(int idx)
    {
        int w = 1;
        if (Cherries[idx]) w += 3;
        if (Gems[idx]) w += 10;
        if (Skulls[idx]) w -= 5;
        return w;
    }
}
