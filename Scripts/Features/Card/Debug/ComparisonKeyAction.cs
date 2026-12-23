namespace CardCleaner.Scripts.Features.Card.Debug;

/// <summary>What a key of the comparison view asks for.</summary>
public enum ComparisonKeyAction
{
    /// <summary>The key means nothing here.</summary>
    None,

    /// <summary>Add 10 cards.</summary>
    AddTen,

    /// <summary>Add 100 cards.</summary>
    AddHundred,

    /// <summary>Remove the added cards.</summary>
    ClearBatch,

    /// <summary>Switch every card's effects off or on.</summary>
    ToggleEffects
}
