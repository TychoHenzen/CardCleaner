using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.CardStacks.Components;
using Godot;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     Reads the decks and piles lying in the scene for a slot and rebuilds them from one, as the nodes' side of
///     <see cref="BundleRecords" />: each with its pose, its pile seed and every card it holds, in the order they went
///     in, so a pile reloads as the same heap.
/// </summary>
internal static class SavedBundles
{
    /// <summary>The records to write for the decks and piles in <paramref name="tree" />.</summary>
    internal static List<object> Capture(SceneTree tree) =>
        BundlesIn(tree)
            .Select(bundle => BundleRecords.RecordOf(new BundleRecords.Saved(bundle.Kind, bundle.GlobalPosition,
                bundle.GlobalRotation, bundle.Cards, bundle.PileSeed)))
            .ToList();

    /// <summary>Frees the scene's decks and piles, then adds each saved one under <paramref name="world" />.</summary>
    internal static void Restore(SceneTree tree, IEnumerable<BundleRecords.Saved> saved, Node3D world)
    {
        foreach (var existing in BundlesIn(tree).ToList())
        {
            existing.GetParent()?.RemoveChild(existing);
            existing.QueueFree();
        }

        foreach (var record in saved)
        {
            var bundle = CardBundle.Create(record.Kind, record.Cards, record.Seed);
            world.AddChild(bundle);
            bundle.GlobalPosition = record.Position;
            bundle.GlobalRotation = record.Rotation;
        }
    }

    private static IEnumerable<CardBundle> BundlesIn(SceneTree tree) =>
        tree.GetNodesInGroup(CardBundle.GroupName).OfType<CardBundle>()
            .Where(bundle => SaveSelection.IsLooseBundle(bundle.IsInsideTree(), bundle.IsQueuedForDeletion(),
                bundle.Count, bundle.IsHeld));
}
