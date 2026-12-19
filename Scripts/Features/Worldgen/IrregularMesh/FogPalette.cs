using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// The overlay colour of each fog state.
/// </summary>
internal readonly record struct FogPalette(Color Hidden, Color Revealed, Color Visible)
{
    internal Color ColorOf(FogState state) => state switch
    {
        FogState.Hidden => Hidden,
        FogState.Revealed => Revealed,
        FogState.Visible => Visible,
        _ => Hidden
    };

    internal float AlphaOf(FogState state) => ColorOf(state).A;
}
