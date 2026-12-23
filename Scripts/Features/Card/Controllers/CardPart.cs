namespace CardCleaner.Scripts.Features.Card.Controllers;

/// <summary>What a card does with a node found under it while it looks for its parts.</summary>
public enum CardPart
{
    /// <summary>Nothing of the card's: the search goes on below it.</summary>
    Other,

    /// <summary>A part to set up; the search goes on below it.</summary>
    Component,

    /// <summary>A part to set up that also acts each physics frame; the search goes on below it.</summary>
    PhysicsComponent,

    /// <summary>The face, which sets up its own parts and hands over the ones that act each physics frame.</summary>
    Face
}
