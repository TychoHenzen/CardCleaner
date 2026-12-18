using System;
using System.Threading;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.Session.Generation;

/// <summary>
/// Builds the progress reporter of one generation. <paramref name="onProgress"/> takes each reported value on the
/// main thread, and nothing reaches it once <paramref name="cancellationToken"/> is cancelled.
/// </summary>
internal delegate ProgressHost ProgressHostFactory(Action<float> onProgress, CancellationToken cancellationToken);

/// <summary>The reporter that one generation reports its progress to, and the call that releases it.</summary>
internal readonly record struct ProgressHost(IProgress<float> Progress, Action Detach)
{
    /// <summary>A reporter that passes each value on at once, on the thread that reports it.</summary>
    internal static ProgressHostFactory Immediate { get; } = (onProgress, cancellationToken) =>
    {
        var reporter = new Reporter(onProgress, cancellationToken);
        return new ProgressHost(reporter, reporter.Close);
    };

    private sealed class Reporter(Action<float> onProgress, CancellationToken cancellationToken) : IProgress<float>
    {
        private bool _closed;

        public void Report(float value)
        {
            if (!_closed && !cancellationToken.IsCancellationRequested)
                onProgress(value);
        }

        internal void Close() => _closed = true;
    }
}
