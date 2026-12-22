namespace The2048.Core;

/// <summary>
/// Immutable record of one spawned tile: its target cell and value.
/// </summary>
/// <param name="Row">Row index of the spawned cell, 0 through 3.</param>
/// <param name="Col">Column index of the spawned cell, 0 through 3.</param>
/// <param name="Value">Spawned tile value (2 or 4 before any adjuster is applied).</param>
public readonly record struct TileSpawn(int Row, int Col, int Value);

/// <summary>
/// Immutable record of one merge: the target cell in the result grid and the merged value.
/// </summary>
/// <param name="Row">Row index of the merged tile in the result grid, 0 through 3.</param>
/// <param name="Col">Column index of the merged tile in the result grid, 0 through 3.</param>
/// <param name="Value">Merged tile value (the sum of the two equal source tiles).</param>
public readonly record struct MergeEvent(int Row, int Col, int Value);

/// <summary>
/// Immutable description of one slide outcome: the deep-copied result grid, the score delta,
/// whether the board changed, every merge that occurred, and an optional spawned tile
/// attached later by the game state.
/// </summary>
/// <param name="NewGrid">Deep-copied result grid, independent of the source <see cref="Board"/>.</param>
/// <param name="ScoreDelta">Sum of all merged tile values; 0 when no merge occurred.</param>
/// <param name="BoardChanged">True if and only if at least one cell differs from the source grid.</param>
/// <param name="Merges">Every merge reported in traversal order; never null.</param>
/// <param name="SpawnedTileInfo">Spawned tile attached by the caller; null directly from <see cref="Board.Slide"/>.</param>
public sealed record MoveResult(
    int[,] NewGrid,
    int ScoreDelta,
    bool BoardChanged,
    IReadOnlyList<MergeEvent> Merges,
    TileSpawn? SpawnedTileInfo = null)
{
    /// <summary>
    /// Gets a value indicating whether a spawned tile is attached to this result.
    /// </summary>
    public bool SpawnedTile => SpawnedTileInfo is not null;
}
