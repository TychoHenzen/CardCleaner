using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>
/// Text and decisions of the world map screen with no state of their own: what its status label says for each
/// session state, how a session's cell ids become tiles, and where loot cards go.
/// </summary>
internal static class WorldMapSheet
{
    internal const string WaitingStatus = "Waiting for map data...";

    /// <summary>The draw order of the player token and the enemy markers, above the tiles and the biome tint.</summary>
    internal const int TokenZIndex = 200;

    /// <summary>The distance between two loot cards in the row, along the loot point's X axis.</summary>
    private const float LootCardSpacing = 0.5f;

    internal static string StatusFor(SessionState state) => state switch
    {
        SessionState.GeneratingMap => "Generating map...",
        SessionState.Exploring => "Exploring map...",
        SessionState.InCombat => "Combat started!",
        SessionState.GeneratingLoot => "Generating loot...",
        SessionState.SessionComplete => "Session complete!",
        _ => $"Status: {state}"
    };

    internal static string StartMessage(int seedCount, int abilityCount) =>
        $"Initializing simple map screen with {seedCount} seed card(s) and {abilityCount} abilities";

    /// <summary>The tile size the screen draws with until the tile registry names one.</summary>
    internal const int DefaultTileSize = 16;

    internal static string RegistryMessage(bool usingCompiledAtlas, int tileSize) =>
        $"[SimpleWorldMapScreen] TileRegistry: UsingCompiledAtlas={usingCompiledAtlas}, TileSize={tileSize}";

    internal const string NoCompiledTileSetMessage =
        "[SimpleWorldMapScreen] Compiled atlas registry but no compiled TileSet";

    internal static string CombatEndStatus(bool playerWon) => playerWon ? "Victory! Generating loot..." : "Defeat!";

    /// <summary>
    /// The grid map of the session's generator. The screen checks that here, once, and any other map throws, which
    /// ends the session.
    /// </summary>
    internal static IGridGeneratedMap RequireGridMap(IGeneratedMap generated) =>
        generated as IGridGeneratedMap
        ?? throw new InvalidOperationException("The session's generator returned no grid map");

    /// <summary>The cells of the session's path as grid tiles, and the target cell as a tile.</summary>
    internal static (IReadOnlyList<Vector2I> Path, Vector2I? Target) PathTiles(
        IGridMapData grid, IReadOnlyList<int> pathCells, int? targetCell) =>
        (pathCells.Select(grid.CellIdToPosition).ToList(),
            targetCell.HasValue ? grid.CellIdToPosition(targetCell.Value) : null);

    /// <summary>Where the player token sits for a world position on the session's grid.</summary>
    internal static Vector2 PlayerTokenPosition(IGridMapData grid, Vector2 worldPosition, int tileSize) =>
        TileGeometry.CellCenter(grid.WorldToGrid(worldPosition), tileSize);

    /// <summary>
    /// Where the loot cards go: a row that starts at the loot point and runs along that point's X axis.
    /// </summary>
    internal static IReadOnlyList<Vector3> LootCardOrigins(Transform3D lootPoint, int count)
    {
        var rowDirection = lootPoint.Basis.Orthonormalized().X;
        return Enumerable.Range(0, count).Select(i => lootPoint.Origin + rowDirection * (i * LootCardSpacing)).ToList();
    }
}
