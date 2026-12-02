#if TOOLS
using CardCleaner.Addons.TileEditor;

namespace CardCleaner.Tests.Addons.TileEditor;

/// <summary>
/// The add-biome dialog's OK handler adds through TryAddBiome, which validates the id before it builds a display
/// name from the id's first letter, so an empty id is refused instead of throwing.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BiomePoolPanelTest
{
    [TestCase]
    public static void AnEmptyIdIsRefusedAndAddsNothing()
    {
        var service = new TileEditorService();
        var panel = AutoFree(new BiomePoolPanel(service))!;

        var result = panel.TryAddBiome("", "");

        AssertBool(result.Valid).IsFalse();
        AssertString(result.Message).IsEqual("ID is required");
        AssertInt(service.BiomeCount).IsEqual(0);
    }

    [TestCase]
    public static void AnIdThatIsNotSnakeCaseIsRefusedAndAddsNothing()
    {
        var service = new TileEditorService();
        var panel = AutoFree(new BiomePoolPanel(service))!;

        var result = panel.TryAddBiome("Deep Forest", "");

        AssertBool(result.Valid).IsFalse();
        AssertString(result.Message).IsEqual("ID must be snake_case starting with a letter");
        AssertInt(service.BiomeCount).IsEqual(0);
    }

    [TestCase]
    public static void AValidIdWithoutADisplayNameIsNamedFromTheId()
    {
        var service = new TileEditorService();
        var panel = AutoFree(new BiomePoolPanel(service))!;

        var result = panel.TryAddBiome("deep_forest", "");

        AssertBool(result.Valid).IsTrue();
        AssertInt(service.BiomeCount).IsEqual(1);
        AssertString(service.GetBiome("deep_forest")!.DisplayName).IsEqual("Deep forest");
    }

    [TestCase]
    public static void ATypedDisplayNameIsKept()
    {
        var service = new TileEditorService();
        var panel = AutoFree(new BiomePoolPanel(service))!;

        var result = panel.TryAddBiome("tundra", "Frozen Tundra");

        AssertBool(result.Valid).IsTrue();
        AssertString(service.GetBiome("tundra")!.DisplayName).IsEqual("Frozen Tundra");
    }

    [TestCase]
    public static void AValidIdIsAddedAfterARefusedOne()
    {
        var service = new TileEditorService();
        var panel = AutoFree(new BiomePoolPanel(service))!;

        var refused = panel.TryAddBiome("", "");
        var added = panel.TryAddBiome("deep_forest", "");

        AssertBool(refused.Valid).IsFalse();
        AssertBool(added.Valid).IsTrue();
        AssertInt(service.BiomeCount).IsEqual(1);
    }
}
#endif
