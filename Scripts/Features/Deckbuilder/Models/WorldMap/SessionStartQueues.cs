namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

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
