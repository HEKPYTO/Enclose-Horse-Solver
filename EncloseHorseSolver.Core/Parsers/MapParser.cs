using System;
using System.Collections.Generic;
using EncloseHorseSolver.Core.Models;

namespace EncloseHorseSolver.Core.Parsers;

public class MapParser
{
    public Level Parse(string mapText, int budget)
    {
        var lines = mapText.Trim().Split('\n');
        int rows = lines.Length;
        int cols = lines[0].Length;

        int size = rows * cols;
        var terrain = new int[size];
        var walls = new bool[size];
        var cherries = new bool[size];
        var gems = new bool[size];
        var skulls = new bool[size];
        var portals = new int?[size];
        int horseIdx = -1;

        for (int r = 0; r < rows; r++)
        {
            var line = lines[r];
            for (int c = 0; c < cols; c++)
            {
                int idx = r * cols + c;
                char ch = c < line.Length ? line[c] : '.';

                int? portalId = ParsePortalChar(ch);

                if (ch == 'H')
                {
                    horseIdx = idx;
                }
                else if (ch == 'G')
                {
                    gems[idx] = true;
                }
                else if (ch == 'S')
                {
                    skulls[idx] = true;
                }
                else if (ch == 'C')
                {
                    cherries[idx] = true;
                }
                else if (ch == 'W')
                {
                    walls[idx] = true;
                }
                else if (ch == '~')
                {
                    terrain[idx] = 1; // Water
                }
                else if (portalId.HasValue)
                {
                    portals[idx] = portalId;
                }
            }
        }

        if (horseIdx == -1)
        {
            throw new ArgumentException("Map must contain exactly one horse (H)");
        }

        var level = new Level
        {
            Cols = cols,
            Rows = rows,
            Terrain = terrain,
            Walls = walls,
            Cherries = cherries,
            Gems = gems,
            Skulls = skulls,
            Portals = portals,
            HorseIdx = horseIdx,
            Budget = budget
        };

        level.Adjacency = BuildAdjacency(level);
        return level;
    }

    private int? ParsePortalChar(char ch)
    {
        if (ch >= '0' && ch <= '9') return ch - '0';
        if (ch >= 'a' && ch <= 'z') return ch - 'a' + 10;
        return null;
    }

    private Dictionary<int, List<int>> BuildAdjacency(Level level)
    {
        var adj = new Dictionary<int, List<int>>();
        var directions = new (int, int)[] { (-1, 0), (1, 0), (0, -1), (0, 1) };

        var portalGroups = new Dictionary<int, List<int>>();
        for (int i = 0; i < level.Size; i++)
        {
            if (level.Portals[i].HasValue)
            {
                int pid = level.Portals[i].Value;
                if (!portalGroups.ContainsKey(pid))
                {
                    portalGroups[pid] = new List<int>();
                }
                portalGroups[pid].Add(i);
            }
        }

        for (int i = 0; i < level.Size; i++)
        {
            if (level.Terrain[i] == 1 || level.Walls[i]) continue; // Skip water and walls

            adj[i] = new List<int>();
            int col = i % level.Cols;
            int row = i / level.Cols;

            foreach (var (dc, dr) in directions)
            {
                int nc = col + dc;
                int nr = row + dr;

                if (nc >= 0 && nc < level.Cols && nr >= 0 && nr < level.Rows)
                {
                    int j = nr * level.Cols + nc;
                    if (level.Terrain[j] != 1 && !level.Walls[j])
                    {
                        adj[i].Add(j);
                    }
                }
            }

            if (level.Portals[i].HasValue)
            {
                int pid = level.Portals[i].Value;
                foreach (int j in portalGroups[pid])
                {
                    if (j != i)
                    {
                        adj[i].Add(j);
                    }
                }
            }
        }

        return adj;
    }
}
