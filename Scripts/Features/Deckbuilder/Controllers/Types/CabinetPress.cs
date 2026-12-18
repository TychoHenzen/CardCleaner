namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>
/// The outcome of an activate press. <see cref="MapKind"/> is the kind of the session to start, or of the one that
/// finished, and <see cref="Refusal"/> says why a refused press does nothing.
/// </summary>
internal readonly record struct CabinetPress(CabinetPressKind Kind, MapGenerationType MapKind, string? Refusal = null);
