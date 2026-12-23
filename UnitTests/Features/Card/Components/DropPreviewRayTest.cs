using CardCleaner.Scripts.Features.Card.Components;
using Godot;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class DropPreviewRayTest
{
    [TestCase]
    public static void TheRayReachesAHundredMetresAlongItsDirection()
    {
        var end = DropPreviewRay.End(new Vector3(0f, 5f, 0f), Vector3.Down);

        AssertThat(end).IsEqual(new Vector3(0f, -95f, 0f));
    }

    [TestCase]
    public static void ARayWithNoDirectionEndsWhereItStarted()
    {
        AssertThat(DropPreviewRay.End(new Vector3(1f, 2f, 3f), Vector3.Zero)).IsEqual(new Vector3(1f, 2f, 3f));
    }

    [TestCase]
    public static void TheLineStopsAtAHitOtherwiseAtTheFarEnd()
    {
        var end = new Vector3(0f, -95f, 0f);

        AssertThat(DropPreviewRay.Stop(end, new Vector3(0f, 1f, 0f))).IsEqual(new Vector3(0f, 1f, 0f));
        AssertThat(DropPreviewRay.Stop(end, null)).IsEqual(end);
    }
}
