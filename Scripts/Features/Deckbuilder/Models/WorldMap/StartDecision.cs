namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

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
