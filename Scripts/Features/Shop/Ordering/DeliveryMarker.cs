using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using CardCleaner.Scripts.Features.Shop.Furniture;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     A delivery area of slot cells under a ceiling: an item goes on the first free ground cell it fits, else on the
///     lowest stack that holds up its whole footprint, and never into a body already standing on the cells. The node
///     gathers the bodies and shapes; <see cref="DeliveryPlacer" /> decides.
/// </summary>
public partial class DeliveryMarker : Marker3D
{
    /// <summary>Vertical gap left between a new item and the top of the item it is stacked on.</summary>
    public const float StackGap = DeliveryTuning.StackGap;

    /// <summary>Smallest height an item counts for, so a flat or shapeless item still occupies a stack level.</summary>
    public const float MinItemHeight = DeliveryTuning.MinItemHeight;

    /// <summary>
    ///     Group of a node whose trigger areas count toward an item's footprint. Triggers take up no space otherwise.
    /// </summary>
    public const string FootprintGroup = DeliveryTuning.FootprintGroup;

    /// <summary>
    ///     Group of a node whose shapes never take footprint, such as a shelf's solid price tag. Beats FootprintGroup.
    /// </summary>
    public const string NoFootprintGroup = DeliveryTuning.NoFootprintGroup;

    // ASSUMPTION: no delivery area holds more shapes than this; the space query reports one hit per shape.
    private const int MostAreaHits = 1024;

    /// <summary>Slot columns along X of a marker that sets no grid of its own.</summary>
    public const int DefaultColumns = DeliveryTuning.DefaultColumns;

    /// <summary>Slot rows along Z of a marker that sets no grid of its own.</summary>
    public const int DefaultRows = DeliveryTuning.DefaultRows;

    /// <summary>
    ///     Cell width (X) of a marker that sets no grid of its own: fits the 2.1 m shelf in one column. A wider
    ///     footprint, such as an arcade cabinet with its holders, takes the next slot that clears every shape.
    /// </summary>
    public const float DefaultCellWidth = DeliveryTuning.DefaultCellWidth;

    /// <summary>
    ///     Cell depth (Z) of a marker that sets no grid of its own: fits the 1 m deep shelf in one row. A deeper
    ///     footprint takes the next slot that clears every shape.
    /// </summary>
    public const float DefaultCellDepth = DeliveryTuning.DefaultCellDepth;

    private readonly List<Node3D> _delivered = [];

    /// <summary>Slot columns along X, centred on the marker.</summary>
    [Export]
    public int Columns { get; set; } = DefaultColumns;

    /// <summary>Slot rows along Z, centred on the marker.</summary>
    [Export]
    public int Rows { get; set; } = DefaultRows;

    /// <summary>
    ///     Width (X) and depth (Z) of one slot's cell, in metres. Size it to the items this area receives: every item
    ///     takes a whole ground cell, so cells sized for shelves leave no room for small stock.
    /// </summary>
    [Export]
    public Vector2 CellSize { get; set; } = new(DefaultCellWidth, DefaultCellDepth);

    /// <summary>How many ground slots the grid has.</summary>
    public int SlotCount => Columns * Rows;

    /// <summary>
    ///     Clearance above the marker, in metres, that stacked deliveries must stay under. Set it to the room's
    ///     ceiling underside measured from the marker.
    /// </summary>
    [Export]
    public float MaxStackHeight { get; set; } = 3.9f;

    /// <summary>
    ///     Floor area, as X and Z offsets in metres from this marker, that every shape of a delivered item must stay
    ///     inside. An empty rectangle sets no limit.
    /// </summary>
    [Export]
    public Rect2 FloorClearance { get; set; }

    /// <summary>Offset from this marker of slot <paramref name="index" />'s centre in this marker's own grid.</summary>
    public Vector3 SlotOffset(int index) => GridOffset(index, Columns, Rows, CellSize);

    /// <summary>
    ///     Offset of slot <paramref name="index" /> in a grid of <paramref name="columns" /> by
    ///     <paramref name="rows" /> cells centred on the marker, filled row by row.
    /// </summary>
    public static Vector3 GridOffset(int index, int columns, int rows, Vector2 cellSize) =>
        DeliveryPlacer.GridOffset(index, columns, rows, cellSize);

