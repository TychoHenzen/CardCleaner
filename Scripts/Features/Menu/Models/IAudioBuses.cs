namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>The audio buses of the running game.</summary>
public interface IAudioBuses
{
    /// <summary>The index of the named bus, negative when the layout has none.</summary>
    int IndexOf(string name);

    void SetVolume(int index, float linear);
}
