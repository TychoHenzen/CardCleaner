using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>
///     A piece of furniture standing on the shop floor. The wrapper is a StaticBody3D with the item's box as its only
///     collider, so the navigation bake sees it as an obstacle (it parses static colliders only). The real scene
///     is its child named <see cref="ContentName" />. A piece is either built by <see cref="Create" /> (a placed
///     box, a restored record) or authored in a scene with its <see cref="Item" /> and a Content instance; either
///     way <see cref="_Ready" /> gives it the collider and freezes the content, and its yaw is its quarter turns.
/// </summary>
public partial class PlacedFurniture : StaticBody3D
{
    public const string ContentName = "Content";

    private const string FootprintName = "Footprint";
    private const uint FloorCollisionLayer = 1;

    /// <summary>
    ///     The catalog entry of the piece. Set by <see cref="Create" />, or in the scene for an authored piece.
    /// </summary>
    [Export]
    public FurnitureItem? Item { get; set; }

    public int QuarterTurns { get; private set; }

    public FurniturePose Pose => new(Position.X, Position.Z, QuarterTurns);

    public FurnitureRect Rect => FurniturePlacementModel.RectOf(Item!.Footprint, Pose);

    /// <summary>True when the piece is a shelf that still holds stock; such a piece cannot be picked up.</summary>
    public bool HoldsStock => GetNodeOrNull<CardShelf>(ContentName) is { StockedCount: > 0 };

    public bool CanPickUp => !HoldsStock;

    /// <summary>True while a placement session carries the piece.</summary>
    public bool IsCarried { get; private set; }

    /// <summary>
    ///     Marks the piece as carried or put down. A carried piece is hidden and leaves the physics space, its
    ///     content's own bodies, slots and price tags included, so the placement probe and the interaction ray pass
    ///     through the spot it left; it stays in the tree and in the saved furniture. The wrapper also leaves the
    ///     collision layer, because the navigation bake reads the layer of a node, not its place in the space.
    /// </summary>
    public void SetCarried(bool carried)
    {
        IsCarried = carried;
        Visible = !carried;
        CollisionLayer = carried ? 0 : FloorCollisionLayer;
        // A disabled CollisionObject3D is removed from the space (its default DisableMode), for every body under it.
        ProcessMode = carried ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
    }

    /// <summary>
    ///     Builds the wrapper for an item at a pose. Returns null when the item has no scene that is a Node3D.
    /// </summary>
    public static PlacedFurniture? Create(FurnitureItem item, FurniturePose pose)
    {
        var instance = item.Scene?.Instantiate();
        if (instance is not Node3D content)
        {
            instance?.Free();
            ILog.Error($"Furniture {item.Id} has no scene that is a Node3D");
            return null;
        }

        var placed = new PlacedFurniture { Item = item };
        content.Name = ContentName;
        placed.AddChild(content);
        placed.Frame();
        placed.Place(pose);
        return placed;
    }

    public override void _Ready()
    {
        if (Item == null)
        {
            ILog.Error($"{Name} is placed furniture with no Item");
            return;
        }

        Frame();
        QuarterTurns = FurniturePlacementModel.TurnsOfYaw(Rotation.Y);
    }

    /// <summary>
    ///     Adds the piece under <paramref name="root" />. It keeps <paramref name="savedName" /> when that is a valid
    ///     node name no sibling has, so a restored piece has the node path it was saved with, and with it the save id
    ///     of every price tag on it. Otherwise it takes the first free <see cref="FurnitureNames.Prefix" /> name.
    /// </summary>
    public void StandUnder(Node root, string? savedName = null)
    {
        var savedIsValid = savedName != null && savedName.ValidateNodeName() == savedName;
        Name = FurnitureNames.Choose(savedName, savedIsValid, candidate => root.HasNode(candidate));
        root.AddChild(this);
    }

    // The collider and the frozen content, built once: an authored piece has neither until it is ready.
    private void Frame()
    {
        CollisionLayer = IsCarried ? 0 : FloorCollisionLayer;
        CollisionMask = 0;
        if (GetNodeOrNull(FootprintName) == null && Item != null)
        {
            var volume = FurnitureVolume.Standing(Item.Width, Item.Height, Item.Depth);
            AddChild(new CollisionShape3D
            {
                Name = FootprintName,
                Shape = new BoxShape3D { Size = new Vector3(volume.Width, volume.Height, volume.Depth) },
                Position = new Vector3(volume.CentreX, volume.CentreY, volume.CentreZ),
            });
        }

        if (GetNodeOrNull(ContentName) is RigidBody3D body)
            body.Freeze = true;
    }

    /// <summary>The floor rects of the pieces standing under <paramref name="root" />, not the carried one.</summary>
    public static List<FurnitureRect> StandingRects(Node? root) =>
        root == null
            ? []
            : root.GetChildren().OfType<PlacedFurniture>()
                .Where(placed => placed is { Item: not null, IsCarried: false })
                .Select(placed => placed.Rect)
                .ToList();

    /// <summary>Puts the piece at a pose: its floor position and its yaw in quarter turns.</summary>
    public void Place(FurniturePose pose)
    {
        Position = new Vector3(pose.X, 0f, pose.Z);
        Rotation = new Vector3(0f, FurniturePlacementModel.Yaw(pose.QuarterTurns), 0f);
        QuarterTurns = pose.QuarterTurns;
    }
}
