using CardCleaner.Scripts.Features.Shop.Ordering;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Ordering;

/// <summary>Builds the plain delivery area and shapes the placement suites share.</summary>
internal static class DeliveryAreas
{
    /// <summary>
    ///     A row of <paramref name="columns" /> cells of one metre square, centred on <paramref name="origin" />.
    /// </summary>
    public static DeliveryArea Row(
        int columns, float maxStackHeight = 2f, Rect2 clearance = default, Vector3 origin = default)
    {
        var cell = new Vector2(1f, 1f);
        return new DeliveryArea(
            origin, columns, slot => DeliveryPlacer.GridOffset(slot, columns, 1, cell), cell, maxStackHeight,
            clearance);
    }

    /// <summary>A box in the world, given by its minimum corner and its size.</summary>
    public static Aabb Box(float x, float y, float z, float width, float height, float depth) =>
        new(new Vector3(x, y, z), new Vector3(width, height, depth));

    /// <summary>A half metre cube whose feet are at its own origin, centred over it, as a small item reads.</summary>
    public static Aabb[] Cube() => [Box(-0.25f, 0f, -0.25f, 0.5f, 0.5f, 0.5f)];

    /// <summary>
    ///     A half metre cube standing on the ground of slot <paramref name="slot" /> of a row of two cells.
    /// </summary>
    public static Aabb[] CubeOn(int slot, float height = 0.5f) =>
        [Box(slot == 0 ? -0.75f : 0.25f, 0f, -0.25f, 0.5f, height, 0.5f)];

    /// <summary>The occupant a standing item makes, with the stack tops it raises.</summary>
    public static DeliveryOccupant Stand(DeliveryArea area, Aabb[] shapes, float[] stackTop) =>
        DeliveryOccupants.Absorb(area, shapes, 0f, stackTop)!.Value;
}
