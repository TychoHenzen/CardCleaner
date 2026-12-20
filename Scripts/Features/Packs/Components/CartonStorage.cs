using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Hand.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Packs.Components;

/// <summary>
///     What a cardboard box holds, and how items get in and out of it. A box comes packed with eight booster boxes.
///     While it stands free with its flaps open, a card, booster pack or booster box that lands on top of it goes in
///     where the packer finds room (<see cref="BoxContents" />); one that does not fit stays where it lies. Items come
///     out last in, first out: into a shelf slot (<see cref="TakeInto" />), onto the floor (<see cref="TakeOnto" />),
///     or into every free slot of a shelf at once (<see cref="MoveInto" />). An emptied box stays a box until the
///     player throws it away. The box shows what it holds once its flaps open (<see cref="CartonView" />). As an item
///     store (<see cref="IPickingStore" />) an open box takes records in and gives them out last in, first out, or the
///     last one a target accepts when it is held.
/// </summary>
public partial class CartonStorage : Node3D, IDependent, IPickingStore
{
    // The space over the box's top that catches what lands there: the box's footprint, from its top up.
    private static readonly Vector3 CatchSize = new(0.8f, 0.3f, 0.86f);

    private static readonly Transform3D CatchOffset =
        new(Basis.Identity, new Vector3(0f, CartonSpace.OutsideHeight + CatchSize.Y / 2f, 0f));

    // Containers lie on layer 1 and cards on layer 2.
    private const uint CatchMask = 0b11;
    private const int MostCaughtPerFrame = 16;

    private readonly ICartonStock _stock;
    private CartonView? _view;
    private IServiceResolver? _services;
    private PhysicsShapeQueryParameters3D? _catchQuery;

    public CartonStorage()
    {
        _stock = CartonStocks.Create(() => Box?.ChildScene?.ResourcePath, () => Box?.SeedForSave());
        _stock.Changed += contents => _view?.Show(contents);
    }

    /// <summary>True until anything goes in or out: the box still holds the eight booster boxes it came with.</summary>
    public bool IsFresh => _stock.IsFresh;

    /// <summary>How many items the box holds.</summary>
    public int Count => _stock.Count;

    /// <summary>
    ///     What the box holds, in the order the items went in. A fresh box lists its booster boxes unseeded.
    /// </summary>
    public IReadOnlyList<StoredItem> Items => _stock.Items;

    /// <summary>What a save stores: the items once any went in or out, or null for a fresh box.</summary>
    public IReadOnlyList<StoredItem>? SavedItems => _stock.SavedItems;

    private CardContainer? Box => GetParentOrNull<CardContainer>();

    private bool LidOpen => Box is { IsLidOpen: true };

    public void Inject(IServiceResolver services) => _services = services;

    /// <summary>
    ///     Sets what the box holds, as a save stored it: <paramref name="items" /> in order, or a fresh box when null.
    ///     Called before the box enters the tree.
    /// </summary>
    public void Restore(IReadOnlyList<StoredItem>? items) => _stock.Restore(items);

    /// <summary>Shows the box's contents; the box calls it when its flaps open.</summary>
    public void ShowContents()
    {
        if (_view == null)
        {
            _view = new CartonView { Name = "Contents" };
            AddChild(_view);
        }

        _view.Show(_stock.Shown);
    }

    /// <summary>The item put in last, read from what the box shows, so a fresh box draws no seed.</summary>
    public StoredItem? Peek() => PeekLast(static _ => true);

    /// <summary>The last item <paramref name="accepts" /> allows; looking draws no seed.</summary>
    public StoredItem? PeekLast(System.Func<StoredItem, bool> accepts) => _stock.PeekLast(accepts);

    /// <summary>
    ///     True when the box's flaps are open and the packer finds room for <paramref name="item" />: a card, booster
    ///     pack or booster box, never another cardboard box.
    /// </summary>
    public bool CanPut(StoredItem item) => _stock.CanPut(item, LidOpen);

    /// <summary>
    ///     Puts <paramref name="item" /> in where the packer finds room; false, with nothing changed, otherwise.
    /// </summary>
    public bool Put(StoredItem item) => _stock.Put(item, LidOpen);

    /// <summary>Takes out the item put in last.</summary>
    public StoredItem? TakeLast() => TakeLast(static _ => true);

    /// <summary>
    ///     Takes out the last item <paramref name="accepts" /> allows and returns its record; the items after it are
    ///     packed again, and one that no longer fits is set down beside the box. Null, with no seed drawn, when there
    ///     is none.
    /// </summary>
    public StoredItem? TakeLast(System.Func<StoredItem, bool> accepts) =>
        Box is { } box ? TakeOut(box, accepts, static _ => true)?.Item : null;

