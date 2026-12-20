using CardCleaner.Scripts.Features.Shop.Checkout;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Checkout;

[TestSuite]
public class CheckoutPropRulesTest
{
    [TestCase]
    public void AnItemWithoutACopyIsTheDefaultBox()
    {
        AssertThat(CheckoutPropRules.SizeOf(null)).IsEqual(CheckoutPropRules.DefaultSize);
    }

    [TestCase]
    public void ACopyKeepsItsSizeUnlessASideIsTooThinToAimAt()
    {
        var size = CheckoutPropRules.SizeOf(new Vector3(0.32f, 0.005f, 0.45f));

        AssertThat(size.IsEqualApprox(new Vector3(0.32f, 0.04f, 0.45f))).IsTrue();
        AssertThat(CheckoutPropRules.SizeOf(Vector3.One)).IsEqual(Vector3.One);
    }

    [TestCase]
    public void TheMiddleSitsHalfAHeightAboveTheBaseDrop()
    {
        var middle = CheckoutPropRules.Middle(new Vector3(0.2f, 0.06f, 0.28f));

        AssertThat(middle.IsEqualApprox(new Vector3(0f, 0f, 0f))).IsTrue();
        AssertThat(CheckoutPropRules.Middle(new Vector3(1f, 1f, 1f)).Y).IsEqual(0.5f - CheckoutPropRules.BaseDrop);
    }

    [TestCase]
    public void TheHighlightIsALittleBiggerOnEverySide()
    {
        var highlight = CheckoutPropRules.HighlightSize(Vector3.One);

        AssertThat(highlight.IsEqualApprox(Vector3.One * 1.04f)).IsTrue();
    }

    [TestCase]
    public void APropSettlesFromWhereItRestsOrElseFromWhereItStands()
    {
        AssertThat(CheckoutPropRules.RestAfter(null, 1.0f, 0.1f)).IsEqualApprox(0.9f, 0.0001f);
        AssertThat(CheckoutPropRules.RestAfter(0.8f, 1.0f, 0.1f)).IsEqualApprox(0.7f, 0.0001f);
    }

    [TestCase]
    public void AnItemCanBeScannedUntilItIs()
    {
        AssertThat(CheckoutPropRules.CanScan(false)).IsTrue();
        AssertThat(CheckoutPropRules.CanScan(true)).IsFalse();
    }
}
