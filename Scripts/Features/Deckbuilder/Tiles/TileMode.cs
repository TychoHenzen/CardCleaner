namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles;

/// <summary>
/// The kinds of tile the tile editor offers and saves as tileMode. Game code does not read the mode.
/// </summary>
public enum TileMode
{
    /// <summary>
    /// A simple tile with fixed atlas coordinates. No variations, auto-tiling, or animation.
    /// </summary>
    PlainTile = 0,

    /// <summary>
    /// Tile that lists visual variations with the per-instance mode. No map draws them.
    /// </summary>
    PerTileVariations = 1,

    /// <summary>
    /// Tile that lists visual variations with the per-generation mode. No map draws them.
    /// </summary>
    PerMapVariations = 2,

    /// <summary>
    /// Auto-tiling tile that selects variants based on neighboring tiles.
    /// Uses bitmask-based variant selection (Corner16, Edge16, or Blob47 format).
    /// </summary>
    AutoTile = 3,

    /// <summary>
    /// Auto-tile that also lists variations with the per-generation mode. No map draws the variations.
    /// </summary>
    PerMapVariationAutoTile = 4,

    /// <summary>
    /// Animated tile that cycles through multiple frames at a configurable speed.
    /// </summary>
    AnimatedTile = 5
}
