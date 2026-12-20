using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Packs.Components;
using Godot;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     Reads the sealed containers lying in the scene for a slot and rebuilds them from one, as the nodes' side of
///     <see cref="ContainerRecords" />. Only sealed containers placed from a scene file can be rebuilt, since an
///     opened one has spilled its contents.
/// </summary>
internal static class SavedContainers
{
    /// <summary>
    ///     Ends every booster opening in a hand in <paramref name="tree" />
    ///     (<see cref="CardContainer.FinishOpening" />), so a save finds every card in the hand instead of losing the
    ///     ones still inside the opening booster.
    /// </summary>
    internal static void FinishOpenings(SceneTree tree)
    {
        foreach (var container in tree.GetNodesInGroup("card_containers").OfType<CardContainer>()
                     .Where(container => container.IsOpened).ToList())
            container.FinishOpening();
    }

    /// <summary>
    ///     The records to write for the sealed containers in <paramref name="tree" /> that the hand does not hold.
    /// </summary>
    internal static List<object> Capture(SceneTree tree) =>
        SealedContainersIn(tree).Where(container => SaveSelection.SavesWithContainers(container.IsHeld))
            .Select(RecordOf).ToList();

    /// <summary>The record to write for one sealed container.</summary>
    internal static object RecordOf(CardContainer container) => ContainerRecords.RecordOf(Facts(container));

    /// <summary>What a slot keeps of one container node: its scene, kind, seed, pose, lid, price and contents.</summary>
    internal static ContainerRecords.Saved Facts(CardContainer container) => new(container.SceneFilePath,
        container.Kind, container.SeedForSave(), container.GlobalPosition, container.GlobalRotation,
        container.IsLidOpen, container.ShopPrice, container.Storage?.SavedItems);

    /// <summary>
    ///     Frees the scene's own containers, then adds one container under <paramref name="world" /> per saved one, and
    ///     locks each one saved on a slot's seat back into that slot.
    /// </summary>
    internal static void Restore(SceneTree tree, IEnumerable<ContainerRecords.Saved> saved, Node3D world)
    {
        foreach (var existing in tree.GetNodesInGroup("card_containers").OfType<CardContainer>()
                     .Where(container => SaveSelection.IsSceneContainer(container.SceneFilePath)).ToList())
        {
            // RemoveChild leaves the tree at once, so a held one is released now, not when Godot frees it.
            existing.GetParent()?.RemoveChild(existing);
            existing.QueueFree();
        }

        var slots = SlotsUnder(world).ToList();
        var seated = new List<((CardContainer Container, DeckSlot Slot) Placed, int Seat)>();
        foreach (var record in saved)
        {
            if (Build(record, world) is { } container && SeatOf(slots, record.Position) is { } seat)
                seated.Add(((container, seat.Slot), seat.Index));
        }

        // Locked now, before any physics step, not by the slot's trigger: a seat lies inside its shelf's solid
        // collider, which pushes a free container off the seat, and out of the trigger, on the first step.
        foreach (var (container, slot) in SaveSelection.InSeatOrder(seated))
            slot.TryLock(container);
    }

    /// <summary>
    ///     Builds one saved container under <paramref name="world" /> at its saved pose, with its seed, contents, price
    ///     and lid. Null, with a logged error, when its scene cannot be loaded as a container.
    /// </summary>
    internal static CardContainer? Build(ContainerRecords.Saved record, Node3D world)
    {
        var packed = ResourceLoader.Load<PackedScene>(record.ScenePath);
        var node = packed?.Instantiate();
        if (node is not CardContainer container)
        {
            node?.Free();
            ILog.Error($"Could not restore container from {record.ScenePath}");
            return null;
        }

        // The seed is set before AddChild, so the container never draws its own.
        container.Kind = record.Kind;
        container.ContentSeed = record.Seed;
        container.Storage?.Restore(record.Contents);
        // Before any slot lock, so the slot's price tag shows this price when it repaints.
        container.ShopPrice = record.Price;
        world.AddChild(container);
        // The transform needs the node in the tree, so it is set after AddChild, and so does the lid, whose parts
        // take their shut pose in their own _Ready.
        container.GlobalPosition = record.Position;
        container.GlobalRotation = record.Rotation;
        if (record.LidOpen)
            container.SetLidOpen(true, instantly: true);
        return container;
    }

    private static (DeckSlot Slot, int Index)? SeatOf(IEnumerable<DeckSlot> slots, Vector3 position)
    {
        foreach (var slot in slots)
        {
            if (slot.SeatAt(position) is { } index)
                return (slot, index);
        }

        return null;
    }

    private static IEnumerable<DeckSlot> SlotsUnder(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is DeckSlot slot)
                yield return slot;

            foreach (var nested in SlotsUnder(child))
                yield return nested;
        }
    }

    private static IEnumerable<CardContainer> SealedContainersIn(SceneTree tree) =>
        tree.GetNodesInGroup("card_containers").OfType<CardContainer>()
            .Where(container => SaveSelection.IsSealedContainer(container.IsOpened, container.SceneFilePath));
}
