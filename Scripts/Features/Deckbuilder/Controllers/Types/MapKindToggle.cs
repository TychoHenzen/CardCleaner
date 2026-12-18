namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>
/// Rules of the cabinet's map kind toggle: which kind a press switches to, and the text that names the picked kind
/// on the map screen. When the toggle may be pressed is the controller's cabinet phase.
/// </summary>
public static class MapKindToggle
{
    /// <summary>The kind a toggle press switches to.</summary>
    public static MapGenerationType Next(MapGenerationType kind) =>
        IsGrid(kind) ? MapGenerationType.IrregularMesh : MapGenerationType.RegularGrid;

    /// <summary>Whether the kind is shown on the grid map screen, which also has the biome preview.</summary>
    public static bool IsGrid(MapGenerationType kind) => kind == MapGenerationType.RegularGrid;

    /// <summary>The status text that names the picked kind.</summary>
    public static string Describe(MapGenerationType kind) =>
        IsGrid(kind) ? "Map: grid" : "Map: irregular";
}
