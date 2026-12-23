namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>
///     One piece of furniture in a save slot: catalog id, floor position, quarter turns, whether it is an unopened
///     box, and a placed piece's node name (null for a box, and in saves written before names were kept).
/// </summary>
public sealed record FurnitureRecord(string Id, float X, float Z, int QuarterTurns, bool IsBox, string? Name = null)
{
    /// <summary>The record of a placed piece standing at a pose under a node name.</summary>
    public static FurnitureRecord ForPiece(string id, FurniturePose pose, string name) =>
        new(id, pose.X, pose.Z, pose.QuarterTurns, false, name);

    /// <summary>The record of an unopened box lying at a floor spot.</summary>
    public static FurnitureRecord ForBox(string id, float x, float z) => new(id, x, z, 0, true);
}
