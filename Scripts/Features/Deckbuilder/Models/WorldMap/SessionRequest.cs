using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>The seed cards, the ability cards and the generator of a session the screen is asked to start.</summary>
internal sealed record SessionRequest(CardSignature[] MapSeed, CardSignature[] Abilities, IMapGenerator Generator);
