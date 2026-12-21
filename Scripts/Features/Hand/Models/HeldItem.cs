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

/// <summary>What the hand's rules need to know about a body, without the body.</summary>
/// <param name="Kind">The kind of thing it is.</param>
/// <param name="PileCards">How many cards a pile holds; 0 for anything else.</param>
/// <param name="Opened">True for a container that has been opened, which the hand no longer takes.</param>
public readonly record struct HeldItem(HeldKind Kind, int PileCards = 0, bool Opened = false);
