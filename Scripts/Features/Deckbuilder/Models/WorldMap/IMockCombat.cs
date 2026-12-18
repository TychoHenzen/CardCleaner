using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>The mock combat the world map plays at a fight: two health pools and random hits.</summary>
internal interface IMockCombat
{
    /// <summary>Plays one round: one side hits the other, picked by the dice.</summary>
    CombatRound PlayRound(IRandom dice);
}
