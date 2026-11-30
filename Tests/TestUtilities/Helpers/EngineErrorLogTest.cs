using Godot;

namespace CardCleaner.Tests.TestUtilities.Helpers;

[TestSuite]
[RequireGodotRuntime]
public class EngineErrorLogTest
{
    // Pins the engine behaviour the log rests on: a warning pushed while a logger is registered reaches its _LogError.
    [TestCase]
    public static void ARegisteredLogRecordsAWarningPushedWhileItIsAlive()
    {
        using var log = EngineErrorLog.Capture();

        GD.PushWarning("engine error log probe");

        AssertThat(log.Matching("engine error log probe").Count).IsEqual(1);
    }

    [TestCase]
    public static void ADisposedLogRecordsNothingMore()
    {
        var log = EngineErrorLog.Capture();
        log.Dispose();

        GD.PushWarning("engine error log probe after dispose");

        AssertThat(log.Matching("after dispose").Count).IsEqual(0);
    }
}
