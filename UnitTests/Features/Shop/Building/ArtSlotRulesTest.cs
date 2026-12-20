using CardCleaner.Scripts.Features.Shop.Building;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Building;

[TestSuite]
public class ArtSlotRulesTest
{
    [TestCase]
    public void AnEditReloadsThePreviewOnlyInTheEditorAndInTheTree()
    {
        AssertThat(ArtSlotRules.ReloadsInEditor(true, true)).IsTrue();
        AssertThat(ArtSlotRules.ReloadsInEditor(false, true)).IsFalse();
        AssertThat(ArtSlotRules.ReloadsInEditor(true, false)).IsFalse();
    }

    [TestCase]
    public void AMeshLoadsOnlyFromANamedFileThatExists()
    {
        AssertThat(ArtSlotRules.CanLoad("res://a.fbx", _ => true)).IsTrue();
        AssertThat(ArtSlotRules.CanLoad("res://a.fbx", _ => false)).IsFalse();
        AssertThat(ArtSlotRules.CanLoad(string.Empty, _ => true)).IsFalse();
    }

    [TestCase]
    public void TheGrayboxShowsOnlyWhileNoMeshIsLoaded()
    {
        AssertThat(ArtSlotRules.PlaceholderShown(false)).IsTrue();
        AssertThat(ArtSlotRules.PlaceholderShown(true)).IsFalse();
    }

    [TestCase]
    public void TheEditorShowsTheGrayboxBeforeASaveAndSyncsItAfter()
    {
        AssertThat(ArtSlotRules.PlaceholderOnSave(true, false, true)).IsEqual(true);
        AssertThat(ArtSlotRules.PlaceholderOnSave(false, true, true)).IsEqual(false);
        AssertThat(ArtSlotRules.PlaceholderOnSave(false, true, false)).IsEqual(true);
        AssertThat(ArtSlotRules.PlaceholderOnSave(false, false, true)).IsNull();
    }

    [TestCase]
    public void TheMeshScalesUniformly()
    {
        AssertThat(ArtSlotRules.ArtScaleOf(2f)).IsEqual(new Vector3(2f, 2f, 2f));
        AssertThat(ArtSlotRules.ArtScaleOf(ArtSlotRules.DefaultArtScale)).IsEqual(Vector3.One);
    }

    [TestCase]
    public void TheMeshIsTexturedOnlyWhenAMeshTookTheMaterial()
    {
        AssertThat(ArtSlotRules.Textured(0)).IsFalse();
        AssertThat(ArtSlotRules.Textured(3)).IsTrue();
    }
}
