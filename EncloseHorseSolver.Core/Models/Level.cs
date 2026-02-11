using System.Collections.Generic;

namespace EncloseHorseSolver.Core.Models;

public class Level
{
    public int Cols { get; init; }
    public int Rows { get; init; }
    public int[] Terrain { get; init; } // 0 = grass, 1 = water
    public bool[] Walls { get; init; }
    public bool[] Cherries { get; init; }
    public bool[] Gems { get; init; }
    public bool[] Skulls { get; init; }
    public int?[] Portals { get; init; }
    public int HorseIdx { get; init; }
    public int Budget { get; init; }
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
