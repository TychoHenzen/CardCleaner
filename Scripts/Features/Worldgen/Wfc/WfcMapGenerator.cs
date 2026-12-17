using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Connectivity;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Modifiers;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Modifiers.Soft;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Selectors;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.Wfc;

/// <summary>
/// High-level WFC map generator that produces terrain maps using Wave Function Collapse.
/// Enforces hard constraints (valid adjacencies from the transition map) and soft constraints (weights from the
/// constraints registered on the tile selector). Biome affinity comes from <see cref="GenerateMultiBiome"/> with a
/// strength field.
/// </summary>
internal sealed class WfcMapGenerator : IWfcMapGenerator, IWfcTerrainSolver
{
    private readonly WfcAdjacencyRules _adjacencyRules;
    private readonly WfcTileSelector _selector;
    private readonly WfcTileSetBuilder _tileSetBuilder;
    private readonly BlobSizeTracker _blobTracker;
    private readonly DiminishingReturnsSoftModifier _diminishingReturns;
    private readonly CompactnessSoftModifier _compactness;
    private readonly SpatialCoherenceConstraint _spatialCoherence;
    private readonly WfcConstraintSet _constraintSet;
    private readonly IWfcTileCatalog? _tileCatalog;
    private readonly IReadOnlyList<(string tileA, string tileB)>? _transitionPairs;

    /// <summary>
    /// Tile ids the rules knew when this generator was built, in enumeration order, before the constructor adds the
    /// gap tiles to them. Serves <see cref="IWfcTerrainSolver.RuleTileIds"/>.
    /// </summary>
    public IReadOnlyList<string> RuleTileIds { get; }

    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// How many attempts Generate makes, the caller's seed first and then derived seeds, before it reports a
    /// disconnected passable region. Values below 1 act as 1.
    /// </summary>
    public int MaxConnectivityAttempts { get; set; } = 5;

    public float NonBiomeTilePenalty
    {
        get => _selector.NonBiomeTilePenalty;
        set => _selector.NonBiomeTilePenalty = value;
    }

    public float DiminishingReturnsDecay
    {
        get => _diminishingReturns.DecayFactor;
        set => _diminishingReturns.DecayFactor = value;
    }

    public bool EnableDiminishingReturns { get; set; } = true;

    public bool EnableSpatialCoherence { get; set; } = true;

    public bool EnableCompactness { get; set; } = true;

    public float CornerBoost
    {
        get => _compactness.CornerBoost;
        set => _compactness.CornerBoost = value;
    }

    public float GapFillBoost
    {
        get => _compactness.GapFillBoost;
        set => _compactness.GapFillBoost = value;
    }

    public float ContinuityBiasMultiplier
    {
        get => _selector.ContinuityBiasMultiplier;
        set => _selector.ContinuityBiasMultiplier = value;
    }

    public bool EnableConnectivity { get; set; } = true;

    /// <summary>
    /// Sets the selected variants for PerGeneration variation groups.
    /// Must be called before Generate/GenerateMultiBiome to ensure
    /// only the selected variant from each group appears on the map.
    /// </summary>
    /// <param name="selectedVariants">Mapping of group base name to selected tile ID.</param>
    public void SetSelectedVariants(Dictionary<string, string>? selectedVariants)
    {
        _constraintSet.SetSelectedVariants(selectedVariants);
    }

    public WfcMapGenerator(
        WfcAdjacencyRules adjacencyRules,
        IWfcTileCatalog? tileCatalog = null,
        IReadOnlyList<(string tileA, string tileB)>? transitionPairs = null)
    {
        // Snapshot before the gap-tile configuration below adds to the rules, so the ids are the pre-gap ones.
        RuleTileIds = adjacencyRules.AllTileIds.ToList();
        _transitionPairs = transitionPairs;
        _adjacencyRules = adjacencyRules;
        _tileCatalog = tileCatalog;
        _blobTracker = new BlobSizeTracker();
        _diminishingReturns = new DiminishingReturnsSoftModifier(_blobTracker);
        _compactness = new CompactnessSoftModifier(_tileCatalog);
        _spatialCoherence = new SpatialCoherenceConstraint(_tileCatalog);
        _constraintSet = new WfcConstraintSet(_diminishingReturns, _spatialCoherence, _compactness, _tileCatalog);
        _selector = new WfcTileSelector();
        _tileSetBuilder = new WfcTileSetBuilder(adjacencyRules.AllTileIds, tileCatalog);

        // Allow all non-auto-tiles to be adjacent to each other (for background layer WFC)
        if (tileCatalog != null)
        {
            GapTileAdjacencyConfigurator.Configure(_adjacencyRules, tileCatalog);
        }
    }

