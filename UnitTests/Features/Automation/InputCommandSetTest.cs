using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>
///     The raw input commands: the key, action and typing events they send and the mouse calls they make.
/// </summary>
[TestSuite]
public class InputCommandSetTest
{
    private readonly List<KeyEdge> _keys = [];
    private IInputPort _input = null!;
    private IPointer _mouse = null!;
    private ICommandTable _table = null!;
    private FakeClock _clock = null!;

    [BeforeTest]
    public void Setup()
    {
        _keys.Clear();
        _clock = new FakeClock();
        _input = Substitute.For<IInputPort>();
        _input.Keycode("E").Returns(Key.E);
        _input.KeyName(Key.E).Returns("E");
        _input.HasAction("ui_up").Returns(true);
        _input.When(i => i.Send(Arg.Any<KeyEdge>())).Do(call => _keys.Add(call.Arg<KeyEdge>()));
        _mouse = Substitute.For<IPointer>();
        _table = CommandTables.Create();
        InputCommandSet.Register(_table, _clock, _input, _mouse);
    }

    [TestCase]
    public async Task ATappedKeyIsHeldForItsFramesAndTypesInTheCaseShiftAsksFor()
    {
        var reply = await _table.Run("key", new JsonObject { ["key"] = "E", ["frames"] = 3, ["shift"] = true });

        AssertThat(reply.Result()).IsEqual("{\"key\":\"E\",\"mode\":\"tap\"}");
        AssertThat(_keys.Count).IsEqual(2);
        AssertBool(_keys[0].Pressed).IsTrue();
        AssertThat(_keys[0].Unicode).IsEqual((long)'E');
        AssertBool(_keys[0].Modifiers.Shift).IsTrue();
        AssertBool(_keys[1].Pressed).IsFalse();
        AssertThat(_keys[1].Unicode).IsEqual(0L);
        AssertThat(_clock.Frames).IsEqual(4);
    }

    [TestCase]
    public async Task DownAndUpSendOneEdgeAndAnUnknownKeyOrModeFails()
    {
        await _table.Run("key", new JsonObject { ["key"] = "E", ["mode"] = "down" });
        await _table.Run("key", new JsonObject { ["key"] = "E", ["mode"] = "up" });
        var unknown = await _table.Run("key", new JsonObject { ["key"] = "Nope" });
        var mode = await _table.Run("key", new JsonObject { ["key"] = "E", ["mode"] = "hold" });

        AssertThat(string.Join(" ", _keys.Select(k => $"{k.Pressed}:{k.Unicode}"))).IsEqual("True:101 False:0");
        AssertThat(unknown.Error()).IsEqual("unknown key \"Nope\"");
        AssertThat(mode.Error()).IsEqual("mode must be tap, down or up, not \"hold\"");
    }

    [TestCase]
    public async Task AnActionIsPressedAtFullStrengthAndReleasedAtNone()
    {
        var reply = await _table.Run("action", new JsonObject { ["name"] = "ui_up" });
        var unknown = await _table.Run("action", new JsonObject { ["name"] = "none" });

        AssertThat(reply.Result()).IsEqual("{\"action\":\"ui_up\",\"mode\":\"tap\"}");
        _input.Received().SendAction("ui_up", true, 1f);
        _input.Received().SendAction("ui_up", false, 0f);
        AssertThat(unknown.Error()).IsEqual("no input action \"none\"");
    }

    [TestCase]
    public async Task TypingSendsEveryCharacterDownAndUpWithItsUnicode()
    {
        var reply = await _table.Run("type", new JsonObject { ["text"] = "a1" });

        AssertThat(reply.Result()).IsEqual("2");
        AssertThat(string.Join(" ", _keys.Select(k => $"{k.Code}:{k.Pressed}:{k.Unicode}")))
            .IsEqual("A:True:97 A:False:97 Key1:True:49 Key1:False:49");
    }

    [TestCase]
    public async Task TheMouseCommandsGoToTheMouse()
    {
        await _table.Run("mouse_move", new JsonObject { ["dx"] = 1 });
        await _table.Run("click");
        await _table.Run("wheel", new JsonObject { ["steps"] = -1 });

        await _mouse.Received().Move(Arg.Is<JsonObject>(a => a.ContainsKey("dx")));
        await _mouse.Received().Click(Arg.Any<JsonObject>());
        await _mouse.Received().Wheel(Arg.Is<JsonObject>(a => a.ContainsKey("steps")));
    }
}
