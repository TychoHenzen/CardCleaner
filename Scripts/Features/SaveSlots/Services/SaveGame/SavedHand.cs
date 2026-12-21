using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     Reads the player's hand for a slot and puts it back, as the nodes' side of <see cref="HandRecords" />. The
///     scene's card, container, deck and pile lists leave out what the hand holds.
/// </summary>
internal static class SavedHand
{
    private const string Holder = "The hand";

    /// <summary>The player's hand in <paramref name="tree" />, or null when the scene has none.</summary>
    // ASSUMPTION: one player has one hand (Risk Low), so the first hand in the group is the player's.
    internal static IHand? HandIn(SceneTree tree) =>
        tree.GetNodesInGroup(IHand.GroupName).OfType<IHand>().FirstOrDefault();

    /// <summary>The record to write for <paramref name="hand" />.</summary>
    internal static object Capture(IHand hand) =>
        HandRecords.RecordOf(hand.FrontIndex, hand.Items.Select(ItemOf).OfType<object>());

    private static object? ItemOf(Node3D body) => body switch
    {
        CardController card => HandRecords.CardItem(StoredItemBodies.RecordOf(card)),
        CardContainer container => HandRecords.ContainerItem(SavedContainers.Facts(container)),
        CardBundle pile => HandRecords.PileItem(new HandRecords.SavedPile(pile.Cards, pile.PileSeed)),
        _ => null
    };

    /// <summary>
    ///     Empties the player's hand, then builds every saved item under <paramref name="world" /> and gives it to the
    ///     hand in the saved order, and makes the saved front item the front again. An item that cannot be built or
    ///     that the hand refuses is logged; the front then stays on the same saved item when it was built.
    /// </summary>
    internal static void Restore(SceneTree tree, HandRecords.Saved saved, Node3D world, ICardSpawningService? spawning)
    {
        if (HandIn(tree) is not { } hand)
        {
            ILog.Error($"{Holder} was saved but the scene has no hand to restore it to");
            return;
        }

        foreach (var held in hand.Items.ToList())
        {
            // RemoveChild leaves the tree at once, so the hand lets go of it now.
            held.GetParent()?.RemoveChild(held);
            held.QueueFree();
        }

        var front = new HandFront(saved.Front);
        for (var i = 0; i < saved.Items.Count; i++)
        {
            var body = Build(saved.Items[i], world, spawning);
            if (body == null)
            {
                ILog.Error($"{Holder} item {i} could not be built and is lost");
                continue;
            }

            if (!hand.TryTake(body))
            {
                // Built at the world origin (a card) or its saved pose (a container); moved to the player instead.
                if (hand is Node3D at)
                    body.GlobalPosition = at.GlobalPosition;
                ILog.Error($"{Holder} refused saved item {i}; it is left where the player stands");
                continue;
            }

            front.Taken(i, hand.Count);
        }

        if (front.HasFront)
            hand.SetFront(front.Index);
    }

    private static Node3D? Build(object item, Node3D world, ICardSpawningService? spawning) => item switch
    {
        StoredCard card => StoredItemBodies.BuildCard(card, world, Transform3D.Identity, spawning),
        ContainerRecords.Saved container => SavedContainers.Build(container, world),
        HandRecords.SavedPile pile => BuildPile(pile, world),
        _ => null
    };

    private static CardBundle BuildPile(HandRecords.SavedPile pile, Node3D world)
    {
        var bundle = CardBundle.Create(CardBundleKind.Pile, pile.Cards, pile.Seed);
        world.AddChild(bundle);
        return bundle;
    }
}
