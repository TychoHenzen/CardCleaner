using CardCleaner.Scripts.Features.Deckbuilder.Services;

namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>What a press of the cabinet's activate button does.</summary>
internal enum CabinetPressKind
{
    /// <summary>The finished session's screen resets, and the cabinet is idle again.</summary>
    Reset,

    /// <summary>The press starts a session of a map kind, and the cabinet runs it.</summary>
    Start,

    /// <summary>The press does nothing, for the reason it carries.</summary>
    Refused
}

/// <summary>
/// The outcome of an activate press. <see cref="MapKind"/> is the kind of the session to start, or of the one that
/// finished, and <see cref="Refusal"/> says why a refused press does nothing.
/// </summary>
internal readonly record struct CabinetPress(CabinetPressKind Kind, MapGenerationType MapKind, string? Refusal = null);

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

/// <summary>
/// The decisions of the deck builder cabinet, with no node in it: which presses and session events it acts on, which
/// map kind is picked, and which buttons are lit. <see cref="DeckBuilderController"/> holds it as its model, passes
/// it what the slots and the screens hold, and applies the answers.
/// </summary>
internal interface ICabinet
{
    /// <summary>The map kind toggle works only while the cabinet is idle, so the kind holds mid-session.</summary>
    bool CanToggleMapKind { get; }

    /// <summary>Whether the activate button is lit: both slots hold cards.</summary>
    bool CanActivate(bool hasAbilityCards, bool hasMapCard);

    /// <summary>
    /// A press of the map kind toggle: the kind it switches to, or null when the cabinet is busy and the kind stays.
    /// </summary>
    MapGenerationType? PressMapKind(MapGenerationType picked);

    /// <summary>
    /// A press of the activate button. A start press takes the cabinet to running, and a reset press takes it back
    /// to idle, before the answer returns.
    /// </summary>
    CabinetPress PressActivate(
        MapGenerationType picked,
        bool slotsFilled,
        bool hasIrregularScreen,
        bool hasPipeline);

    /// <summary>The game session's state changed. It matters only while a session the cabinet started runs.</summary>
    CabinetReaction SessionStateChanged(SessionState newState);
}
