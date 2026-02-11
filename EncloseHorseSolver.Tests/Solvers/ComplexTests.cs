using EncloseHorseSolver.Core.Parsers;
using EncloseHorseSolver.Core.Solvers;
using FluentAssertions;
using Xunit;

namespace EncloseHorseSolver.Tests.Solvers;

public class ComplexTests
{
    [Fact]
    public void Solve_DoubleSpiral()
    {
        string map =
@".........
.WWWWWWW.
.W.....W.
.W.WWW.W.
.W.WHW.W.
.W.WWW.W.
.W.....W.
.WWWWWWW.
.........";

        var parser = new MapParser();
        var level = parser.Parse(map, 1);
        var solver = new SatSolver();

        var solution = solver.Solve(level);

        solution.EnclosedCells.Should().Contain(level.HorseIdx);
        solution.Score.Should().Be(1);
    }

    [Fact]
    public void Solve_PortalMaze()
    {
        string map =
@"#.#.#.#
.0.1.2.
#.#.#.#
.1.H.0.
#.#.#.#
.2.3.3.
#.#.#.#";

        var parser = new MapParser();
        var level = parser.Parse(map, 20);
        var solver = new SatSolver();

        var solution = solver.Solve(level);

        solution.EnclosedCells.Should().Contain(level.HorseIdx);
        solution.Score.Should().BeGreaterThanOrEqualTo(10);
    }

    [Fact]
    public void Solve_Minefield_AvoidSkulls()
    {
        string map =
@".....
.G.S.
..H..
.....
.....";

        var parser = new MapParser();
        var level = parser.Parse(map, 12);
        var solver = new SatSolver();

        var solution = solver.Solve(level);

        solution.EnclosedCells.Should().Contain(level.HorseIdx);
        int gemIdx = 6;
        int skullIdx = 8;
        solution.EnclosedCells.Should().Contain(gemIdx);
        solution.EnclosedCells.Should().NotContain(skullIdx);
        solution.Score.Should().BeGreaterThanOrEqualTo(12);
    }

    [Fact]
    public void Solve_GemIslands_RequiresBridge()
    {
        string map =
@".....
.H~G.
.....
.G~G.
.....";

        var parser = new MapParser();
        var level = parser.Parse(map, 10);
        var solver = new SatSolver();

        var solution = solver.Solve(level);

        solution.EnclosedCells.Should().Contain(level.HorseIdx);
        solution.Score.Should().BeGreaterThanOrEqualTo(10);
    }
}
