using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>The window the options ask for; <see cref="Size" /> is null in fullscreen.</summary>
public sealed record DisplayChoice(bool Fullscreen, Vector2I? Size, bool Vsync);

/// <summary>The display part of the options.</summary>
public static class DisplayRules
{
    public static IReadOnlyList<string> ResolutionLabels { get; } =
        GameOptions.Resolutions.Select(r => $"{r.Width}x{r.Height}").ToList();

    /// <summary>
    ///     Options are clamped first, so an out-of-range resolution index gives the nearest allowed size.
    /// </summary>
    public static DisplayChoice For(GameOptions options)
    {
        var clean = options.Clamped();
        Vector2I? size = null;
        if (!clean.Fullscreen)
        {
            var (width, height) = GameOptions.Resolutions[clean.ResolutionIndex];
            size = new Vector2I(width, height);
        }

        return new DisplayChoice(clean.Fullscreen, size, clean.Vsync);
    }
}
