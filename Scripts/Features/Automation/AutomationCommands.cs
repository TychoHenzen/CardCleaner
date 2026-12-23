using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     Builds the command table of the automation agent on the running game, and gives its commands the frame waits.
///     Commands run one at a time on the main thread and await frames, which keep firing while the tree is paused.
/// </summary>
public sealed class AutomationCommands : IFrameClock
{
    private readonly Node _host;
    private readonly ICommandTable _table = CommandTables.Create();

    public AutomationCommands(Node host)
    {
        _host = host;
        var pointer = Pointers.Create(new VirtualPointer(host), this);
        var session = new CoreCommands(host);
        var aim = ViewAims.Create(new ViewAim(host), this, pointer);
        SessionCommandSet.Register(_table, this, session);
        InputCommandSet.Register(_table, this, new InputCommands(), pointer);
        InspectCommandSet.Register(_table, new InspectCommands(host));
        UiCommandSet.Register(_table, this, new UiList(host), pointer);
        MotionCommandSet.Register(_table, new MotionRig(new MotionCommands(host), aim, pointer, this, session));
        CaptureCommandSet.Register(_table, new CaptureCommands(host));
    }

    public Task<string> Execute(AutomationRequest request) => _table.Execute(request);

    public async Task NextFrame() => await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);

    public async Task NextPhysicsFrame() =>
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
}
