using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Screens;

internal sealed class DesktopScreen(IEnumerable<DesktopApp> installed) : IDesktopScreen
{
    private readonly HashSet<DesktopApp> _installed = [..installed];
    private DesktopApp? _open;

    public bool WindowVisible => _open != null;

    public bool IsInstalled(DesktopApp app) => _installed.Contains(app);

    public bool IsShown(DesktopApp app) => _open == app;

    public void Open(DesktopApp app)
    {
        Reset();
        if (!IsInstalled(app))
            return;

        _open = app;
    }

    public void Reset() => _open = null;
}
