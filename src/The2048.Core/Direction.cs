namespace The2048.Core;

/// <summary>
/// Direction of a board slide.
/// </summary>
public enum Direction
{
    /// <summary>Tiles move toward row 0.</summary>
    Up = 0,

    /// <summary>Tiles move toward row 3.</summary>
    Down = 1,

    /// <summary>Tiles move toward column 0.</summary>
    Left = 2,

    /// <summary>Tiles move toward column 3.</summary>
    Right = 3,
}
