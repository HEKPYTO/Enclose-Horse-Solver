using EncloseHorseSolver.Core.Parsers;
using EncloseHorseSolver.Core.Solvers;
using FluentAssertions;
using Xunit;

namespace EncloseHorseSolver.Tests.Solvers;

public class SatSolverTests
{
    [Fact]
    public void Solve_SimpleSquare_ShouldEnclose()
    {
        string map =
@"..........
..........
..........
..........
....H.....
..........
..........
..........
..........
..........";
        var parser = new MapParser();
        var level = parser.Parse(map, 4);
        var solver = new SatSolver();

        var solution = solver.Solve(level);

        solution.Status.Should().Be("Optimal");
        solution.Score.Should().Be(1);
        solution.WallIndices.Count.Should().BeLessThanOrEqualTo(4);
        solution.EnclosedCells.Should().Contain(level.HorseIdx);
    }

    [Fact]
    public void Solve_WithCherry_ShouldMaximizeScore()
    {
        string map =
@"..........
..........
....HC....
..........
..........
..........
..........
..........
..........
..........";
        int budget = 10;
        var parser = new MapParser();
        var level = parser.Parse(map, budget);
        var solver = new SatSolver();

        var solution = solver.Solve(level);

        solution.Status.Should().Be("Optimal");
        solution.EnclosedCells.Should().Contain(level.HorseIdx);
        int cherryIdx = -1;
        for (int i = 0; i < level.Size; i++) if (level.Cherries[i]) cherryIdx = i;
        solution.EnclosedCells.Should().Contain(cherryIdx);
        solution.Score.Should().BeGreaterThanOrEqualTo(5);
    }
}
