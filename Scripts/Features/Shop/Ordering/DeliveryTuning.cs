namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     The sizes and tolerances of a delivery area, in metres. <see cref="DeliveryMarker" /> exposes the public ones.
/// </summary>
public static class DeliveryTuning
{
    /// <summary>Vertical gap left between a new item and the top of the item it is stacked on.</summary>
    public const float StackGap = 0.02f;

    /// <summary>Smallest height an item counts for, so a flat or shapeless item still occupies a stack level.</summary>
    public const float MinItemHeight = 0.1f;

    /// <summary>Overlaps and height gaps shorter than this are touching, not overlapping.</summary>
    public const float OverlapEpsilon = 0.001f;

    /// <summary>
    ///     How far a stacked item may overhang its support, and how far a support's top may sit below the stack top.
    ///     Delivered bodies settle by a few millimetres, so equal items still stack on each other.
    /// </summary>
    public const float SupportTolerance = 0.05f;

    /// <summary>
    ///     How far below the marker's ground a shape's top may sit and still count as standing on it. A body rests a
    ///     few millimetres into the floor, and a shapeless item is a point at its feet; a fallen item is far lower.
    /// </summary>
    public const float BelowAreaTolerance = 0.05f;

    /// <summary>
    ///     Group of a node whose trigger areas count toward an item's footprint. Triggers take up no space otherwise.
    /// </summary>
    public const string FootprintGroup = "delivery_footprint";

    /// <summary>
    ///     Group of a node whose shapes never take footprint, such as a shelf's solid price tag. Beats FootprintGroup.
    /// </summary>
    public const string NoFootprintGroup = "delivery_no_footprint";

    /// <summary>Slot columns along X of a marker that sets no grid of its own.</summary>
    public const int DefaultColumns = 3;

    /// <summary>Slot rows along Z of a marker that sets no grid of its own.</summary>
    public const int DefaultRows = 2;

    /// <summary>Cell width (X) of a marker that sets no grid of its own: fits the 2.1 m shelf in one column.</summary>
    public const float DefaultCellWidth = 2.3f;

    /// <summary>Cell depth (Z) of a marker that sets no grid of its own: fits the 1 m deep shelf in one row.</summary>
    public const float DefaultCellDepth = 1.5f;
}
