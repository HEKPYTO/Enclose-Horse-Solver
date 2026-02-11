using Xunit;
using FluentAssertions;
using EncloseHorseSolver.Core.Parsers;
using EncloseHorseSolver.Core.Models;

namespace EncloseHorseSolver.Tests.Parsers;

public class MapParserTests
{
    [Fact]
    public void Parse_ShouldReturnCorrectLevel()
    {
        var parser = new MapParser();
        string map = "H...\n.~.G\n0..0";
        int budget = 5;
        var level = parser.Parse(map, budget);

        level.Should().NotBeNull();
        level.Cols.Should().Be(4);
        level.Rows.Should().Be(3);
        level.HorseIdx.Should().Be(0); // H is at 0,0
        level.Budget.Should().Be(5);
        
        // (1,1) is '~', index 1*4 + 1 = 5
        level.Terrain[5].Should().Be(1);
        
        // (1,3) is 'G', index 1*4 + 3 = 7
        level.Gems[7].Should().BeTrue();

        // (2,0) is '0', index 8
        level.Portals[8].Should().Be(0);

        // (2,3) is '0', index 11
        level.Portals[11].Should().Be(0);
    }
}
