namespace CardCleaner.Scripts.Features.Shop.Screens;

/// <summary>
///     Whether a PC terminal is open. The node asks it before it claims the cursor and freezes the player, so a second
///     open or close does nothing.
/// </summary>
public interface ITerminalSession
{
    /// <summary>True from an accepted open until the matching close.</summary>
    bool IsOpen { get; }

    /// <summary>Opens the session. False, and no change, when it is already open or <paramref name="canOpen" /> is
    /// false.</summary>
    bool TryOpen(bool canOpen);

    /// <summary>Closes the session. False, and no change, when it is not open.</summary>
    bool TryClose();

    /// <summary>True when the close action was pressed while the session is open.</summary>
    bool ClosesOn(bool closeActionPressed);
}
