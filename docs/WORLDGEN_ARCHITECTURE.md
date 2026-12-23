# World Generation Architecture

This document describes the architecture for CardCleaner's procedural world generation system, built on a **Soft WFC**
approach using probability-based tile selection with composable soft constraints (`IWfcConstraint`).

## Map pipeline

- `IMapPipeline` (`MapPipeline`, `Scripts/Features/Worldgen/Pipeline`) hands out the `Grid` and `Irregular`
  `IMapGenerator`; the cabinet hands the picked one to that kind's screen.
- Both run the same phases: off the main thread, one RNG from the seed, the form's terrain phase, `MapPopulation` for
  start and enemies, progress 1.0; a cancellation surfaces as `MapGenerationCancelledException`.
- A terrain phase (`GridTerrainPhase`, `MeshTerrainPhase`) reports progress below 1 and returns an `IMapTerrain`,
  which the pipeline populates. The grid draws its variation group picks, gradient and terrain from the pipeline's RNG
  before placement; the mesh draws none from it.

## Quick Reference

**Active System**: Two-Phase WFC via **GridTerrainPhase**
(`Scripts/Features/Deckbuilder/Services/GridMapGeneration/GridTerrainPhase.cs`)

The map generator uses a **two-phase Wave Function Collapse** approach with dual-layer terrain:

1. **Background Layer (Phase 1)**: WFC generates simple (non-auto-tile) terrain tiles
   - Gap tiles fill the entire map with biome-influenced probability
   - Creates the base visual layer seen through gaps in foreground terrain

2. **Foreground Layer (Phase 2)**: WFC generates auto-tile terrain with gap constraints
   - `AutoTileGapConstraint` enforces 1-tile gaps between different auto-tile types (8-way check)
   - Gap tiles (non-auto-tiles) separate auto-tile regions, eliminating bitmask conflicts
   - Dual-grid rendering samples 4 data corners per visual tile; gap constraint ensures at most one auto-tile type per
     2x2 window

3. **Merge**: Foreground takes precedence where present; background shows through gaps
4. **Join**: With `EnableConnectivity` on (the default), the merged map's walkable ground is made one 4-connected
   area, so the player's start and every enemy can reach each other (`MergedMapJoin`)

**Key Files** (all in `Scripts/Features/Worldgen/Wfc/`):
- `WfcMapGenerator.cs`: High-level generator that configures and runs WFC
- Outside this folder, code holds `IWfcMapGenerator`, `IWfcTerrainSolver` or the factory interfaces
  `IWfcMapGeneratorFactory` and `IWfcTerrainSolver.IFactory`, never `WfcMapGenerator` or `WfcAdjacencyRules`; the
  production factory is the internal `WfcMapGenerator.Factory` (one class for both factory interfaces), found by the
  `[Service]` scan. `WfcMapGenerator` implements `IWfcTerrainSolver` itself (RuleTileIds snapshot, GenerateBackground,
  SolveGraphWithCatalog). `WfcSolveRunner` times the retrying solve and builds the `WfcGenerationResult`.
- `WfcSolver.cs`: Core WFC algorithm (cell selection, collapse, propagation)
- `WfcPropagator.cs`: Constraint propagation using adjacency rules
- `WfcTileSelector.cs`: Weighted tile selection with soft constraints
- `Constraints/AutoTileGapConstraint.cs`: Prevents adjacent different auto-tiles (hard constraint)
- `Constraints/SpatialCoherenceConstraint.cs`: Encourages contiguous tile regions

Map generators and `BiomeStrengthGrid` take a signature sampler, a `Func<Vector2I, Vector2I, CardSignature>`
(position, map size), not a gradient. The map builders create the gradient for a map: `GridTerrainPhase` for the grid
path and `TerrainGeneratorFactory.CardSampler` for the mesh path, each from one seeded rng, so the draw order and the
seeded maps stay the same. `BiomeDistributionCalculator` also builds one, per simulation run, to estimate biome
shares. A null sampler on the mesh path means fallback terrain.

**CRITICAL - WFC Soft Constraints and Entropy**:
- **Tiles are NOT removed from possibility sets** - constraints set weights to 0 instead
- `cell.GetPossibleTiles().Count` is MEANINGLESS for entropy - it includes 0-weight tiles
- Entropy MUST be calculated using weighted probabilities from constraint evaluation
- **DO NOT** try to optimize cell selection by counting tiles - this breaks WFC completely
- Any entropy optimization must preserve full constraint weight calculation

**Dual-Grid Auto-Tiling**:
- Visual tiles sit half a cell up and left of the data grid: `TerrainTransitionRenderer` moves the terrain layer by
  half a tile, so a lone cell's pieces centre on that cell, and `WorldMapCameraRig.FitToMap` follows the layer
