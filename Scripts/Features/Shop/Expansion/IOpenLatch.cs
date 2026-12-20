namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>Remembers that something opened, so opening it again does nothing.</summary>
public interface IOpenLatch
{
    /// <summary>True once opened.</summary>
    bool IsOpen { get; }

    /// <summary>Marks it open. False when it already was.</summary>
    bool TryOpen();
}
