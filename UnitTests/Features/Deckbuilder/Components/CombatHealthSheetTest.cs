using CardCleaner.Scripts.Features.Deckbuilder.Components;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>What the world map's combat UI shows for the health of the two sides.</summary>
[TestSuite]
public class CombatHealthSheetTest
{
    [TestCase]
    public static void ABarFillsByTheShareOfHealthLeft()
    {
        AssertThat(CombatHealthSheet.BarValue(25, 50)).IsEqual(50f);
        AssertThat(CombatHealthSheet.BarValue(50, 50)).IsEqual(100f);
    }

    [TestCase]
    public static void TheTextsNameTheSideAndNeverShowNegativeHealth()
    {
        AssertThat(CombatHealthSheet.PlayerText(37, 50)).IsEqual("Player: 37/50");
        AssertThat(CombatHealthSheet.EnemyText(-4, 30)).IsEqual("Enemy: 0/30");
    }
}
