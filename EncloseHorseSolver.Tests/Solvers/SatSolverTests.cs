using Xunit;
using FluentAssertions;
using EncloseHorseSolver.Core.Parsers;
using EncloseHorseSolver.Core.Solvers;

namespace EncloseHorseSolver.Tests.Solvers;

public class SatSolverTests
{
    [Fact]
    public void Solve_SimpleSquare_ShouldEnclose()
    {
        string map = ".....\n.....\n..H..\n.....\n.....";
        // 5x5 grid. Horse at center.
        // Budget 4.
        
        var parser = new MapParser();
        var level = parser.Parse(map, 4);
        var solver = new SatSolver();
        
        var solution = solver.Solve(level);
        
        solution.Status.Should().Be("Optimal");
        solution.Score.Should().Be(1); // Only horse enclosed
        solution.WallIndices.Count.Should().Be(4);
        solution.EnclosedCells.Should().Contain(level.HorseIdx);
    }

    [Fact]
    public void Solve_WithCherry_ShouldMaximizeScore()
    {
        // Horse at 0,0 (corner). Cherry at 0,1.
        // H C .
        // . . .
        // . . .
        // To enclose H and C:
        // Wall at (1,0) (below H) and (1,1) (below C) and (0,2) (right of C)?
        // H C |
        // _ _ .
        // Wait. 3x3.
        // H C .
        // . . .
        // . . .
        // Indices:
        // 0 1 2
        // 3 4 5
        // 6 7 8
        // Horse at 0. Cherry at 1.
        // Edges: 0,1,2, 3,5, 6,7,8.
        // 4 is the only non-edge.
        // Actually, in 3x3, EVERYTHING is edge except center (4).
        // If horse is at 0 (edge), it is escaped unless walled?
        // Wait, "If the horse BFS-reaches any edge cell, it escapes".
        // If horse IS at an edge cell, it escapes immediately unless that edge cell is ENCLOSED?
        // But edge cell constraint: "If i is edge... model.add(enclosed[i] == 0)".
        // UNLESS `i` has a wall?
        // Wait, if `i` has a wall, `enclosed[i]` is 0.
        // If `i` is edge and NO wall, `enclosed[i]` is 0.
        // So `enclosed[edge]` is ALWAYS 0.
        // So an edge cell can NEVER be part of the enclosed area (safe area).
        // Since Horse MUST be enclosed (enclosed[horse] == 1), the Horse CANNOT be at an edge cell!
        // If the map places the horse at an edge, the problem is UNSATISFIABLE (Infeasible).
        
        // Let's verify this logic.
        // In "Migration" example, horse is at row 8, col 7 (135). That is center.
        // In all valid puzzles, horse is never on the edge.
        
        // So my test case must place horse away from edge.
        // 4x4 grid.
        // . . . .
        // . H C .
        // . . . .
        // . . . .
        // Horse at (1,1). Cherry at (1,2).
        // Both are internal.
        // We need to wall off the path to edges.
        
        string map = 
@"....
.HC.
....
....";
        int budget = 10;
        var parser = new MapParser();
        var level = parser.Parse(map, budget);
        var solver = new SatSolver();
        
        var solution = solver.Solve(level);
        
        solution.Status.Should().Be("Optimal");
        // H (1) + C (1+3=4) = 5.
        // Plus maybe other cells?
        // Enclosed cells should include H and C.
        solution.EnclosedCells.Should().Contain(level.HorseIdx);
        // Find cherry index
        int cherryIdx = -1;
        for(int i=0; i<level.Size; i++) if(level.Cherries[i]) cherryIdx = i;
        solution.EnclosedCells.Should().Contain(cherryIdx);
        solution.Score.Should().BeGreaterThanOrEqualTo(5);
    }
}
