// Project patch to the vendored gdUnit4 addon (issue 526). Keep it, and its call in GdUnit4CSharpApi.ExecuteAsync,
// when the addon is updated; docs/VENDORED_ADDONS.md names it and MainThreadBridgeGuardTest fails without it.
#pragma warning disable IDE1006
namespace gdUnit4.addons.gdUnit4.src.dotnet;
#pragma warning restore IDE1006

#if GDUNIT4NET_API_V5
using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

using GdUnit4.Api;
using GdUnit4.Core.Commands;

using Godot;

/// <summary>
///     Starts each C# test suite on Godot's main thread, where the package starts it on a thread-pool thread.
///     <para>
///         The package's bridge (<c>GdUnit4NetApiGodotBridge.ExecuteAsync</c>) wraps the whole run in
///         <c>Task.Run</c>. A suite's first await is Godot's process_frame, and that await can complete without
///         suspending, so the suite's constructor, its hooks and its first cases then stay on the pool thread. A hook
///         that touches the scene tree fails there ("The caller thread can't call the function get_node_or_null()
///         on this node"). Called from the main thread, this runs the package's own suite command in place instead:
///         the suite is built on the main thread, awaits process_frame there, and every continuation returns to the
///         main thread through Godot's synchronization context.
///     </para>
///     <para>
///         The package keeps its suite command, its event listener and its logger internal, so they are reached by
///         reflection. When that fails, the run goes to the package's own bridge, as before, and
///         <see cref="FailureReason" /> says why. MainThreadBridgeGuardTest fails then. docs/VENDORED_ADDONS.md names
///         this patch.
///     </para>
/// </summary>
public static class MainThreadSuiteExecutor
{
    private const string CommandTypeName = "GdUnit4.Core.Commands.ExecuteTestSuiteCommand";
    private const string ListenerTypeName = "GdUnit4.Core.Execution.GdUnit4TestEventListener";
    private const string LoggerTypeName = "GdUnit4.Core.Logging.GodotLogger";

    private const BindingFlags AnyConstructor = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private static readonly Func<TestSuiteNode, Callable, Task<Response>>? Starter = Resolve();

    /// <summary>Why the package's internals could not be reached, or null while they can.</summary>
    internal static string? FailureReason { get; private set; }

    /// <summary>
    ///     Runs <paramref name="suites" /> one after the other, reporting to <paramref name="listener" />, and
    ///     starts each on the calling thread. Falls back to the package's bridge when its internals cannot be reached.
    /// </summary>
    /// <param name="suites">The suites to run.</param>
    /// <param name="listener">The Godot callable that receives the test events.</param>
    /// <param name="cancellation">Stops the wait for the run; a suite that has started is not stopped.</param>
    /// <returns>A task that completes when the run has ended, cancelled or failed too.</returns>
    // ASSUMPTION (Low): GDScript calls this on the main thread, as it calls GdUnit4CSharpApi.ExecuteAsync. The suite
    // starts on the calling thread, so a call from elsewhere would run the suite elsewhere.
    public static Task ExecuteAsync(
        IReadOnlyCollection<TestSuiteNode> suites, Callable listener, CancellationToken cancellation)
    {
        if (Starter != null)
            return RunAsync(suites, listener, cancellation);

        GD.PrintErr(
            "gdUnit4 main-thread executor unavailable, running on the package's thread-pool bridge: "
            + FailureReason);
        return GdUnit4NetApiGodotBridge.ExecuteAsync(suites, listener, cancellation);
    }

    private static async Task RunAsync(
        IReadOnlyCollection<TestSuiteNode> suites, Callable listener, CancellationToken cancellation)
    {
        try
        {
            await RunAll(suites, listener).WaitAsync(cancellation);
        }
        catch (OperationCanceledException)
        {
            GD.Print("Running tests are cancelled.");
        }
#pragma warning disable CA1031
        catch (Exception e)
#pragma warning restore CA1031
        {
            var cause = (e as TargetInvocationException)?.InnerException ?? e;
            GD.PrintErr($"{cause.Message}\n{cause.StackTrace}");
        }
    }

    private static async Task RunAll(IReadOnlyCollection<TestSuiteNode> suites, Callable listener)
    {
        foreach (var suite in suites)
        {
            var response = await Starter!(suite, listener);
            if (response.StatusCode == HttpStatusCode.InternalServerError)
                throw new InvalidOperationException(response.Payload);
        }
    }

    // ASSUMPTION (Medium): the package keeps the constructor shapes of its suite command (suite, capture stdout, report
    // orphan nodes) and of its event listener (callable, logger). The settings are the package's own: it captures no
    // stdout (TestEngineSettings default) and reports orphan nodes. A package update that changes a shape lands in
    // FailureReason, and MainThreadBridgeGuardTest fails.
    private static Func<TestSuiteNode, Callable, Task<Response>>? Resolve()
    {
        try
        {
            var assembly = typeof(TestSuiteNode).Assembly;
            var commandType = InternalType(assembly, CommandTypeName, typeof(BaseCommand));
            var listenerType = InternalType(assembly, ListenerTypeName, typeof(ITestEventListener));
            var loggerType = InternalType(assembly, LoggerTypeName, typeof(ITestEngineLogger));
            var commandConstructor = commandType?.GetConstructor(
                AnyConstructor, null, new[] { typeof(TestSuiteNode), typeof(bool), typeof(bool) }, null);
            var listenerConstructor = listenerType?.GetConstructor(
                AnyConstructor, null, new[] { typeof(Callable), typeof(ITestEngineLogger) }, null);
            if (commandConstructor == null || listenerConstructor == null || loggerType == null)
            {
                FailureReason = "gdUnit4.api changed, one of these is gone: "
                    + $"{CommandTypeName}(TestSuiteNode, bool, bool), "
                    + $"{ListenerTypeName}(Callable, ITestEngineLogger), {LoggerTypeName}";
                return null;
            }

            var logger = Activator.CreateInstance(loggerType, true)!;
            return (suite, callable) =>
            {
                var listener = (ITestEventListener)listenerConstructor.Invoke(new object[] { callable, logger });
                var command = (BaseCommand)commandConstructor.Invoke(new object[] { suite, false, true });
                return command.Execute(listener);
            };
        }
#pragma warning disable CA1031
        catch (Exception e)
#pragma warning restore CA1031
        {
            FailureReason = $"{e.GetType().Name}: {e.Message}";
            return null;
        }
    }

    private static Type? InternalType(Assembly assembly, string name, Type assignableTo)
    {
        var type = assembly.GetType(name);
        return type != null && assignableTo.IsAssignableFrom(type) ? type : null;
    }
}
#endif
