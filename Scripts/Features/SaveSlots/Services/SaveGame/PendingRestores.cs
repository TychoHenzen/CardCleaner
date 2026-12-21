namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     Builds the <see cref="IPendingRestore" /> of one load; a node holds the interface and never the class.
/// </summary>
internal static class PendingRestores
{
    internal static IPendingRestore Create() => new PendingRestore();
}
