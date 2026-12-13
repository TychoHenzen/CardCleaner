using System;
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

    /// <exception cref="OperationCanceledException">Thrown when the token is cancelled during a WFC solve.</exception>
    public TwoPhaseWfcResult Generate(Vector2I size, CancellationToken cancellationToken = default)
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
        GenerateBackground(size, layers, biomes, strengths, cancellationToken);
        GenerateForeground(size, layers, biomes, strengths, cancellationToken);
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

    private void GenerateBackground(
        Vector2I size,
        WfcLayerBuffers layers,
        BiomeSet biomes,
        BiomeStrengthField? strengths,
        CancellationToken cancellationToken)
    {
        var result = Solve(
            size,
            biomes,
            strengths,
            tileId => _context.Tiles.GetTile(tileId)?.HasAutoTileVariants == false,
            cancellationToken);

        if (result.Success && result.TileIds != null)
        {
            ILog.Print($"[WFC] Background phase succeeded in {result.Iterations} iterations");
            CopyLayer(result.TileIds, layers.BackgroundLayer, size);
            return;
        }

        ILog.Print(
            $"[WFC] Background phase failed: {result.ErrorMessage}, " +
            "using default passable fallback");
        FillLayer(layers.BackgroundLayer, size, _context.DefaultPassableTileId);
    }

    private void GenerateForeground(
        Vector2I size,
        WfcLayerBuffers layers,
        BiomeSet biomes,
        BiomeStrengthField? strengths,
        CancellationToken cancellationToken)
    {
        var result = Solve(size, biomes, strengths, null, cancellationToken);

        if (result.Success && result.TileIds != null)
        {
            ILog.Print($"[WFC] Foreground phase succeeded in {result.Iterations} iterations");
            CopyAutoTileLayer(result.TileIds, layers.ForegroundLayer, size);
            return;
        }

        ILog.Print(
            $"[WFC] Foreground phase failed: {result.ErrorMessage}, " +
            "using empty foreground");
        FillLayer(layers.ForegroundLayer, size, NoForegroundTile);
    }

    /// <summary>
    /// One WFC solve over the whole map with a seed drawn from the pipeline's random source, and its step totals
    /// recorded in the profiler. Only tiles that pass the filter take part, and a null filter lets every tile in.
    /// </summary>
    private WfcGenerationResult Solve(
        Vector2I size,
        BiomeSet biomes,
        BiomeStrengthField? strengths,
        Func<string, bool>? tileFilter,
        CancellationToken cancellationToken)
    {
        var result = _context.WfcGenerator!.GenerateMultiBiome(
            biomes,
            position => _context.BiomeProvider.GetBiomeAt(position),
            size,
            _context.Rng.Randi(),
            strengths,
            tileFilter,
            cancellationToken);
        RecordTimings(result.Timings);
        return result;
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
}
