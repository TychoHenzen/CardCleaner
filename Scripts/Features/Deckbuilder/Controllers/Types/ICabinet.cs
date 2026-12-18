using CardCleaner.Scripts.Features.Deckbuilder.Services;

namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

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

    /// <summary>The screen that shows for the picked kind, the text that names it and the biome preview rule.</summary>
    CabinetView ViewOf(MapGenerationType picked);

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
