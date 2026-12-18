namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>
/// The outcome of an activate press. <see cref="MapKind"/> is the kind of the session to start, or of the one that
/// finished, <see cref="Screen"/> is that kind's screen, and <see cref="Refusal"/> says why a refused press does
/// nothing.
/// </summary>
internal readonly record struct CabinetPress(
    CabinetPressKind Kind,
    MapGenerationType MapKind,
    CabinetScreen Screen,
    string? Refusal = null);
