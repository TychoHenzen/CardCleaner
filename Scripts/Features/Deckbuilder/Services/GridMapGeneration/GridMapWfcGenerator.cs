using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;

internal sealed class GridMapWfcGenerator
{
    private const string PropagationStep = "Propagation";
    private const string TileSelectionStep = "TileSelection";
    private const string CellCollapseStep = "CellCollapse";
    private const string SolveStep = "MultiBiomeWfcSolve";
    private const string MapDataConversionStep = "MultiBiomeMapDataConversion";

    /// <summary>How many times a grid map WFC solve is retried with a derived seed before it fails.</summary>
    internal const int WfcRetries = 5;

    /// <summary>The foreground layer's value for a cell that draws no auto-tile over its background.</summary>
    internal const string NoForegroundTile = "";

    private readonly GridMapGenerationContext _context;

    public GridMapWfcGenerator(GridMapGenerationContext context)
    {
        _context = context;
    }

    /// <param name="size">The map size in cells.</param>
    /// <param name="groupVariants">The variant this map picked for each per-generation variation group.</param>
    /// <param name="cancellationToken">Stops the solve within one collapsed cell.</param>
    /// <exception cref="OperationCanceledException">Thrown when the token is cancelled during a WFC solve.</exception>
    public TwoPhaseWfcResult Generate(
        Vector2I size,
        IReadOnlyDictionary<string, string> groupVariants,
        CancellationToken cancellationToken = default)
    {
        var layers = new WfcLayerBuffers(size);
        if (_context.WfcGenerator == null || _context.Biomes == null)
        {
            GenerateFallback(size, layers);
            return ToResult(layers);
        }

        _context.WfcGenerator.MaxRetries = WfcRetries;
        var biomes = _context.Biomes;
        var strengths = _context.SignatureAt == null
            ? null
            : BiomeStrengthGrid.Sample(size, _context.SignatureAt, biomes);
        var input = new PhaseInput(size, biomes, strengths, groupVariants, cancellationToken);
        GenerateBackground(layers, input);
        GenerateForeground(layers, input);
        MergeLayers(size, layers);
        if (_context.WfcGenerator.EnableConnectivity)
            MergedMapJoin.Join(ToResult(layers), _context.Tiles, _context.DefaultPassableTileId);
        return ToResult(layers);
    }

    private void GenerateFallback(Vector2I size, WfcLayerBuffers layers)
    {
        ILog.Print("[WFC] No WFC generator, using random fallback");
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
        {
            var biome = _context.BiomeProvider.GetBiomeAt(new Vector2I(x, y));
            var tile = TilePoolSelection.SelectPassableTile(biome, _context.Rng) ?? _context.DefaultPassableTileId;
            layers.BackgroundLayer[y, x] = tile;
            layers.ForegroundLayer[y, x] = NoForegroundTile;
            layers.MergedGrid[y, x] = tile;
        }
    }

    private void GenerateBackground(WfcLayerBuffers layers, PhaseInput input)
    {
        // The biome lists choose the mix of ground tiles, so a variation group that a list names is not cut down to
        // the one variant this map picked; the foreground keeps every pick.
        _context.WfcGenerator!.SetSelectedVariants(WithoutGroupsOnGroundLists(input.GroupVariants, input.Biomes));
        var result = Solve(
            input,
            tileId => _context.Tiles.GetTile(tileId)?.HasAutoTileVariants == false,
            groundFromBiomeLists: true);

        if (result.Success && result.TileIds != null)
        {
            ILog.Print($"[WFC] Background phase succeeded in {result.Iterations} iterations");
            CopyLayer(result.TileIds, layers.BackgroundLayer, input.Size);
            return;
        }

        ILog.Print(
            $"[WFC] Background phase failed: {result.ErrorMessage}, " +
            "using default passable fallback");
        FillLayer(layers.BackgroundLayer, input.Size, _context.DefaultPassableTileId);
    }

    private void GenerateForeground(WfcLayerBuffers layers, PhaseInput input)
    {
        _context.WfcGenerator!.SetSelectedVariants(new Dictionary<string, string>(input.GroupVariants));
        var result = Solve(input, tileFilter: null, groundFromBiomeLists: false);

        if (result.Success && result.TileIds != null)
        {
            ILog.Print($"[WFC] Foreground phase succeeded in {result.Iterations} iterations");
            CopyAutoTileLayer(result.TileIds, layers.ForegroundLayer, input.Size);
            return;
        }

        ILog.Print(
            $"[WFC] Foreground phase failed: {result.ErrorMessage}, " +
            "using empty foreground");
        FillLayer(layers.ForegroundLayer, input.Size, NoForegroundTile);
    }

