using Godot;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     What the shop sign shows in one state. The board shows the state; the click prompt says what a click does.
/// </summary>
public sealed record ShopSignFace(string Board, string Prompt, Color Colour)
{
    public static ShopSignFace Open { get; } = new("OPEN", "Close the shop", new Color(0.35f, 0.95f, 0.45f));

    public static ShopSignFace Closed { get; } = new("CLOSED", "Open the shop", new Color(1f, 0.38f, 0.32f));
}
