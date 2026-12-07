using System;
using CardCleaner.Scripts.Features.Card.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.Biomes;

public class BiomeMapGenerator : IBiomeProvider
{
    private readonly BiomeDefinition _fallbackBiome;
    private readonly Func<Vector2I, Vector2I, CardSignature> _signatureAt;
    private readonly Vector2I _mapSize;
    private readonly BiomeSet _biomes;

    /// <param name="biomes">The biomes a position can fall in.</param>
    /// <param name="signatureAt">Gives the signature at a position of a map of the given size.</param>
    /// <param name="mapSize">The size of the map the sampler covers.</param>
    /// <param name="defaultPassableTileId">
    ///     The fallback biome's passable tile; without it the fallback biome's passable pool is empty.
    /// </param>
    /// <param name="defaultSolidTileId">
    ///     The fallback biome's solid tile; without it the fallback biome's blocked pool is empty.
    /// </param>
    public BiomeMapGenerator(
        BiomeSet biomes,
        Func<Vector2I, Vector2I, CardSignature> signatureAt,
        Vector2I mapSize,
        string? defaultPassableTileId = null,
        string? defaultSolidTileId = null)
    {
        ArgumentNullException.ThrowIfNull(biomes);
        ArgumentNullException.ThrowIfNull(signatureAt);

        _biomes = biomes;
        _signatureAt = signatureAt;
        _mapSize = mapSize;

        _fallbackBiome = CreateFallbackBiome(defaultPassableTileId, defaultSolidTileId);
    }

    private static BiomeDefinition CreateFallbackBiome(string? passableTileId, string? solidTileId)
    {
        var passable = new TilePool.Builder();
        if (!string.IsNullOrEmpty(passableTileId))
            passable.Add(passableTileId);

        var blocked = new TilePool.Builder();
        if (!string.IsNullOrEmpty(solidTileId))
            blocked.Add(solidTileId);

        return new BiomeDefinition(
            "plains",
            new CardSignature(),
            passable.Build(),
            blocked.Build());
    }

    public BiomeDefinition GetBiomeAt(Vector2I position) =>
        _biomes.FindClosestBySignature(GetSignatureAt(position)) ?? _fallbackBiome;

    public CardSignature GetSignatureAt(Vector2I position) => _signatureAt(position, _mapSize);
}
