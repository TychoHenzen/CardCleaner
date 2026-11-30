using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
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
    private LegacySaveImporter? _importer;

    // Godot instantiates scenes through this constructor, and the DI scan does not build Godot objects.
    public GameSaveService()
    {
    }

    internal GameSaveService(ISlotFileSystem files, IActiveSaveSlot activeSlot)
    {
        _files = files;
        _activeSlot = activeSlot;
        _store = new SlotStore(files);
        _importer = new LegacySaveImporter(_store, files, activeSlot);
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

        // Bring a pre-slot game_save.json across before the first load reads the active slot.
        _importer?.TryImport();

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
        services.Get<LegacySaveImporter>(importer => _importer ??= importer);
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
        var cardData = SavedCards.Capture(GetTree());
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

    // One read step and one restore step per saved part, as docs/PERSISTENCE.md describes.
    public void Load(NodeSave save)
    {
        ILog.Print("GameSaveService Load() called");

        // Every container, deck, pile and hand record is checked before the first node is freed, so a malformed
        // record leaves the scene as it was.
        var containers = ReadContainers(save);
        var bundles = ReadBundles(save);
        var hand = ReadHand(save);

        ScheduleHandRestore(hand);
        RestoreContainers(containers);
        RestoreBundles(bundles);
        ReplaceCards(save);
    }

    private static List<SavedContainers.Saved>? ReadContainers(NodeSave save) =>
        save.TryGetProperty<List<object>>("containers", out var raw)
            ? SavedContainers.Parse(raw ?? new List<object>())
            : null;

    private static List<SavedBundles.Saved>? ReadBundles(NodeSave save) =>
        save.TryGetProperty<List<object>>("bundles", out var raw)
            ? SavedBundles.Parse(raw ?? new List<object>())
            : null;

    private static SavedHand.Saved? ReadHand(NodeSave save) =>
        save.TryGetProperty<object>("hand", out var raw) && raw != null ? SavedHand.Parse(raw) : null;

    // Deferred like the cards below: the hand first lets go of what it holds now, then takes the saved items.
    private void ScheduleHandRestore(SavedHand.Saved? hand)
    {
        if (hand == null)
            return;

        _pendingHand = hand;
        CallDeferred(MethodName.RestoreHand);
    }

    private void RestoreHand()
    {
        var hand = _pendingHand;
        _pendingHand = null;
        if (hand == null || WorldFor("the hand") is not { } world)
            return;

        SavedHand.Restore(GetTree(), hand, world, _cardSpawningService);
    }

    private void RestoreContainers(List<SavedContainers.Saved>? containers)
    {
        if (containers != null && WorldFor("containers") is { } world)
            SavedContainers.Restore(GetTree(), containers, world);
    }

    private void RestoreBundles(List<SavedBundles.Saved>? bundles)
    {
        if (bundles != null && WorldFor("decks and piles") is { } world)
            SavedBundles.Restore(GetTree(), bundles, world);
    }

    // The cards are replaced in two steps: the scene's own are freed now, so a slot gives up its seat, and the saved
    // ones respawn deferred, like the hand.
    private void ReplaceCards(NodeSave save)
    {
        if (!save.TryGetProperty<List<object>>("cards", out var raw))
        {
            ILog.Print("No 'cards' property found in save data");
            return;
        }

        if (_cardSpawningService == null)
        {
            ILog.Print("CardSpawningService not available");
            return;
        }

        ILog.Print($"Found {raw?.Count ?? 0} cards in save data");
        SavedCards.Clear(GetTree());
        _pendingCardData = raw;
        CallDeferred(MethodName.RecreateCards);
    }

    private void RecreateCards()
    {
        ILog.Print("RecreateCards() called");
        var raw = _pendingCardData;
        _pendingCardData = null;
        if (raw == null || _cardSpawningService == null)
        {
            ILog.Print("No pending card data or no CardSpawningService");
            return;
        }

        if (WorldFor("cards") is { } world)
            SavedCards.Respawn(new SavedCardRespawner(GetTree(), _cardSpawningService, world), raw);
    }

    // The scene the saved nodes go back under. Logs what could not be restored when it is not a Node3D.
    private Node3D? WorldFor(string restoring)
    {
        if (GetTree().CurrentScene is Node3D world)
            return world;

        ILog.Error($"CurrentScene is not a Node3D, cannot restore {restoring}");
        return null;
    }

    // The autosave timer's Timeout handler; the bool result is for ManualSave only.
    public void SaveGame() => TrySave();

    private bool TrySave()
    {
        if (_store == null || _activeSlot == null)
            return false;

        try
        {
            var slot = _activeSlot.Current;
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

        var result = _store.Load(_activeSlot.Current);
        if (result.IsMissing)
        {
            ILog.Print("No save file found - starting fresh");
            return;
        }

        // A refused file is logged by the store and left in place; nothing is loaded from it.
        if (!result.IsLoaded)
            return;

        try
        {
            var root = GetTree().CurrentScene;
            SaveSystem.LoadTreeFromJson(LegacyShelfSaveMigration.Migrate(result.Envelope!.Payload, root), root);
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
