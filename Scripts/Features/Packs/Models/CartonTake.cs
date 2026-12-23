using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     An item taken out of a cardboard box, and the later items that no longer fit once the rest was repacked.
/// </summary>
public sealed record CartonTake(StoredItem Item, IReadOnlyList<StoredItem> Spilled);
