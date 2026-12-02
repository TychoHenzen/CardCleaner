using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using Godot;
using Saveable;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

// Names ISaveable (the save file's owner) and ISaveGameCommand (the pause menu's Save button).
[Service(typeof(ISaveable), typeof(ISaveGameCommand))]
public partial class GameSaveService : Node, ISaveable, ISaveGameCommand, IDependent
{
    // Default values for exported properties
    private const float DefaultAutoSaveInterval = 10.0f;
    private const bool DefaultAutoLoadOnStart = true;

    [Export] public float AutoSaveInterval { get; set; } = DefaultAutoSaveInterval; // Save every 10 seconds
    [Export] public bool AutoLoadOnStart { get; set; } = DefaultAutoLoadOnStart;

    public override bool _PropertyCanRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(AutoSaveInterval) => true,
            nameof(AutoLoadOnStart) => true,
            _ => base._PropertyCanRevert(property)
        };
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(AutoSaveInterval) => DefaultAutoSaveInterval,
            nameof(AutoLoadOnStart) => DefaultAutoLoadOnStart,
            _ => base._PropertyGetRevert(property)
        };
    }

    private Timer? _autoSaveTimer;
    private ICardSpawningService? _cardSpawningService;
    private List<object>? _pendingCardData;
    private SavedHand.Saved? _pendingHand;
    private IServiceResolver? _services;

    // The slot files this service reads and writes. Production resolves them in _Ready; tests pass them to the
    // internal constructor, which keeps every save inside their in-memory file system.
    private ISlotFileSystem? _files;
    private IActiveSaveSlot? _activeSlot;
    private SlotStore? _store;

    // The key of a slot whose save did not load: it was refused, or the load threw. That slot is not written, so the
    // fresh or partly loaded scene never replaces its file.
    private string? _unloadedSlot;

    // Godot instantiates scenes through this constructor, and the DI scan does not build Godot objects.
    public GameSaveService()
    {
    }

    internal GameSaveService(ISlotFileSystem files, IActiveSaveSlot activeSlot)
    {
        _files = files;
        _activeSlot = activeSlot;
        _store = new SlotStore(files);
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
    // the ??= below leaves the seam collaborators of a test untouched. A pending callback only fills a null field.
    private void ResolveServices(IServiceResolver services)
    {
        services.Get<ICardSpawningService>(service => _cardSpawningService = service);
        services.Get<IActiveSaveSlot>(slot => _activeSlot ??= slot);
        services.Get<ISlotFileSystem>(files => _files ??= files);
        services.Get<SlotStore>(store => _store ??= store);
    }

    private void SetupAutoSave()
    {
        // Ensure AutoSaveInterval is valid (Godot Timer requires WaitTime > 0)
        if (AutoSaveInterval <= 0)
        {
            AutoSaveInterval = 10.0f;
            ILog.Print($"AutoSaveInterval was <= 0, reset to default: {AutoSaveInterval}s");
        }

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
        var cardData = CaptureCards();
        save.SetOrAddProperty("cards", cardData);
        ILog.Print($"Saved {cardData.Count} cards to persistence data");

        var containers = SavedContainers.Capture(GetTree());
        save.SetOrAddProperty("containers", containers);
        ILog.Print($"Saved {containers.Count} containers to persistence data");

        var bundles = SavedBundles.Capture(GetTree());
        save.SetOrAddProperty("bundles", bundles);
        ILog.Print($"Saved {bundles.Count} decks and piles to persistence data");

        if (SavedHand.HandIn(GetTree()) is { } hand)
        {
            save.SetOrAddProperty("hand", SavedHand.Capture(hand));
            ILog.Print($"Saved {hand.Count} items in hand to persistence data");
        }
    }

    // A held card is saved with the hand, in hand order, so the card list leaves it out.
    private List<Dictionary<string, object?>> CaptureCards()
    {
        return GetTree().GetNodesInGroup("Cards").OfType<CardController>()
            .Where(card => card.GetParent() is not Camera3D)
            .Select(card => new Dictionary<string, object?>
            {
                ["signature_elements"] = card.HasSignature ? card.Signature.Elements : null,
                ["look_seed"] = card.LookSeed,
                ["price"] = card.ShopPrice,
                ["position"] = card.GlobalPosition,
                ["rotation"] = card.GlobalRotation,
                ["parentPath"] = card.GetParent()?.GetPath().ToString() ?? ""
            })
            .ToList();
    }

    // One read step per saved part, then one restore step each, as docs/PERSISTENCE.md describes.
    public void Load(NodeSave save)
    {
        ILog.Print("GameSaveService Load() called");

        // Every container, deck, pile and hand record is checked before the first node is freed, so a malformed
        // record leaves the scene as it was.
        var containers = ReadList(save, "containers", SavedContainers.Parse);
        var bundles = ReadList(save, "bundles", SavedBundles.Parse);
        var hand = save.TryGetProperty<object>("hand", out var handDataRaw) && handDataRaw != null
            ? SavedHand.Parse(handDataRaw)
            : null;

        // Deferred like the cards below: the hand first lets go of what it holds now, then takes the saved items.
        if (hand != null)
        {
            _pendingHand = hand;
            CallDeferred(MethodName.RestoreHand);
        }

        RestoreUnderWorld(containers, "containers", SavedContainers.Restore);
        RestoreUnderWorld(bundles, "decks and piles", SavedBundles.Restore);

        ReplaceCards(save);
    }

    // A list part's records: null when the save lacks the key, and an empty list when the key holds null.
    private static List<T>? ReadList<T>(NodeSave save, string key, Func<List<object>, List<T>> parse) =>
        save.TryGetProperty<List<object>>(key, out var raw) ? parse(raw ?? new List<object>()) : null;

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
        if (!save.TryGetProperty<List<object>>("cards", out var cardDataRaw))
        {
            ILog.Print("No 'cards' property found in save data");
            return;
        }
        
        if (_cardSpawningService == null)
        {
            ILog.Print("CardSpawningService not available");
            return;
        }
        
        ILog.Print($"Found {cardDataRaw?.Count ?? 0} cards in save data");
        
        var existingCards = GetTree().GetNodesInGroup("Cards").OfType<CardController>().ToList();
        ILog.Print($"Clearing {existingCards.Count} existing cards");
        foreach (var card in existingCards)
        {
            // RemoveChild leaves the tree at once, so a slot holding the card frees its seat now, before the saved
            // cards respawn into it, not when Godot frees the card.
            card.GetParent()?.RemoveChild(card);
            card.QueueFree();
        }
        
        _pendingCardData = cardDataRaw;
        CallDeferred(MethodName.RecreateCards);
    }
    
    private void RecreateCards()
    {
        ILog.Print("RecreateCards() called");

        if (_cardSpawningService == null)
        {
            ILog.Print("CardSpawningService is null");
            return;
        }

        if (_pendingCardData == null)
        {
            ILog.Print("PendingCardData is null");
            return;
        }

        ILog.Print($"Processing {_pendingCardData.Count} card entries");

        var worldNode = GetTree().CurrentScene as Node3D;
        if (worldNode == null)
        {
            ILog.Error("CurrentScene is not a Node3D, cannot recreate cards");
            return;
        }

        var respawner = new SavedCardRespawner(GetTree(), _cardSpawningService, worldNode);

        var recreatedCount = 0;
        foreach (var cardDataObj in _pendingCardData)
        {
            if (TryRecreateCard(respawner, cardDataObj))
                recreatedCount++;
        }

        // Clear the pending data
        _pendingCardData = null;
        ILog.Print($"Recreated {recreatedCount} cards from save data");
    }

    private void RestoreHand()
    {
        var hand = _pendingHand;
        _pendingHand = null;
        if (hand == null)
            return;

        if (GetTree().CurrentScene is not Node3D world)
        {
            ILog.Error("CurrentScene is not a Node3D, cannot restore the hand");
            return;
        }

        SavedHand.Restore(GetTree(), hand, world, _cardSpawningService);
    }

    private static bool TryRecreateCard(SavedCardRespawner respawner, object cardDataObj)
    {
        try
        {
            var saved = SavedCardReader.Read(cardDataObj);
            if (saved == null)
                return false;

            respawner.Respawn(saved);
            return true;
        }
        catch (Exception ex)
        {
            ILog.Error($"Failed to recreate card: {ex.Message}");
            return false;
        }
    }

    // The autosave timer's Timeout handler; the bool result is for ManualSave only.
    public void SaveGame() => TrySave();

    private bool TrySave()
    {
        if (_store == null || _activeSlot == null)
            return false;

        var slot = _activeSlot.Current;
        if (slot.Key == _unloadedSlot)
        {
            ILog.Warning($"Slot {slot.Value} was not saved, because its save did not load");
            return false;
        }

        try
        {
            var payload = SaveSystem.SerializeTree(GetTree().CurrentScene);
            if (!_store.Save(slot, payload, DateTime.UtcNow))
                return false;

            ILog.Print($"Game auto-saved to slot {slot.Value}");
            return true;
        }
        catch (System.Exception ex)
        {
            ILog.Error($"Failed to save game: {ex.Message}");
            return false;
        }
    }

    public void LoadGame()
    {
        if (_store == null || _activeSlot == null)
            return;

        // Marked before the file is read, and cleared only when there is no file or the whole load went through.
        var slot = _activeSlot.Current;
        _unloadedSlot = slot.Key;
        var result = _store.Load(slot);
        if (result.IsMissing)
        {
            _unloadedSlot = null;
            ILog.Print("No save file found - starting fresh");
            return;
        }

        // A refused file is logged by the store and left in place; nothing is loaded from it.
        if (!result.IsLoaded)
            return;

        try
        {
            SaveSystem.LoadTreeFromJson(result.Envelope!.Payload, GetTree().CurrentScene);
            _unloadedSlot = null;
            ILog.Print("📁 Game loaded from save file");
        }
        catch (System.Exception ex)
        {
            ILog.Error($"Failed to load game: {ex.Message}");
        }
    }

    public bool HasSaveFile()
    {
        return _files != null && _activeSlot != null && _files.Exists(SaveSlotLayout.FileFor(_activeSlot.Current));
    }
    
    public bool ManualSave()
    {
        var saved = TrySave();
        if (saved)
            ILog.Print("Manual save completed");
        return saved;
    }
    
    public override void _ExitTree()
    {
        // Final save when exiting; without a store there is no slot to write to
        if (_store == null)
            return;

        if (HasSaveFile() || GetTree().CurrentScene.GetChildCount() > 0)
        {
            SaveGame();
            ILog.Print("🏁 Final save on exit");
        }
    }
}
