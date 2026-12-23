using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Debug;
using CardCleaner.Scripts.Features.Card.Models.Effects;
using Godot;

namespace CardCleaner.Tests.Features.Card.Debug;

[TestSuite]
public class CardEffectComparisonSheetTest
{
    [TestCase]
    public static void EachKeyOfTheViewMapsToItsAction()
    {
        AssertThat(CardEffectComparisonSheet.KeyAction(Key.Key2)).IsEqual(ComparisonKeyAction.AddTen);
        AssertThat(CardEffectComparisonSheet.KeyAction(Key.Key3)).IsEqual(ComparisonKeyAction.AddHundred);
        AssertThat(CardEffectComparisonSheet.KeyAction(Key.Key0)).IsEqual(ComparisonKeyAction.ClearBatch);
        AssertThat(CardEffectComparisonSheet.KeyAction(Key.E)).IsEqual(ComparisonKeyAction.ToggleEffects);
    }

    [TestCase]
    public static void AnyOtherKeyMeansNothing()
    {
        AssertThat(CardEffectComparisonSheet.KeyAction(Key.A)).IsEqual(ComparisonKeyAction.None);
    }

    [TestCase]
    public static void ACellIsNamedAfterItsRarityAndTier()
    {
        AssertThat(CardEffectComparisonSheet.CellName(CardRarity.Rare, IntensityTier.Dormant))
            .IsEqual($"{CardRarity.Rare}_{IntensityTier.Dormant}");
        AssertThat(CardEffectComparisonSheet.LabelText(CardRarity.Rare, IntensityTier.Dormant))
            .IsEqual($"{CardRarity.Rare}\n{IntensityTier.Dormant}");
    }

    [TestCase]
    public static void ABatchCardIsNamedAfterItsIndex()
    {
        AssertThat(CardEffectComparisonSheet.BatchName(7)).IsEqual("Batch7");
    }

    [TestCase]
    public static void TheReadoutNamesTheCardsTheEffectsAndTheTimes()
    {
        var lines = CardEffectComparisonSheet.Readout(55, true, 16.67, 1.234).Split('\n');

        AssertThat(lines.Length).IsEqual(3);
        AssertThat(lines[0]).IsEqual("55 cards, effects on");
        AssertThat(lines[1]).IsEqual("frame 16.7 ms (capped by vsync), GPU 1.23 ms");
        AssertThat(lines[2]).IsEqual("2: +10 cards   3: +100 cards   0: remove them   E: effects on/off");
    }

    [TestCase]
    public static void SwitchedOffEffectsReadOff()
    {
        AssertThat(CardEffectComparisonSheet.Readout(55, false, 1.0, 1.0)).Contains("effects off");
    }
}
