using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Tests.Features.Shop.Progression;

[TestSuite]
public class LevelBarSheetTest
{
    [TestCase]
    public void WithoutProgressionTheBarShowsADashAndIsEmpty()
    {
        AssertThat(LevelBarSheet.LevelText(null)).IsEqual("Level -");
        AssertThat(LevelBarSheet.Fill(null)).IsEqual(0d);
    }

    [TestCase]
    public void TheLabelNamesTheLevelAndTheBarFollowsProgress()
    {
        IXpLedger ledger = XpLedgers.Create();
        ledger.AwardCheckout(500);

        AssertThat(LevelBarSheet.LevelText(new Ledger(ledger))).IsEqual("Level 2");
        AssertThat(LevelBarSheet.Fill(new Ledger(ledger))).IsEqual((double)ledger.Progress);
    }

    [TestCase]
    public void TheTopLevelIsMarkedMaxWithAFullBar()
    {
        IXpLedger ledger = XpLedgers.Create();
        ledger.AwardCheckout(5000);

        AssertThat(LevelBarSheet.LevelText(new Ledger(ledger))).IsEqual("Level 5 (max)");
        AssertThat(LevelBarSheet.Fill(new Ledger(ledger))).IsEqual((double)ledger.Progress);
    }

    private sealed class Ledger(IXpLedger ledger) : IShopProgression
    {
        public int Xp => ledger.Xp;

        public int Level => ledger.Level;

        public float Progress => ledger.Progress;

        public bool AtMaxLevel => ledger.AtMaxLevel;

        public event System.Action? ProgressChanged
        {
            add { }
            remove { }
        }

        public void AwardCheckout(int amountPaid) => ledger.AwardCheckout(amountPaid);

        public bool IsUnlocked(string id) => ledger.IsUnlocked(id);

        public int? RequiredLevel(string id) => ledger.RequiredLevel(id);
    }
}
