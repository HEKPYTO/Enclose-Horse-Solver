using EncloseHorseSolver.Core.Parsers;
using EncloseHorseSolver.Core.Solvers;
using FluentAssertions;
using Xunit;

namespace EncloseHorseSolver.Tests.Solvers;

public class ConnectivityTests
{
    [Fact]
    public void Solve_ShouldNotCountDisconnectedEnclosures()
    {
        string map =
@"WWWWWWWWWW
WHWWWWWGWW
WWWWWWWWWW
..........
..........
..........
..........
..........
..........
..........";

        var parser = new MapParser();
        var level = parser.Parse(map, 0);
        var solver = new SatSolver();

        var solution = solver.Solve(level);

        solution.EnclosedCells.Should().Contain(level.HorseIdx);

        int gemIdx = 17;
        solution.EnclosedCells.Should().NotContain(gemIdx);

        solution.Score.Should().Be(1);
    }

    [Fact]
    public void Solve_ShouldConnectViaNarrowPath()
    {
        string map =
@"..........
.H......G.
..........
WWWWWWWWWW
..........
..........
..........
..........
..........
..........";

        var parser = new MapParser();
        var level = parser.Parse(map, 20);
        var solver = new SatSolver();

        var solution = solver.Solve(level);

        int gemIdx = 18;
        solution.EnclosedCells.Should().Contain(gemIdx);
    }
}
