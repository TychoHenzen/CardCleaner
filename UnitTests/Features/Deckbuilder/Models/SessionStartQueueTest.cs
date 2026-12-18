using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Models;

/// <summary>
/// A session start that arrives before the world map screen is ready waits, and a request with no seed is refused.
/// </summary>
[TestSuite]
public class SessionStartQueueTest
{
    [TestCase]
    public static void ARequestWithoutSeedCardsIsRefusedWhetherOrNotTheScreenIsReady()
    {
        var queue = SessionStartQueues.Create();

        AssertThat(queue.Decide(Request(0), true) == StartDecision.Refuse).IsTrue();
        AssertThat(queue.Decide(Request(0), false) == StartDecision.Refuse).IsTrue();
        AssertThat(queue.Take()).IsNull();
    }

    [TestCase]
    public static void ARequestToAReadyScreenStartsAtOnceAndWaitsForNothing()
    {
        var queue = SessionStartQueues.Create();

        AssertThat(queue.Decide(Request(1), true) == StartDecision.Start).IsTrue();
        AssertThat(queue.Take()).IsNull();
    }

    [TestCase]
    public static void ARequestToAScreenThatIsNotReadyWaitsAndIsTakenOnce()
    {
        var queue = SessionStartQueues.Create();
        var request = Request(2);

        AssertThat(queue.Decide(request, false) == StartDecision.Wait).IsTrue();

        AssertThat(ReferenceEquals(queue.Take(), request)).IsTrue();
        AssertThat(queue.Take()).IsNull();
    }

    [TestCase]
    public static void ALaterRequestReplacesTheOneThatWaits()
    {
        var queue = SessionStartQueues.Create();
        queue.Decide(Request(1), false);
        var later = Request(2);
        queue.Decide(later, false);

        AssertThat(ReferenceEquals(queue.Take(), later)).IsTrue();
    }

    private static SessionRequest Request(int seedCards) =>
        new(new CardSignature[seedCards], [], Substitute.For<IMapGenerator>());
}
