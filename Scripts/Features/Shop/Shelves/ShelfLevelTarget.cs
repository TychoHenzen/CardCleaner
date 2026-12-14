using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Pricing;
using Godot;
using CardCleaner.Scripts.Features.Shop.Ordering;

namespace CardCleaner.Scripts.Features.Shop.Shelves;

/// <summary>
///     The click target of a shelf level, in one of two sizes. On a product shelf and a storage rack it is one box over
///     the whole board, its stock included, highlighted as one; the player's hand router decides what a click on it
///     does from the point the aim hit (<see cref="ShelfLevel.PartAt" />). On the card display it is one box over one
///     place (<see cref="Place" />), so the aim picks a place, only that place is highlighted, and a click acts on the
///     card in that place and no other. The target itself offers no click (<see cref="CanInteract" /> is false), so
///     without a router it is never used. The box is on the interaction layer while the shelf is shown and what it
///     covers holds anything or has room, so it stands in front of the stock and a click on any stocked item reaches
///     the level.
/// </summary>
public partial class ShelfLevelTarget : StaticBody3D, IInteractable
{
    private const uint InteractableLayerBit = 4;
    private const float StockReach = 4.5f;
    private const float SurfaceMargin = 0.05f;
    private const string HighlightMaterialPath = "res://Data/Ui/AimHighlightMaterial.tres";

    private ShelfLevel? _level;
    private MeshInstance3D? _highlight;

    /// <summary>The level this target stocks and takes from.</summary>
    public ShelfLevel? Level => _level;

    /// <summary>The one place of the level this target covers, or null when it covers the whole level.</summary>
    public PlaceStore? Place { get; private set; }

    /// <summary>The seat of <see cref="Place" />, or null when this target covers the whole level.</summary>
    public DeckSlot? Seat => Place?.Seat;

    public bool CanInteract => false;

    public Node3D InteractionBody => this;

    public float InteractionRange => StockReach;

    public string Prompt => string.Empty;

    /// <summary>
    ///     Builds the target for <paramref name="level" /> as a child of <paramref name="shelf" />. It covers the
    ///     trigger boxes of all the level's seats and reaches down to their surface, where the stock lies, so aiming
    ///     anywhere along the board hits it. Null when no seat has a box trigger.
    /// </summary>
    public static ShelfLevelTarget? Cover(Node3D shelf, ShelfLevel level) => Build(shelf, level, null);

    /// <summary>
    ///     Builds the target for the one place <paramref name="seat" /> of <paramref name="level" />, as a child of
    ///     <paramref name="shelf" />. It covers that seat's trigger box and nothing of its neighbours. Null when the
    ///     seat has no box trigger.
    /// </summary>
    public static ShelfLevelTarget? CoverPlace(Node3D shelf, ShelfLevel level, DeckSlot seat) =>
        Build(shelf, level, new PlaceStore(level, seat));

