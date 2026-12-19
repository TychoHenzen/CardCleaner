using Godot;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>The decisions of a furniture box and of where a new box is put, without a node.</summary>
public static class FurnitureBoxRules
{
    /// <summary>The height boxes are put at, so one lands on the shop floor.</summary>
    // ASSUMPTION: boxes sit on the shop floor at a fixed height; no export records a delivery height (Risk Low).
    public const float BoxHeight = 0.5f;

    /// <summary>A box can be opened when it carries an item with a scene and placement is not busy.</summary>
    public static bool CanInteract(bool itemHasScene, bool? placementActive) =>
        itemHasScene && placementActive == false;

    /// <summary>The prompt over a box.</summary>
    public static string Prompt(string? displayName) => $"Unbox and place {displayName ?? "furniture"}";

    /// <summary>Where a box stands on the floor at a spot.</summary>
    public static Vector3 OnFloor(float x, float z) => new(x, BoxHeight, z);

    /// <summary>Where a box stands in a delivery cell: the cell's offset from the marker, lifted by its stack.</summary>
    public static Vector3 InCell(Vector3 marker, Vector3 slotOffset, float lift) =>
        marker + slotOffset + new Vector3(0f, lift, 0f);

}
