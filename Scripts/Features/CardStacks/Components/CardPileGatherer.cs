using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.CardStacks.Models;
using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Components;

/// <summary>
///     Heaps loose cards into piles (<see cref="CardBundle" />) under its parent, every <see cref="GatherSeconds" />.
///     A loose card is one at rest in the world: frozen (a card freezes once it lies still), on a collision layer, and
///     held by no hand, slot or booster reveal. More than <see cref="CardBundleRules.MostLooseCards" /> loose cards
///     linked within <see cref="LinkDistance" /> of each other become one pile where they lay; a loose card that comes
///     to rest on or beside a pile joins it; and two piles that run into each other become one, the newer pile's cards
///     going on top of the older's. A card that touches a pile joins it sooner, through the pile's own join area. The
///     shop puts it directly under its scene root, which is where a save load puts the cards, decks and piles it
///     restores.
/// </summary>
public partial class CardPileGatherer : Node
{
    private const float DefaultGatherSeconds = 0.5f;
    private const float DefaultLinkDistance = 0.5f;

    /// <summary>How often the loose cards are gathered.</summary>
    [Export] public float GatherSeconds = DefaultGatherSeconds;

    /// <summary>Cards closer together than this lie in close proximity.</summary>
    [Export] public float LinkDistance = DefaultLinkDistance;

    private double _sinceGather;

    public override bool _PropertyCanRevert(StringName property) =>
        property.ToString() is nameof(GatherSeconds) or nameof(LinkDistance) || base._PropertyCanRevert(property);

    public override Variant _PropertyGetRevert(StringName property) => property.ToString() switch
    {
        nameof(GatherSeconds) => DefaultGatherSeconds,
        nameof(LinkDistance) => DefaultLinkDistance,
        _ => base._PropertyGetRevert(property)
    };

    public override void _PhysicsProcess(double delta)
    {
        if (PileGathering.Due(ref _sinceGather, delta, GatherSeconds))
            Gather();
    }

    /// <summary>
    ///     One pass: loose cards join the piles they lie on, form new piles, then touching piles merge
    ///     (<see cref="PileGathering" /> decides each).
    /// </summary>
    public void Gather()
    {
        if (GetParent() is not { } scope)
            return;

        var piles = GetTree().GetNodesInGroup(CardBundle.GroupName).OfType<CardBundle>()
            .Where(bundle => PileGathering.Gathers(bundle.Kind, LooseCards.IsAlive(bundle), bundle.IsHeld,
                scope.IsAncestorOf(bundle)))
            .ToList();
        var loose = GetTree().GetNodesInGroup("Cards").OfType<CardController>()
            .Where(card => scope.IsAncestorOf(card) && PileGathering.IsLoose(card.Freeze, LooseCards.IsFree(card)))
            .ToList();

        JoinPiles(loose, piles);
        FormPiles(loose, piles);
        MergePiles(piles);
    }

    // Each card that lies on or beside a pile goes into that pile; the joined cards leave the list.
    private void JoinPiles(List<CardController> loose, List<CardBundle> piles)
    {
        var joins = PileGathering.Joining(loose.Select(card => card.GlobalPosition).ToList(), Spots(piles),
            LinkDistance);
        var joining = piles.Select((pile, index) =>
            (Pile: pile, Cards: loose.Where((_, card) => joins[card] == index).ToList())).ToList();
        foreach (var (pile, cards) in joining.Where(entry => entry.Cards.Count > 0))
        {
            pile.Add(LooseCards.TakeRecords(cards));
            loose.RemoveAll(cards.Contains);
        }
    }

    private void FormPiles(List<CardController> loose, List<CardBundle> piles)
    {
        var points = loose.Select(card => card.GlobalPosition).ToList();
        foreach (var forming in PileGathering.Forming(points, LinkDistance))
        {
            var cards = forming.Cards.Select(index => loose[index]).ToList();
            if (cards[0].GetParent() is not Node3D parent)
                continue;

            var pile = CardBundle.Create(CardBundleKind.Pile, LooseCards.TakeRecords(cards));
            parent.AddChild(pile);
            pile.GlobalPosition = forming.At;
            piles.Add(pile);
        }
    }

    private static void MergePiles(List<CardBundle> piles)
    {
        foreach (var merge in PileGathering.Merges(Spots(piles)))
            piles[merge.Into].Add(piles[merge.From].Take(piles[merge.From].Count));
    }

    private static List<PileSpot> Spots(List<CardBundle> piles) =>
        piles.Select(pile => new PileSpot(pile.GlobalPosition, pile.Count)).ToList();
}
