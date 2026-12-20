using CardCleaner.Scripts.Features.Card.Components;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class CardRendererRulesTest
{
    [TestCase]
    public static void ACardIsBakedOnce()
    {
        AssertThat(CardRendererRules.ShouldBake(false)).IsTrue();
        AssertThat(CardRendererRules.ShouldBake(true)).IsFalse();
    }

    [TestCase]
    public static void ABakeWaitsUntilTheMeshAndTheMaterialManagerAreThere()
    {
        AssertThat(CardRendererRules.CanApplyBake(true, true)).IsTrue();
        AssertThat(CardRendererRules.CanApplyBake(false, true)).IsFalse();
        AssertThat(CardRendererRules.CanApplyBake(true, false)).IsFalse();
    }

    [TestCase]
    public static void WithoutAMaterialManagerTheEffectsReadOffAndTheRequestNamesNothing()
    {
        AssertThat(CardRendererRules.ArtEffectsEnabled(null)).IsFalse();
        AssertThat(CardRendererRules.ArtEffectsEnabled(true)).IsTrue();
        AssertThat(CardRendererRules.ArtEffectsEnabled(false)).IsFalse();
        AssertThat(CardRendererRules.NoRequest).IsEqual(0);
    }
}
