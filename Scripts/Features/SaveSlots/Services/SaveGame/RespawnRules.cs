using CardCleaner.Scripts.Features.Card.Models;
using Godot;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The decisions of respawning one saved card, from plain facts: where it goes, with what signature and pose, and
///     whether it keeps no signature at all. <see cref="GameSaveService.Respawner" /> applies them to the nodes.
/// </summary>
internal static class RespawnRules
{
    /// <summary>What a saved parent path found in the scene.</summary>
    internal enum ParentLookup
    {
        /// <summary>No node, or a node that is not a 3D node.</summary>
        Missing,

        /// <summary>The player's camera.</summary>
        Camera,

        /// <summary>Any other 3D node.</summary>
        Node3D
    }

    /// <summary>Where a respawned card goes.</summary>
    internal enum SpawnParent
    {
        /// <summary>The scene's world node, loose.</summary>
        World,

        /// <summary>The node the saved parent path found.</summary>
        Found
    }

    /// <summary>Whether a saved card names a parent at all; without one the card lies loose in the world.</summary>
    internal static bool NamesParent(string parentPath) => !string.IsNullOrEmpty(parentPath);

    /// <summary>
    ///     The parent a card goes under. A card under the camera was held. The hand's record brings held cards back
    ///     now, so a card list entry under the camera comes from a save made before that record and loads loose in
    ///     the world, never as a card hanging in view that the hand does not hold.
    /// </summary>
    internal static SpawnParent ParentFor(string parentPath, ParentLookup found) =>
        NamesParent(parentPath) && found == ParentLookup.Node3D ? SpawnParent.Found : SpawnParent.World;

    /// <summary>The signature the spawner is given: a card saved with none gets a blank one, cleared after.</summary>
    internal static CardSignature SpawnSignature(SavedCardRecord saved) => saved.Signature ?? new CardSignature();

    /// <summary>Whether the spawned card must forget the blank signature the spawner gave it.</summary>
    internal static bool ClearsSignature(SavedCardRecord saved) => !saved.Signature.HasValue;

    /// <summary>The pose the card spawns at.</summary>
    internal static Transform3D SpawnTransform(SavedCardRecord saved) =>
        new(Basis.FromEuler(saved.Rotation), saved.Position);
}
