namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>Builds the stack of a counter's tray. The tray node holds it as <see cref="ITrayLayout" />.</summary>
public static class TrayLayouts
{
    /// <summary>The air between two items stacked on one spot.</summary>
    public const float StackGap = 0.01f;

    /// <summary>An empty tray stack.</summary>
    public static ITrayLayout Create() => new TrayLayout();
}
