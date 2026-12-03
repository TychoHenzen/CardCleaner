using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Worldgen.Pipeline;

/// <summary>What a terrain phase builds from. The placement later draws from the same <c>Rng</c>.</summary>
public sealed record MapTerrainRequest(MapGenerationConfig Config, IRandom Rng, IProgress<float>? Progress);
