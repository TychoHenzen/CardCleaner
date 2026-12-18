using System;
using System.Threading;
using CardCleaner.Scripts.Core.Services;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.Session.Generation;

/// <summary>
/// Hosts a GodotProgress reporter under the owner node for one generation
/// and forwards its main-thread updates.
/// </summary>
internal static class GenerationProgressBinding
{
    /// <summary>The factory that hosts each generation's reporter under <paramref name="owner"/>.</summary>
    internal static ProgressHostFactory HostUnder(Node owner) =>
        (onProgress, cancellationToken) => Attach(owner, onProgress, cancellationToken);

    private static ProgressHost Attach(Node owner, Action<float> onProgress, CancellationToken cancellationToken)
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
