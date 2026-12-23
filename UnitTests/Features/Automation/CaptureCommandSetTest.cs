using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The screenshot command: its path and viewport checks, the scaling and the reply.</summary>
[TestSuite]
public class CaptureCommandSetTest
{
    private ICapturePort _capture = null!;
    private ICapturedFrame _frame = null!;
    private ICommandTable _table = null!;

    [BeforeTest]
    public void Setup()
    {
        _capture = Substitute.For<ICapturePort>();
        _frame = Substitute.For<ICapturedFrame>();
        _frame.Width.Returns(200);
        _frame.Height.Returns(100);
        _frame.SavePng(Arg.Any<string>()).Returns(Error.Ok);
        _capture.Capture(null).Returns(Task.FromResult<ICapturedFrame?>(_frame));
        _table = CommandTables.Create();
        CaptureCommandSet.Register(_table, _capture);
    }

    [TestCase]
    public async Task AScreenshotIsSavedAndScaledOnlyWhenNarrowerAndNotTiny()
    {
        var reply = await Shot(new JsonObject { ["width"] = 50 });
        await Shot(new JsonObject { ["width"] = 400 });
        await Shot(new JsonObject { ["width"] = 8 });

        AssertThat(reply.Result()).IsEqual("{\"path\":\"user://a.png\",\"width\":200,\"height\":100}");
        _frame.Received(1).Resize(50, 25);
        _frame.Received(1).Resize(Arg.Any<int>(), Arg.Any<int>());
    }

    [TestCase]
    public async Task ARelativePathAHeadlessRunAndABadViewportFail()
    {
        var relative = await _table.Run("screenshot", new JsonObject { ["path"] = "a.png" });
        _capture.IsViewport("Nope").Returns((bool?)null);
        _capture.IsViewport("Node").Returns(false);
        var missing = await Shot(new JsonObject { ["viewport"] = "Nope" });
        var plain = await Shot(new JsonObject { ["viewport"] = "Node" });
        _capture.Headless.Returns(true);
        var headless = await Shot(new JsonObject());

        AssertThat(relative.Error()).IsEqual("\"path\" must be absolute or user://");
        AssertThat(missing.Error()).IsEqual("no node at Nope");
        AssertThat(plain.Error()).IsEqual("Node is not a Viewport");
        AssertThat(headless.Error()).Contains("this run is headless");
    }

    [TestCase]
    public async Task ANamedViewportIsCapturedAndAFailedSaveOrNoImageSaysSo()
    {
        _capture.IsViewport("Screen").Returns(true);
        _capture.Capture("Screen").Returns(Task.FromResult<ICapturedFrame?>(null));
        var empty = await Shot(new JsonObject { ["viewport"] = "Screen" });
        _frame.SavePng(Arg.Any<string>()).Returns(Error.FileCantWrite);
        var failed = await Shot(new JsonObject());

        AssertThat(empty.Error()).IsEqual("the viewport returned no image");
        AssertThat(failed.Error()).IsEqual("saving user://a.png failed: FileCantWrite");
    }

    private Task<JsonNode> Shot(JsonObject args)
    {
        args["path"] = "user://a.png";
        return _table.Run("screenshot", args);
    }
}
