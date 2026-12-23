using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class ContainerLidTest
{
    [TestCase]
    public static void AShutLidStaysPutAndIsNotMoving()
    {
        var lid = ContainerLids.Create(0.4f);

        lid.Advance(1f);

        AssertThat(lid.IsOpen).IsFalse();
        AssertThat(lid.Progress).IsEqual(0f);
        AssertThat(lid.Moving).IsFalse();
    }

    [TestCase]
    public static void ALidSetOpenSwingsOverItsSecondsAndStopsAtOpen()
    {
        var lid = ContainerLids.Create(0.4f);

        lid.SetOpen(true, instantly: false);
        AssertThat(lid.Moving).IsTrue();
        lid.Advance(0.2f);
        AssertThat(lid.Progress).IsEqualApprox(0.5f, 0.0001f);
        lid.Advance(0.2f);
        AssertThat(lid.Progress).IsEqual(1f);
        AssertThat(lid.Moving).IsFalse();
        lid.Advance(5f);
        AssertThat(lid.Progress).IsEqual(1f);
    }

    [TestCase]
    public static void ALidSwingsBackShutTheSameWay()
    {
        var lid = ContainerLids.Create(0.4f);
        lid.SetOpen(true, instantly: true);

        lid.SetOpen(false, instantly: false);
        lid.Advance(0.1f);

        AssertThat(lid.IsOpen).IsFalse();
        AssertThat(lid.Progress).IsEqualApprox(0.75f, 0.0001f);
        AssertThat(lid.Moving).IsTrue();
    }

    [TestCase]
    public static void AnInstantSetMovesTheLidAtOnce()
    {
        var lid = ContainerLids.Create(0.4f);

        lid.SetOpen(true, instantly: true);

        AssertThat(lid.IsOpen).IsTrue();
        AssertThat(lid.Progress).IsEqual(1f);
        AssertThat(lid.Moving).IsFalse();
    }
}
