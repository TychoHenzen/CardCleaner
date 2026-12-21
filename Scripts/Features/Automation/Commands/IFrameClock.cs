using System.Threading.Tasks;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The frame waits every command shares; they keep firing while the tree is paused.</summary>
public interface IFrameClock
{
    Task NextFrame();

    Task NextPhysicsFrame();
}

public static class FrameWaits
{
    public static async Task Frames(IFrameClock clock, int count)
    {
        for (var i = 0; i < count; i++)
            await clock.NextFrame();
    }
}
