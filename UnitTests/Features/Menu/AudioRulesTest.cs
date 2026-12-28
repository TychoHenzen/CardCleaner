using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Menu.Models;
using CardCleaner.Tests.TestUtilities;
using NSubstitute;

namespace CardCleaner.Tests.Features.Menu;

/// <summary>Which bus gets which volume, and what a missing bus does.</summary>
[TestSuite]
public class AudioRulesTest
{
    [TestCase]
    public void EachVolumeGoesToItsBusAndAMissingBusIsWarnedAbout()
    {
        var buses = Substitute.For<IAudioBuses>();
        buses.IndexOf("Master").Returns(0);
        buses.IndexOf("Music").Returns(1);
        buses.IndexOf("SFX").Returns(-1);
        var log = new RecordingLog();
        var previous = ILog.Sink;
        ILog.Sink = log;
        try
        {
            AudioRules.Apply(GameOptions.Defaults with { MasterVolume = 0.5f, MusicVolume = 0.25f }, buses);
        }
        finally
        {
            ILog.Sink = previous;
        }

        buses.Received().SetVolume(0, 0.5f);
        buses.Received().SetVolume(1, 0.25f);
        buses.Received(2).SetVolume(Arg.Any<int>(), Arg.Any<float>());
        AssertThat(string.Join("\n", log.Calls))
            .IsEqual("warning:Audio bus 'SFX' is missing from the bus layout; its volume was not applied");
    }
}