    /// <summary>Where the next item should go in this marker's own grid; see the overload below.</summary>
    public Placement? FindPlacement(Node3D item) => FindPlacement(SlotCount, SlotOffset, CellSize, item);

    /// <summary>
    ///     Where the next item should go: the first free ground slot <paramref name="item" /> fits on, otherwise the
    ///     lowest stack it fits on under <see cref="MaxStackHeight" />. Null when no slot is left. The occupants are
    ///     what this area delivered and every body standing on its cells.
    /// </summary>
    /// <param name="slotCount">How many slots the area has.</param>
    /// <param name="slotOffset">Offset of a slot's centre from this marker.</param>
    /// <param name="cellSize">Width (X) and depth (Z) of one slot's cell.</param>
    /// <param name="item">
    ///     The item to put on the area, its origin taken to be at its feet. It is not in the world yet, or lies below
    ///     the cells (a fallen item), where the area's search for standing bodies does not reach it.
    /// </param>
    public Placement? FindPlacement(int slotCount, Func<int, Vector3> slotOffset, Vector2 cellSize, Node3D item)
    {
        var area = AreaOf(slotCount, slotOffset, cellSize);
        var stackTop = new float[slotCount];
        var occupants = Occupants(area, stackTop);
        return DeliveryPlacer.FindPlacement(area, stackTop, DeliveryFootprints.LocalShapeBounds(item), occupants);
    }

    /// <summary>
    ///     Counts <paramref name="item" /> as an occupant at once: the physics space may not report a body added in
    ///     this frame yet, and never reports an item without a body.
    /// </summary>
    public void Track(Node3D item) => _delivered.Add(item);

    private DeliveryArea AreaOf(int slotCount, Func<int, Vector3> slotOffset, Vector2 cellSize) =>
        new(GlobalPosition, slotCount, slotOffset, cellSize, MaxStackHeight, FloorClearance);

    /// <summary>
    ///     Every occupant of the cells, each raising <paramref name="stackTop" /> under it: the items this area
    ///     delivered, less those that touch no cell any more, and every body standing on the cells.
    /// </summary>
    private List<DeliveryOccupant> Occupants(DeliveryArea area, float[] stackTop)
    {
        var occupants = new List<DeliveryOccupant>();
        var counted = new HashSet<Node3D>();
        foreach (var item in _delivered.ToArray().Concat(BodiesOn(area)))
        {
            if (!counted.Add(item))
                continue;
            var occupant = IsLive(item)
                ? DeliveryOccupants.Absorb(area, DeliveryFootprints.WorldShapeBounds(item), item.GlobalPosition.Y,
                    stackTop)
                : null;
            if (occupant is not { } found)
            {
                _delivered.Remove(item);
                continue;
            }

            occupants.Add(found);
        }

        return occupants;
    }

    /// <summary>
    ///     The bodies on the cells that something can move: an item (a RigidBody3D, frozen or not) or a character on
    ///     a collision layer, such as the player. The room's static bodies never count.
    /// </summary>
    private Node3D[] BodiesOn(DeliveryArea area)
    {
        // The space has no state before its first physics frame, and a marker outside the tree has no world.
        var space = IsInsideTree() ? GetWorld3D().DirectSpaceState : null;
        if (space == null)
            return [];

        var cells = DeliveryPlacer.CellsBounds(area);
        if (!cells.HasVolume())
            return [];

        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = new BoxShape3D { Size = cells.Size },
            Transform = new Transform3D(Basis.Identity, cells.GetCenter()),
            CollisionMask = uint.MaxValue,
            CollideWithAreas = false,
        };
        return space.IntersectShape(query, MostAreaHits)
            .Select(hit => hit["collider"].AsGodotObject())
            .OfType<Node3D>()
            .Where(body => body is RigidBody3D or CharacterBody3D)
            .Distinct()
            .ToArray();
    }

    private static bool IsLive(Node3D item) =>
        GodotObject.IsInstanceValid(item) && item.IsInsideTree() && !item.IsQueuedForDeletion();
}
