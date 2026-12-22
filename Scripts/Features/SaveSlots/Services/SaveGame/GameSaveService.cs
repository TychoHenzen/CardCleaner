using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using Godot;
using Saveable;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

// Names ISaveable (the save file's owner) and ISaveGameCommand (the pause menu's Save button).
[Service(typeof(ISaveable), typeof(ISaveGameCommand))]
public partial class GameSaveService : Node, ISaveable, ISaveGameCommand, IDependent
{
    [Export] public float AutoSaveInterval { get; set; } = SaveServiceDefaults.AutoSaveInterval;
    [Export] public bool AutoLoadOnStart { get; set; } = SaveServiceDefaults.AutoLoadOnStart;

    public override bool _PropertyCanRevert(StringName property) =>
        SaveServiceDefaults.For(property.ToString()) != null || base._PropertyCanRevert(property);

    public override Variant _PropertyGetRevert(StringName property) =>
        SaveServiceDefaults.For(property.ToString()) switch
        {
            float value => value,
            bool value => value,
            _ => base._PropertyGetRevert(property)
        };

    private Timer? _autoSaveTimer;
    private ICardSpawningService? _cardSpawningService;
    private IServiceResolver? _services;

    // What a load has read and not yet put back; the cards and the hand come back deferred.
    private readonly IPendingRestore _pending = PendingRestores.Create();

    // The slot files this service reads and writes. Production resolves them in _Ready; tests pass them to the
    // internal constructor, which keeps every save inside their in-memory file system.
    private readonly SlotSession _session = new();

    // Godot instantiates scenes through this constructor, and the DI scan does not build Godot objects.
    public GameSaveService()
    {
    }

    internal GameSaveService(ISlotFileSystem files, IActiveSaveSlot activeSlot)
    {
        _session.ProvideSlot(activeSlot);
        _session.ProvideStore(new SlotStore(files));
    }

    // ISaveable implementation for managing dynamic cards
    public StringName UniqueID => "game_save_service";

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        ResolveServices(_services);

        SetupAutoSave();

