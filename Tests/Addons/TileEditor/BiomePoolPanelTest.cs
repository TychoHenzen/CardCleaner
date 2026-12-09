#if TOOLS
using System.Linq;
using CardCleaner.Addons.TileEditor;
using Godot;

namespace CardCleaner.Tests.Addons.TileEditor;

/// <summary>
/// The add-biome dialog's OK handler adds through TryAddBiome, which validates the id before it builds a display
/// name from the id's first letter, so an empty id is refused instead of throwing. The id "universal" belongs to the
/// panel's own universal tiles section, so the dialog refuses it too.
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

    [TestCase]
    public static void TypingTheUniversalIdShowsAMessageAndDisablesOk()
    {
        var dialog = OpenAddBiomeDialog();

        TypeBiomeId(dialog, "universal");

        AssertBool(dialog.GetOkButton().Disabled).IsTrue();
        AssertString(ValidationMessage(dialog)).IsEqual(UniversalIdMessage);
    }

    [TestCase]
    public static void AnotherIdEnablesOkAgainAfterTheUniversalOne()
    {
        var dialog = OpenAddBiomeDialog();

        TypeBiomeId(dialog, "universal");
        TypeBiomeId(dialog, "universal_plains");

        AssertBool(dialog.GetOkButton().Disabled).IsFalse();
        AssertString(ValidationMessage(dialog)).IsEmpty();
    }

    [TestCase]
    public static void TheUniversalIdIsRefusedAndAddsNothing()
    {
        var service = new TileEditorService();
        var panel = AutoFree(new BiomePoolPanel(service))!;

        var result = panel.TryAddBiome("universal", "");

        AssertBool(result.Valid).IsFalse();
        AssertString(result.Message).IsEqual(UniversalIdMessage);
        AssertInt(service.BiomeCount).IsEqual(0);
    }

    [TestCase]
    public static void AnIdThatOnlyStartsWithUniversalIsAdded()
    {
        var service = new TileEditorService();
        var panel = AutoFree(new BiomePoolPanel(service))!;

        var result = panel.TryAddBiome("universal_plains", "");

        AssertBool(result.Valid).IsTrue();
        AssertInt(service.BiomeCount).IsEqual(1);
    }

    private const string UniversalIdMessage = "ID 'universal' is reserved for the Universal tiles section";

    // Presses the panel's Add Biome button, as the user does, and returns the dialog it opens.
    private static AcceptDialog OpenAddBiomeDialog()
    {
        var panel = new BiomePoolPanel(new TileEditorService());
        AddNode(panel);
        var addButton = panel.FindChildren("*", "Button", true, false).OfType<Button>().Single();
        addButton.EmitSignal(BaseButton.SignalName.Pressed);
        return panel.GetChildren().OfType<AcceptDialog>().Single();
    }

    // Setting LineEdit.Text in code emits no text_changed, which the dialog validates on, so the test emits it.
    private static void TypeBiomeId(AcceptDialog dialog, string id)
    {
        var idField = dialog.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().First();
        idField.Text = id;
        idField.EmitSignal(LineEdit.SignalName.TextChanged, id);
    }

    private static string ValidationMessage(AcceptDialog dialog) =>
        dialog.GetChildren().OfType<VBoxContainer>().Single().GetChildren().OfType<Label>().Last().Text;
}
#endif
