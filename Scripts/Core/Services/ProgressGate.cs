using System.Threading;

namespace CardCleaner.Scripts.Core.Services;

/// <summary>Decides whether a progress report still reaches anyone: not after its owner cancelled, nor once freed.</summary>
public sealed class ProgressGate(CancellationToken cancellationToken)
{
    public bool IsActive(bool nodeAlive) => !cancellationToken.IsCancellationRequested && nodeAlive;
}
