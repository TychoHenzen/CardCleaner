using Godot;

namespace CardCleaner.Tests.TestUtilities.Helpers;

[TestSuite]
[RequireGodotRuntime]
public class EngineErrorLogTest
{
    // Each case pushes its own error, which the engine writes to its log.
    [TestCase]
    public static void ALogReadsAnErrorPushedAfterItsCapture()
    {
        using var log = EngineErrorLog.Capture();

        GD.PushError("engine error log probe: alive");

        AssertThat(log.Matching("probe: alive").Count).IsEqual(1);
    }

    [TestCase]
    public static void ALogSkipsAnErrorPushedBeforeItsCapture()
    {
        GD.PushError("engine error log probe: before capture");

        using var log = EngineErrorLog.Capture();

        AssertThat(log.Matching("probe: before capture").Count).IsEqual(0);
    }

    [TestCase]
    public static void ADisposedLogReadsNothingMore()
    {
        var log = EngineErrorLog.Capture();
        log.Dispose();

        GD.PushError("engine error log probe: after dispose");

        AssertThat(log.Matching("probe: after dispose").Count).IsEqual(0);
    }
}
