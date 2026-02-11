using Xunit;
using FluentAssertions;
using EncloseHorseSolver.Core.Parsers;
using EncloseHorseSolver.Core.Solvers;
using EncloseHorseSolver.Core.Models;

namespace EncloseHorseSolver.Tests.Solvers;

public class GameRulesTests
{
    [Fact]
    public void Solve_AvoidsSkulls()
    {
        // Horse should avoid enclosing skulls if possible, or mitigate damage.
        // H . S .
        // . . . .
        // . . . .
        // Budget enough to avoid S.
        
        string map = 
@"H.S.
....
....
....";
        
        var parser = new MapParser();
        var level = parser.Parse(map, 10);
        var solver = new SatSolver();
        
        var solution = solver.Solve(level);
        
        int skullIdx = 2; // (0,2)
        solution.EnclosedCells.Should().NotContain(skullIdx);
    }

    [Fact]
    public void Solve_UsesPortals()
    {
        // Horse (H) -- Wall -- (0)  ...  (0) -- Gem -- Wall
        // H must use portal 0 to reach Gem.
        // . . . . .
        // . H W 0 .
        // . . . . .
        // . 0 G W .
        // . . . . .
        
        string map = 
@".....
.HW0.
.....
.0GW.
.....";
        // Pre-placed walls block direct path.
        // H at (1,1). W at (1,2). 0 at (1,3).
        // 0 at (3,1). G at (3,2). W at (3,3).
        // Portal (1,3) is index 8. (3,1) is index 16.
        // G (3,2) is index 17.
        
        var parser = new MapParser();
        var level = parser.Parse(map, 12); 
        var solver = new SatSolver();
        
        var solution = solver.Solve(level);
        
        int gemIdx = 17;
        solution.EnclosedCells.Should().Contain(gemIdx);
    }
}
