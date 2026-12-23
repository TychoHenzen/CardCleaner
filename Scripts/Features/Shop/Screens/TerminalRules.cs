namespace CardCleaner.Scripts.Features.Shop.Screens;

/// <summary>The fixed values of a PC terminal: how far it can be used from, which layer it lives on and what it
/// says.</summary>
public static class TerminalRules
{
    /// <summary>Metres from which the player can use a terminal that sets no range of its own.</summary>
    public const float DefaultInteractionRange = 4.5f;

    /// <summary>Layer 3, in the InteractionSystem mask.</summary>
    public const uint InteractableLayerBit = 4;

    /// <summary>The action that closes an open terminal.</summary>
    public const string CloseAction = "ui_cancel";

    /// <summary>What the interaction prompt says.</summary>
    public const string Prompt = "Use the computer";

    /// <summary>The group the player is found in.</summary>
    public const string PlayerGroup = "player";
}
