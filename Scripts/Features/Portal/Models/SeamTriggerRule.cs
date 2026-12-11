using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;

namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>
///     Decides when the backoffice wall seam shows: only while the player stands in the backoffice, and there
///     while they carry at least one special (magical) card, or with any hand once they have passed through the
///     seam on this save, so leaving the card in the workshop cannot lock them out. Common cards have an all-zero
///     signature and never trigger it. A card without a signature counts as common.
/// </summary>
public static class SeamTriggerRule
{
    public static bool ShouldShow(bool isInBackoffice, bool hasPassedThrough, IEnumerable<CardSignature> carriedCards)
    {
        return isInBackoffice
               && (hasPassedThrough || carriedCards.Any(signature => signature.HasMagicalPotential()));
    }
}
