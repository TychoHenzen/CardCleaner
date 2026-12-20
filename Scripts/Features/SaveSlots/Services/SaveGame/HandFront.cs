namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     Follows which place of the refilled hand holds the item that was the front when the hand was saved. Items that
///     could not be built or that the hand refused leave places out, so the saved index and the new one can differ.
/// </summary>
internal sealed class HandFront
{
    private readonly int _savedFront;

    internal HandFront(int savedFront) => _savedFront = savedFront;

    /// <summary>The place of the saved front item in the hand, or -1 while it has not been taken.</summary>
    internal int Index { get; private set; } = -1;

    /// <summary>Whether the hand has a front item to set.</summary>
    internal bool HasFront => Index >= 0;

    /// <summary>
    ///     Notes that saved item <paramref name="savedIndex" /> is now the hand's last of <paramref name="count" />.
    /// </summary>
    internal void Taken(int savedIndex, int count)
    {
        if (savedIndex == _savedFront)
            Index = count - 1;
    }
}