    /// <summary>
    /// One WFC solve over the whole map with a seed drawn from the pipeline's random source, and its step totals
    /// recorded in the profiler. Only tiles that pass the filter take part, and a null filter lets every tile in.
    /// With <paramref name="groundFromBiomeLists"/>, each cell draws only the tiles on its own biome's passable list.
    /// </summary>
    private WfcGenerationResult Solve(PhaseInput input, Func<string, bool>? tileFilter, bool groundFromBiomeLists)
    {
        var result = _context.WfcGenerator!.GenerateMultiBiome(
            input.Biomes,
            position => _context.BiomeProvider.GetBiomeAt(position),
            input.Size,
            _context.Rng.Randi(),
            input.Strengths,
            tileFilter,
            groundFromBiomeLists,
            input.CancellationToken);
        RecordTimings(result.Timings);
        return result;
    }

    /// <summary>
    /// The picks of the variation groups that no biome list names a tile of. A group with a tile on any biome's
    /// passable list drops out, so its tiles take the weights the lists give them.
    /// </summary>
    private Dictionary<string, string> WithoutGroupsOnGroundLists(
        IReadOnlyDictionary<string, string> groupVariants,
        BiomeSet biomes)
    {
        var listed = biomes.Biomes.SelectMany(biome => biome.PassableTiles.GetAllTileIds()).ToHashSet();
        var listedGroups = _context.Tiles.GetAllVariationGroups()
            .Where(group => group.Variants.Any(variant => listed.Contains(variant.TileId)))
            .Select(group => group.BaseName)
            .ToHashSet();
        return groupVariants
            .Where(pick => !listedGroups.Contains(pick.Key))
            .ToDictionary(pick => pick.Key, pick => pick.Value);
    }

    /// <summary>
    /// Records one WFC phase's step totals in the pipeline's profiler, a failed phase's zero totals included.
    /// </summary>
    private void RecordTimings(WfcStepTimings timings)
    {
        var profiler = _context.Profiler;
        profiler.RecordDuration(PropagationStep, (long)timings.Propagation.TotalMilliseconds);
        profiler.RecordDuration(TileSelectionStep, (long)timings.TileSelection.TotalMilliseconds);
        profiler.RecordDuration(CellCollapseStep, (long)timings.CellCollapse.TotalMilliseconds);
        profiler.RecordDuration(SolveStep, (long)timings.Solve.TotalMilliseconds);
        profiler.RecordDuration(MapDataConversionStep, (long)timings.MapDataConversion.TotalMilliseconds);
    }

    private void CopyAutoTileLayer(string[,] source, string[,] destination, Vector2I size)
    {
        var autoTileCount = 0;
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
        {
            var tileId = source[y, x];
            var isAutoTile = _context.Tiles.GetTile(tileId)?.HasAutoTileVariants == true;
            destination[y, x] = isAutoTile ? tileId : NoForegroundTile;
            if (isAutoTile)
                autoTileCount++;
        }

        ILog.Print($"[WFC] Foreground contains {autoTileCount} auto-tile cells");
    }

    private static void CopyLayer(string[,] source, string[,] destination, Vector2I size)
    {
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            destination[y, x] = source[y, x];
    }

    private static void FillLayer(string[,] layer, Vector2I size, string tileId)
    {
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            layer[y, x] = tileId;
    }

    private static void MergeLayers(Vector2I size, WfcLayerBuffers layers)
    {
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
        {
            layers.MergedGrid[y, x] = !string.IsNullOrEmpty(layers.ForegroundLayer[y, x])
                ? layers.ForegroundLayer[y, x]
                : layers.BackgroundLayer[y, x];
        }
    }

    private static TwoPhaseWfcResult ToResult(WfcLayerBuffers layers)
    {
        return new TwoPhaseWfcResult(
            layers.BackgroundLayer,
            layers.ForegroundLayer,
            layers.MergedGrid);
    }

    /// <summary>What both WFC phases solve from.</summary>
    private readonly record struct PhaseInput(
        Vector2I Size,
        BiomeSet Biomes,
        BiomeStrengthField? Strengths,
        IReadOnlyDictionary<string, string> GroupVariants,
        CancellationToken CancellationToken);
}
