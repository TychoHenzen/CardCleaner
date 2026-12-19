using Godot;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>The sizes and heights of an item prop on the counter, as plain values the prop node applies.</summary>
public static class CheckoutPropRules
{
    /// <summary>How far the prop's origin sits above the spot's marker, so its underside rests on it.</summary>
    public const float BaseDrop = 0.03f;

    private const float MinimumSide = 0.04f;
    private const float HighlightMargin = 0.04f;

    /// <summary>The box of an item that kept no copy.</summary>
    public static readonly Vector3 DefaultSize = new(0.2f, 0.06f, 0.28f);

    /// <summary>The prop's size: its copy's size with no side thinner than a hand can aim at, else the box.</summary>
    public static Vector3 SizeOf(Vector3? lookSize) =>
        lookSize is { } size ? size.Max(new Vector3(MinimumSide, MinimumSide, MinimumSide)) : DefaultSize;

    /// <summary>The middle of the prop's box, relative to its origin.</summary>
    public static Vector3 Middle(Vector3 size) => new(0f, size.Y / 2f - BaseDrop, 0f);

    /// <summary>The size of the box that lights up around the prop.</summary>
    public static Vector3 HighlightSize(Vector3 size) => size + Vector3.One * HighlightMargin;

    /// <summary>The height a prop settles to after <paramref name="drop" />, from where it rests or stands.</summary>
    public static float RestAfter(float? rest, float height, float drop) => (rest ?? height) - drop;

    /// <summary>An item can be scanned until it is.</summary>
    public static bool CanScan(bool scanned) => !scanned;
}
