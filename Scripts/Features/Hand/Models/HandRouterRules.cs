using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>What one event of the right button does to the hand.</summary>
public enum RightButton
{
    /// <summary>The button was let go: an aimed drop is completed.</summary>
    CompleteDrop,

    /// <summary>A booster opens in the hand, so the press does nothing.</summary>
    Nothing,

    /// <summary>Shift picks up the aimed pile whole.</summary>
    TakePile,

    /// <summary>The container in front is used.</summary>
    UseFront,

    /// <summary>A card starts aiming a drop.</summary>
    AimDrop
}

/// <summary>
///     The choices of the hand's router (<c>CardHighlighter</c>): what the right button does, whether a left click may
///     move anything, and which key hints show.
/// </summary>
public static class HandRouterRules
{
    /// <summary>
    ///     The right button uses the front item: a container opens (a box swings its flaps, a booster box empties, a
    ///     booster opens into the hand) and a card starts aiming a drop. With Shift, an empty hand picks up the aimed
    ///     pile whole.
    /// </summary>
    /// <param name="pressed">False for the release of the button.</param>
    /// <param name="opening">True while a booster opens in the hand.</param>
    /// <param name="takesPile">True when Shift is held on a pile the empty hand would take whole.</param>
    /// <param name="containerInFront">True when the front item is a container.</param>
    public static RightButton RightPress(bool pressed, bool opening, Func<bool> takesPile,
        Func<bool> containerInFront)
    {
        if (!pressed)
            return RightButton.CompleteDrop;
        if (opening)
            return RightButton.Nothing;
        if (takesPile())
            return RightButton.TakePile;

        return containerInFront() ? RightButton.UseFront : RightButton.AimDrop;
    }

    /// <summary>A click moves something only while no booster opens in the hand and no drop is being aimed.</summary>
    public static bool CanClick(bool opening, bool aimingDrop) => !opening && !aimingDrop;

    /// <summary>
    ///     The key hints to show, or null to show none: while a booster opens in the hand nothing it holds can be used.
    /// </summary>
    public static IReadOnlyList<ControlHint>? Hints(bool opening, Func<HandHintState> state) =>
        opening ? null : HandHints.For(state());

    /// <summary>Whether a Shift-click that takes <paramref name="count" /> items takes many.</summary>
    public static bool TakesMany(int count) => count > 1;
}
