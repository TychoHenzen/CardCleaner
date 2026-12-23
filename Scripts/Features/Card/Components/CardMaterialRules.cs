using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     What a card's material takes from the layer and gem data, as plain values: the shader's parameter names, the
///     number of gem slots and how a layer's region and a gem's colour become shader arrays.
/// </summary>
public static class CardMaterialRules
{
    /// <summary>How many gem slots the shader has: four on each edge of the card.</summary>
    public const int GemSlots = 8;

    public const string RarityEffectParameter = "rarity_effect";
    public const string ConditionEffectParameter = "condition_effect";
    public const string ArtSeedParameter = "art_seed";
    public const string ArtNormalMapParameter = "art_normal_map";

    /// <summary>The parameters the art effects write, which can change after the material is applied.</summary>
    public static readonly string[] ArtEffectParameters =
        { RarityEffectParameter, ConditionEffectParameter, ArtSeedParameter, ArtNormalMapParameter };

    public static bool IsGemIndex(int index) => index is >= 0 and < GemSlots;

    /// <summary>A region as the shader reads it: position, then size.</summary>
    public static Vector4 RegionOf(Rect2 region) =>
        new(region.Position.X, region.Position.Y, region.Size.X, region.Size.Y);

    /// <summary>A gem's emission colour as the shader reads it: red, green and blue, no alpha.</summary>
    public static Vector3 EmissionOf(Color color) => new(color.R, color.G, color.B);
}
