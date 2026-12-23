using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Pause.Models;

namespace CardCleaner.Scripts.Features.Player.Models;

internal sealed class AimHudPresenter : IAimHudPresenter
{
    private IControlHints? _hints;
    private ICursorOwner? _cursor;

    public event Action? HintsChanged;

    public IReadOnlyList<ControlHint> Hints => _hints?.Hints ?? [];

    public bool HasTarget { get; private set; }

    public void UseCursor(ICursorOwner cursor) => _cursor = cursor;

    public void UseHints(IControlHints hints)
    {
        _hints = hints;
        Attach();
    }

    public void Attach()
    {
        if (_hints == null)
            return;

        _hints.Changed -= Redraw;
        _hints.Changed += Redraw;
        Redraw();
    }

    public void Detach()
    {
        if (_hints != null)
            _hints.Changed -= Redraw;
    }

    public bool IsShownTo(object hud) => _cursor?.HasClaimOtherThan(hud) != true;

    public bool Aim(bool hasTarget)
    {
        if (HasTarget == hasTarget)
            return false;

        HasTarget = hasTarget;
        return true;
    }

    private void Redraw() => HintsChanged?.Invoke();
}
