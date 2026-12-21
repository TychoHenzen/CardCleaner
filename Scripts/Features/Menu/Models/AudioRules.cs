using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>The audio buses of the running game.</summary>
public interface IAudioBuses
{
    /// <summary>The index of the named bus, negative when the layout has none.</summary>
    int IndexOf(string name);

    void SetVolume(int index, float linear);
}

/// <summary>Sets the three bus volumes of the options; a bus the layout lacks is warned about and left alone.</summary>
public static class AudioRules
{
    private const string MasterBus = "Master";
    private const string MusicBus = "Music";
    private const string SfxBus = "SFX";

    public static void Apply(GameOptions options, IAudioBuses buses)
    {
        Set(buses, MasterBus, options.MasterVolume);
        Set(buses, MusicBus, options.MusicVolume);
        Set(buses, SfxBus, options.SfxVolume);
    }

    private static void Set(IAudioBuses buses, string bus, float volume)
    {
        var index = buses.IndexOf(bus);
        if (index < 0)
        {
            ILog.Warning($"Audio bus '{bus}' is missing from the bus layout; its volume was not applied");
            return;
        }

        buses.SetVolume(index, volume);
    }
}
