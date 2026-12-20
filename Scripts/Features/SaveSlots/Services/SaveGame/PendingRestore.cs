using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Saveable;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     What a load has read and not yet put back: the card entries and the hand, which the node restores deferred, the
///     hand first. Decides whether the scene's cards are replaced at all, and respawns the entries one by one so one
///     unreadable entry costs only itself.
/// </summary>
internal sealed class PendingRestore
{
    private List<object>? _cards;
    private HandRecords.Saved? _hand;

    /// <summary>Holds the hand to restore on the next deferred call.</summary>
    internal void ExpectHand(HandRecords.Saved hand) => _hand = hand;

    /// <summary>The held hand, which is forgotten at once; null when none is pending.</summary>
    internal HandRecords.Saved? TakeHand()
    {
        var hand = _hand;
        _hand = null;
        return hand;
    }

    /// <summary>
    ///     Decides whether a load replaces the scene's cards: not when the save has no card list, and not when
    ///     nothing can spawn them. When it does, the entries are held for <see cref="RecreateCards" />.
    /// </summary>
    internal bool ExpectCards(NodeSave save, bool canSpawn)
    {
        if (!save.TryGetProperty<List<object>>(SaveParts.CardsKey, out var entries))
        {
            ILog.Print("No 'cards' property found in save data");
            return false;
        }

        if (!canSpawn)
        {
            ILog.Print("CardSpawningService not available");
            return false;
        }

        ILog.Print($"Found {entries?.Count ?? 0} cards in save data");
        _cards = entries;
        return true;
    }

    /// <summary>Whether the deferred respawn has what it needs; logs the reason when it has not.</summary>
    internal bool CanRecreate(bool canSpawn)
    {
        ILog.Print("RecreateCards() called");
        if (!canSpawn)
        {
            ILog.Print("CardSpawningService is null");
            return false;
        }

        if (_cards == null)
        {
            ILog.Print("PendingCardData is null");
            return false;
        }

        ILog.Print($"Processing {_cards.Count} card entries");
        return true;
    }

    /// <summary>
    ///     Respawns every held entry through <paramref name="respawn" /> and forgets them. An entry that cannot be read
    ///     or respawned is logged and skipped. Returns how many came back.
    /// </summary>
    internal int RecreateCards(Action<SavedCardRecord> respawn)
    {
        var recreated = 0;
        foreach (var entry in _cards!)
        {
            if (TryRecreate(entry, respawn))
                recreated++;
        }

        _cards = null;
        ILog.Print($"Recreated {recreated} cards from save data");
        return recreated;
    }

    private static bool TryRecreate(object entry, Action<SavedCardRecord> respawn)
    {
        try
        {
            var saved = SavedCardReader.Read(entry);
            if (saved == null)
                return false;

            respawn(saved);
            return true;
        }
        catch (Exception ex)
        {
            ILog.Error($"Failed to recreate card: {ex.Message}");
            return false;
        }
    }
}
