namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>
/// What the cabinet's screens show for a picked map kind: the one screen that is visible and names the kind in its
/// status, the text that names it, and whether the biome preview follows the map slot.
/// </summary>
internal readonly record struct CabinetView(CabinetScreen Shown, string KindText, bool ShowsBiomePreview);
