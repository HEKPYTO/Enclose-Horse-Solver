using System.Collections.Generic;

namespace EncloseHorseSolver.Core.Models;

public record Solution(
    List<int> WallIndices,
    long Score,
    HashSet<int> EnclosedCells,
    string Status
);
