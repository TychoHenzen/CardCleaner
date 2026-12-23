using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using Godot;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

// The respawner is an engine class nested in the node, so the dependency gate folds its references into the node
// instead of rating a class of its own that nothing else in the save area holds on to.
public partial class GameSaveService
{
    /// <summary>
    /// Spawns saved cards back into the current scene and locks a card saved under a slot back into that slot.
    /// Cards the hand held come back through <see cref="SavedHand" />.
    /// </summary>
    internal sealed class Respawner
    {
        private readonly SceneTree _tree;
        private readonly ICardSpawningService _spawningService;
        private readonly Node3D _worldNode;

        internal Respawner(SceneTree tree, ICardSpawningService spawningService, Node3D worldNode)
        {
            _tree = tree;
            _spawningService = spawningService;
            _worldNode = worldNode;
        }

        internal void Respawn(SavedCardRecord saved)
        {
            var spawnParent = ResolveSpawnParent(saved.ParentPath);
            var cardInstance = _spawningService.SpawnCard(
                RespawnRules.SpawnSignature(saved),
                saved.LookSeed,
                RespawnRules.SpawnTransform(saved),
                spawnParent);

            if (cardInstance is not CardController controller)
                return;

            if (RespawnRules.ClearsSignature(saved))
                controller.ClearSignature();

            // Before the slot lock below, so the slot's price tag shows this price when it repaints.
            controller.ShopPrice = saved.Price;

            // ASSUMPTION: a card is a slot's child only while the slot holds it. ReleaseCard leaves a card under its
            // slot, but its only card caller (CarriedStock) takes the card out of the tree at once, and a pickup moves
            // it to the camera. So a card saved under a slot goes back into that slot, at the seat the scene has now:
            // a shelf whose seats moved since the save still gets its cards back.
            // Locked now, not by the slot's trigger: a seat can lie inside its shelf's solid collider, which pushes a
            // free card off the seat, and out of the trigger, on the first physics step (see
            // SavedContainers.Restore).
            if (spawnParent is DeckSlot slot)
                slot.TryLock(controller);
        }

        private Node3D ResolveSpawnParent(string parentPath)
        {
            var found = RespawnRules.NamesParent(parentPath) ? _tree.CurrentScene.GetNodeOrNull(parentPath) : null;
            var lookup = found switch
            {
                Camera3D => RespawnRules.ParentLookup.Camera,
                Node3D => RespawnRules.ParentLookup.Node3D,
                _ => RespawnRules.ParentLookup.Missing
            };
            var parent = RespawnRules.ParentFor(parentPath, lookup);
            return parent == RespawnRules.SpawnParent.Found ? (Node3D)found! : _worldNode;
        }
    }
}
