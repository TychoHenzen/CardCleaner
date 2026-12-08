using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using gdUnit4.addons.gdUnit4.src.dotnet;

namespace CardCleaner.Tests.Addons.TestRunner;

/// <summary>
/// Runs SuiteStartWatchdog over one fake attempt per start and records what the watchdog did with each of them.
/// </summary>
internal sealed class FakeSuiteBridge
{
    // Every silent attempt waits out the whole bound, so the bound is kept short. A busy machine can stall for longer
    // than that, so an attempt that must start under it sends its event before it returns (StartsAtOnce).
    private static readonly TimeSpan Bound = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(50);
    private readonly Attempt[] _attempts;

    public FakeSuiteBridge(params Attempt[] attempts) => _attempts = attempts;

    public delegate Task Attempt(int attempt, Action<string> receive, CancellationToken token);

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

    // The attempt sends its event at once and finishes, as a suite that started does.
    public static async Task Starts(int attempt, Action<string> receive, CancellationToken token)
    {
        await Task.Yield();
        receive($"event {attempt}");
    }

    // The attempt sends its event before it returns and finishes later, so no bound can run out ahead of its start.
    public static async Task StartsAtOnce(int attempt, Action<string> receive, CancellationToken token)
    {
        receive($"event {attempt}");
        await Task.Yield();
    }

    // The attempt sends its event only after two start bounds, well past the bound, then finishes.
    public static async Task StartsLate(int attempt, Action<string> receive, CancellationToken token)
    {
        await Task.Delay(Bound * 2, CancellationToken.None);
        receive($"event {attempt}");
    }

    // The attempt sends nothing until it is cancelled, as a suite whose start was lost; like the real bridge, it
    // ends quietly on cancellation.
    public static async Task StaysSilent(int attempt, Action<string> receive, CancellationToken token)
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
    public static Task IgnoresCancellation(int attempt, Action<string> receive, CancellationToken token) =>
        new TaskCompletionSource().Task;

    private Task Start(Action<string> receive, CancellationToken token)
    {
        var attempt = ++AttemptsStarted;
        Receivers.Add(receive);
        token.Register(() => CancelledAttempts.Add(attempt));
        return _attempts[attempt - 1](attempt, receive, token);
    }
}
