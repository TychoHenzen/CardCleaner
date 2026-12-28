using System.Threading.Tasks;

namespace CardCleaner.Scripts.Features.Automation;

public static class FrameWaits
{
    public static async Task Frames(IFrameClock clock, int count)
    {
        for (var i = 0; i < count; i++)
            await clock.NextFrame();
    }
}