    /// <summary>
    /// Generates one map for a single biome. The tiles are the adjacency-rule tiles that the tile catalog contains and
    /// allows in the biome (WfcTileSetBuilder.ForBiome). Each candidate gets a uniform base weight, so biome pool
    /// weights do not choose the tile; they still feed the weighted entropy that orders cell collapses. For biome
    /// affinity, use GenerateMultiBiome with a strength field. With a catalog and EnableConnectivity, a
    /// disconnected passable result is retried with derived seeds, up to MaxConnectivityAttempts, and the call fails
    /// if every attempt is disconnected. A solver failure on any attempt ends the call; the solver has already retried
    /// that seed.
    /// </summary>
    /// <exception cref="OperationCanceledException">Thrown when the token is cancelled during a solve.</exception>
    public WfcGenerationResult Generate(
        BiomeDefinition biome,
        Vector2I size,
        ulong seed,
        CardSignature? signature = null,
        CancellationToken cancellationToken = default)
    {
        var initialTileSets = _tileSetBuilder.ForBiome(biome);
        var initialTiles = initialTileSets.AllTiles;
        if (initialTiles.Count == 0)
        {
            return WfcGenerationResult.Failed(
                "No valid tiles found: biome tiles have no overlap with adjacency rules");
        }

        var attemptCap = Math.Max(1, MaxConnectivityAttempts);
        for (var attempt = 0; attempt < attemptCap; attempt++)
        {
            var attemptSeed = attempt == 0 ? seed : unchecked(seed + (ulong)attempt * 0x9E3779B97F4A7C15UL);
            // ASSUMPTION: GenerateOnce builds a new solver, grid and passability graph, so a rejected attempt
            // leaves no state behind for the next one.
            var result = GenerateOnce(biome, size, attemptSeed, initialTiles, cancellationToken);
            if (!result.Success && attempt > 0)
            {
                return WfcGenerationResult.Failed(
                    $"Connectivity attempt {attempt + 1} (seed {attemptSeed}) failed: {result.ErrorMessage}");
            }

            if (!result.Success || !EnableConnectivity || _tileCatalog == null)
            {
                return result;
            }

            var graph = PassabilityGraph.FromTileIds(result.TileIds!, _tileCatalog.IsPassable);
            if (!graph.HasDisconnectedRegions())
            {
                return result;
            }
        }

        return WfcGenerationResult.Failed($"Passable cells disconnected after {attemptCap} attempts (seed {seed})");
    }

    private WfcGenerationResult GenerateOnce(
        BiomeDefinition biome,
        Vector2I size,
        ulong seed,
        IReadOnlyCollection<string> initialTiles,
        CancellationToken cancellationToken)
    {
        // Initialize spatial coherence for this map size
        _spatialCoherence.Reset(size.X, size.Y);

        var solver = CreateSolver();

        WfcGrid CreateGrid() => new WfcGrid(size.X, size.Y, initialTiles);

        var attempt = WfcSolveRunner.SolveTimed(solver, CreateGrid, biome, seed, MaxRetries, cancellationToken);
        return WfcSolveRunner.ToGenerationResult(attempt, size, _ => biome);
    }

    /// <summary>
    /// Generates one map across all registered biomes; with a strength field, BiomeAffinityConstraint weights
    /// tiles toward the local biome. <paramref name="biomeLists"/> also limits each cell to the passable list of its
    /// own biome (BiomeGroundListConstraint) or to the auto-tiles on its foreground list
    /// (BiomeForegroundListConstraint). Unlike Generate, there is no post-solve connectivity check or retry: with a
    /// catalog and EnableConnectivity only the reactive ConnectivityConstraint runs, so a disconnected map can be
    /// returned. The grid map joins its merged map itself, in GridMapWfcGenerator.
    /// </summary>
    /// <exception cref="OperationCanceledException">Thrown when the token is cancelled during the solve.</exception>
    public WfcGenerationResult GenerateMultiBiome(
        BiomeSet biomes,
        Func<Vector2I, BiomeDefinition> getBiomeAt,
        Vector2I size,
        ulong seed,
        IBiomeStrengthField? strengths = null,
        Func<string, bool>? tileFilter = null,
        BiomeListLayer biomeLists = BiomeListLayer.None,
        CancellationToken cancellationToken = default)
    {
        var tileSets = _tileSetBuilder.ForAllBiomes(biomes, tileFilter);
        var allTiles = tileSets.AllTiles;
        if (allTiles.Count == 0)
        {
            return WfcGenerationResult.Failed("No valid tiles across all biomes");
        }

        _spatialCoherence.Reset(size.X, size.Y);

        // ConfigureConstraints replaces the selector's constraints, so it runs before any extra one is added.
        ConfigureConstraints();
        if (strengths != null)
            _selector.AddConstraint(new BiomeAffinityConstraint(strengths, biomes, _tileCatalog));

        AddBiomeListConstraint(biomeLists, biomes, getBiomeAt, size, allTiles);

        var solver = CreateSolver(skipBaseConstraints: true, size);

        WfcGrid CreateGrid() => new WfcGrid(size.X, size.Y, allTiles);

        // The solve gets no run biome: each cell's biome steers it through the constraints above, and the pool of one
        // biome must not weight the entropy of the cells that fall in another (it did, for the first biome in the set).
        var attempt = WfcSolveRunner.SolveTimed(solver, CreateGrid, null, seed, MaxRetries, cancellationToken);
        return WfcSolveRunner.ToGenerationResult(attempt, size, getBiomeAt);
    }

