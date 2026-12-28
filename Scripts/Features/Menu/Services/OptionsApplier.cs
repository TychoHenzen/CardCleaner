using System;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Menu.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Menu.Services;

/// <summary>
///     Pushes the engine-global parts of a <see cref="GameOptions" /> value into the engine: the audio bus volumes
///     (<see cref="AudioRules" />) directly, and the window mode, size and vsync as a <see cref="DisplayPlan" /> handed
///     to a display sink (the engine calls by default). It works in any scene.
/// </summary>
// ASSUMPTION: registered under its own type (no interface), matching OptionsStore; the menu resolves it directly.
// Medium risk: revisit if a contract is wanted.
[Service(typeof(OptionsApplier))]
public class OptionsApplier : IAudioBuses
{
    private readonly Action<DisplayPlan, Window> _displaySink;

    // The container builds the public constructor, and it resolves every parameter from the container. A delegate
    // is not a service, so the sink lives in an internal constructor that only tests call.
    public OptionsApplier() : this(ApplyToEngine)
    {
    }

    internal OptionsApplier(Action<DisplayPlan, Window> displaySink)
    {
        _displaySink = displaySink;
    }

    /// <summary>The engine-facing display state of <see cref="DisplayRules.For" />.</summary>
    public static DisplayPlan DisplayFor(GameOptions options)
    {
        var choice = DisplayRules.For(options);
        return new DisplayPlan(
            choice.Fullscreen ? DisplayServer.WindowMode.ExclusiveFullscreen : DisplayServer.WindowMode.Windowed,
            choice.Size,
            choice.Vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
    }

    public void Apply(GameOptions options, Window window)
    {
        AudioRules.Apply(options, this);
        _displaySink(DisplayFor(options), window);
    }

    int IAudioBuses.IndexOf(string name) => AudioServer.GetBusIndex(name);

    void IAudioBuses.SetVolume(int index, float linear) =>
        AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(linear));

    private static void ApplyToEngine(DisplayPlan plan, Window window)
    {
        DisplayServer.WindowSetMode(plan.Mode);
        if (plan.Size is { } size)
            window.Size = size;

        DisplayServer.WindowSetVsyncMode(plan.VSync);
    }
}
