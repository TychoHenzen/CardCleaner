using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>Sets the mouse part of the options on the settings of the current scene.</summary>
public static class MouseOptions
{
    public static void Apply(GameOptions options, IGameSettings settings)
    {
        settings.MouseSensitivity = options.MouseSensitivity;
        settings.InvertY = options.InvertY;
    }
}
