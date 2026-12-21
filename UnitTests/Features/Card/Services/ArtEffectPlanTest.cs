using CardCleaner.Scripts.Features.Card.Models.Effects;
using CardCleaner.Scripts.Features.Card.Services;

namespace CardCleaner.Tests.Features.Card.Services;

/// <summary>When a card's rarity effect appears: at once, or once its art's bevel map is baked.</summary>
[TestSuite]
public class ArtEffectPlanTest
{
    private const string Art = "art";

    [TestCase]
    public static void ARarityEffectWaitsForTheBevelMapOfTheArt()
    {
        var (now, artToBake) = new ArtEffectPlan(RarityEffect.Foil, ConditionEffect.Worn).Start(Art);

        Assertions.AssertThat(now).IsEqual(RarityEffect.None);
        Assertions.AssertBool(ReferenceEquals(artToBake, Art)).IsTrue();
    }

    [TestCase]
    public static void ACardWithoutArtShowsItsRarityEffectAtOnce()
    {
        var (now, artToBake) = new ArtEffectPlan(RarityEffect.Foil, ConditionEffect.Worn).Start<string>(null);

        Assertions.AssertThat(now).IsEqual(RarityEffect.Foil);
        Assertions.AssertBool(artToBake == null).IsTrue();
    }

    [TestCase]
    public static void ACardWithoutARarityEffectBakesNothing()
    {
        var (now, artToBake) = new ArtEffectPlan(RarityEffect.None, ConditionEffect.Worn).Start(Art);

        Assertions.AssertThat(now).IsEqual(RarityEffect.None);
        Assertions.AssertBool(artToBake == null).IsTrue();
    }
}
