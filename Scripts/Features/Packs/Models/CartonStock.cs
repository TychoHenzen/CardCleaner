using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Packs.Models;

internal sealed class CartonStock(Func<string?> childScene, Func<ulong?> seedForSave) : ICartonStock
{
    private BoxContents? _contents;
    private BoxContents? _preview;

    // Bodies that found no room, so a body resting on a full box is not packed again every frame. Any change to what
    // the box holds clears it, since room may have opened up.
    private readonly HashSet<ulong> _noRoom = new();

    public event Action<BoxContents>? Changed;

    public bool IsFresh => _contents == null;

    public int Count => Shown.Count;

    public IReadOnlyList<StoredItem> Items => Shown.Items;

    public IReadOnlyList<StoredItem>? SavedItems => _contents?.Items;

    // A fresh box is shown and counted from an unseeded copy of what it came with, so looking draws no seed.
    public BoxContents Shown => _contents ?? (_preview ??= Packed(FreshItems(null)));

    public void Restore(IReadOnlyList<StoredItem>? items)
    {
        _contents = null;
        _noRoom.Clear();
        if (items != null)
        {
            var (contents, unfit) = BoxContents.Packed(CartonSpace.Packer(), items);
            _contents = contents;
            if (unfit.Count > 0)
                ILog.Error($"{unfit.Count} saved items no longer fit their cardboard box and were left out");
        }

        Changed?.Invoke(Shown);
    }

    public StoredItem? PeekLast(Func<StoredItem, bool> accepts)
    {
        var index = Shown.LastIndexOf(accepts);
        return index < 0 ? null : Shown.Items[index];
    }

    // ASSUMPTION: a shut box takes nothing through a click either, as it catches nothing that lands on it (Risk Low).
    public bool CanPut(StoredItem item, bool lidOpen) =>
        lidOpen
        && item is StoredCard or StoredContainer { Kind: CardContainerKind.Booster or CardContainerKind.Pack }
        && Shown.HasRoomFor(item.Shape);

    public bool Put(StoredItem item, bool lidOpen)
    {
        if (!CanPut(item, lidOpen) || Contents().With(item) is not { } contents)
            return false;

        Change(contents);
        return true;
    }

    public bool TryAdmit(ulong bodyId, ItemShape shape, Func<StoredItem> record)
    {
        if (_noRoom.Contains(bodyId))
            return false;

        // Room is checked on what the box shows, which packs the same shapes in the same places, so an item that does
        // not fit draws no seed: a fresh box stays fresh and the landing container stays unseeded.
        if (!Shown.HasRoomFor(shape))
        {
            _noRoom.Add(bodyId);
            return false;
        }

        if (Contents().With(record()) is not { } contents)
            return false;

        Change(contents);
        return true;
    }

    public CartonTake? TakeLast(Func<StoredItem, bool> accepts, Func<StoredItem, bool> give)
    {
        // The box is asked about what it shows first, so a store that takes none of it draws no seed.
        if (Shown.LastIndexOf(accepts) < 0)
            return null;

        var contents = Contents();
        var index = contents.LastIndexOf(accepts);
        if (index < 0 || !give(contents.Items[index]))
            return null;

        var item = contents.Items[index];
        var (rest, spilled) = contents.Without(index);
        Change(rest);
        return new CartonTake(item, spilled);
    }

    public int CountOf(Func<StoredItem, bool> accepts) => Items.Count(accepts);

    public int NextStore<TStore>(IReadOnlyList<TStore> stores, Func<TStore, StoredItem, bool> canPut)
    {
        var items = Shown.Items;
        for (var index = items.Count - 1; index >= 0; index--)
        {
            var item = items[index];
            for (var store = 0; store < stores.Count; store++)
            {
                if (canPut(stores[store], item))
                    return store;
            }
        }

        return -1;
    }

    private void Change(BoxContents contents)
    {
        _contents = contents;
        _noRoom.Clear();
        Changed?.Invoke(contents);
    }

    // The first time anything goes in or out, the box's own booster boxes become real items, the n-th seeded with
    // ContainerSeeds.ChildSeed of the box's seed and n. The last one in comes out first, so the first taken gets child
    // seed 0.
    private BoxContents Contents()
    {
        if (_contents != null)
            return _contents;

        _contents = Packed(FreshItems(seedForSave()).Reverse());
        _preview = null;
        return _contents;
    }

    private IEnumerable<StoredItem> FreshItems(ulong? seed)
    {
        var scene = childScene();
        if (string.IsNullOrEmpty(scene))
            yield break;

        for (var index = 0; index < CardContainerLayout.ItemsPerContainer; index++)
        {
            yield return new StoredContainer(scene, CardContainerKind.Pack,
                seed is { } parent ? ContainerSeeds.ChildSeed(parent, index) : null, null);
        }
    }

    private static BoxContents Packed(IEnumerable<StoredItem> items) =>
        BoxContents.Packed(CartonSpace.Packer(), items).Contents;
}
