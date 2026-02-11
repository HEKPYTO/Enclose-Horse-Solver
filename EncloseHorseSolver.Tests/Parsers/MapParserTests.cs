using EncloseHorseSolver.Core.Models;
using EncloseHorseSolver.Core.Parsers;
using FluentAssertions;
using Xunit;

namespace EncloseHorseSolver.Tests.Parsers;

public class MapParserTests
{
    [Fact]
    public void Parse_ShouldReturnCorrectLevel()
    {
        var parser = new MapParser();
        string map =
@"H.........
..........
.~.......G
..........
..........
..........
..........
..........
0.........
.........0";
        int budget = 5;
        var level = parser.Parse(map, budget);

        level.Should().NotBeNull();
        level.Cols.Should().Be(10);
        level.Rows.Should().Be(10);
        level.HorseIdx.Should().Be(0);
        level.Budget.Should().Be(5);
        level.Terrain[21].Should().Be(1);
        level.Gems[29].Should().BeTrue();
        level.Portals[80].Should().Be(0);
        level.Portals[99].Should().Be(0);
    }
}
