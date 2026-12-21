using System;
using Saveable;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     What a load has read and not yet put back: the card entries and the hand, which <see cref="GameSaveService" />
///     restores deferred, the hand first. Decides whether the scene's cards are replaced at all, and respawns the
///     entries one by one so one unreadable entry costs only itself. Built by <see cref="PendingRestores" />.
/// </summary>
internal interface IPendingRestore
{
    /// <summary>Holds the hand to restore on the next deferred call.</summary>
    void ExpectHand(HandRecords.Saved hand);

    /// <summary>The held hand, which is forgotten at once; null when none is pending.</summary>
    HandRecords.Saved? TakeHand();

    /// <summary>
    ///     Decides whether a load replaces the scene's cards: not when the save has no card list, and not when
    ///     nothing can spawn them. When it does, the entries are held for <see cref="RecreateCards" />.
    /// </summary>
    bool ExpectCards(NodeSave save, bool canSpawn);

    /// <summary>Whether the deferred respawn has what it needs; logs the reason when it has not.</summary>
    bool CanRecreate(bool canSpawn);

    /// <summary>
    ///     Respawns every held entry through <paramref name="respawn" /> and forgets them. An entry that cannot be read
    ///     or respawned is logged and skipped. Returns how many came back.
    /// </summary>
    int RecreateCards(Action<SavedCardRecord> respawn);
}
