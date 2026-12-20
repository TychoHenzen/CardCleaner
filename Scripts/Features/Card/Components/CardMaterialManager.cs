using CardCleaner.Scripts.Features.Card.Models;
using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using Godot.Collections;
using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Card.Components;

public partial class CardMaterialManager : Node, ICardMaterialComponent
{
    // Stands in for a layer that has no texture, so every other layer keeps its index in the shader's arrays.
    private static readonly Lazy<ImageTexture> EmptyLayer = new(CreateEmptyLayer);

    private readonly Dictionary<string, Variant> _shaderParameters = new();

    private ShaderMaterial? _activeMaterial;

    // The latest art-effect request as its caller gave it, and its number (a bevel map is applied only while its
    // request is the latest one). The shader gets the effective values (WriteArtEffects).
    private ArtEffectState _art;
    private Texture2D? _normalMap;

    private bool _artEffectsEnabled = true;

    public bool ArtEffectsEnabled
    {
        get => _artEffectsEnabled;
        set
        {
            _artEffectsEnabled = value;
            WriteArtEffects();
        }
    }

    [Export] public ShaderMaterial CardMaterialTemplate { get; set; } = null!;

    public void SetLayerTextures(LayerData[] layers)
    {
        var texturesArr = new Array<Texture2D>();
        var regionsArr = new Array<Vector4>();
        var frontFlagsArr = new Array<bool>();
        var backFlagsArr = new Array<bool>();

        foreach (var layer in layers)
        {
            // The shader finds the art layer by its index in GatherAllLayers, so a layer without a texture must
            // still take its slot.
            texturesArr.Add(layer.Texture ?? EmptyLayer.Value);
            regionsArr.Add(CardMaterialRules.RegionOf(layer.Region));
            frontFlagsArr.Add(layer.RenderOnFront);
            backFlagsArr.Add(layer.RenderOnBack);
        }

        _shaderParameters["textures"] = texturesArr;
        _shaderParameters["regions"] = regionsArr;
        _shaderParameters["frontFlags"] = frontFlagsArr;
        _shaderParameters["backFlags"] = backFlagsArr;
    }

    public void SetGemEmission(int index, Color color, float strength)
    {
        // Ensure arrays exist with proper size
        if (!_shaderParameters.TryGetValue("gem_emission_colors", out var existingColorsVar))
        {
            var colors = new Array<Vector3>();
            var strengths = new Array<float>();

            // Initialize with 8 empty slots
            for (var i = 0; i < CardMaterialRules.GemSlots; i++)
            {
                colors.Add(Vector3.Zero);
                strengths.Add(0.0f);
            }

            _shaderParameters["gem_emission_colors"] = colors;
            _shaderParameters["gem_emission_strengths"] = strengths;
            existingColorsVar = colors;
        }

        var existingColors = existingColorsVar.As<Array<Vector3>>();
        var existingStrengths = _shaderParameters["gem_emission_strengths"].As<Array<float>>();

        if (!CardMaterialRules.IsGemIndex(index))
        {
            ILog.Error($"Invalid gem index: {index}");
            return;
        }

        existingColors[index] = CardMaterialRules.EmissionOf(color);
        existingStrengths[index] = strength;
    }

    public int SetArtEffects(RarityEffect rarity, ConditionEffect condition, float seed, Texture2D? normalMap)
    {
        _art = _art.Begin(rarity, condition, seed, normalMap != null);
        _normalMap = normalMap;
        WriteArtEffects();
        return _art.Request;
    }

    public void SetArtNormalMap(int request, RarityEffect rarity, Texture2D normalMap)
    {
        if (_art.Deliver(request, rarity) is not { } delivered) return;

        _art = delivered;
        _normalMap = normalMap;
        WriteArtEffects();
    }

    // Writes what the shader gets: the requested effects while they are enabled, none while they are switched off.
    // ApplyMaterial copies _shaderParameters, so these entries must hold the effective values.
    private void WriteArtEffects()
    {
        if (_art.Effective(ArtEffectsEnabled) is not { } effective) return;

        _shaderParameters[CardMaterialRules.RarityEffectParameter] = effective.Rarity;
        _shaderParameters[CardMaterialRules.ConditionEffectParameter] = effective.Condition;
        _shaderParameters[CardMaterialRules.ArtSeedParameter] = effective.Seed;
        // Setting a nil map clears it, so the shader keeps its default, which shows no rarity effect.
        _shaderParameters[CardMaterialRules.ArtNormalMapParameter] =
            effective.HasMap && _normalMap != null ? _normalMap : default(Variant);

        WriteArtEffectsToActiveMaterial();
    }

    // The bevel map is baked off the main thread, so the effects can change after the material is applied.
    private void WriteArtEffectsToActiveMaterial()
    {
        if (_activeMaterial == null) return;

        foreach (var name in CardMaterialRules.ArtEffectParameters)
            _activeMaterial.SetShaderParameter(name, _shaderParameters[name]);
    }

    public ShaderMaterial? ApplyMaterial(MeshInstance3D target)
    {
        if (CardMaterialTemplate == null) return null;

        if (CardMaterialTemplate.Duplicate() is not ShaderMaterial material) return null;

        foreach (var param in _shaderParameters) material.SetShaderParameter(param.Key, param.Value);

        target.MaterialOverride = material;
        _activeMaterial = material;
        return material;
    }

    private static ImageTexture CreateEmptyLayer()
    {
        var image = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        image.Fill(Colors.Transparent);
        return ImageTexture.CreateFromImage(image);
    }
}
