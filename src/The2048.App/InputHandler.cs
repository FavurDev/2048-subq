// Pure key-mapping layer for The2048: translates WinForms Keys values into
// application commands. It holds no state and never mutates game state.

using The2048.Core;

namespace The2048.App;

/// <summary>
/// Identifies the application command produced by a key press.
/// </summary>
public enum InputCommandKind
{
    /// <summary>No command; the key is not mapped.</summary>
    None,

    /// <summary>Move the tiles in the direction carried by the command.</summary>
    Move,

    /// <summary>Undo the last legal move.</summary>
    Undo,

    /// <summary>Restart the game (applied only when the game is over).</summary>
    Restart,

    /// <summary>Quit the application.</summary>
    Quit,
}

/// <summary>
/// Immutable command produced by <see cref="InputHandler.Map"/>.
/// </summary>
/// <param name="Kind">The kind of command.</param>
/// <param name="Direction">
/// The slide direction; meaningful only when <paramref name="Kind"/> is <see cref="InputCommandKind.Move"/>.
/// Defaults to <see cref="Direction.Left"/>.
/// </param>
public readonly record struct InputCommand(InputCommandKind Kind, Direction Direction = Direction.Left)
{
    /// <summary>The no-op command for unmapped keys.</summary>
    public static InputCommand None => new(InputCommandKind.None);

    /// <summary>The undo command.</summary>
    public static InputCommand Undo => new(InputCommandKind.Undo);

    /// <summary>The restart command.</summary>
    public static InputCommand Restart => new(InputCommandKind.Restart);

    /// <summary>The quit command.</summary>
    public static InputCommand Quit => new(InputCommandKind.Quit);

    /// <summary>
    /// Creates a move command for the given direction.
    /// </summary>
    /// <param name="direction">The direction the tiles should slide.</param>
    /// <returns>A move command carrying <paramref name="direction"/>.</returns>
    public static InputCommand Move(Direction direction) => new(InputCommandKind.Move, direction);
}

/// <summary>
/// Stateless mapper from WinForms key data to an <see cref="InputCommand"/>.
/// It never holds or alters game state.
/// </summary>
public sealed class InputHandler
{
    /// <summary>
    /// Maps a WinForms key value (including modifier flags) to an application command.
    /// </summary>
    /// <param name="keyData">
    /// The <see cref="Keys"/> value from <c>KeyEventArgs.KeyData</c>, which packs the key code
    /// together with any modifier bit flags.
    /// </param>
    /// <returns>
    /// <see cref="InputCommandKind.Move"/> for the arrow keys,
    /// <see cref="InputCommandKind.Undo"/> for <see cref="Keys.U"/> or <see cref="Keys.Control"/> + <see cref="Keys.Z"/>,
    /// <see cref="InputCommandKind.Restart"/> for <see cref="Keys.R"/>,
    /// <see cref="InputCommandKind.Quit"/> for <see cref="Keys.Escape"/>,
    /// and <see cref="InputCommandKind.None"/> for anything else.
    /// </returns>
    public InputCommand Map(Keys keyData)
    {
        // IMPLEMENTATION DECISION: exact-match switch on the packed keyData value.
        // Rationale: WinForms encodes modifiers as bit flags (Keys.Control, Keys.Shift, Keys.Alt),
        // so an exact match keeps plain keys from matching when modifiers are held and requires
        // Control for Keys.Z. Alternatives: masking with Keys.KeyCode (rejected — it would let
        // plain Keys.Z match and would ignore unexpected modifiers on arrow keys).
        return keyData switch
        {
            Keys.Left => InputCommand.Move(Direction.Left),
            Keys.Right => InputCommand.Move(Direction.Right),
            Keys.Up => InputCommand.Move(Direction.Up),
            Keys.Down => InputCommand.Move(Direction.Down),
            Keys.U => InputCommand.Undo,
            Keys.Z | Keys.Control => InputCommand.Undo,
            Keys.R => InputCommand.Restart,
            Keys.Escape => InputCommand.Quit,
            _ => InputCommand.None,
        };
    }
}
