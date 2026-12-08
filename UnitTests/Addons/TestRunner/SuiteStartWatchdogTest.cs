using System;
using System.Threading;
using System.Threading.Tasks;
using gdUnit4.addons.gdUnit4.src.dotnet;
using static CardCleaner.Tests.Addons.TestRunner.FakeSuiteBridge;

namespace CardCleaner.Tests.Addons.TestRunner;

/// <summary>
/// SuiteStartWatchdog (issue 448) starts a C# suite again when gdUnit loses its start. Each case drives it with a fake
/// bridge whose attempts either send an event, stay silent until cancelled (a lost start), or send late.
/// </summary>
[TestSuite]
public class SuiteStartWatchdogTest
{
    // For a case in which the bound must not run out: the bound the addon runs with, which no case waits for.
    private static readonly TimeSpan UnreachedBound = SuiteStartWatchdog.DefaultPolicy.StartBound;
    private const int Attempts = 3;

    [TestCase]
    public static async Task AnAttemptThatStartsRunsOnce()
    {
        var bridge = new FakeSuiteBridge(Starts);

        await bridge.Run(Attempts, UnreachedBound);

        AssertThat(bridge.AttemptsStarted).IsEqual(1);
        AssertThat(bridge.LostStarts).IsEmpty();
        AssertThat(bridge.Forwarded).ContainsExactly("event 1");
    }

    [TestCase]
    public static async Task ASilentAttemptIsAbandonedAndTheSuiteStartsAgain()
    {
        var bridge = new FakeSuiteBridge(StaysSilent, StartsAtOnce);

        await bridge.Run(Attempts);

        AssertThat(bridge.AttemptsStarted).IsEqual(2);
        AssertThat(bridge.LostStarts).ContainsExactly(1);
        AssertThat(bridge.CancelledAttempts).ContainsExactly(1);
        AssertThat(bridge.Forwarded).ContainsExactly("event 2");
    }

    [TestCase]
    public static async Task AnEventFromAnAbandonedAttemptIsDropped()
    {
        var bridge = new FakeSuiteBridge(StaysSilent, StartsAtOnce);
        await bridge.Run(Attempts);

        bridge.Receivers[0]("late event 1");

        AssertThat(bridge.Forwarded).ContainsExactly("event 2");
        AssertThat(bridge.Dropped).ContainsExactly("late event 1");
    }

    [TestCase]
    public static async Task TheLastAttemptIsNeverAbandoned()
    {
        var bridge = new FakeSuiteBridge(StaysSilent, StartsLate);

        await bridge.Run(maxAttempts: 2);

        AssertThat(bridge.AttemptsStarted).IsEqual(2);
        AssertThat(bridge.LostStarts).ContainsExactly(1);
        AssertThat(bridge.Forwarded).ContainsExactly("event 2");
    }

    [TestCase]
    public static async Task AnAttemptThatIgnoresItsCancellationDoesNotBlockTheNextAttempt()
    {
        var bridge = new FakeSuiteBridge(IgnoresCancellation, StartsAtOnce);

        await bridge.Run(Attempts);

        AssertThat(bridge.AttemptsStarted).IsEqual(2);
        AssertThat(bridge.LostStarts).ContainsExactly(1);
        AssertThat(bridge.Unsettled).ContainsExactly(1);
        AssertThat(bridge.Forwarded).ContainsExactly("event 2");
    }

    [TestCase]
    public static async Task ACancelledRunIsNotStartedAgain()
    {
        var bridge = new FakeSuiteBridge(StaysSilent, Starts);
        using var cancellation = new CancellationTokenSource();
        // Run returns once the watchdog is waiting on the attempt, so the cancel always lands in that wait.
        var run = bridge.Run(Attempts, UnreachedBound, cancellation.Token);
        cancellation.Cancel();
        await run;

        AssertThat(bridge.AttemptsStarted).IsEqual(1);
        AssertThat(bridge.LostStarts).IsEmpty();
        AssertThat(bridge.Forwarded).IsEmpty();
    }
}
