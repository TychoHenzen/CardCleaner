using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>
/// What a terrain phase builds from. <paramref name="Rng"/> is seeded from the config's seed, and the placement
/// draws from it after the terrain has.
/// </summary>
public sealed record MapTerrainRequest(MapGenerationConfig Config, IRandom Rng, IProgress<float>? Progress);
