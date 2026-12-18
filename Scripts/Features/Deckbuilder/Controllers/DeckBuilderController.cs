using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>
/// Updated DeckBuilder Controller that spawns 3D world screens. The cabinet's decisions are its model
/// (<see cref="ICabinet"/>); the controller passes it what the slots and screens hold and applies its answers.
/// </summary>
public partial class DeckBuilderController : Node, IDependent
{
    private static readonly Vector3 DefaultScreenSpawnPosition = Vector3.Zero;
    private const MapGenerationType DefaultMapType = MapGenerationType.RegularGrid;

    private IGameSessionService? _gameSession;
    private IMapPipeline? _pipeline;
    private IServiceResolver? _services;
    private readonly ICabinet _cabinet = Cabinets.Create();

    [Export] public DeckSlot AbilityDeckSlot { get; set; } = null!;
    [Export] public DeckSlot MapCardSlot { get; set; } = null!;
    [Export] public InteractableButton ActivateButton { get; set; } = null!;
    [Export] public InteractableButton? MapKindButton { get; set; }
    [Export] public PackedScene BattleScreenScene { get; set; } = null!;
    [Export] public SimpleWorldMapScreen WorldTileMapScreenScene { get; set; } = null!;
    [Export] public IrregularWorldMapScreen IrregularMapScreen { get; set; } = null!;
    [Export] public MapGenerationType MapType { get; set; } = DefaultMapType;
    [Export] public Vector3 ScreenSpawnPosition { get; set; } = DefaultScreenSpawnPosition;

    public void Inject(IServiceResolver services) => _services = services;

