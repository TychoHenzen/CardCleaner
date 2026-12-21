using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The automation mouse: where it is, and the motion and button events it builds.</summary>
[TestSuite]
public class PointerTest
{
    private readonly List<ButtonEdge> _edges = [];
    private readonly List<(Vector2 At, Vector2 Relative)> _motions = [];
    private IPointer _mouse = null!;

    [BeforeTest]
    public void Setup()
    {
        _edges.Clear();
        _motions.Clear();
        var device = Substitute.For<IPointerDevice>();
        device.ViewportSize.Returns(new Vector2(200, 100));
        device.When(d => d.Button(Arg.Any<ButtonEdge>())).Do(c => _edges.Add(c.Arg<ButtonEdge>()));
        device.When(d => d.Motion(Arg.Any<Vector2>(), Arg.Any<Vector2>()))
            .Do(c => _motions.Add((c.ArgAt<Vector2>(0), c.ArgAt<Vector2>(1))));
        _mouse = Pointers.Create(device, new FakeClock());
    }

    [TestCase]
    public async Task ItStartsAtTheCentreAndRelativeMotionDoesNotMoveIt()
    {
        var reply = await _mouse.Move(Args("{\"dx\": 5}"));

        AssertThat(reply!.ToJsonString()).IsEqual("[100,50]");
        AssertBool(_motions[0] == (new Vector2(100, 50), new Vector2(5, 0))).IsTrue();
    }

    [TestCase]
    public async Task MovingToAPointReportsTheDistanceAndKeepsThePosition()
    {
        var reply = await _mouse.Move(Args("{\"x\": 10, \"y\": 20}"));

        AssertThat(reply!.ToJsonString()).IsEqual("[10,20]");
        AssertBool(_motions[0].Relative == new Vector2(-90, -30)).IsTrue();
        AssertBool(_mouse.Position == new Vector2(10, 20)).IsTrue();
    }

    [TestCase]
    public async Task AClickPressesAndReleasesWithTheModifiersAndADoubleFlagOnThePress()
    {
        var reply = await _mouse.Click(Args("{\"button\": \"right\", \"double\": true, \"ctrl\": true}"));

        AssertThat(reply!.ToJsonString()).IsEqual("{\"at\":[100,50],\"button\":\"Right\"}");
        AssertThat(string.Join(" ", _edges.Select(e => $"{e.Button}:{e.Pressed}:{e.DoubleClick}:{(long)e.Mask}")))
            .IsEqual("Right:True:True:2 Right:False:False:0");
        AssertBool(_edges.All(e => e.Modifiers is { Ctrl: true, Shift: false })).IsTrue();
    }

    [TestCase]
    public async Task TheWheelClicksOncePerStepInItsDirection()
    {
        var reply = await _mouse.Wheel(Args("{\"steps\": -2}"));

        AssertThat(reply!.ToJsonString()).IsEqual("-2");
        AssertThat(_edges.Count).IsEqual(4);
        AssertBool(_edges.All(e => e.Button == MouseButton.WheelDown)).IsTrue();
    }

    [TestCase]
    public async Task AnUnknownButtonAndAMoveWithoutAPointFail()
    {
        var button = await Failure(() => _mouse.Click(Args("{\"button\": \"back\"}")));
        var point = await Failure(() => _mouse.Move(Args("{\"x\": 1}")));

        AssertThat(button).IsEqual("button must be left, right or middle, not \"back\"");
        AssertThat(point).IsEqual("give {dx, dy} or {x, y}");
    }

    private static JsonObject Args(string json) => (JsonObject)JsonNode.Parse(json)!;

    private static async Task<string> Failure(System.Func<Task> act)
    {
        try
        {
            await act();
        }
        catch (AutomationException e)
        {
            return e.Message;
        }

        return "";
    }
}
