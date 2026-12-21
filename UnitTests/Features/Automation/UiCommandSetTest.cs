using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The UI commands: what they list, and which button a press finds and how it presses it.</summary>
[TestSuite]
public class UiCommandSetTest
{
    private IUiPort _ui = null!;
    private IPointer _mouse = null!;
    private ICommandTable _table = null!;

    [BeforeTest]
    public void Setup()
    {
        _ui = Substitute.For<IUiPort>();
        _mouse = Substitute.For<IPointer>();
        _table = CommandTables.Create();
        UiCommandSet.Register(_table, new FakeClock(), _ui, _mouse);
    }

    [TestCase]
    public async Task OnlyTextualControlsAreListedUnlessAllAreAsked()
    {
        _ui.VisibleControls().Returns(new[]
        {
            Button("/a", "Go"),
            new UiControl("/b", "Panel", null, new Rect2(0, 0, 1, 1), false, false, "/view")
        });

        var textual = await _table.Run("ui");
        var all = await _table.Run("ui", new JsonObject { ["all"] = true });

        AssertThat(textual.Result()).IsEqual(
            "[{\"node\":\"/a\",\"type\":\"Button\",\"text\":\"Go\",\"rect\":[[10,20],[20,10]]}]");
        AssertThat(all["result"]![1]!.ToJsonString()).IsEqual(
            "{\"node\":\"/b\",\"type\":\"Panel\",\"text\":null,\"rect\":[[0,0],[1,1]],\"viewport\":\"/view\"}");
    }

    [TestCase]
    public async Task AButtonInTheWindowIsClickedAtItsCentre()
    {
        _ui.VisibleControls().Returns(new[] { Button("/a", " Go "), Button("/b", "Stop") });

        var reply = await _table.Run("press", new JsonObject { ["text"] = "go" });

        AssertThat(reply.Result()).IsEqual("{\"clicked\":\"/a\",\"at\":[20,25]}");
        await _mouse.Received().MoveTo(new Vector2(20, 25));
        await _mouse.Received().Press(MouseButton.Left, new Vector2(20, 25), false, KeyModifiers.None);
    }

    [TestCase]
    public async Task AButtonInASubViewportIsSentItsSignal()
    {
        _ui.At("/c").Returns(Button("/c", "Buy") with { Viewport = "/screen" });

        var reply = await _table.Run("press", new JsonObject { ["node"] = "/c" });

        AssertThat(reply.Result()).IsEqual("{\"pressed\":\"/c\",\"via\":\"signal\"}");
        _ui.Received().SignalPressed("/c");
    }

    [TestCase]
    public async Task AMissingAmbiguousDisabledOrWrongButtonFails()
    {
        _ui.VisibleControls().Returns(new[] { Button("/a", "Go"), Button("/b", "Go") });
        _ui.At("/d").Returns(Button("/d", "Off") with { Disabled = true });
        _ui.At("/e").Returns(Button("/e", "Label") with { IsButton = false });

        var none = await _table.Run("press", new JsonObject { ["text"] = "Run" });
        var two = await _table.Run("press", new JsonObject { ["text"] = "Go" });
        var disabled = await _table.Run("press", new JsonObject { ["node"] = "/d" });
        var wrong = await _table.Run("press", new JsonObject { ["node"] = "/e" });
        var absent = await _table.Run("press", new JsonObject { ["node"] = "/z" });

        AssertThat(none.Error()).IsEqual("no visible button reads \"Run\"");
        AssertThat(two.Error()).IsEqual("2 buttons read \"Go\": /a, /b");
        AssertThat(disabled.Error()).IsEqual("/d is disabled");
        AssertThat(wrong.Error()).IsEqual("/e is not a button");
        AssertThat(absent.Error()).IsEqual("no node at /z");
    }

    private static UiControl Button(string path, string text) =>
        new(path, "Button", text, new Rect2(10, 20, 20, 10), true, false, null);
}
