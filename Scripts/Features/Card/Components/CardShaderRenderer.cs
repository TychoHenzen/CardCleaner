using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using Godot;
using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Card.Components;

public partial class CardShaderRenderer : Node, ICardComponent
{
    private bool _baked;

    private Node _cardRoot = null!;

    private Vector3[] _gemEmissionColors = new Vector3[8];
    private float[] _gemEmissionStrengths = new float[8];

    private ICardMaterialComponent? _materialManager;

    // --- Text fields (front only) ---
    [Export] public Label3D NameLabel { get; set; } = null!;
    [Export] public Label3D FlavorLabel { get; set; } = null!;


    public void Setup(Node cardRoot)
    {
        _cardRoot = cardRoot;
        _materialManager = _cardRoot.GetNode<CardMaterialManager>(CardRendererRules.MaterialManagerNode);
    }


    public void Bake(CardTemplate template)
    {
        if (!CardRendererRules.ShouldBake(_baked)) return;
        CallDeferred(MethodName.DeferredBake, template);
        _baked = true;
    }

    private void DeferredBake(CardTemplate template)
    {
        var box = GetParent().GetNodeOrNull<MeshInstance3D>(CardRendererRules.BoxNode);
        if (!CardRendererRules.CanApplyBake(box != null, _materialManager != null))
        {
            CallDeferred(MethodName.DeferredBake, template);
            return;
        }

        var layers = template.GatherAllLayers();
        _materialManager!.SetLayerTextures(layers);
        var material = _materialManager.ApplyMaterial(box!);

        if (material == null) return;
        var blacklightController = _cardRoot.GetNodeOrNull<BlacklightController>(CardRendererRules.BlacklightNode);
        blacklightController?.UpdateBlacklightEffect(material);
    }

    public virtual void SetGemEmission(int index, Color color, float strength)
    {
        if (_materialManager == null)
        {
            CallDeferred(MethodName.SetGemEmission, index, color, strength);
            return;
        }

        _materialManager.SetGemEmission(index, color, strength);
    }

    public virtual int SetArtEffects(RarityEffect rarity, ConditionEffect condition, float seed, Texture2D? normalMap)
    {
        if (_materialManager == null)
        {
            ILog.Error("Card renderer has no material manager; the art effects were not applied.");
            return CardRendererRules.NoRequest;
        }

        return _materialManager.SetArtEffects(rarity, condition, seed, normalMap);
    }

    public virtual void SetArtNormalMap(int request, RarityEffect rarity, Texture2D normalMap)
    {
        _materialManager?.SetArtNormalMap(request, rarity, normalMap);
    }

    public bool ArtEffectsEnabled
    {
        get => CardRendererRules.ArtEffectsEnabled(_materialManager?.ArtEffectsEnabled);
        set
        {
            if (_materialManager == null)
            {
                ILog.Error("Card renderer has no material manager; the art effects were not switched.");
                return;
            }

            _materialManager.ArtEffectsEnabled = value;
        }
    }
}