    public override bool _PropertyCanRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(ScreenSpawnPosition) => true,
            nameof(MapType) => true,
            _ => base._PropertyCanRevert(property)
        };
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(ScreenSpawnPosition) => Variant.From(DefaultScreenSpawnPosition),
            nameof(MapType) => (int)DefaultMapType,
            _ => base._PropertyGetRevert(property)
        };
    }

    public override void _Ready()
    {
        // MapCardSlot accepts up to 5 cards for multi-card map generation
        MapCardSlot.Capacity = 5;

        // Listen for when cards are dropped into slots (for UI feedback only)
        AbilityDeckSlot.CardsChanged += OnSlotsUpdated;
        MapCardSlot.CardsChanged += OnSlotsUpdated;

        ActivateButton.ButtonPressed += OnButtonPressed;
        if (MapKindButton != null)
            MapKindButton.ButtonPressed += OnMapKindButtonPressed;

        ResolveServices();

        // Show the picked kind, and initially disable the button
        ShowPickedKind();
        UpdateButtonState();
    }

    // A separate method so the slot, button and screen setup in _Ready still runs when not injected.
    private void ResolveServices()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<IGameSessionService>(gameSession =>
        {
            _gameSession = gameSession;
            gameSession.StateChanged += OnSessionStateChanged;
        });

        // The pipeline holds each kind's generator, handed to the session when a session of that kind starts
        _services.Get<IMapPipeline>(pipeline => _pipeline = pipeline);
    }

    public override void _ExitTree()
    {
        if (_gameSession != null)
            _gameSession.StateChanged -= OnSessionStateChanged;
        if (MapKindButton != null)
            MapKindButton.ButtonPressed -= OnMapKindButtonPressed;
    }

    /// <summary>
    /// Called when the map kind toggle is pressed: switches between the grid and the irregular map while the
    /// cabinet is idle, and shows the picked kind's screen with the kind in its status text.
    /// </summary>
    private void OnMapKindButtonPressed()
    {
        if (_cabinet.PressMapKind(MapType) is not { } kind) return;

        MapType = kind;
        ShowPickedKind();
        UpdateBiomePreview();
    }

    /// <summary>
    /// Applies the cabinet's view of the picked kind: the screen it names shows and names the kind in its status,
    /// and the other hides. This is the only place that applies which map screen is visible.
    /// </summary>
    private void ShowPickedKind()
    {
        var view = _cabinet.ViewOf(MapType);
        if (WorldTileMapScreenScene != null) WorldTileMapScreenScene.Visible = view.Shown == CabinetScreen.Grid;
        if (IrregularMapScreen != null) IrregularMapScreen.Visible = view.Shown == CabinetScreen.Irregular;

        switch (view.Shown)
        {
            case CabinetScreen.Grid:
                WorldTileMapScreenScene?.ShowMapKind(view.KindText);
                break;
            case CabinetScreen.Irregular:
                IrregularMapScreen?.ShowMapKind(view.KindText);
                break;
        }
    }

    /// <summary>
    /// Called when the game session state changes; the cabinet decides whether it matters. A completed session
    /// waits for the reset press (map stays visible); one that falls back to waiting without completing leaves the
    /// cabinet idle again at once.
    /// </summary>
    private void OnSessionStateChanged(SessionState newState)
    {
        switch (_cabinet.SessionStateChanged(newState))
        {
            case CabinetReaction.AwaitMapReset:
                ActivateButton.SetEnabled(true);
                UpdateMapKindButtonState();
                break;
            case CabinetReaction.ReturnedToIdle:
                UpdateButtonState();
                break;
        }
    }

    /// <summary>Called when slots are updated - updates button state and biome preview</summary>
    private void OnSlotsUpdated()
    {
        UpdateButtonState();
        UpdateBiomePreview();
    }

    /// <summary>
    /// Updates the biome distribution preview based on current MapCardSlot cards, when the cabinet's view of the
    /// picked kind has one.
    /// </summary>
    private void UpdateBiomePreview()
    {
        if (!_cabinet.ViewOf(MapType).ShowsBiomePreview) return;

        var signatures = MapCardSlot.GetCardSignatures();
        WorldTileMapScreenScene.UpdateBiomePreview(signatures.ToArray());
    }

    /// <summary>Lights the button when the cabinet says both slots are populated</summary>
    private void UpdateButtonState()
    {
        ActivateButton.SetEnabled(_cabinet.CanActivate(AbilityDeckSlot.HasCards, MapCardSlot.HasCard));
        UpdateMapKindButtonState();
    }

    private void UpdateMapKindButtonState() => MapKindButton?.SetEnabled(_cabinet.CanToggleMapKind);

    /// <summary>
    /// Called when the activation button is pressed. The cabinet decides whether the press resets the finished
    /// session's view, starts a new session, or is refused.
    /// </summary>
    private void OnButtonPressed()
    {
        var press = _cabinet.PressActivate(MapType, AbilityDeckSlot.HasCards && MapCardSlot.HasCard,
            IrregularMapScreen != null, _pipeline != null);

        switch (press.Kind)
        {
            case CabinetPressKind.Reset:
                ResetFinishedSession(press.Screen);
                break;
            case CabinetPressKind.Start:
                StartSession(press);
                break;
        }
    }

    // Consumes the slotted cards and has the kind's screen start the session with the kind's generator.
    private void StartSession(CabinetPress press)
    {
        ShowPickedKind();

        var mapSeeds = MapCardSlot.ConsumeAllCardSignatures();
        var abilities = AbilityDeckSlot.ConsumeAllCardSignatures();

        switch (press.Screen)
        {
            case CabinetScreen.Grid:
                WorldTileMapScreenScene.Initialize(mapSeeds.ToArray(), abilities.ToArray(), _pipeline!.Grid);
                break;

            case CabinetScreen.Irregular:
                IrregularMapScreen.Initialize(mapSeeds.ToArray(), abilities.ToArray(), _pipeline!.Irregular);
                break;
        }

        AbilityDeckSlot.Clear();
        MapCardSlot.Clear();
        UpdateButtonState();

        ILog.Print($"{press.MapKind} map session started");
    }

    /// <summary>
    /// The reset press after a finished session: the finished screen is reset, and the picked kind's screen shows.
    /// </summary>
    private void ResetFinishedSession(CabinetScreen finishedScreen)
    {
        ResetScreen(finishedScreen);
        ShowPickedKind();

        // Update biome preview and button state based on current slot contents
        UpdateBiomePreview();
        UpdateButtonState();
    }

    /// <summary>Resets the screen of the session that just finished to its initial state.</summary>
    private void ResetScreen(CabinetScreen finishedScreen)
    {
        switch (finishedScreen)
        {
            case CabinetScreen.Grid:
                WorldTileMapScreenScene.ResetToInitialState();
                break;

            case CabinetScreen.Irregular:
                IrregularMapScreen?.Reset();
                break;
        }
    }
}
