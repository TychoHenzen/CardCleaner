namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>What a change of the game session's state means for the cabinet.</summary>
internal enum CabinetReaction
{
    /// <summary>The cabinet shows nothing new.</summary>
    None,

    /// <summary>The session completed: its map stays up and the next activate press resets the screen.</summary>
    AwaitMapReset,

    /// <summary>The session ended without completing, so the cabinet is idle again at once.</summary>
    ReturnedToIdle
}
