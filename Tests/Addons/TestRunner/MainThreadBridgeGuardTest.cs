using gdUnit4.addons.gdUnit4.src.dotnet;
using Godot;

namespace CardCleaner.Tests.Addons.TestRunner;

/// <summary>
/// Keeps the issue 526 patch of the vendored gdUnit4 addon working. The package's own bridge runs a suite inside
/// Task.Run, and the suite is built before its first await, so unpatched its constructor runs on a pool thread, and
/// its hooks and first cases can follow it there (the first [BeforeTest] then fails on any scene tree call). The first
/// case fails when this suite's constructor, hook or case runs off the main thread. The second fails when the executor
/// cannot reach the package's internals, which would leave every run on the pool.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class MainThreadBridgeGuardTest
{
    private readonly ulong _constructorThread = OS.GetThreadCallerId();
    private ulong _hookThread;

    [BeforeTest]
    public void RecordHookThread() => _hookThread = OS.GetThreadCallerId();

    [TestCase]
    public void TheSuiteConstructorHookAndCaseRunOnTheMainThread()
    {
        var main = OS.GetMainThreadId();
        var caseThread = OS.GetThreadCallerId();

        AssertThat(_constructorThread == main && _hookThread == main && caseThread == main)
            .OverrideFailureMessage(
                $"The suite must start on the main thread {main}, but its constructor ran on {_constructorThread}, "
                + $"its [BeforeTest] hook on {_hookThread} and the case on {caseThread}; the package's bridge starts "
                + "a suite in Task.Run, so start it through MainThreadSuiteExecutor (issue 526)")
            .IsTrue();
    }

    [TestCase]
    public static void TheExecutorReachedThePackagesInternals()
    {
        AssertThat(MainThreadSuiteExecutor.FailureReason)
            .OverrideFailureMessage(
                "MainThreadSuiteExecutor fell back to the package's thread-pool bridge; restore the patch after a "
                + "gdUnit4.api update (issue 526)")
            .IsNull();
    }
}
