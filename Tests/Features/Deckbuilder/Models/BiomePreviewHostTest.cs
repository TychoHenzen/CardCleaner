using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Models;

/// <summary>
/// The biome preview lives inside the map viewport. Without a viewport there is nowhere to put it, so no preview is
/// created: a parentless Control would never be freed. A preview in the tree shows the card's own biome: one desert
/// card gives one strip, labelled desert, at 100 percent (#727).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BiomePreviewHostTest
{
    [AfterTest]
    public static void TearDown()
    {
        TestServices.Reset();
    }

    [TestCase]
    public static void SetupWithoutAViewportLeavesNoOrphanNode()
    {
        var orphansBefore = OrphanNodeCount();

        new BiomePreviewHost().Setup(null);

        AssertThat(OrphanNodeCount()).IsEqual(orphansBefore);
    }

    [TestCase]
    public static void SetupPutsThePreviewInsideTheViewport()
    {
        var viewport = AutoFree(new SubViewport());

        new BiomePreviewHost().Setup(viewport);

        AssertThat(viewport.GetChildCount()).IsEqual(1);
    }

    [TestCase]
    public static void TwoHostsResolveTheRegisteredCatalog()
    {
        var catalog = new BiomeRegistry();
        TestServices.Container.RegisterSingleton<IBiomeCatalog>(catalog);
        var first = new BiomePreviewHost();
        var second = new BiomePreviewHost();

        TestServices.Resolver.Get<IBiomeCatalog>(first.UseCatalog);
        TestServices.Resolver.Get<IBiomeCatalog>(second.UseCatalog);

        AssertThat(first.Catalog).IsSame(catalog);
        AssertThat(second.Catalog).IsSame(catalog);
    }

    [TestCase]
    public static void SetupDoesNotBuildACatalog()
    {
        var host = new BiomePreviewHost();

        host.Setup(AutoFree(new SubViewport()));

        AssertThat(host.Catalog).IsNull();
    }

    [TestCase]
    public static void UpdateBeforeTheCatalogArrivesDoesNothing()
    {
        var host = new BiomePreviewHost();
        host.Setup(AutoFree(new SubViewport()));
        var recorder = new RecordingCatalog();

        host.Update(new[] { new CardSignature() });
        host.UseCatalog(recorder);

        // The early Update neither threw nor left work behind for the catalog.
        AssertThat(recorder.Lookups).IsEqual(0);
    }

    [TestCase]
    public static void ACatalogSuppliedAfterSetupIsUsedByTheNextUpdate()
    {
        var host = new BiomePreviewHost();
        host.Setup(AutoFree(new SubViewport()));
        var recorder = new RecordingCatalog();
        host.UseCatalog(recorder);

        host.Update(new[] { new CardSignature() });

        AssertThat(host.Catalog).IsSame(recorder);
        AssertThat(recorder.Lookups).IsGreater(0);
    }

    [TestCase]
    public static void UpdateWithoutAPreviewNeverConsultsTheCatalog()
    {
        var host = new BiomePreviewHost();
        var recorder = new RecordingCatalog();
        host.UseCatalog(recorder);

        host.Update(new[] { new CardSignature() });

        AssertThat(recorder.Lookups).IsEqual(0);
    }

    [TestCase]
    public static void OneDesertCardShowsOneStripLabelledDesertAtOneHundredPercent()
    {
        // ASSUMPTION: the desert card is the desert biome's own signature in tiles.json, so its map is desert alone.
        var desert = new CardSignature(new[] { 0.3f, 0.7f, 0.3f, 0.4f, 0f, -0.2f, -0.2f, 0.3f });
        var viewport = AutoFree(new SubViewport())!;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(viewport);
        var catalog = new BiomeRegistry();
        catalog.RegisterDefaultBiomes(new GodotAssetPaths());
        var host = new BiomePreviewHost();
        host.Setup(viewport);
        host.UseCatalog(catalog);

        host.Update(new[] { desert });

        var preview = viewport.GetChild(0);
        var strips = preview.FindChildren("*", nameof(ColorRect), true, false);
        var shownTexts = preview.FindChildren("*", nameof(Label), true, false)
            .Cast<Label>()
            .Where(label => label.Visible)
            .Select(label => label.Text)
            .ToArray();
        AssertThat(strips.Count).IsEqual(1);
        AssertThat(shownTexts).ContainsExactlyInAnyOrder("Biome Distribution Preview", "desert", "100%");
    }

    [TestCase]
    public static async Task ThePreviewAppliesTheStripBoundsFillsAndTextColorsThePlainLayoutGives()
    {
        var viewport = AutoFree(new SubViewport())!;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(viewport);
        var preview = new BiomeDistributionPreview { Size = new Vector2(400, 300) };
        viewport.AddChild(preview);
        await BoundedWait.ProcessFrames(2);
        var split = new Dictionary<string, float> { ["desert"] = 0.75f, ["tundra"] = 0.25f };

        preview.UpdateDistribution(split);
        await BoundedWait.ProcessFrames(2);

        var container = preview.GetChild<Control>(2);
        var strips = BiomeStripLayout.Strips(split);
        var bounds = BiomeStripLayout.Layout(strips, container.Size);
        var rects = container.GetChildren().OfType<ColorRect>().ToArray();
        var labels = container.GetChildren().OfType<Label>().ToArray();
        AssertThat(container.Size.X).IsGreater(0f);
        AssertThat(rects.Length).IsEqual(strips.Count);
        for (var i = 0; i < strips.Count; i++)
        {
            AssertThat(rects[i].Color).IsEqual(strips[i].Fill);
            AssertThat(new Rect2(rects[i].Position, rects[i].Size)).IsEqual(bounds[i].Strip);
            AssertThat(labels[2 * i].Text).IsEqual(strips[i].BiomeId);
            AssertThat(new Rect2(labels[2 * i].Position, labels[2 * i].Size)).IsEqual(bounds[i].Name);
            AssertThat(labels[2 * i + 1].Text).IsEqual(strips[i].PercentText);
            AssertThat(new Rect2(labels[2 * i + 1].Position, labels[2 * i + 1].Size)).IsEqual(bounds[i].Percent);
            AssertThat(labels[2 * i].GetThemeColor("font_color")).IsEqual(strips[i].TextColor);
            AssertThat(labels[2 * i + 1].GetThemeColor("font_color")).IsEqual(strips[i].TextColor);
        }
    }

    private static double OrphanNodeCount() => Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);

    /// <summary>A default catalog that counts how often the distribution calculation asks it for biomes.</summary>
    private sealed class RecordingCatalog : IBiomeCatalog
    {
        private readonly BiomeRegistry _inner = CreateDefault();

        public int Lookups { get; private set; }

        public int Count => _inner.Count;

        public BiomeDefinition? GetBiome(string biomeId) => _inner.GetBiome(biomeId);

        public IEnumerable<BiomeDefinition> GetAllBiomes()
        {
            Lookups++;
            return _inner.GetAllBiomes();
        }

        public IEnumerable<string> GetAllBiomeIds() => _inner.GetAllBiomeIds();

        public BiomeDefinition? FindClosestBySignature(CardSignature signature)
        {
            Lookups++;
            return _inner.FindClosestBySignature(signature);
        }

        private static BiomeRegistry CreateDefault()
        {
            var registry = new BiomeRegistry();
            registry.RegisterDefaultBiomes(new GodotAssetPaths());
            return registry;
        }
    }
}
