using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>What the biome overlay draws for a map, and what it reports about the map's biomes.</summary>
internal sealed record BiomeOverlayDrawing(IReadOnlyList<TintedCell> Cells, IReadOnlyList<string> Report);
