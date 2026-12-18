using System;
using System.Threading;
using CardCleaner.Scripts.Core.Services;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.Session.Generation;

/// <summary>
/// Hosts a GodotProgress reporter under the owner node for each generation
/// and forwards its main-thread updates.
/// </summary>
internal sealed class GenerationProgressBinding(Node owner)
{
    /// <summary>Hosts the reporter of one generation under the owner node.</summary>
    internal ProgressHost Host(Action<float> onProgress, CancellationToken cancellationToken)
    {
        var progress = new GodotProgress(cancellationToken);
        owner.AddChild(progress);
        GodotProgress.ProgressUpdatedEventHandler handler = value => onProgress(value);
        progress.ProgressUpdated += handler;
        return new ProgressHost(progress, () => Detach(progress, handler));
    }

    private static void Detach(GodotProgress progress, GodotProgress.ProgressUpdatedEventHandler handler)
    {
        progress.ProgressUpdated -= handler;
        if (!GodotObject.IsInstanceValid(progress))
            return;

        try
        {
            progress.QueueFree();
        }
        catch (ObjectDisposedException)
        {
            // The node was disposed between the validity check and the free call.
        }
    }
}
