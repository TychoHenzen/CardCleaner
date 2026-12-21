using System.Linq;
using CardCleaner.Scripts.Features.CardStacks.Models;

namespace CardCleaner.Tests.Features.CardStacks.Models;

/// <summary>A pile shows its newest cards only: a join adds a face, a take frees one, and no other moves.</summary>
[TestSuite]
public class PileFacesTest
{
    [TestCase]
    public static void APileShowsItsNewestCards()
    {
        var shown = Enumerable.Range(0, PileFaces.FacesShown).ToArray();

        AssertThat(PileFaces.Missing([], 3).ToArray()).IsEqual(new[] { 0, 1, 2 });
        AssertThat(PileFaces.Missing([], 100)[0]).IsEqual(100 - PileFaces.FacesShown);
        AssertThat(PileFaces.Missing([], 100).Count).IsEqual(PileFaces.FacesShown);
        AssertThat(PileFaces.Gone(shown, PileFaces.FacesShown + 1).ToArray()).IsEqual(new[] { 0 });
        AssertThat(PileFaces.Missing(shown, PileFaces.FacesShown + 1).ToArray())
            .IsEqual(new[] { PileFaces.FacesShown });
    }

    [TestCase]
    public static void ACardThatLeftLosesItsFace()
    {
        AssertThat(PileFaces.Gone([0, 1, 2], 2).ToArray()).IsEqual(new[] { 2 });
        AssertThat(PileFaces.Missing([0, 1], 2).Count).IsEqual(0);
    }

    [TestCase]
    public static void TheMoundSitsInsideTheDomeTheCardsLieOn()
    {
        var mound = PileFaces.Mound(150);

        AssertThat(mound.Radius).IsEqual(CardBundleRules.PileRadius(150) * 0.95f);
        AssertThat(mound.Height).IsEqual(CardBundleRules.PileHeight(150) * 0.95f);
    }
}
