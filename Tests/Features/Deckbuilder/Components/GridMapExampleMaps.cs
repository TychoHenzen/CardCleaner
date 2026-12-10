using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// The grounds and the 9 by 7 maps of the grid map ground examples in #679, shared by the unit tier's
/// DualGridOverlayBuilderBaseGroundTest and the Godot tier's GridMapGroundPlacementTest. Grass and snow are walkable,
/// deep water is blocked and dirt has blended edges. Nothing here calls the engine.
/// </summary>
public static class GridMapExampleMaps
{
    public const string Grass = "grass";
    public const string Snow = "tundra_snow";
    public const string DeepWater = "water_deep";
    public const string Dirt = "dirt";
    public static readonly Vector2I Size = new(9, 7);
    public static readonly Vector2I LoneCell = new(4, 3);

    /// <summary>A map of <see cref="Size"/> that is all <paramref name="ground"/>.</summary>
    public static string[,] Filled(string ground) => Filled(Size, ground);

    public static string[,] Filled(Vector2I size, string ground)
    {
        var grid = new string[size.Y, size.X];
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            grid[y, x] = ground;
        return grid;
    }

    /// <summary>
    /// A map that is all <paramref name="ground"/> except <paramref name="lone"/> at <see cref="LoneCell"/>.
    /// </summary>
    public static string[,] LoneCellIn(string ground, string lone)
    {
        var grid = Filled(ground);
        grid[LoneCell.Y, LoneCell.X] = lone;
        return grid;
    }

    /// <summary>Columns 0 to 3 hold <paramref name="west"/> and columns 4 to 8 hold <paramref name="east"/>.</summary>
    public static string[,] Halves(string west, string east)
    {
        var grid = Filled(east);
        for (var y = 0; y < Size.Y; y++)
        for (var x = 0; x < 4; x++)
            grid[y, x] = west;
        return grid;
    }
}
