using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// What the non-terrain layers draw for a map, and the line to log about it (null when nothing was drawn).
/// </summary>
internal sealed record NonTerrainDrawing(IReadOnlyList<NonTerrainCell> Cells, string? Report);