    // The target of one place, or of the whole level when no place is given.
    private static ShelfLevelTarget? Build(Node3D shelf, ShelfLevel level, PlaceStore? place)
    {
        var name = place == null ? $"{level.Name}Target" : $"{level.Name}{place.Seat.Name}Target";
        if (BoundsInLevel(level, place == null ? level.Seats : [place.Seat]) is not { } bounds)
        {
            ILog.Error($"{name} has no seat with a box trigger, so it gets no click target");
            return null;
        }

        var target = new ShelfLevelTarget { Name = name, _level = level, Place = place };
        target.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = bounds.Size } });
        target._highlight = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = bounds.Size },
            MaterialOverride = GD.Load<Material>(HighlightMaterialPath),
            Visible = false,
        };
        target.AddChild(target._highlight);
        target.AddToGroup(DeliveryMarker.NoFootprintGroup);
        shelf.AddChild(target);
        target.Transform = shelf.GlobalTransform.AffineInverse() * level.GlobalTransform
                           * new Transform3D(Basis.Identity, bounds.GetCenter());
        return target;
    }

    // Every given seat's trigger box, each grown down to a little below its seat's origin, merged in the level's frame.
    private static Aabb? BoundsInLevel(ShelfLevel level, IReadOnlyList<DeckSlot> seats)
    {
        Aabb? bounds = null;
        var toLevel = level.GlobalTransform.AffineInverse();
        foreach (var seat in seats)
        {
            var shapeNode = seat.Area?.GetChildOrNull<CollisionShape3D>(0);
            if (shapeNode?.Shape is not BoxShape3D box)
                continue;

            var half = box.Size / 2f;
            var toBox = toLevel * shapeNode.GlobalTransform;
            var corners = from x in new[] { -half.X, half.X }
                from y in new[] { -half.Y, half.Y }
                from z in new[] { -half.Z, half.Z }
                select toBox * new Vector3(x, y, z);
            var seatBox = corners.Aggregate(new Aabb(toBox.Origin, Vector3.Zero), (b, c) => b.Expand(c));
            var surface = (toLevel * seat.GlobalPosition).Y - SurfaceMargin;
            if (surface < seatBox.Position.Y)
                seatBox = seatBox.Expand(new Vector3(seatBox.Position.X, surface, seatBox.Position.Z));
            bounds = bounds is { } merged ? merged.Merge(seatBox) : seatBox;
        }

        return bounds;
    }

    public override void _Ready()
    {
        CollisionMask = 0;
        RefreshLayer();
    }

    // Subscribed on every entry, not in _Ready, so a target that is reparented keeps hearing its level.
    public override void _EnterTree()
    {
        if (_level == null)
            return;
        _level.Changed -= RefreshLayer;
        _level.Changed += RefreshLayer;
        if (IsNodeReady())
            RefreshLayer();
    }

    public override void _ExitTree()
    {
        if (_level != null)
            _level.Changed -= RefreshLayer;
    }

    public override void _Notification(int what)
    {
        // A shelf being carried to a new spot is hidden; its levels must not take clicks at the old spot.
        if (what == NotificationVisibilityChanged)
            RefreshLayer();
    }

    // The hand router plans every click on a board (it claims this target), so the target itself offers none.
    public void Interact()
    {
    }

    public void Highlight()
    {
        if (_highlight != null)
            _highlight.Visible = true;
    }

    public void ClearHighlight()
    {
        if (_highlight != null)
            _highlight.Visible = false;
    }

    // What the target covers holds stock or can take some: its place, or its whole level.
    private bool HoldsOrHasRoom(ShelfLevel level) =>
        Place is { Seat: var seat } ? seat.HasCards || seat.HasRoom : level.Count > 0 || level.HasRoom;

    private void RefreshLayer()
    {
        var open = _level != null && IsInstanceValid(_level) && IsVisibleInTree() && HoldsOrHasRoom(_level);
        CollisionLayer = open ? InteractableLayerBit : 0;
        if (!open)
            ClearHighlight();
    }

    /// <summary>
    ///     One place of a level as a store: the seat a player aims at on the card display. A take gives back the card
    ///     in that place and no other, and a put goes into that place and no other, so the other cards stay where they
    ///     are. The level is the store for everything that has no aim at a place (a Shift-click, a customer, the
    ///     restocker). Nested here so it is part of the click target, a node, and not a class of its own.
    /// </summary>
    public sealed class PlaceStore : IItemStore
    {
        public PlaceStore(ShelfLevel level, DeckSlot seat)
        {
            Level = level;
            Seat = seat;
        }

        /// <summary>The level the place belongs to, which is the store for a Shift-click.</summary>
        public ShelfLevel Level { get; }

        /// <summary>The place's seat.</summary>
        public DeckSlot Seat { get; }

        public int Count => Seat.Cards.Count;

        /// <summary>
        ///     What the shop calls the card in this place ("Rare card"), or null while the place is empty or holds no
        ///     card. The aim prompt names the card with it.
        /// </summary>
        public string? CardName => Seat.Cards is [CardController card] ? SlotPricing.CardName(card) : null;

        public StoredItem? Peek() => Seat.Cards is [.., var top] && StoredItemBodies.IsRecorded(top)
            ? StoredItemBodies.CurrentRecordOf(top)
            : null;

        /// <summary>Whether the place is free and the level takes this item now.</summary>
        public bool CanPut(StoredItem item)
        {
            var stock = ShelfPlacementRule.From(item);
            return Level.IsVisibleInTree() && ShelfPlacementRule.LevelTakes(Level.Kind, Level.Holds, stock)
                   && Seat.CanTake(stock);
        }

        /// <summary>Puts the item into this place, not into the level's first free seat.</summary>
        public bool Put(StoredItem item) => CanPut(item) && Level.PutInto(Seat, item);

        public StoredItem? TakeLast() => Seat.Cards is [.., var top] ? ShelfLevel.TakeBody(top) : null;
    }
}
