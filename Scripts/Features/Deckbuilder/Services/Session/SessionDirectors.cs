using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session.Generation;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.Session;

/// <summary>Builds the session director that a <see cref="GameSessionService"/> holds as its model.</summary>
internal static class SessionDirectors
{
    /// <summary>
    /// Builds a director from the factories the container registers. Its generations report progress through
    /// <paramref name="progressHosts"/>, or at once on the reporting thread when that is null.
    /// </summary>
    internal static ISessionDirector Create(
        ISessionFactory sessions,
        ICombatSystemFactory combat,
        ProgressHostFactory? progressHosts = null) =>
        new SessionDirector(sessions, combat, progressHosts ?? ProgressHost.Immediate);
}
