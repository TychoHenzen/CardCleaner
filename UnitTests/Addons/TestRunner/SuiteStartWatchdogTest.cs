using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using gdUnit4.addons.gdUnit4.src.dotnet;

namespace CardCleaner.Tests.Addons.TestRunner;

/// <summary>
/// SuiteStartWatchdog (issue 448) starts a C# suite again when gdUnit loses its start. Each case drives it with a fake
/// bridge whose attempts either send an event, stay silent until cancelled (a lost start), or send late.
/// </summary>
[TestSuite]
public class SuiteStartWatchdogTest
{
    // Every silent attempt waits out the whole bound, so the bound is kept short. A busy machine can stall for longer
    // than that, so an attempt that must start under it sends its event before it returns (StartsAtOnce).
    private static readonly TimeSpan Bound = TimeSpan.FromMilliseconds(100);
    // For a case in which the bound must not run out: the bound the addon runs with, which no case waits for.
    private static readonly TimeSpan UnreachedBound = SuiteStartWatchdog.DefaultPolicy.StartBound;
    private const int Attempts = 3;
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(50);

    [TestCase]
    public static async Task AnAttemptThatStartsRunsOnce()
    {
        var bridge = new FakeBridge(Starts);

        await bridge.Run(Attempts, UnreachedBound);

        AssertThat(bridge.AttemptsStarted).IsEqual(1);
        AssertThat(bridge.LostStarts).IsEmpty();
        AssertThat(bridge.Forwarded).ContainsExactly("event 1");
    }

    [TestCase]
    public static async Task ASilentAttemptIsAbandonedAndTheSuiteStartsAgain()
    {
        var bridge = new FakeBridge(StaysSilent, StartsAtOnce);

        await bridge.Run(Attempts);

        AssertThat(bridge.AttemptsStarted).IsEqual(2);
        AssertThat(bridge.LostStarts).ContainsExactly(1);
        AssertThat(bridge.CancelledAttempts).ContainsExactly(1);
        AssertThat(bridge.Forwarded).ContainsExactly("event 2");
    }

    [TestCase]
    public static async Task AnEventFromAnAbandonedAttemptIsDropped()
    {
        var bridge = new FakeBridge(StaysSilent, StartsAtOnce);
        await bridge.Run(Attempts);

        bridge.Receivers[0]("late event 1");

        AssertThat(bridge.Forwarded).ContainsExactly("event 2");
        AssertThat(bridge.Dropped).ContainsExactly("late event 1");
    }

    [TestCase]
    public static async Task TheLastAttemptIsNeverAbandoned()
    {
        var bridge = new FakeBridge(StaysSilent, StartsLate);

        await bridge.Run(maxAttempts: 2);

        AssertThat(bridge.AttemptsStarted).IsEqual(2);
        AssertThat(bridge.LostStarts).ContainsExactly(1);
        AssertThat(bridge.Forwarded).ContainsExactly("event 2");
    }

    [TestCase]
    public static async Task AnAttemptThatIgnoresItsCancellationDoesNotBlockTheNextAttempt()
    {
        var bridge = new FakeBridge(IgnoresCancellation, StartsAtOnce);

        await bridge.Run(Attempts);

        AssertThat(bridge.AttemptsStarted).IsEqual(2);
        AssertThat(bridge.LostStarts).ContainsExactly(1);
        AssertThat(bridge.Unsettled).ContainsExactly(1);
        AssertThat(bridge.Forwarded).ContainsExactly("event 2");
    }

    [TestCase]
    public static async Task ACancelledRunIsNotStartedAgain()
    {
        var bridge = new FakeBridge(StaysSilent, Starts);
        using var cancellation = new CancellationTokenSource();
        cancellation.CancelAfter(TimeSpan.FromMilliseconds(10));

        await bridge.Run(Attempts, UnreachedBound, cancellation.Token);

        AssertThat(bridge.AttemptsStarted).IsEqual(1);
        AssertThat(bridge.LostStarts).IsEmpty();
        AssertThat(bridge.Forwarded).IsEmpty();
    }

    // The attempt sends its event at once and finishes, as a suite that started does.
    private static async Task Starts(int attempt, Action<string> receive, CancellationToken token)
    {
        await Task.Yield();
        receive($"event {attempt}");
    }

    // The attempt sends its event before it returns and finishes later, so no bound can run out ahead of its start.
    private static async Task StartsAtOnce(int attempt, Action<string> receive, CancellationToken token)
    {
        receive($"event {attempt}");
        await Task.Yield();
    }

    // The attempt sends its event only after two start bounds, well past the bound, then finishes.
    private static async Task StartsLate(int attempt, Action<string> receive, CancellationToken token)
    {
        await Task.Delay(Bound * 2, CancellationToken.None);
        receive($"event {attempt}");
    }

    // The attempt sends nothing until it is cancelled, as a suite whose start was lost; like the real bridge, it
    // ends quietly on cancellation.
    private static async Task StaysSilent(int attempt, Action<string> receive, CancellationToken token)
    {
        try
        {
            await Task.Delay(Timeout.Infinite, token);
        }
        catch (OperationCanceledException)
        {
        }
    }

    // The attempt never ends, as a run that ignores its token.
    private static Task IgnoresCancellation(int attempt, Action<string> receive, CancellationToken token) =>
        new TaskCompletionSource().Task;

    private delegate Task Attempt(int attempt, Action<string> receive, CancellationToken token);

    private sealed class FakeBridge(params Attempt[] attempts)
    {
        public int AttemptsStarted { get; private set; }
        public List<Action<string>> Receivers { get; } = new();
        public List<int> CancelledAttempts { get; } = new();
        public List<int> LostStarts { get; } = new();
        public List<int> Unsettled { get; } = new();
        public List<string> Forwarded { get; } = new();
        public List<string> Dropped { get; } = new();

        public Task Run(int maxAttempts, TimeSpan? startBound = null, CancellationToken cancellation = default) =>
            SuiteStartWatchdog.Run<string>(
                Start,
                new SuiteStartWatchdog.Callbacks<string>(Forwarded.Add, LostStarts.Add, Dropped.Add, Unsettled.Add),
                new SuiteStartWatchdog.Policy(startBound ?? Bound, maxAttempts, Settle),
                cancellation);

        private Task Start(Action<string> receive, CancellationToken token)
        {
            var attempt = ++AttemptsStarted;
            Receivers.Add(receive);
            token.Register(() => CancelledAttempts.Add(attempt));
            return attempts[attempt - 1](attempt, receive, token);
        }
    }
}
