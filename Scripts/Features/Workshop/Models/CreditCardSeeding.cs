using CardCleaner.Scripts.Features.Card.Models;

namespace CardCleaner.Scripts.Features.Workshop.Models;

/// <summary>Which card the workshop seats in its card holder, and when.</summary>
public static class CreditCardSeeding
{
    /// <summary>The credit card's signature.</summary>
    public static CardSignature Signature { get; } = new([0f, 0f, 0.5f, 0f, 0f, 0f, 0.5f, 0f]);

    /// <summary>Whether to seat the card now: once, and only while the seeder is in the tree and wired up.</summary>
    public static bool IsDue(bool inTree, bool alreadySeated, bool wired) => inTree && !alreadySeated && wired;
}
