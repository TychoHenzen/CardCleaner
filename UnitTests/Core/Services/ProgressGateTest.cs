using System.Threading;
using CardCleaner.Scripts.Core.Services;

namespace CardCleaner.Tests.Core.Services;

[TestSuite]
public class ProgressGateTest
{
    [TestCase]
    public void AReportReachesALiveNodeUntilTheTokenIsCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        var gate = new ProgressGate(cancellation.Token);

        Assertions.AssertBool(gate.IsActive(true)).IsTrue();
        Assertions.AssertBool(gate.IsActive(false)).IsFalse();

        cancellation.Cancel();

        Assertions.AssertBool(gate.IsActive(true)).IsFalse();
    }

    [TestCase]
    public void ADefaultTokenNeverCancels()
    {
        Assertions.AssertBool(new ProgressGate(default).IsActive(true)).IsTrue();
    }
}
