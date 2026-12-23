namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>The kinds of thing the hand meets, as its rules tell them apart.</summary>
public enum HeldKind
{
    Card,
    Booster,
    BoosterBox,
    CardboardBox,
    Pile,

    /// <summary>A deck, or any other body the hand never takes.</summary>
    Other
}
