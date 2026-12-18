using System;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// The text and decisions of the irregular map screen that need no node: the status line of each session state, the
/// line for each step, the check that a session's map is an irregular mesh, and where the loot cards lie.
/// </summary>
internal static class IrregularMapScreenSheet
{
    /// <summary>Metres between two loot cards in a row.</summary>
    internal const float LootCardSpacing = 0.5f;

    /// <summary>The status text of a session state, or null when the state leaves the status as it is.</summary>
    internal static string? StatusText(SessionState state) => state switch
    {
        SessionState.GeneratingMap => "Generating map...",
        SessionState.Exploring => "Exploring map...",
        SessionState.InCombat => "Combat started!",
        SessionState.GeneratingLoot => "Generating loot...",
        SessionState.SessionComplete => "Session complete!",
        _ => null
    };

    /// <summary>The status line for the player's step into a cell.</summary>
    internal static string StepText(int cellId, Vector2 worldPos) => $"Cell: {cellId} Pos: {worldPos:F1}";

    /// <summary>
    /// The session's map as an irregular mesh map. Any other map throws, which ends the session.
    /// </summary>
    internal static IMeshGeneratedMap RequireMeshMap(IGeneratedMap generated) =>
        generated as IMeshGeneratedMap
        ?? throw new InvalidOperationException("The session's generator returned no irregular mesh map");

    /// <summary>
    /// The origins of the loot cards: a row that starts at the loot point and runs along that point's X axis.
    /// </summary>
    internal static Vector3[] LootOrigins(Transform3D lootPoint, int count)
    {
        var rowDirection = lootPoint.Basis.Orthonormalized().X;
        return Enumerable.Range(0, count).Select(i => lootPoint.Origin + rowDirection * (i * LootCardSpacing))
            .ToArray();
    }

    /// <summary>The line logged when a map shows: the statistics of its mesh.</summary>
    internal static string MapShownText(IIrregularMesh mesh)
    {
        var statistics = MeshStatistics.Of(mesh.Vertices, mesh.Quads.Select(q => q.Area).ToList(), mesh.Bounds);
        return $"Showing map: {statistics}";
    }
}
