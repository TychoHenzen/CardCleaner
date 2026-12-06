using CardCleaner.Scripts.Features.Automation;
using Godot;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>
///     The automation quit sends the window close request, on which the shop saves, before it quits. The test owns the
///     root that gets the request and replaces the quit, so the test run goes on.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class AutomationQuitTest
{
    [TestCase]
    public void QuitSendsTheCloseRequestToTheNodesUnderTheRootBeforeItQuits()
    {
        var root = AutoFree(new Node())!;
        var probe = new CloseRequestProbe();
        root.AddChild(probe);

        CoreCommands.CloseAndQuit(root, () => probe.Log.Add("quit"));

        AssertThat(probe.Log).ContainsExactly(CloseRequestProbe.Received, "quit");
    }
}
