using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>A frame clock whose frames are over at once; it counts them and can act on each.</summary>
internal sealed class FakeClock : IFrameClock
{
    public int Frames { get; private set; }
    public int PhysicsFrames { get; private set; }
    public System.Action? OnFrame { get; set; }

    public Task NextFrame()
    {
        Frames++;
        OnFrame?.Invoke();
        return Task.CompletedTask;
    }

    public Task NextPhysicsFrame()
    {
        PhysicsFrames++;
        return Task.CompletedTask;
    }
}
