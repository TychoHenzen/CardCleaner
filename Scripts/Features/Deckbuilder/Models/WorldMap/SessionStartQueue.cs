using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>The seed cards, the ability cards and the generator of a session the screen is asked to start.</summary>
internal sealed record SessionRequest(CardSignature[] MapSeed, CardSignature[] Abilities, IMapGenerator Generator);

/// <summary>What the screen does with a request to start a session.</summary>
internal enum StartDecision
{
    /// <summary>The request has no seed cards, so it is refused.</summary>
    Refuse,

    /// <summary>The screen is not ready, so the request waits until it is.</summary>
    Wait,

    /// <summary>The screen is ready, so the session starts now.</summary>
    Start
}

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

internal static class SessionStartQueues
{
    internal static ISessionStartQueue Create() => new SessionStartQueue();

    private sealed class SessionStartQueue : ISessionStartQueue
    {
        private SessionRequest? _waiting;

        public StartDecision Decide(SessionRequest request, bool screenReady)
        {
            if (request.MapSeed.Length == 0)
                return StartDecision.Refuse;

            if (screenReady)
                return StartDecision.Start;

            _waiting = request;
            return StartDecision.Wait;
        }

        public SessionRequest? Take()
        {
            var request = _waiting;
            _waiting = null;
            return request;
        }
    }
}
