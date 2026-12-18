namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>
/// Holds the one session start that arrives before the world map screen is ready (a screen that is not in the tree
/// yet has no runtime to start it).
/// </summary>
internal interface ISessionStartQueue
{
    StartDecision Decide(SessionRequest request, bool screenReady);

    /// <summary>The waiting request, which is no longer waiting once taken, or null when none waits.</summary>
    SessionRequest? Take();
}