- Each visual tile samples 4 data corners -> 4-bit bitmask (Corner16 format)
- The gap constraint ensures each visual tile sees at most ONE auto-tile type
- `Dominance` property on tiles determines which terrain renders "on top"
- A visual tile's base ground (`BaseGroundRule.Pick`): a walkable ground beats a blocked one, then the ground on more
  of the four cells wins, then the higher `Dominance`, then the id that sorts first, so the pick never depends on which
  corner comes first. A lone walkable cell shows as a patch two cells wide, and a lone blocked cell in walkable ground
  does not show (#679)

**Gradient Systems**:
- `CardBasedGradient`: Creates gradients from input cards (sphere/capsule/Bezier)
- `RadialGradient`: Center-to-edge signature blending
- `NoiseGradient`: FastNoiseLite-based variation
- Gradients influence biome selection via `BiomeAffinityConstraint`

## Table of Contents

1. [Core Concept: Soft WFC](#core-concept-soft-wfc)
2. [Current State](#current-state)
3. [Generation Pipeline](#generation-pipeline)
4. [Implementation Phases](#implementation-phases)
5. [Data Definition Guide](#data-definition-guide)
6. [Technical Reference](#technical-reference)

---

## Core Concept: Soft WFC

### The Problem with Hard Constraints

Traditional Wave Function Collapse (WFC) uses **hard socket rules**: tile X at position (0,0) completely bans tiles A,
B, C from position (0,1). This approach has drawbacks:

- **Constraint explosion**: Each tile needs explicit compatibility rules with every other tile
- **Brittle failures**: One incompatible placement can make entire regions unsolvable
- **Difficult to extend**: Adding new tiles requires updating many existing constraint definitions
- **Over-deterministic**: Maps feel "solved" rather than naturally varied

### Soft WFC: Probability Over Prohibition

CardCleaner uses **Soft WFC** - a probabilistic approach where:

```
Instead of: "Forest floor tiles are BANNED in mountain biomes"
We use:     "Forest floor tiles have 0.2x weight in mountain biomes"
```

**Key Principles:**

1. **Zero is the only ban** - A constraint bans a tile by returning 0 (`AutoTileGapConstraint` does on a conflict, and
   `WfcConstraintModifierApplier` stops at the first 0); every other modifier only scales the weight
2. **Multiplicative weights** - The solver's choice starts every candidate at a uniform base weight and multiplies in
   each constraint: biome affinity x spatial coherence x compactness x gap check (in a single-biome solve the biome pool
   weight feeds the entropy estimate, `ComputeWeights`; a multi-biome solve has no run biome, so no pool weights the
   entropy, and the grid map's ground phase turns each cell's passable list into weights with
   `BiomeGroundListConstraint`, see Biome Tile Lists)
3. **Composable constraints** - A new rule is one more `IWfcConstraint`, registered in `WfcConstraintSet`, with no
   change to the existing ones
4. **Context-aware selection** - Same tile pool, different probabilities based on position and neighbors

### How It Works

```
SOFT WFC TILE SELECTION (one cell, each valid candidate tile)

  1. Start from the base weight
     (uniform 1.0 in the solver's tile choice)

  2. Multiply by each constraint's GetProbabilityModifier:
     BiomeAffinityConstraint       biome strength boosts or cuts the tile
     BiomeGroundListConstraint     grid map ground only: the cell's biome list weights the tile, or bans it
     BiomeForegroundListConstraint grid map top layer only: an auto-tile off the cell's biome list -> 0
     SpatialCoherenceConstraint    extending a nearby region boosts it
     CompactnessSoftModifier       filling a corner or a gap boosts it
     AutoTileGapConstraint         conflicting auto-tile neighbor -> 0 (banned)
     ... the other constraints in WfcConstraintSet ...

  3. Weighted random pick from the final weights
     Tile A: 0.45, Tile B: 2.7, Tile C: 0.1 -> B most likely
```

`WfcWeightedCandidateBuilder` builds the weighted candidates for a cell and `WfcConstraintModifierApplier` multiplies in
the constraints (both in `Wfc/Selectors/`).
After that, `WfcTileBudget` (same folder) holds the combined weight of one group of tiles at what that group's
baseline tiles weigh, when the selector has a `TileBudget`. The grid map's top layer is its only user, see "Biome Tile
Lists".

### Comparison: Hard vs Soft Constraints

| Aspect | Hard WFC (Socket Rules) | Soft WFC (Constraint Weights) |
|--------|-------------------------|----------------------------|
| Constraint type | Binary (allowed/banned) | Continuous (0 bans the tile, above 0 scales it) |
| Failure mode | Contradiction → backtrack | Contradiction -> retry with a new seed (`WfcRetrySolver`) |
| Adding new tiles | Update all neighbor rules | Define affinity values |
| Map variety | Deterministic patterns | Probabilistic variation |
| Biome influence | Must encode in sockets | Natural weight adjustment |
| Performance | Constraint propagation | Simple multiplication |

---

## Current State

### Implemented Systems

| System | Status | Location |
|--------|--------|----------|
| **Biome System** | ✅ Complete | `Scripts/Features/Worldgen/Biomes/` |
| **Auto-Tiling** | ✅ Complete | `Scripts/Features/Worldgen/AutoTiling/` |
| **Soft WFC Constraints** | ✅ Complete | `Scripts/Features/Worldgen/Wfc/Constraints/` |
| **Map Generator** | ✅ Complete | `Scripts/Features/Worldgen/Pipeline/MapPipeline.cs` |

### Biome System

**Files:**
- `BiomeDefinition.cs` - Runtime biome model with signature and tile pools
- `BiomeData.cs` - JSON deserialization model for biome data from tiles.json
- `BiomeRegistry.cs` - Registry that loads biomes from tiles.json (data-driven)
- `BiomeMapGenerator.cs` - Implements `IBiomeProvider`, maps gradient positions to biomes
- `TilePool.cs` - Weighted random tile selection from pool
- `IBiomeProvider.cs` - Interface for biome/signature queries

**10 Biomes** (loaded from `Data/Tiles/tiles.json`):
- Plains, Forest, Desert, Tundra, Swamp, Mountains (original)
- Water, Cave, Volcanic, Magical (added in refactor)

**Data-Driven Loading:**

Biomes are defined in `tiles.json` under the `"biomes"` key:

```json
{
  "biomes": {
    "plains": {
      "displayName": "Plains",
      "signature": [0, 0, 0.2, 0.1, 0, 0, 0.2, 0],
      "blockedPercentage": 0.15,
      "passableTiles": { "base_grass7": 0.22, "base_grass8": 0.22 },
      "blockedTiles": { "rocks1": 0.40, "mound1": 0.30 }
    }
  }
}
```

**How biome selection works:**

```csharp
// Each biome has an 8D affinity signature
// Position signature comes from card-based gradient
// Closest signature distance wins

var positionSignature = gradient.GetSignatureAt(position);
var selectedBiome = biomes
    .OrderBy(b => positionSignature.DistanceTo(b.AffinitySignature))
    .First();
```

### Auto-Tiling System

**Files:**
- `BitmaskType.cs` - Enum specifying neighbor computation algorithm (Corner4, Edge4, Full8)
- `VariantDefinition.cs` - Immutable record for variant spatial properties (size, offset)
- `AutoTileFormatDefinition.cs` - Complete format specification with allowed bitmasks and variant mappings
- `AutoTileFormatRegistry.cs` - Thread-safe registry for format definitions
- `BuiltInAutoTileFormats.cs` - Factory methods for Corner16, Edge16, Blob47
- `NeighborBitmask8.cs` - 8-bit blob bitmask utility for Blob47 format
- `DualGridAutoTile.cs` - Dual-grid technique for terrain transitions

#### Flexible Auto-Tile Format System

The auto-tile system uses a **data-driven format registry** that supports both built-in and custom formats:

```csharp
// BitmaskType determines which neighbor computation algorithm is used
enum BitmaskType {
    Corner4,  // Diagonal corners only (NE, SE, SW, NW) → 0-15
    Edge4,    // Cardinal edges only (N, E, S, W) → 0-15
    Full8     // All 8 neighbors → 0-255 (47 valid blob combinations)
}

// VariantDefinition specifies atlas location and spatial properties
record struct VariantDefinition(
    Vector2I AtlasCoords,           // Position in atlas
    Vector2I Size = (1, 1),         // Cells occupied (for multi-cell variants)
    Vector2I Offset = (0, 0),       // Anchor offset (negative Y = extends upward)
    Vector2I? AtlasRegionSize = null // Non-standard source region size
);

// AutoTileFormatDefinition is a complete format specification
class AutoTileFormatDefinition {
    string Name;                     // "corner16", "hedge4", etc.
    BitmaskType BitmaskType;         // Algorithm to use
    HashSet<int> AllowedBitmasks;    // Which values are valid (omitted = forbidden)
    Dictionary<int, VariantDefinition> VariantMappings;
    bool IsBuiltIn;                  // True for built-in formats
}
```

**Built-in Formats:**

| Format | BitmaskType | Variants | Use Case |
|--------|-------------|----------|----------|
| corner16 | Corner4 | 16 | Standard diagonal terrain transitions |
| edge16 | Edge4 | 16 | Cardinal-only patterns (fences, roads) |
| blob47 | Full8 | 47 | Smooth blob terrain with corner rules |

**Custom Format Examples:**

```json
{
  "autoTileFormats": [
    {
      "name": "hedge4",
      "bitmaskType": "edge4",
      "variants": [
        { "bitmask": 0, "atlasCoords": {"x": 0, "y": 0} },
        { "bitmask": 1, "atlasCoords": {"x": 1, "y": 0} },
        // ... bitmask 15 (interior) intentionally omitted = forbidden
        // Creates 1-tile-wide hedges that never fill in
      ]
    },
    {
      "name": "wall_south",
      "bitmaskType": "edge4",
      "variants": [
        {
          "bitmask": 4,
          "atlasCoords": {"x": 0, "y": 5},
          "size": {"x": 1, "y": 3},
          "offset": {"x": 0, "y": -2}
        }
        // 3-tile-tall wall variant extending 2 cells above anchor
      ]
    }
  ]
}
```

#### Cell Reservation for Multi-Cell Variants

Variants with `Size` > (1,1) reserve additional cells during WFC collapse:

```
Variant with Size=(1,3), Offset=(0,-2):

  ┌─────────────┐
  │  Reserved   │ Y-2 (reserved by anchor)
  ├─────────────┤
  │  Reserved   │ Y-1 (reserved by anchor)
  ├─────────────┤
  │   Anchor    │ Y   (collapsed cell, stores tile)
  └─────────────┘

WfcCellState properties:
- ReservedBy: Vector2I? → anchor position of reserving variant
- IsReserved: bool → true if reserved by another cell
- IsExcludedFromSelection() → true if collapsed OR reserved
```

**How auto-tiling works:**

Per-tile `autoTileVariants` array stores atlas coordinates indexed by bitmask:
- **Corner16**: 16 entries indexed by 4-bit corner mask (0-15)
- **Blob47**: 47 entries indexed by constrained 8-bit mask
- **Edge16**: 16 entries indexed by 4-bit cardinal mask (0-15)

```
For each tile with auto-tile variants:
  1. Compute neighbor bitmask based on format's BitmaskType
  2. Check if bitmask is allowed (format.AllowedBitmasks)
  3. Look up atlas coords in tile's autoTileVariants array
  4. If variant is multi-cell, reserve additional cells
  5. Render using variant coords with size/offset applied

Example: dirt tile with NE+SE corners → bitmask 3 → autoTileVariants[3] coords
```

### Gradient System

**Implemented Files:**
- `BaselineGradient.cs` - Abstract base class for all gradients
- `CardBasedGradient.cs` - Creates gradients from input cards (primary implementation)
- `RadialGradient` - Center-to-edge signature blending with configurable falloff
- `NoiseGradient` - FastNoiseLite-based variation around a base signature

**Gradient modes by card count:**
- 1 card: Hypersphere sampling around single signature
- 2 cards: Capsule interpolation between signatures
- 3+ cards: Bezier curve through all signature points

**Sampling.** `CardGradientCore` fills a 16 x 16 grid of samples and the map reads it with bilinear interpolation. Each
sample is a point drawn straight from the ball of the sampling radius (0.1 times the card count, scaled by 0.8 for
two cards and 0.6 for three or more) around a centre: eight normal draws scaled to length one give the direction, and
the eighth root of a uniform draw gives the distance. No draw is thrown away, so no sample is blank unless its centre
is. #727 replaced a version that kept eight draws from [-1, 1] only when they fell inside the unit ball (1.6 percent of
tries) and returned the all-zero signature after 20 failed tries, which happened in 73 percent of the calls and made a
one-card map mostly plains, the biome nearest to a blank signature. Now a map from one card is that card's biome on
every cell, unless the card sits within 0.1 of another biome's border (`CardGradientCoreTest`,
`CardMapBiomeShareTest`). The grid pins (`SeededMapPinTest`, `WfcGridFingerprintTest`,
`WorldMapTerrainRendererPinTest`, `GridMapGolden.txt`) move with any change to the order or number of draws here.

---

## Generation Pipeline

### Two-Phase WFC with Dual-Layer Terrain

The current system uses a **two-phase Wave Function Collapse** approach that separates background and foreground
terrain, solving the dual-grid bitmask conflict problem through a gap constraint.

```
TWO-PHASE WFC GENERATION PIPELINE (GridMapGenerationPipeline.GenerateTerrain)

  1. VARIANTS AND BIOMES
     - Pick one tile for each per-generation variation group
     - Build the biome map: IBiomeProvider.GetBiomeAt for every cell

  2. BACKGROUND LAYER (simple tiles only)
     - WFC solves with ONLY the non-auto-tile tiles (gap tiles)
     - BiomeGroundListConstraint keeps each cell to its biome's ground
     - Biome-influenced probability via BiomeAffinityConstraint
     - SpatialCoherenceConstraint encourages contiguous regions
     - Creates the base layer seen through foreground gaps
     - A failed solve fills the layer with the default passable tile

  3. FOREGROUND LAYER (auto-tiles with the gap constraint)
     - WFC solves with ALL tiles (auto-tiles + gap tiles)
     - BiomeForegroundListConstraint bans an auto-tile that is missing
       from the foreground list of the cell's biome
     - AutoTileGapConstraint bans an auto-tile when a different
       auto-tile type is among its 8 neighbors, so regions of
       different auto-tiles do not touch
     - Non-auto-tiles become empty (the background shows through)
     - A failed solve leaves the foreground empty

  4. MERGE AND JOIN
     - Foreground takes precedence where present
     - With EnableConnectivity on, the merged map's walkable cells are
       labelled into 4-connected areas. Each area but the largest is joined
       to the rest along the path through the fewest blocked cells
       (MergedMapJoin, with WalkableAreaJoiner choosing the cells), and each
       opened cell becomes a walkable ground of its own biome's passable
       list in every layer, drawn by weight from the map's random source
       (the default passable tile when that list names no loaded ground).
       The two solves judge connectivity on their own layer only, so this
       step is what keeps a walled map in one piece. The same seed and cards
       give the same map, and it opens nothing on a map that is already
       joined
     - Collect the passable tiles
     - GridMapDiagnostics logs the spatial coherence of the map,
       measured by RegionAnalyzer
     - GridMapDiagnostics logs each biome's cells and share, counted
       on the finished biome map (biome lookups repeat per cell)
     - MapPipeline then populates the terrain: MapPopulation.Place
       picks the player start and the enemies
```

**When the map is drawn (TerrainTransitionRenderer):**

The dual grid is not part of generation. `TerrainTransitionRenderer.Render` runs when the finished map is shown, on its
background and foreground layers (`TerrainTransitionRenderer.cs:37-48`):

```
  - DualGridOverlayBuilder builds one overlay per visual tile:
    it samples 4 data corners -> 4-bit Corner16 bitmask, and the
    Dominance property selects the top terrain; walkable first, then
    the ground on most corners, then Dominance and id select the base
  - DualGridDiagnostics logs the overlay summary
  - BitmaskConsistencyValidator (through DualGridDiagnostics) checks
    that adjacent visual tiles agree
  - Each overlay is then resolved to atlas coordinates and drawn on
    the terrain layer, which sits half a tile up and left
```

### The Gap Constraint

The `AutoTileGapConstraint` is the key to eliminating dual-grid bitmask conflicts:

```
+-----------------------------------------------------------------+
|                    GAP CONSTRAINT RULES                          |
+-----------------------------------------------------------------+
|  8-NEIGHBOR CHECK (cardinal + diagonal):                        |
|                                                                 |
|  * Auto-tile A adjacent to same Auto-tile A -> ALLOWED          |
|    (regions can grow)                                           |
|                                                                 |
|  * Auto-tile A adjacent to different Auto-tile B -> BANNED      |
|    (hard constraint, weight = 0.0)                              |
|                                                                 |
|  * Gap tile adjacent to any tile -> ALLOWED                     |
|    (gap tiles separate auto-tile regions)                       |
+-----------------------------------------------------------------+
|  WHY 8-WAY CHECK:                                                |
|                                                                 |
|  Dual-grid rendering samples 4 data corners for each visual     |
|  tile. Diagonal adjacency would place two different auto-tiles  |
|  in the same 2x2 visual window, causing bitmask conflicts.      |
|                                                                 |
|  Example of what the constraint prevents:                       |
|                                                                 |
|     Data Grid:          Visual Grid:                            |
|     +---+---+           +-----+                                 |
|     | A | B |  -> X     | ??? | <- Both A and B contribute      |
|     +---+---+           +-----+    to this visual tile          |
|     | B | A |           CONFLICT: bitmask undefined             |
|     +---+---+                                                   |
|                                                                 |
|  With gap constraint (G = gap tile):                            |
|     +---+---+           +-----+                                 |
|     | A | G |  ->       |  A  | <- Only A present               |
|     +---+---+           +-----+    bitmask well-defined         |
|     | G | B |                                                   |
|     +---+---+                                                   |
+-----------------------------------------------------------------+
```

### Dual-Grid Auto-Tiling

Visual tiles are offset by half a cell from the data grid:

```
Data Grid (NxN):              Visual Grid ((N+1)x(N+1)):
┌───┬───┬───┐                 ┌───┬───┬───┬───┐
│D00│D01│D02│                 │V00│V01│V02│V03│
├───┼───┼───┤                 ├───┼───┼───┼───┤
│D10│D11│D12│                 │V10│V11│V12│V13│
├───┼───┼───┤                 ├───┼───┼───┼───┤
│D20│D21│D22│                 │V20│V21│V22│V23│
└───┴───┴───┘                 ├───┼───┼───┼───┤
                              │V30│V31│V32│V33│
                              └───┴───┴───┴───┘

Each visual tile V[vy,vx] samples 4 data corners:
  NW = D[vy-1, vx-1]    NE = D[vy-1, vx]
  SW = D[vy,   vx-1]    SE = D[vy,   vx]

Bitmask bits (Corner16 format):
  NE=1, SE=2, SW=4, NW=8

If corner has the "top terrain" → bit is set
```

### Spatial Coherence

The `SpatialCoherenceConstraint` encourages tiles to form contiguous regions rather than a scattered pattern:

- Boosts probability of tiles matching nearby collapsed cells
- `RegionAnalyzer` measures quality via flood-fill region detection
- Target: 70%+ of tiles in regions >= 30 tiles

Metrics logged after generation:
```
[SpatialCoherence] 60 regions (avg 68.3, min 1, max 412 tiles); 78.5% of tiles (3215/4096) in regions >= 30 tiles,
  meets the 70% target
```

---

## Implementation Phases

Phases 3 to 5 (a tile weight pipeline, fixed structures and contextual tile variants) were removed on 2026-01-03 in
commit `cdfc261a` ("remove unused structure and variant systems"); git history keeps their notes.

### Phase 1: Biome System ✅ COMPLETE

**Goal**: Cards create meaningful biome zones on the map

**Implemented Features:**
- The pre-configured biomes of `Data/Tiles/tiles.json` (the count is under Biome System), each with signature affinities
- Gradient-based biome selection via signature distance
- Per-biome passable/blocked tile pools
- Configurable blocked percentage per biome

### Phase 2: Auto-Tiling ✅ COMPLETE

**Goal**: Smooth visual transitions for terrain tiles

**Implemented Features:**
- 4-bit neighbor bitmask system (NESW)
- Three auto-tile formats:
  - **Edge16**: 4-bit cardinal format (N=1, E=2, S=4, W=8) - 16 combinations
  - **Corner16**: 4-bit diagonal format (NE=1, SE=2, SW=4, NW=8) - 16 combinations
  - **Blob47**: 8-bit format with all 8 neighbors - 47 valid combinations
- Two-pass algorithm for consistent results
- Editor UI for configuring variants

### Phase 6: Card Input Refactoring 🔲 PLANNED

**Goal**: Separate deck purposes for clearer gameplay

| Deck | Purpose |
|------|---------|
| **Map Deck** | Cards consumed to generate the world |
| **Loadout Deck** | Cards that configure the player (not consumed) |

**Map Deck Effects:**
- Card count → map size
- Card rarity distribution → enemy count/difficulty
- Card signatures → biome gradient (existing)

---

## Data Definition Guide

### Defining a Biome

Biomes are defined in `Data/Tiles/tiles.json` under the `"biomes"` key:

```json
{
  "biomes": {
    "forest": {
      "displayName": "Forest",
      "signature": [0.0, -0.3, -0.3, -0.3, 0.0, 0.2, 0.3, 0.0],
      "blockedPercentage": 0.35,
      "passableTiles": {
        "grass": 0.40,
        "forest_floor": 0.35,
        "forest_moss": 0.25
      },
      "blockedTiles": {
        "forest_tree": 0.50,
        "forest_dense_trees": 0.30,
        "forest_stump": 0.20
      }
    },
    "volcanic": {
      "displayName": "Volcanic",
      "signature": [0.3, 0.9, -0.4, 0.4, 0.0, 0.3, -0.6, 0.0],
      "blockedPercentage": 0.30,
      "passableTiles": {
        "volcanic_rock": 0.30,
        "volcanic_cooled_lava": 0.25,
        "volcanic_obsidian": 0.20,
        "volcanic_ash": 0.15,
        "volcanic_lava_crack": 0.10
      },
      "blockedTiles": {
        "volcanic_lava": 0.60,
        "volcanic_magma_vent": 0.40
      }
    }
  }
}
```

**Signature Array Order:**
`[Solidum, Febris, Ordinem, Lumines, Varias, Inertiae, Subsidium, Spatium]`

Each value ranges from -1.0 to 1.0. See Appendix for signature element meanings.

**Signature Affinity Reference:**

| Biome | Key Signature Traits |
|-------|---------------------|
| Plains | Neutral temperature, ordered (Ordinem+), helpful |
| Forest | Cool (Febris-), helpful (Subsidium+), organic |
| Desert | Hot (Febris+), solid (Solidum+), ordered |
| Tundra | Cold (Febris-), ordered (Ordinem+), solid |
| Swamp | Cool (Febris-), chaotic (Ordinem-), heavy (Inertiae-) |
| Mountains | Very solid (Solidum+), cool, distant |
| Water | Fluid (Solidum-), cool (Febris-), light (Inertiae-) |
| Cave | Solid (Solidum+), dark (Lumines-), dense (Inertiae+) |
| Volcanic | Hot (Febris++), chaotic (Ordinem-), harmful (Subsidium-) |
| Magical | Chaotic (Ordinem-), bright (Lumines+), spatial (Varias+) |

### Biome Tile Lists

A biome's `passableTiles`, `blockedTiles` and `foregroundTiles` name tiles of the catalog the game loads, which is the
Tiled catalog while `Data/Tiled/tileset.tmx` exists (`TileDataLoader.LoadTileRegistry`). `BiomeTileListsTest` fails,
naming the biome and the name, when a list names a tile that catalog does not hold. It does not read the tiles.json
fallback catalog, whose tiles carry other ids; under that fallback the lists name no tile the catalog holds, so they
steer nothing and both layers are drawn as before.

- **Passable list = the grid map's ground.** In the ground phase (the background layer, drawn from the tiles that have
  no auto-tile variants) `GridMapWfcGenerator` asks for `BiomeListLayer.Ground`, and `BiomeGroundListConstraint` gives
  each tile on the list of the biome the cell falls in its list weight and bans every other tile in that cell. A
  biome whose list names none of the drawable tiles is not steered. The irregular mesh map registers neither list
  constraint, so it does not depend on the lists.
- **Foreground list = the auto-tiles the top layer may draw.** The top layer covers much of the ground, so a biome
  that looks like one terrain names its auto-tiles here. `BiomeForegroundListConstraint` bans any other auto-tile in
  that biome's cells and leaves every tile with no auto-tile variants alone, so a cell can always draw none. The list
  holds names only, with no weights. A biome with no list is not steered. Plains names the green grasses, mounds,
  bushes, hedges and rocks, desert the two sand auto-tiles, forest the two hedges (sage green, like its moss),
  mountains the rocks (grey cobble), tundra, cave, volcanic and magical only `rocks1` (grey stones on the snow, the
  cave floor, the basalt and the enchanted ground), water `fdr_sand1`, `fdr_sand2` and `rocks1` (sand banks and
  stones in the water, which are its shore), and swamp the two brown dirt auto-tiles, the dark mound and the rocks.
  All ten biomes name a list. With no list the top layer covered a third or more of swamp and magical with grass, sand
  and rocks and hid their grounds, and the green grasses, bushes and hedges would grow on a cave floor or on basalt.
  A list that names none of the drawable auto-tiles is not steered, so a biome cannot ask for no top layer at all.
- **No decoration has odds of its own (#733).** Every tile with no auto-tile variants, a ground, is one choice to
  draw no decoration in the top layer, so the odds of none used to rise with each ground the catalog gained and
  thinned the decorations of every biome (plains fell from 1105 decorated cells of 2601 to 260 as grounds came in,
  #711). The top layer's solve now sets a `WfcTileBudget` on the selector
  (`WfcMapGenerator.AddBiomeListConstraint`): the grounds of the catalog the owner chose the amount for
  (`NoDecorationBaseline.GroundIds`, 49 ids) hold their combined weight in every cell, and a ground outside that set
  takes a share of that weight instead of adding to it. The baseline is the amount of decoration each biome had on
  master 5168c074, so the budget scales nothing on that catalog, and the recorded maps, the seeded map pin and the
  grid fingerprint did not move. A ground added to the catalog needs nothing here, and it needs no id in the
  baseline. Remove or rename a baseline ground and the odds of none fall, so `NoDecorationBaselineTest` names each
  id that is no ground of the catalog. The weights of the other modifiers still differ per tile (continuity, spatial
  coherence), so a map with more grounds drifts by about a point of share, not by the tens of percent it did.
  `NoDecorationOddsTest` checks one cell's odds on a small catalog and `GridMapDecorationShareTest` (Daily) the
  recorded map with ten more grounds, with biome affinity and without. The mesh map solves no top layer with lists,
  so it sets no budget.
- **No pool weights the entropy of a multi-biome solve.** `GenerateMultiBiome` passes the solver no run biome: it used
  to pass the first biome in the set, whose pool then weighted the entropy of every cell, so renaming that pool to
  loaded tiles moved the irregular mesh map too.
- **Weights shape which tiles appear, not their shares.** The constraint multiplies in with spatial coherence and the
  other modifiers, so the shares on a map differ from the list weights; tests check which tiles appear.
- **Blocked list = obstacles, not drawn yet.** Nothing draws from `blockedTiles`, but the check still reads it, so its
  names are obstacles the catalog holds (mounds, bushes, rocks, hedges).
- **The tile editor shows every weighted list name.** The editor loads only the `tiles` of tiles.json, so a list name
  from the
  game's catalog has no tile there. `BiomeSection` still shows a row for it (name, weight, remove), so the list can be
  reweighted or trimmed and saving writes it back as read (`BiomePoolListRowsTest`). It shows no row for
  `foregroundTiles`; saving writes that list back unchanged. `TileEditorService.TilesPath` is the file it loads and
  saves (tiles.json by default); `TileEditorSavesTilesJsonTest` points it at a copy under `user://`, saves a biome
  list edit and reads the file back.
- **Grounds today.** Plains draws the bright green and lime grounds (`base_grass7` to `base_grass12`), desert the
  sand grounds (`base_sand1` to `3`), tundra four snow grounds (`base_snow1` to `4`, from `FD_Winter_Village.png`),
  water three rippled water grounds (`base_water1` to `3`, from `FDR_Water_Tiles_Godot.png`), forest four leafy moss
  grounds (`forest_moss`, `forest_deep_moss`, `forest_leaf_litter`, `forest_dark_leaves`, from `FD_Forest.png`),
  mountains four grey grounds (`rock_gravel`, `rock_slate`, `rock_flint`, `rock_shale`, from `FD_City.png`), swamp
  murky moss and brown mud, mostly mud, from the Fantasy Dreamland marshland sheet (`marsh_moss_a`, `marsh_moss_b`,
  `marsh_mud_a`, `marsh_mud_b`, from `FD_Marshlands.tsx`), magical the violet and mauve sparkling floors of its
  dream sheet (`dream_violet`, `dream_mauve`, from `FD_Dreams.tsx`), cave three dark brown cave floors
  (`base_cave1` to `3`, from `RA_Caverns.png`) and volcanic one dark rock ground (`base_basalt1`) and three cooled
  lava grounds, dark rock with glowing orange cracks (`base_lava1` to `3`), all four from `RA_Hell.png`. Every biome
  now has grounds of its own, and none uses stand-in grounds any more (`base_grass1` to `6` and `base_dirt1` to
  `3` belong to no biome's list).
- **The grid map screen tints each cell in its biome's colour, and a biome with no colour gets no tint.**
  `WorldMapBiomeOverlay` holds colours for plains, forest, desert, tundra, mountains and swamp. Water, cave, volcanic
  and magical have none, so their ground shows as drawn (a magenta stand-in used to cover the shallow water, which is
  how #712 found it). Judge a biome's look in a frame of the game with the overlay on, not from the atlas colours.
- **The biome preview gives every biome of tiles.json a strip colour of its own.** `BiomeDistributionPreview` (the
  strips shown while the map waits to be generated) takes each colour from `BiomeStripColors`, which holds all ten
  biomes, and draws magenta only for an id it does not know (#734). A biome added to tiles.json needs an entry there
  that is not close to any other: `BiomeStripColorsTest` (a unit test) names the biome without one, or two that look
  alike. The overlay above is a separate table and stays without water, cave, volcanic and magical.
- **A ground that belongs to a biome carries that biome in the tile data, and the irregular mesh map skips it.** The
  snow tiles have the Tiled `biome` property tundra, the water tiles water, the moss tiles forest, the rock tiles
  mountains, the marsh tiles swamp, the dream tiles magical, the cave floors cave and the basalt and lava tiles
  volcanic (`FD_Winter_Village.tsx`, `FDR_Water_Tiles_Godot.tsx`, `FD_Forest.tsx`, `FD_City.tsx`,
  `FD_Marshlands.tsx`, `FD_Dreams.tsx`, `RA_Caverns.tsx`, `RA_Hell.tsx`), so `AllowedBiomes` holds that one biome.
  The mesh map solves with every biome and no biome list, so it would draw those grounds everywhere;
  `MeshForegroundTileCandidates.IsPlaceableOnMesh` keeps a ground with a biome restriction out of both of its solves
  (background and direct mesh), which leaves the mesh map what it was (`SeededMapPinTest`,
  `MeshTerrainFingerprintTest`). An auto-tile with a restriction is still placed. `BiomeGroundOwnershipTest` pins
  both halves for the eight biomes that own grounds, and also fails when one owning biome names another's ground.
  `BiomeGroundArtTest` reads each list's grounds from the compiled atlas and checks that tundra draws near-white,
  water blue, forest green and textured, mountains grey, swamp dark mud and moss, magical violet or mauve, cave dark
  brown and volcanic dark rock with glowing cracks on at least two of its grounds (cooled lava), with no ground of
  another biome drawn like swamp or magical ground and no plains or desert ground as dark as a cave.
  Forest is checked for texture, not only green, because the mean colours of its moss cells and the plain grass cells
  are near each other: only the moss and leaf shapes tell a forest floor from plains grass. Cave and swamp are both
  dark brown, so darkness cannot tell them apart: `IsMurkyMud` asks for olive brown, a green at least 82 percent of
  the red. The marsh mud measures 89 percent, while the cave floors reach at most 76 percent and the volcanic grounds
  70, so none of them counts as mud. The swamp and magical cells are flat fills, so their check is hue and darkness
  alone; how they look next to each other is judged in a rendered frame (E9 of #713, a map of 3 swamp and 2 magical
  cards: swamp areas dark olive-brown mud with a few tan dirt patches, magical areas violet and mauve with sparkle
  dots, neither like the bright plains grass), and so are cave and volcanic (E11 of #714). A map of 3 cave and 2
  volcanic cards (57 x 57, 844 cave cells, 477 volcanic cells), fully revealed, showed the cave areas as flat dark
  brown floors with a faint speckle and the volcanic areas as near-black cracked rock, neither like the bright plains
  grass, and where they touch the brown against the black told them apart. Only 65 of the 477 volcanic cells are the
  lava grounds, so the glowing orange-red cracks sit in a few small patches and most of a volcanic area is plain
  dark rock. A map of 3 swamp and 2 cave cards (56 x 56, 895 swamp cells, 305 cave cells) showed the swamp as flat
  grey olive mud with darker olive moss squares and the cave as warm red-brown, so the two dark browns differ by tone
  at a glance. The grid map has no such scope: a fixed-seed grid map moves whenever the catalog gains a ground, even
  one its biomes never draw, so the grid pins are recorded again for it.
- **A tile drawn raised blocks movement and a tile drawn flat does not, whatever its name says.** In
  `A2_Autotiles.tsx`, Rocks1, Hedge1, Hedge2, Bush1, Bush3 to Bush5, Mound1 to Mound4 and Mound7 are `solid`: each is
  drawn with a shadow under it or a cliff edge. Grass1 to Grass3, Bush2 and Mound5 are drawn flat, so they stay
  `passable`, and the other Tiled sheets hold only flat ground. `ShippedTilePassabilityTest` pins that list. On the
  grid map a cell is transparent exactly when it is passable, so a blocking tile blocks sight too. Changing a tile's
  passability moves every seeded map, so record `GridMapGolden.txt` (`CARDCLEANER_RECORD_GRID_GOLDEN=1`) and the hashes
  in `WfcGridFingerprintTest`, `SeededMapPinTest` and `MeshTerrainFingerprintTest` again. `A2_Autotiles.tsx` leaves out
  every property equal to the loader's default (a missing `passability` means `passable`), because the same property
  block repeated across the sheet's 18 Wang sets fails the quality gate as duplicate blocks; `OuterTerrain` `*` has no
  default and
  stays.

#### Adding a ground to the Tiled catalog

A ground is a tile with a `type` (its id) in a `.tsx` under `Data/Tiled` whose tileset `tileset.tmx` references. The
game draws a ground from the compiled atlas, so the atlas has to be compiled again with the tile editor's
`TmxAtlasCompiler` (the dock's "Compile from TMX", which reads every `.tsx` in the folder and writes
`Data/CompiledAtlas/terrain_atlas.png`, `atlas_mapping.json` and `transition_map.json`). A ground with no compiled
transition has no cell to draw, and the renderer falls back to the atlas corner. The steps, as #712 did them for
tundra and water, #711 for forest and mountains and #713 for swamp and magical:

1. Add a `.tsx` for the art sheet (or the tiles to an existing one) with a `type` on each tile, the properties of the
   `FD_City.tsx` grounds (layer `terrain`, passable, istransparent) and `biome` set to the biome's flag (plains 1,
   forest 2, desert 4, tundra 8, swamp 16, mountains 32, water 64, cave 128, volcanic 256, magical 512; the flags are
   in `Tiles.tiled-project`; 0 means every biome, which also lets the mesh map draw it). Give the id no trailing digit
   and no single trailing letter where you can (`forest_moss`), because `VariationGroupBuilder` would make a
   variation group of such an id.
2. Add the tileset to `tileset.tmx` with the next `firstgid` (the last one plus its `tilecount`). Two branches that
   each add a tileset take the same `firstgid`, so the second one to merge renumbers.
3. Compile the atlas. The compile is deterministic (an unchanged catalog reproduces the committed three files, whatever
   order the file system lists the `.tsx` files in, because the compiler sorts their paths with an ordinal comparer
   before it loads them, `TmxAtlasCompileOrderTest`; the compiler writes CRLF on Windows and the repository keeps LF,
   so save the two JSON files with LF). A new ground
   moves the sheet coordinates of the tiles packed after it, so most transition entries change along with the new
   ones; never merge the three files as text, compile them again. The compiler sits behind `#if TOOLS`, so a Debug
   build can call `new TmxAtlasCompiler().CompileFromTmx("res://Data/Tiled")` from a throwaway test when the dock is
   not at hand.
4. Name the ground on a biome's `passableTiles` in `tiles.json` (`BiomeTileListsTest` checks that it is loaded) and
   record the seeded maps again through their switches.

**Atlas budget.** Every ground adds a composite of itself under each auto-tile (632 cells for 26 auto-tiles), so the
atlas grows by that much per ground, whatever the art. #712 added 7 grounds: 27,222 to 31,646 cells in a 4096 x 2048
picture, which holds 32,768. #711 added 8 more, which made 36,702 cells and no longer fit, so the picture became
4096 x 4096 (64 MB of texture) and holds 65,536. #713 added 6 more (four marsh and two dream grounds), which made
40,494 cells (40,452 of them composites). #714 added 7 more (3 cave, 4 volcanic): 44,918 cells (44,869 of them
composites). The compiler picks the picture's width from an estimate of the cell count that runs about 1.5 times high
(70,291 estimated for these 44,918), so once the estimate passes 65,536 the width doubles: the picture is now
8192 x 2048, which holds the same 65,536 cells in the same 64 MB of texture. About 32 more grounds fit before the
picture needs the next size. The size is the `atlas` entry of `atlas_mapping.json`; nothing reads it as a constant.

**Mapping keys.** `TmxAtlasOutputWriter` files each tileset's packed tiles in `atlas_mapping.json` under the tileset's
`firstgid` in `tileset.tmx` (`TmxTilesetSourceIds` reads it from the map files of the folder), by their `x,y` in
their own sheet. That is the source id `TiledTilesetLoader` gives each of the tileset's tiles, so
`AtlasMapping.Translate(sourceId, x, y)` finds the cell of exactly that tile, and two tilesets that use the same `x,y`
(`forest_moss` and `base_snow1` both sit at `4,0` of their own sheets) keep one entry each (`TmxAtlasMappingTest`).
A tileset that no map references gets no entry, because the game never loads its tiles, and a tileset that holds only
Wang sets, which the compiler draws as composites (`A2_Autotiles.tsx`, `FDR_Ground_Tiles_Godot.tsx`), has no packed
tile of its own and so no source in the file. The renderer finds a ground through the transition map and reaches the
mapping only for a ground with no solid fill (`TerrainTransitionResolver`); the catalog load translates each tile's
coordinates through it (`CompiledAtlasTileTranslator`) and reports the ones it has no entry for in one line.
A compile in which no tileset with packed tiles gets a source id (every map unreadable, or no map file at all) fails
with a message that names the maps it could not read, and writes none of the three files, so it never replaces the
committed mapping with an empty one (`TmxAtlasMappingTest`).

### Tile Variations

A tile's `variations` list and its own `variationMode` load but are not drawn on the grid map. Map generation picks no
variant from them and the map stores none. Loading a list logs no warning, because tile authors write them on purpose.

Variation groups are separate, and map generation does use them. `VariationGroupBuilder` forms them from tile ids, not
from a tile's `variationMode`: two or more tiles with a numbered suffix (`grass1`, `grass2`) make a per-generation
group, of which each map gets one tile, and a lettered suffix (`flower_a`, `flower_b`) makes a per-instance group,
whose tiles mix on one map. The grid map's ground phase is the one exception: a group with a tile on any biome's
passable list is not cut down to its one pick there, because the lists choose that mix (see Biome Tile Lists). The
foreground phase keeps every pick.

### Defining Auto-Tile Configurations

#### Custom Auto-Tile Formats

Define custom formats in `tiles.json` under `autoTileFormats`:

```json
{
  "autoTileFormats": [
    {
      "name": "hedge4",
      "bitmaskType": "edge4",
      "variants": [
        { "bitmask": 0, "atlasCoords": {"x": 0, "y": 0} },
        { "bitmask": 1, "atlasCoords": {"x": 1, "y": 0} },
        { "bitmask": 2, "atlasCoords": {"x": 2, "y": 0} },
        { "bitmask": 3, "atlasCoords": {"x": 3, "y": 0} },
        { "bitmask": 4, "atlasCoords": {"x": 4, "y": 0} },
        { "bitmask": 5, "atlasCoords": {"x": 5, "y": 0} },
        { "bitmask": 6, "atlasCoords": {"x": 6, "y": 0} },
        { "bitmask": 7, "atlasCoords": {"x": 7, "y": 0} },
        { "bitmask": 8, "atlasCoords": {"x": 8, "y": 0} },
        { "bitmask": 9, "atlasCoords": {"x": 9, "y": 0} },
        { "bitmask": 10, "atlasCoords": {"x": 10, "y": 0} },
        { "bitmask": 11, "atlasCoords": {"x": 11, "y": 0} },
        { "bitmask": 12, "atlasCoords": {"x": 12, "y": 0} },
        { "bitmask": 13, "atlasCoords": {"x": 13, "y": 0} },
        { "bitmask": 14, "atlasCoords": {"x": 14, "y": 0} }
      ]
    }
  ]
}
```

**Format Properties:**

| Property | Type | Required | Description |
|----------|------|----------|-------------|
| `name` | string | Yes | Unique format name (case-insensitive) |
| `bitmaskType` | string | No | `"corner4"`, `"edge4"`, or `"full8"` (default: corner4) |
| `variants` | array | Yes | Variant definitions for each bitmask |

**Variant Properties:**

| Property | Type | Required | Description |
|----------|------|----------|-------------|
| `bitmask` | int | Yes | Bitmask value this variant handles |
| `atlasCoords` | {x, y} | Yes | Atlas position for this variant |
| `size` | {x, y} | No | Cells occupied (default: 1x1) |
| `offset` | {x, y} | No | Anchor offset (default: 0,0) |
| `atlasRegionSize` | {x, y} | No | Non-standard source region |

**BitmaskType Values:**

| Type | Neighbors Checked | Max Bitmask | Use Case |
|------|-------------------|-------------|----------|
| `corner4` | NE, SE, SW, NW (diagonal) | 15 | Standard terrain transitions |
| `edge4` | N, E, S, W (cardinal) | 15 | Fences, roads, pipes |
| `full8` | All 8 directions | 255 | Blob terrain (47 valid) |

**Bitmask Reference (Edge4 - NESW):**

| Bitmask | Neighbors | Typical Use |
|---------|-----------|-------------|
| 0 | None | Isolated single tile |
| 1 | N | South edge |
| 2 | E | West edge |
| 3 | N+E | SW inside corner |
| 4 | S | North edge |
| 5 | N+S | Horizontal corridor |
| 6 | E+S | NW inside corner |
| 7 | N+E+S | West edge (peninsula) |
| 8 | W | East edge |
| 9 | N+W | SE inside corner |
| 10 | E+W | Vertical corridor |
| 11 | N+E+W | South edge (peninsula) |
| 12 | S+W | NE inside corner |
| 13 | N+S+W | East edge (peninsula) |
| 14 | E+S+W | North edge (peninsula) |
| 15 | All | Interior (fully surrounded) |

**Bitmask Reference (Corner4 - Diagonal):**

| Bitmask | Neighbors | Description |
|---------|-----------|-------------|
| 0 | None | Isolated |
| 1 | NE | NE corner only |
| 2 | SE | SE corner only |
| 3 | NE+SE | East edge |
| ... | ... | ... |
| 15 | All | Interior (all corners) |

**Configuration via Tile Editor UI:**

1. Open Tile Editor dock → "Formats" tab
2. Create new format with name and bitmask type
3. Configure allowed bitmasks in the grid
4. Set variant atlas coords, size, and offset
5. Use format in tile definitions via `autoTileFormat` property

---

## Technical Reference

### Key Interfaces

```csharp
/// <summary>
/// Provides biome information at any map position.
/// </summary>
public interface IBiomeProvider
{
    BiomeDefinition GetBiomeAt(Vector2I position);
    CardSignature GetSignatureAt(Vector2I position);
}

/// <summary>
/// Applies a probability modifier to a candidate WFC tile.
/// Return 0 to ban the tile, 1 for neutral, above 1 to boost.
/// </summary>
public interface IWfcConstraint
{
    float GetProbabilityModifier(WfcConstraintContext context);
}
```

Irregular Map reaches WFC only through interfaces in `Scripts/Features/Worldgen/Wfc/`. It may name only
`IWfcTerrainSolver`, its nested `IWfcTerrainSolver.IFactory`, `WfcGraphSolution` and `WfcGenerationResult` from Wfc,
and no Wfc sub-namespace. The concrete classes stay internal to Wfc: the production factory is the internal
`WfcMapGenerator.Factory`, marked `[Service]` for both factory interfaces, so the lazy `[Service]` scan registers it and
`CompositionRoot` resolves only the interfaces.
`IrregularMeshWfcSeamTest` fails when a file under `Scripts/Features/Worldgen/IrregularMesh/` names any other type
declared under Wfc or references a Wfc sub-namespace. The grid terrain phase reaches WFC the same way:
`GridTerrainPhase` takes an `IWfcMapGeneratorFactory` (production: `WfcMapGenerator.Factory`, found by the scan) and
creates an `IWfcMapGenerator` for each build.

### Weighted Random Selection Algorithm

```csharp
// After the constraints have scaled every candidate's weight (WfcWeightedTileChooser):
internal static string? SelectWeightedTile(
    List<(string tileId, float weight)> weights,
    IRandom rng)
{
    var totalWeight = 0f;
    foreach (var candidate in weights)
        totalWeight += candidate.weight;

    if (totalWeight <= 0)
        return null;

    var roll = rng.Randf() * totalWeight;
    var cumulative = 0f;
    foreach (var candidate in weights)
    {
        cumulative += candidate.weight;
        if (roll <= cumulative)
            return candidate.tileId;
    }

    return weights[^1].tileId;
}
```

### File Organization

```
Scripts/Features/Worldgen/
|-- Biomes/
|   |-- BiomeData.cs                 # JSON deserialization model
|   |-- BiomeDataLoader.cs
|   |-- BiomeDefinition.cs           # Runtime biome model
|   |-- BiomeDistributionCalculator.cs
|   |-- BiomeMapGenerator.cs
|   |-- BiomeMaps.cs
|   |-- BiomeRegistry.cs             # Data-driven biome loading
|   |-- BiomeSet.cs
|   |-- BiomeStrengthField.cs
|   |-- BiomeStrengthGrid.cs
|   |-- IBiomeCatalog.cs
|   |-- IBiomeProvider.cs
|   |-- NoDecorationBaseline.cs      # The grounds whose weight holds the odds of no top-layer decoration
|   |-- TilePool.cs
|   |-- TilePoolSelection.cs
|   `-- Pools/
|       `-- TilePoolEntry.cs
|-- AutoTiling/
|   |-- AutoTileFormatDefinition.cs  # Complete format specification
|   |-- AutoTileFormatRegistry.cs    # Thread-safe format registry
|   |-- BitmaskConsistencyValidator.cs # Validates dual-grid bitmask agreement
|   |-- BitmaskType.cs               # Enum: Corner4, Edge4, Full8
|   |-- BuiltInAutoTileFormats.cs    # Factory for Corner16, Edge16, Blob47
|   |-- CompiledTransitionMap.cs
|   |-- CompiledTransitionResolver.cs
|   |-- DualGridAutoTile.cs          # Dual-grid visual tile computation
|   |-- ITransitionResolver.cs
|   |-- Neighbor8.cs
|   |-- NeighborBitmask8.cs          # Blob47 (8-direction)
|   |-- NeighborCorner.cs
|   |-- TileAutoTileFormats.cs
|   |-- TransitionResolvers.cs
|   |-- VariantDefinition.cs         # Immutable record for variant properties
|   |-- Transitions/
|   `-- Validation/
|-- Gradients/
|   |-- NoiseGradient.cs
|   `-- RadialGradient.cs
|-- BaselineGradient.cs
|-- CardBasedGradient.cs
|-- IrregularMesh/
|   |-- CellQueries/
|   |-- Debug/
|   |-- MeshGeneration/
|   |-- MeshTerrain/
|   |-- Rendering/
|   |-- Statistics/
|   |-- Topology/
|   `-- WorldMap/
`-- Wfc/                             # Two-Phase WFC
    |-- WfcMapGenerator.cs           # High-level WFC orchestrator; also implements IWfcTerrainSolver
    |-- WfcSolveRunner.cs            # Times the retrying solve and builds the WfcGenerationResult
    |-- IWfcMapGenerator.cs          # Contract the grid pipeline uses to run WFC
    |-- IWfcMapGeneratorFactory.cs
    |-- IWfcTerrainSolver.cs
    |-- IWfcTileCatalog.cs
    |-- IWfcTopology.cs
    |-- IBiomeStrengthField.cs
    |-- WfcSolver.cs                 # Core WFC collapse algorithm
    |-- WfcGrid.cs                   # Grid of superposition cells
    |-- WfcCellState.cs
    |-- WfcGridTileIds.cs
    |-- WfcNeighborListTopology.cs
    |-- WfcTileVariation.cs
    |-- WfcPropagator.cs             # Constraint propagation
    |-- WfcTileSelector.cs           # Weighted tile selection with constraints
    |-- WfcAdjacencyRules.cs         # Hard adjacency constraint rules
    |-- RegionAnalyzer.cs            # Spatial coherence measurement
    |-- RegionTracker.cs
    |-- EntropyCache.cs              # Picks the next cell: lowest entropy beside a collapsed cell, ties at random
    |-- Analysis/
    |-- Constraints/                 # Soft probability modifiers
    |   |-- IWfcConstraint.cs
    |   |-- AdjacencyConstraint.cs
    |   |-- AutoTileGapConstraint.cs # 8-way gap between different auto-tiles
    |   |-- BiomeAffinityConstraint.cs    # Biome-based tile probability
    |   |-- BiomeForegroundListConstraint.cs # Grid map top layer: only the biome's listed auto-tiles
    |   |-- BiomeGroundListConstraint.cs  # Grid map ground: draws only the cell's biome list
    |   |-- BitmaskValidityConstraint.cs
    |   |-- ConnectivityConstraint.cs     # Passable tile reachability
    |   |-- NoSolidFillConstraint.cs
    |   |-- SpatialCoherenceConstraint.cs # Encourages contiguous regions
    |   |-- TileProbabilityConstraint.cs
    |   |-- WfcConstraintContext.cs
    |   `-- Spatial/
    |-- Connectivity/                # Passability graph for reachability
    |   |-- PassabilityGraph.cs
    |   |-- PassabilityGraphUpdater.cs
    |   `-- Graph/
    |-- Contracts/
    |-- Generation/
    |   |-- GapTileAdjacencyConfigurator.cs
    |   |-- WfcConstraintSet.cs
    |   |-- WfcConstraintToggles.cs
    |   `-- WfcTileSetBuilder.cs
    |-- Grid/
    |-- Modifiers/
    |   |-- BlobSizeTracker.cs
    |   `-- Soft/
    |       |-- CompactnessSoftModifier.cs
    |       `-- DiminishingReturnsSoftModifier.cs
    |-- Selectors/
    |   |-- WfcConstraintModifierApplier.cs
    |   |-- WfcTileBudget.cs         # Holds a tile group's combined weight at its baseline tiles' weight
    |   |-- WfcTileWeightContext.cs
    |   |-- WfcWeightedCandidateBuilder.cs
    |   `-- WfcWeightedTileChooser.cs
    `-- Solving/
        |-- MultiCellReserver.cs
        |-- WfcCollapseEffects.cs
        |-- WfcRetrySolver.cs
        |-- WfcSolveRun.cs
        |-- WfcStepOutcome.cs
        `-- WfcStepStatus.cs

Scripts/Features/Deckbuilder/Services/
`-- GridMapGeneration/
    |-- GridTerrainPhase.cs          # The grid map's terrain phase of the map pipeline
    |-- GridMapTerrain.cs            # The built grid terrain, waiting for a placement
    |-- GridMapGenerationPipeline.cs # Runs the two-phase WFC pipeline
    |-- GridMapWfcGenerator.cs
    |-- MergedMapJoin.cs             # Joins the merged map's walkable areas in all three layers
    |-- WalkableAreaJoiner.cs        # Finds the blocked cells to open to join the walkable areas
    |-- AreaGrid.cs                  # The walkable areas of a grid and which are joined so far
    |-- AreaPathSearch.cs            # Nearest unjoined area by blocked cells
    `-- GridMapDiagnostics.cs

addons/tile_editor/
|-- BiomePoolPanel.cs                # Data-driven biome pool editing
|-- TilePropertiesPanel.cs
|-- TileAtlasPanel.cs
|-- TileEditorDock.cs
`-- TileEditorService.cs

Data/Tiles/
`-- tiles.json                       # Tile + biome data (data-driven config)
```

---

## Appendix: Signature Element Reference

| Index | Name | Range | Low Value | High Value |
|-------|------|-------|-----------|------------|
| 0 | Solidum | -1 to 1 | Air/void | Rock/solid |
| 1 | Febris | -1 to 1 | Cold/water | Hot/fire |
| 2 | Ordinem | -1 to 1 | Entropy/chaos | Order/structure |
| 3 | Lumines | -1 to 1 | Dark | Light |
| 4 | Varias | -1 to 1 | Time-focused | Space-focused |
| 5 | Inertiae | -1 to 1 | Heavy/dense | Light/airy |
| 6 | Subsidium | -1 to 1 | Harmful | Helpful |
| 7 | Spatium | -1 to 1 | Nearby/close | Distant/far |

## Appendix: Biome Signature Values

| Biome | Sol | Feb | Ord | Lum | Var | Ine | Sub | Spa |
|-------|-----|-----|-----|-----|-----|-----|-----|-----|
| Plains | 0.0 | 0.0 | 0.2 | 0.1 | 0.0 | 0.0 | 0.2 | 0.0 |
| Forest | 0.0 | -0.3 | -0.3 | -0.3 | 0.0 | 0.2 | 0.3 | 0.0 |
| Desert | 0.3 | 0.7 | 0.3 | 0.4 | 0.0 | -0.2 | -0.2 | 0.3 |
| Tundra | 0.2 | -0.7 | 0.5 | 0.3 | 0.0 | 0.1 | 0.0 | -0.1 |
| Swamp | -0.2 | -0.2 | -0.5 | -0.5 | 0.0 | -0.3 | -0.1 | 0.0 |
| Mountains | 0.7 | -0.2 | 0.4 | 0.2 | 0.0 | 0.4 | 0.0 | 0.3 |
| Water | -0.8 | -0.3 | 0.2 | 0.3 | 0.0 | -0.5 | 0.1 | 0.0 |
| Cave | 0.6 | -0.1 | -0.2 | -0.7 | 0.0 | 0.5 | 0.0 | -0.3 |
| Volcanic | 0.3 | 0.9 | -0.4 | 0.4 | 0.0 | 0.3 | -0.6 | 0.0 |
| Magical | -0.2 | 0.1 | -0.6 | 0.5 | 0.5 | -0.3 | 0.3 | 0.4 |
