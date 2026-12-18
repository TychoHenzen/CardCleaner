using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// Builds the plain fog state, so a node holds it as <see cref="IFogGrid"/> and never names the class.
/// </summary>
internal static class FogGrids
{
    internal static IFogGrid Create() => new FogGrid();

    /// <summary>The opacity of the fog sprite over a cell after a visibility update, or null to leave it.</summary>
    internal static float? OpacityAfterUpdate(FogState state) => state switch
    {
        FogState.Visible => 0f,
        FogState.Revealed => 0.5f,
        _ => null
    };

    /// <summary>The opacity of a fog sprite over a cell nobody has seen, so the map is barely visible.</summary>
    internal const float HiddenOpacity = 0.9f;

    /// <summary>The opacity of a fog sprite over a cell that is visible.</summary>
    internal const float VisibleOpacity = 0f;
}
