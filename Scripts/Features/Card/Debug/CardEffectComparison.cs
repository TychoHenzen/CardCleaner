using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Models;
using Godot;
using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Card.Debug;

/// <summary>
///     Lays out one real card for every rarity (columns, common on the left) and intensity tier (rows, dormant at the
///     top), each with a label below it, and frames them in the window whatever its size, so the art-region effects
///     can be compared side by side. The cards come from the normal spawning service, so they take the same path as
///     cards in the shop. Run <c>Scenes/Debug/CardEffectComparison.tscn</c> with F6; it is not the main scene.
///     <para>
///         To watch the cost of the effects, key 2 adds 10 cards and key 3 adds 100 (rows below the grid, cycling
///         through every cell), key 0 removes them, and key E switches every card's effects off and on through
///         <c>CardShaderRenderer.ArtEffectsEnabled</c>. The readout shows the frame time and the GPU time of the view.
///     </para>
/// </summary>
public partial class CardEffectComparison : Node3D, IDependent
{
    private const float LabelPixelSize = 0.001f;
    private const int LabelFontSize = 44;

    private ICardSpawningService? _spawner;
    private IServiceResolver? _services;
    private int _batchCount;
    private ReadoutWindow _readout;

    [Export] public Node3D CardParent { get; set; } = null!;
    [Export] public Node3D LabelParent { get; set; } = null!;
    [Export] public Node3D BatchParent { get; set; } = null!;
    [Export] public Camera3D Camera { get; set; } = null!;
    [Export] public Label? Readout { get; set; }

    public bool EffectsEnabled { get; private set; } = true;

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        GetViewport().SizeChanged += FitCamera;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        FitCamera();
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<ICardSpawningService>(SpawnGrid);
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= FitCamera;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;

        switch (CardEffectComparisonSheet.KeyAction(key.Keycode))
        {
            case ComparisonKeyAction.AddTen: SpawnBatch(10); break;
            case ComparisonKeyAction.AddHundred: SpawnBatch(100); break;
            case ComparisonKeyAction.ClearBatch: ClearBatch(); break;
            case ComparisonKeyAction.ToggleEffects: SetEffectsEnabled(!EffectsEnabled); break;
            default: return;
        }

        GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        if (Readout == null) return;

        _readout = _readout.Add(delta);
        if (!_readout.IsDue) return;

        var gpuMs = RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid());
        Readout.Text = CardEffectComparisonSheet.Readout(CardParent.GetChildCount() + _batchCount, EffectsEnabled,
            _readout.FrameMs, gpuMs);
        _readout = default;
    }

    /// <summary>Adds <paramref name="count" /> frozen cards in rows below the grid, with their effects on.</summary>
    public void SpawnBatch(int count)
    {
        if (_spawner == null) return;

        SetEffectsEnabled(true);
        for (var i = 0; i < count; i++, _batchCount++)
            SpawnFrozen(CardEffectComparisonLayout.BatchSignature(_batchCount),
                CardEffectComparisonLayout.BatchCenter(_batchCount), BatchParent,
                CardEffectComparisonSheet.BatchName(_batchCount));
        FitCamera();
    }

    public void ClearBatch()
    {
        foreach (var card in BatchParent.GetChildren())
            card.QueueFree();
        _batchCount = 0;
        FitCamera();
    }

    /// <summary>Switches the art effects of every card off, or back on, through each card's renderer.</summary>
    public void SetEffectsEnabled(bool enabled)
    {
        if (enabled == EffectsEnabled) return;

        EffectsEnabled = enabled;
        foreach (var renderer in CardRenderers())
            renderer.ArtEffectsEnabled = enabled;
    }

    private IEnumerable<CardShaderRenderer> CardRenderers()
    {
        return CardParent.GetChildren().Concat(BatchParent.GetChildren())
            .Where(card => !card.IsQueuedForDeletion())
            .SelectMany(card => card.GetChildren().OfType<CardFace>())
            .Select(face => face.Renderer);
    }

    private void FitCamera()
    {
        var pose = CardEffectComparisonLayout.CameraPose(GetViewport().GetVisibleRect().Size, Camera.Fov,
            _batchCount);
        if (pose is { } camera) Camera.Transform = camera;
    }

    private void SpawnGrid(ICardSpawningService spawner)
    {
        _spawner = spawner;
        foreach (var (rarity, tier) in CardEffectComparisonGrid.Cells)
        {
            var center = CardEffectComparisonLayout.CellCenter(rarity, tier);
            SpawnFrozen(CardEffectComparisonGrid.SignatureFor(rarity, tier), center, CardParent,
                CardEffectComparisonSheet.CellName(rarity, tier));
            AddLabel(rarity, tier, center);
        }
    }

    private void SpawnFrozen(CardSignature signature, Vector2 center, Node3D parent, string name)
    {
        var place = GlobalTransform * CardEffectComparisonLayout.CardPose(center);
        var card = _spawner!.SpawnCard(signature, place, parent);
        if (card == null) return;

        card.Name = name;
        if (card is not RigidBody3D body) return;

        // Hold the card where it is laid out instead of letting it fall.
        body.FreezeMode = RigidBody3D.FreezeModeEnum.Static;
        body.Freeze = true;
    }

    private void AddLabel(CardRarity rarity, IntensityTier tier, Vector2 center)
    {
        var label = new Label3D
        {
            Name = CardEffectComparisonSheet.CellName(rarity, tier),
            Text = CardEffectComparisonSheet.LabelText(rarity, tier),
            FontSize = LabelFontSize,
            PixelSize = LabelPixelSize,
            Shaded = false,
            NoDepthTest = true,
            VerticalAlignment = VerticalAlignment.Top,
            Position = CardEffectComparisonLayout.LabelAnchor(center)
        };
        LabelParent.AddChild(label);
    }
}
