namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>What the biome preview does when the map seed cards change.</summary>
internal enum PreviewAction
{
    /// <summary>The preview or the biome catalog is not there yet, so nothing changes.</summary>
    Nothing,

    /// <summary>No seed cards are placed, so the preview shows its empty state.</summary>
    Clear,

    /// <summary>The preview shows the biome split of the placed cards.</summary>
    Distribute
}
