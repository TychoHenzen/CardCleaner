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
