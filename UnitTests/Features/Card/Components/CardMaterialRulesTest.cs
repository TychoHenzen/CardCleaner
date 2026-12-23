using CardCleaner.Scripts.Features.Card.Components;
using Godot;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class CardMaterialRulesTest
{
    [TestCase]
    public static void OnlyTheEightGemSlotsTakeAnEmission()
    {
        AssertThat(CardMaterialRules.IsGemIndex(0)).IsTrue();
        AssertThat(CardMaterialRules.IsGemIndex(7)).IsTrue();
        AssertThat(CardMaterialRules.IsGemIndex(-1)).IsFalse();
        AssertThat(CardMaterialRules.IsGemIndex(8)).IsFalse();
    }

    [TestCase]
    public static void ARegionReachesTheShaderAsPositionThenSize()
    {
        var region = CardMaterialRules.RegionOf(new Rect2(0.1f, 0.2f, 0.5f, 0.6f));

        AssertThat(region).IsEqual(new Vector4(0.1f, 0.2f, 0.5f, 0.6f));
    }

    [TestCase]
    public static void AnEmissionColorLosesItsAlpha()
    {
        var emission = CardMaterialRules.EmissionOf(new Color(0.1f, 0.2f, 0.3f, 0.4f));

        AssertThat(emission).IsEqual(new Vector3(0.1f, 0.2f, 0.3f));
    }

    [TestCase]
    public static void TheArtEffectParametersAreTheFourTheEffectsWrite()
    {
        AssertThat(CardMaterialRules.ArtEffectParameters).IsEqual(new[]
        {
            "rarity_effect", "condition_effect", "art_seed", "art_normal_map"
        });
    }
}
