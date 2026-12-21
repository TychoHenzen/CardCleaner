using CardCleaner.Scripts.Features.Card.Controllers;
using Godot;

namespace CardCleaner.Tests.Features.Card.Controllers;

[TestSuite]
public class BlacklightExposureTest
{
    private const float Range = 5f;

    // A spotlight at the origin shining down -Z, 45 degrees to each side, at full energy.
    private static float Exposure(Vector3 card, float spotAngle = 45f, float energy = 1f) =>
        BlacklightExposure.Of(Vector3.Zero, Vector3.Forward, spotAngle, energy, card, Range);

    [TestCase]
    public static void ACardOutsideTheRangeIsDark()
    {
        AssertThat(Exposure(new Vector3(0f, 0f, -100f))).IsEqual(0f);
    }

    [TestCase]
    public static void ACardInFrontWithinRangeIsLit()
    {
        var exposure = Exposure(new Vector3(0f, 0f, -2f));

        AssertThat(exposure).IsGreater(0f);
        AssertThat(exposure).IsLessEqual(1f);
    }

    [TestCase]
    public static void ACardOutsideTheConeIsDark()
    {
        AssertThat(Exposure(new Vector3(5f, 0f, -1f), 30f)).IsEqual(0f);
    }

    [TestCase]
    public static void ACloserCardIsLitMoreThanAFartherOne()
    {
        var near = Exposure(new Vector3(0f, 0f, -1f));
        var far = Exposure(new Vector3(0f, 0f, -4f));

        AssertThat(near).IsGreater(far);
        AssertThat(far).IsGreater(0f);
    }

    [TestCase]
    public static void ACardOnTheAxisAtDistanceOneIsLitByTheFractionOfRangeLeft()
    {
        // On the axis the angle factor is 1, so the exposure is 1 - 1 / 5.
        AssertThat(Exposure(new Vector3(0f, 0f, -1f))).IsEqualApprox(0.8f, 1e-5f);
    }

    [TestCase]
    public static void ACardNearTheEdgeOfTheConeIsLitLessThanOneOnTheAxis()
    {
        var onAxis = Exposure(new Vector3(0f, 0f, -2f));
        var offAxis = Exposure(new Vector3(1.5f, 0f, -2f));

        AssertThat(offAxis).IsLess(onAxis);
        AssertThat(offAxis).IsGreater(0f);
    }

    [TestCase]
    public static void TheLightEnergyScalesTheExposureAndItNeverPassesOne()
    {
        var card = new Vector3(0f, 0f, -1f);

        AssertThat(Exposure(card, 45f, 0.5f)).IsEqualApprox(0.4f, 1e-5f);
        AssertThat(Exposure(card, 45f, 10f)).IsEqual(1f);
    }
}
