using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     When and in what order <see cref="CardDropper" /> lets go of held cards. The dropper passes in what the hand
///     holds and applies the answer.
/// </summary>
public static class CardDropRules
{
    /// <summary>The input action that drops the front card where it hangs.</summary>
    public const string SingleDropAction = "card_drop_single";

    /// <summary>Aiming a drop needs held items and a hand that is not opening a booster.</summary>
    public static bool CanStart(int heldCount, bool handOpening) => heldCount > 0 && !handOpening;

    /// <summary>
    ///     X drops the front item only when it is a card (a container in front stays) and no drop is being aimed.
    /// </summary>
    public static bool CanDropSingle(bool preparing, bool frontIsCard) => !preparing && frontIsCard;

    /// <summary>The preview follows the cards while a drop is aimed and something is held.</summary>
    public static bool ShouldUpdatePreview(bool preparing, int heldCount) => preparing && heldCount > 0;

    /// <summary>
    ///     The order a completed drop lets go in: the last card first, as the old holder let go of them, so each
    ///     release re-lays the rest only once.
    /// </summary>
    public static IEnumerable<int> ReleaseOrder(int heldCount)
    {
        for (var i = heldCount - 1; i >= 0; i--)
            yield return i;
    }
}
