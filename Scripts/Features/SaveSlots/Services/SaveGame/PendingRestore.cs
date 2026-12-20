using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Saveable;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The state behind <see cref="IPendingRestore" />: the card entries and the hand a load has read and not yet put
///     back.
/// </summary>
internal sealed class PendingRestore : IPendingRestore
{
    private List<object>? _cards;
    private HandRecords.Saved? _hand;

    /// <inheritdoc />
    public void ExpectHand(HandRecords.Saved hand) => _hand = hand;

    /// <inheritdoc />
    public HandRecords.Saved? TakeHand()
    {
        var hand = _hand;
        _hand = null;
        return hand;
    }

    /// <inheritdoc />
    public bool ExpectCards(NodeSave save, bool canSpawn)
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

    /// <inheritdoc />
    public bool CanRecreate(bool canSpawn)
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

    /// <inheritdoc />
    public int RecreateCards(Action<SavedCardRecord> respawn)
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
