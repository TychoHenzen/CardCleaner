using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class ArtEffectStateTest
{
    [TestCase]
    public static void BeforeTheFirstRequestNothingIsWritten()
    {
        AssertThat(default(ArtEffectState).Effective(true)).IsNull();
    }

    [TestCase]
    public static void EachRequestGetsTheNextNumber()
    {
        var first = default(ArtEffectState).Begin(RarityEffect.Glow, ConditionEffect.None, 1f, false);
        var second = first.Begin(RarityEffect.Foil, ConditionEffect.None, 2f, false);

        AssertThat(first.Request).IsEqual(1);
        AssertThat(second.Request).IsEqual(2);
    }

    [TestCase]
    public static void TheEffectsShowWhileEnabled()
    {
        var state = default(ArtEffectState).Begin(RarityEffect.Foil, ConditionEffect.Worn, 0.25f, true);

        var values = state.Effective(true);

        AssertThat(values).IsEqual(new ArtEffectValues((int)RarityEffect.Foil, (int)ConditionEffect.Worn, 0.25f, true));
    }

    [TestCase]
    public static void SwitchedOffTheShaderGetsNoEffectsButKeepsTheSeed()
    {
        var state = default(ArtEffectState).Begin(RarityEffect.Foil, ConditionEffect.Worn, 0.25f, true);

        var values = state.Effective(false);

        AssertThat(values).IsEqual(new ArtEffectValues(0, 0, 0.25f, true));
        AssertThat(state.Effective(true)!.Value.Rarity).IsEqual((int)RarityEffect.Foil);
    }

    [TestCase]
    public static void AMapForTheLatestRequestIsKeptWithItsEffect()
    {
        var state = default(ArtEffectState).Begin(RarityEffect.Embossed, ConditionEffect.None, 1f, false);

        var delivered = state.Deliver(state.Request, RarityEffect.Glossy);

        AssertThat(delivered).IsNotNull();
        AssertThat(delivered!.Value.Rarity).IsEqual(RarityEffect.Glossy);
        AssertThat(delivered.Value.HasMap).IsTrue();
    }

    [TestCase]
    public static void AMapForASupersededRequestIsDropped()
    {
        var first = default(ArtEffectState).Begin(RarityEffect.Embossed, ConditionEffect.None, 1f, false);
        var second = first.Begin(RarityEffect.Foil, ConditionEffect.None, 2f, false);

        AssertThat(second.Deliver(first.Request, RarityEffect.Glossy)).IsNull();
    }

    [TestCase]
    public static void AMapBeforeAnyRequestIsDropped()
    {
        AssertThat(default(ArtEffectState).Deliver(0, RarityEffect.Glossy)).IsNull();
    }
}
