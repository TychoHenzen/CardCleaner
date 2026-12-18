namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>Builds the cabinet model that a <see cref="DeckBuilderController"/> holds.</summary>
internal static class Cabinets
{
    internal static ICabinet Create() => new Cabinet();
}
