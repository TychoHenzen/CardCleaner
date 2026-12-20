namespace CardCleaner.Scripts.Features.Shop.Shelves;

internal sealed class CloseUpTracker : ICloseUpTracker
{
    private int _count;
    private bool _queued;

    public bool Closing { get; private set; }

    public void Reset(int count) => _count = count;

    public bool Observe(int count, bool hasPlaces)
    {
        var queue = count < _count && !hasPlaces && !Closing && !_queued;
        _queued |= queue;
        _count = count;
        return queue;
    }

    public bool Begin(bool insideTree, bool filledInOrder)
    {
        _queued = false;
        if (!insideTree || filledInOrder)
            return false;

        Closing = true;
        return true;
    }

    public void Complete(int count)
    {
        Closing = false;
        _count = count;
    }
}