        if (AutoLoadOnStart)
        {
            // Defer loading to ensure scene is fully ready
            CallDeferred(MethodName.LoadGame);
        }
    }

    // ASSUMPTION: these services are registered before this node readies, so each callback runs synchronously and
    // the session keeps the seam collaborators of a test untouched. A pending callback only fills a missing one.
    private void ResolveServices(IServiceResolver services)
    {
        services.Get<ICardSpawningService>(service => _cardSpawningService = service);
        services.Get<IActiveSaveSlot>(_session.ProvideSlot);
        services.Get<SlotStore>(_session.ProvideStore);
    }

    private void SetupAutoSave()
    {
        // The Godot Timer requires a WaitTime above zero.
        AutoSaveInterval = SaveServiceDefaults.Interval(AutoSaveInterval);

        _autoSaveTimer = new Timer();
        AddChild(_autoSaveTimer);
        _autoSaveTimer.WaitTime = AutoSaveInterval;
        _autoSaveTimer.Timeout += SaveGame;
        _autoSaveTimer.Start();

        ILog.Print($"Auto-save enabled: every {AutoSaveInterval} seconds");
    }

    public void Save(NodeSave save)
    {
        SavedContainers.FinishOpenings(GetTree());
        SaveParts.PutCards(save, CaptureCards());
        SaveParts.PutContainers(save, SavedContainers.Capture(GetTree()));
        SaveParts.PutBundles(save, SavedBundles.Capture(GetTree()));

        if (SavedHand.HandIn(GetTree()) is { } hand)
            SaveParts.PutHand(save, SavedHand.Capture(hand), hand.Count);
    }

    // A held card is saved with the hand, in hand order, so the card list leaves it out.
    private List<Dictionary<string, object?>> CaptureCards()
    {
        return GetTree().GetNodesInGroup("Cards").OfType<CardController>()
            .Where(card => SaveSelection.SavesWithCards(card.GetParent() is Camera3D))
            .Select(card => SavedCards.RecordOf(card.HasSignature ? card.Signature.Elements : null, card.LookSeed,
                card.ShopPrice, card.GlobalPosition, card.GlobalRotation, card.GetParent()?.GetPath().ToString()))
            .ToList();
    }

    // One read step per saved part, then one restore step each, as docs/PERSISTENCE.md describes.
    public void Load(NodeSave save)
    {
        ILog.Print("GameSaveService Load() called");

        // Every container, deck, pile and hand record is checked before the first node is freed, so a malformed
        // record leaves the scene as it was.
        var read = SaveParts.ReadAll(save);

        // Deferred like the cards below: the hand first lets go of what it holds now, then takes the saved items.
        if (read.Hand != null)
        {
            _pending.ExpectHand(read.Hand);
            CallDeferred(MethodName.RestoreHand);
        }

        RestoreUnderWorld(read.Containers, "containers", SavedContainers.Restore);
        RestoreUnderWorld(read.Bundles, "decks and piles", SavedBundles.Restore);

        ReplaceCards(save);
    }

    // Restores one part under the current scene; logs the part and restores nothing when it is not a Node3D.
    private void RestoreUnderWorld<T>(T? saved, string part, Action<SceneTree, T, Node3D> restore) where T : class
    {
        if (saved == null)
            return;

        if (GetTree().CurrentScene is not Node3D world)
        {
            ILog.Error($"CurrentScene is not a Node3D, cannot restore {part}");
            return;
        }

        restore(GetTree(), saved, world);
    }

    // The scene's cards are freed now, so a slot gives up its seat before the saved ones respawn into it, deferred
    // after the hand (RecreateCards).
    private void ReplaceCards(NodeSave save)
    {
        if (!_pending.ExpectCards(save, _cardSpawningService != null))
            return;

        var existingCards = GetTree().GetNodesInGroup("Cards").OfType<CardController>().ToList();
        ILog.Print($"Clearing {existingCards.Count} existing cards");
        foreach (var card in existingCards)
        {
            // RemoveChild leaves the tree at once, so a slot holding the card frees its seat now, before the saved
            // cards respawn into it, not when Godot frees the card.
            card.GetParent()?.RemoveChild(card);
            card.QueueFree();
        }

        CallDeferred(MethodName.RecreateCards);
    }

    private void RecreateCards()
    {
        if (!_pending.CanRecreate(_cardSpawningService != null))
            return;

        if (GetTree().CurrentScene is not Node3D worldNode)
        {
            ILog.Error("CurrentScene is not a Node3D, cannot recreate cards");
            return;
        }

        var respawner = new Respawner(GetTree(), _cardSpawningService!, worldNode);
        _pending.RecreateCards(respawner.Respawn);
    }

    private void RestoreHand()
    {
        if (_pending.TakeHand() is not { } hand)
            return;

        if (GetTree().CurrentScene is not Node3D world)
        {
            ILog.Error("CurrentScene is not a Node3D, cannot restore the hand");
            return;
        }

        SavedHand.Restore(GetTree(), hand, world, _cardSpawningService);
    }

    // The autosave timer's Timeout handler; the bool result is for ManualSave only.
    public void SaveGame() => _session.Save(Payload);

    public void LoadGame() => _session.Load(payload =>
        SaveSystem.LoadTreeFromJson(payload, GetTree().CurrentScene ?? throw new NoSceneToLoadException()));

    public bool ManualSave() => _session.SaveManually(Payload);

    private string Payload() => SaveSystem.SerializeTree(GetTree().CurrentScene);

    // The final save. Closing the window sends this to every node while the whole scene is still in the tree. Leaving
    // the tree saves nothing: Godot takes a scene's later children out first, and a save made then lost the loose
    // items a load had put under the scene root (#550). Quit to menu saves before it changes the scene.
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
            SaveGame();
    }
}
