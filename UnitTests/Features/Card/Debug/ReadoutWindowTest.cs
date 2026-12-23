using CardCleaner.Scripts.Features.Card.Debug;

namespace CardCleaner.Tests.Features.Card.Debug;

[TestSuite]
public class ReadoutWindowTest
{
    [TestCase]
    public static void AFreshWindowIsNotDue()
    {
        AssertThat(default(ReadoutWindow).IsDue).IsFalse();
        AssertThat(default(ReadoutWindow).FrameMs).IsEqual(0.0);
    }

    [TestCase]
    public static void TheWindowFallsDueOnceHalfASecondHasPassed()
    {
        var window = default(ReadoutWindow).Add(0.25);
        AssertThat(window.IsDue).IsFalse();

        window = window.Add(0.25);

        AssertThat(window.IsDue).IsTrue();
    }

    [TestCase]
    public static void TheFrameTimeIsTheAverageOfTheFramesInMilliseconds()
    {
        var window = default(ReadoutWindow).Add(0.010).Add(0.020).Add(0.030);

        AssertThat(window.FrameMs).IsEqualApprox(20.0, 1e-9);
        AssertThat(window.Frames).IsEqual(3);
    }
}
