using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Pause.Models;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>
///     What the aim HUD shows: whether it is on screen, whether the crosshair has its ring, and the key hints.
/// </summary>
public interface IAimHudPresenter
{
    /// <summary>Raised when the hint row has to be drawn again.</summary>
    event Action? HintsChanged;

    IReadOnlyList<ControlHint> Hints { get; }

    /// <summary>Whether something is aimed at, which draws the ring around the crosshair.</summary>
    bool HasTarget { get; }

    void UseCursor(ICursorOwner cursor);

    void UseHints(IControlHints hints);

    /// <summary>Listens for hints again after <see cref="Detach" />, as for a HUD back in the tree.</summary>
    void Attach();

    void Detach();

    /// <summary>False while anything but <paramref name="hud" /> holds the cursor: a menu, the PC, the till.</summary>
    bool IsShownTo(object hud);

    /// <summary>Takes the latest aim; true when the crosshair has to be drawn again.</summary>
    bool Aim(bool hasTarget);
}