    /// <summary>How many items the box holds that <paramref name="accepts" /> takes.</summary>
    public int CountOf(System.Func<StoredItem, bool> accepts) => _stock.CountOf(accepts);

    /// <summary>
    ///     The part of the box a point on it (world space) lies on: its open top, where a click puts the hand's item,
    ///     while the box is open, else its stock.
    /// </summary>
    public AimPart PartAt(Vector3 point) =>
        Box is { } box && CartonRules.AimsAtOpenTop(box.IsLidOpen, box.ToLocal(point).Y)
            ? AimPart.Space
            : AimPart.Stock;

    public override void _PhysicsProcess(double delta)
    {
        if (Box is not { } box || !CartonRules.Catches(box.IsLidOpen, box.IsOpened, box.IsHeld, box.CollisionLayer))
            return;

        // One query, built once: a body keeps its RID when it moves, so only the transform changes each frame.
        _catchQuery ??= new PhysicsShapeQueryParameters3D
        {
            Shape = new BoxShape3D { Size = CatchSize },
            CollisionMask = CatchMask,
            CollideWithAreas = false,
            Exclude = [box.GetRid()],
        };
        _catchQuery.Transform = box.GlobalTransform * CatchOffset;
        foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(_catchQuery, MostCaughtPerFrame))
        {
            if (hit["collider"].AsGodotObject() is RigidBody3D body)
                TryPut(body);
        }
    }

    /// <summary>
    ///     Puts <paramref name="body" /> in the box when the box keeps it (<see cref="StoredItemBodies.ShapeOf" />), it
    ///     lies free in the world and there is room; the body is freed. False, with the body left alone, otherwise.
    /// </summary>
    public bool TryPut(RigidBody3D body)
    {
        if (body == Box || !DeckSlot.IsFreeStock(body) || body.GetParent() is Camera3D
            || StoredItemBodies.ShapeOf(body) is not { } shape
            || !_stock.TryAdmit(body.GetInstanceId(), shape, () => StoredItemBodies.RecordOf(body)))
            return false;

        body.GetParent()?.RemoveChild(body);
        body.QueueFree();
        return true;
    }

    /// <summary>
    ///     Takes out the last item <paramref name="store" /> takes and puts it there. False, with nothing taken, when
    ///     the store takes none of the items or refuses the one taken. Unlike <see
    ///     cref="TakeLast(System.Func{StoredItem, bool})" /> followed by a put, this works on a shut box too: the
    ///     restocker unpacks a box without opening it.
    /// </summary>
    public bool TakeInto(IItemStore store) => Box is { } box && TakeOut(box, store.CanPut, store.Put) != null;

    /// <summary>
    ///     Takes out the last item and sets it down loose at <paramref name="at" />. False when the box is empty.
    /// </summary>
    public bool TakeOnto(Transform3D at) =>
        Box is { } box
        && TakeOut(box, static _ => true, item => StoredItemBodies.Build(item, LooseParent(box), at, box) != null)
        != null;

    /// <summary>
    ///     Moves items into <paramref name="stores" /> while any store takes one, the last item in first, and returns
    ///     how many moved. The first store that takes an item gets it, so one shelf level fills before the next.
    /// </summary>
    public int MoveInto(IReadOnlyList<IItemStore> stores)
    {
        var moved = 0;
        while (_stock.NextStore(stores, static (store, item) => store.CanPut(item)) is var next and >= 0
               && TakeInto(stores[next]))
            moved++;

        return moved;
    }

    // Takes the item out of the data, then sets down any later item that no longer fits once the rest is packed again.
    private CartonTake? TakeOut(CardContainer box, System.Func<StoredItem, bool> accepts,
        System.Func<StoredItem, bool> give)
    {
        if (_stock.TakeLast(accepts, give) is not { } take)
            return null;

        for (var i = 0; i < take.Spilled.Count; i++)
        {
            var beside = CartonRules.SpillPoint(box.GlobalTransform.Origin, box.GlobalBasis.X, i);
            var spilled = take.Spilled[i];
            if (StoredItemBodies.Build(spilled, LooseParent(box), new Transform3D(Basis.Identity, beside), box) == null)
                ILog.Error($"A {spilled.Shape} spilled from a cardboard box could not be set down and was lost");
        }

        return take;
    }

    // Where loose items go: the card spawner's node, as for a container set down, else the box's own parent.
    private Node3D LooseParent(CardContainer box)
    {
        if (_services != null && _services.Has<ICardSpawner>())
            return _services.Get<ICardSpawner>().GetNode();

        return box.GetParent() is Node3D parent and not Camera3D ? parent : (Node3D)GetTree().CurrentScene;
    }
}
