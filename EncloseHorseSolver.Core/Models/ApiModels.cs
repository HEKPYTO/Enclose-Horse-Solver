using System.Collections.Generic;

namespace EncloseHorseSolver.Core.Models;

public class Config
{
    public string? PlayerId { get; set; }
    public string? PlayerName { get; set; }
}

public class DailyPuzzle
{
    public string? id { get; set; }
    public string? map { get; set; }
    public int budget { get; set; }
    public int? dayNumber { get; set; }
    public string? name { get; set; }
}

public class SubmitResult
{
    public object? score { get; set; }
    public Stats? stats { get; set; }
}

public class CommunityPage
{
    public List<DailyPuzzle>? levels { get; set; }
    public bool? hasMore { get; set; }
}

public class Stats
{
    public int? playCount { get; set; }
    public double? averageScore { get; set; }
    public int? optimalScore { get; set; }
}
