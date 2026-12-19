namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>A box in the shop's space: its size and where its centre is, in metres.</summary>
public readonly record struct FurnitureVolume(
    float Width, float Height, float Depth, float CentreX, float CentreY, float CentreZ)
{
    /// <summary>How far the probe box is pulled in on every side, so a piece that touches another is not blocked.</summary>
    public const float Shrink = 0.1f;

    /// <summary>How far above the floor the probe box starts, so the floor itself never blocks.</summary>
    public const float FloorClearance = 0.05f;

    /// <summary>How far from the camera a placed piece can be aimed at, in metres.</summary>
    public const float PickUpReach = 4.5f;

    /// <summary>
    ///     The collider of a piece that stands on its own origin: the full footprint and height, centred on the
    ///     origin and resting on the floor. The ghost uses the same box as its mesh.
    /// </summary>
    public static FurnitureVolume Standing(float width, float height, float depth) =>
        new(width, height, depth, 0f, height / 2f, 0f);

    /// <summary>
    ///     The box the physics check tests for a carried piece at a pose: the turned footprint and the height, each
    ///     shrunk a little, standing a little above the floor.
    /// </summary>
    public static FurnitureVolume Probe(FurnitureFootprint footprint, float height, FurniturePose pose)
    {
        var rect = FurniturePlacementModel.RectOf(footprint, pose);
        var probeHeight = height - Shrink;
        return new FurnitureVolume(
            rect.MaxX - rect.MinX - Shrink,
            probeHeight,
            rect.MaxZ - rect.MinZ - Shrink,
            pose.X,
            FloorClearance + probeHeight / 2f,
            pose.Z);
    }
}
