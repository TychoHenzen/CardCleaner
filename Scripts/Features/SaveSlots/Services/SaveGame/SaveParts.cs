using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Saveable;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The parts of a game save under the one save node's keys ("cards", "containers", "bundles", "hand"): how each
///     part is put into a <see cref="NodeSave" />, and how every part is read and checked before the load frees a
///     node.
/// </summary>
internal static class SaveParts
{
    internal const string CardsKey = "cards";
    private const string ContainersKey = "containers";
    private const string BundlesKey = "bundles";
    private const string HandKey = "hand";

    /// <summary>
    ///     What a slot's save holds besides the cards, every record already checked; null for a part it lacks.
    /// </summary>
    internal sealed record Read(
        List<ContainerRecords.Saved>? Containers,
        List<BundleRecords.Saved>? Bundles,
        HandRecords.Saved? Hand);

    internal static void PutCards(NodeSave save, List<Dictionary<string, object?>> cards)
    {
        save.SetOrAddProperty(CardsKey, cards);
        ILog.Print($"Saved {cards.Count} cards to persistence data");
    }

    internal static void PutContainers(NodeSave save, List<object> containers)
    {
        save.SetOrAddProperty(ContainersKey, containers);
        ILog.Print($"Saved {containers.Count} containers to persistence data");
    }

    internal static void PutBundles(NodeSave save, List<object> bundles)
    {
        save.SetOrAddProperty(BundlesKey, bundles);
        ILog.Print($"Saved {bundles.Count} decks and piles to persistence data");
    }

    internal static void PutHand(NodeSave save, object hand, int count)
    {
        save.SetOrAddProperty(HandKey, hand);
        ILog.Print($"Saved {count} items in hand to persistence data");
    }

    /// <summary>
    ///     Checks every container, deck, pile and hand record before the first node is freed, so a malformed record
    ///     throws <see cref="FormatException" /> and leaves the scene as it was.
    /// </summary>
    internal static Read ReadAll(NodeSave save) => new(
        ReadList(save, ContainersKey, ContainerRecords.Parse),
        ReadList(save, BundlesKey, BundleRecords.Parse),
        save.TryGetProperty<object>(HandKey, out var handRaw) && handRaw != null ? HandRecords.Parse(handRaw) : null);

    // A list part's records: null when the save lacks the key, and an empty list when the key holds null.
    private static List<T>? ReadList<T>(NodeSave save, string key, Func<List<object>, List<T>> parse) =>
        save.TryGetProperty<List<object>>(key, out var raw) ? parse(raw ?? new List<object>()) : null;
}