    private void AddBiomeListConstraint(
        BiomeListLayer biomeLists,
        BiomeSet biomes,
        Func<Vector2I, BiomeDefinition> getBiomeAt,
        Vector2I size,
        IReadOnlySet<string> allTiles)
    {
        if (biomeLists == BiomeListLayer.Ground)
        {
            _selector.AddConstraint(new BiomeGroundListConstraint(biomes, getBiomeAt, size, allTiles));
        }
        else if (biomeLists == BiomeListLayer.Foreground && _tileCatalog != null)
        {
            var autoTiles = allTiles.Where(_tileCatalog.IsAutoTile).ToHashSet();
            _selector.AddConstraint(new BiomeForegroundListConstraint(biomes, getBiomeAt, size, autoTiles));

            // Every tile with no auto-tile variants is one choice to draw no decoration. The grounds of the catalog the
            // owner chose the amount of decoration for hold their total weight, so a later ground does not add to it.
            var grounds = allTiles.Where(tileId => !autoTiles.Contains(tileId)).ToHashSet();
            _selector.TileBudget = new WfcTileBudget(grounds, NoDecorationBaseline.GroundIds);
        }
    }

    /// <summary>
    /// IWfcTerrainSolver.GenerateBackground: one multi-biome map with no strength field, only tiles passing the filter.
    /// </summary>
    public WfcGenerationResult GenerateBackground(
        BiomeSet biomes,
        Func<Vector2I, BiomeDefinition> getBiomeAt,
        Vector2I size,
        ulong seed,
        Func<string, bool> tileFilter) =>
        GenerateMultiBiome(biomes, getBiomeAt, size, seed, null, tileFilter);

    /// <summary>
    /// IWfcTerrainSolver.SolveGraphWithCatalog: solves a cell graph with the catalog's tiles, using the transition
    /// pairs this generator was built with. Needs both a tile catalog and transition pairs.
    /// </summary>
    public WfcGraphSolution SolveGraphWithCatalog(
        int[][] neighbors,
        IReadOnlyCollection<string> initialTiles,
        ulong seed,
        Func<string, bool>? gapTileFilter)
    {
        var catalog = _tileCatalog
            ?? throw new InvalidOperationException("SolveGraphWithCatalog needs a tile catalog");

        return WfcRetrySolver.SolveGraph(
            neighbors,
            _transitionPairs ?? throw new InvalidOperationException("SolveGraphWithCatalog needs transition pairs"),
            catalog,
            initialTiles,
            seed,
            gapTileFilter);
    }

    private WfcSolver CreateSolver(bool skipBaseConstraints = false, Vector2I? size = null)
    {
        if (!skipBaseConstraints)
        {
            ConfigureConstraints();
        }

        var propagator = new WfcPropagator(_adjacencyRules);

        WfcSolver solver;
        if (!EnableConnectivity || _tileCatalog == null)
        {
            solver = new WfcSolver(propagator, _selector, _blobTracker, _spatialCoherence, _tileCatalog);
        }
        else
        {
            var passabilityGraph = new PassabilityGraph();
            bool IsPassable(string tileId) => _tileCatalog.IsPassable(tileId);

            _selector.AddConstraint(new ConnectivityConstraint(passabilityGraph, IsPassable));
            solver = new WfcSolver(
                propagator,
                _selector,
                _blobTracker,
                passabilityGraph,
                IsPassable,
                _spatialCoherence,
                _tileCatalog);
        }

        return solver;
    }

    private void ConfigureConstraints()
    {
        _constraintSet.ApplyTo(
            _selector,
            new WfcConstraintToggles(EnableDiminishingReturns, EnableSpatialCoherence, EnableCompactness));
    }

    /// <summary>
    /// The container's <see cref="IWfcMapGeneratorFactory"/> and <see cref="IWfcTerrainSolver.IFactory"/>: one recipe
    /// for both. Each call builds fresh adjacency rules, because the generator constructor adds gap tiles to them.
    /// </summary>
    [Service(typeof(IWfcMapGeneratorFactory), typeof(IWfcTerrainSolver.IFactory))]
    internal sealed class Factory : IWfcMapGeneratorFactory, IWfcTerrainSolver.IFactory
    {
        /// <summary>Builds a generator over fresh rules for the transition pairs.</summary>
        public static WfcMapGenerator Build(
            IReadOnlyList<(string tileA, string tileB)> transitionPairs,
            IWfcTileCatalog? tileCatalog) =>
            new(new WfcAdjacencyRules(transitionPairs), tileCatalog, transitionPairs);

        IWfcMapGenerator IWfcMapGeneratorFactory.Create(
            IReadOnlyList<(string tileA, string tileB)> transitionPairs,
            IWfcTileCatalog? tileCatalog) =>
            Build(transitionPairs, tileCatalog);

        IWfcTerrainSolver IWfcTerrainSolver.IFactory.Create(
            IReadOnlyList<(string tileA, string tileB)> transitionPairs,
            IWfcTileCatalog? tileCatalog) =>
            Build(transitionPairs, tileCatalog);
    }
}
