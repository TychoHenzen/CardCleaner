namespace CardCleaner.Scripts.Features.Shop.Screens;

internal sealed class TerminalSession : ITerminalSession
{
    public bool IsOpen { get; private set; }

    public bool TryOpen(bool canOpen)
    {
        if (IsOpen || !canOpen)
            return false;

        IsOpen = true;
        return true;
    }

    public bool TryClose()
    {
        if (!IsOpen)
            return false;

        IsOpen = false;
        return true;
    }

    public bool ClosesOn(bool closeActionPressed) => IsOpen && closeActionPressed;
}
