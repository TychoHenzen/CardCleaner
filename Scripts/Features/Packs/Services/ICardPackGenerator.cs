using CardCleaner.Scripts.Features.Card.Models;

namespace CardCleaner.Scripts.Features.Packs.Services;

/// <summary>Decides what is inside a booster. The container nodes name this, never the generator behind it.</summary>
public interface ICardPackGenerator
{
    /// <summary>The signatures of the cards in one booster, in spawn order.</summary>
    CardSignature[] OpenBooster();
}
