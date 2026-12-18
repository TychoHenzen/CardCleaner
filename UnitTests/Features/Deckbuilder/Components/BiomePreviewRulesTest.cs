using CardCleaner.Scripts.Features.Deckbuilder.Components;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>What the biome preview does when the map seed cards change.</summary>
[TestSuite]
public class BiomePreviewRulesTest
{
    [TestCase]
    public static void APreviewOrCatalogThatIsNotThereYetChangesNothing()
    {
        AssertThat(BiomePreviewRules.ActionFor(false, 3) == PreviewAction.Nothing).IsTrue();
        AssertThat(BiomePreviewRules.ActionFor(false, 0) == PreviewAction.Nothing).IsTrue();
    }

    [TestCase]
    public static void NoCardsClearThePreviewAndSomeCardsShowTheirBiomeSplit()
    {
        AssertThat(BiomePreviewRules.ActionFor(true, 0) == PreviewAction.Clear).IsTrue();
        AssertThat(BiomePreviewRules.ActionFor(true, 2) == PreviewAction.Distribute).IsTrue();
    }
}
