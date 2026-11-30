using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using Godot;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>The cards part of a save: the scene's loose cards, and their respawn on a load.</summary>
internal static class SavedCards
{
    /// <summary>The record to write for each card of the scene that no camera holds.</summary>
    internal static List<Dictionary<string, object?>> Capture(SceneTree tree)
    {
        return tree.GetNodesInGroup("Cards").OfType<CardController>()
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

    /// <summary>Frees every card of the scene now, so a slot that held one has its seat free again.</summary>
    internal static void Clear(SceneTree tree)
    {
        var existingCards = tree.GetNodesInGroup("Cards").OfType<CardController>().ToList();
        ILog.Print($"Clearing {existingCards.Count} existing cards");
        foreach (var card in existingCards)
        {
            // RemoveChild leaves the tree at once, so a slot holding the card frees its seat now, before the saved
            // cards respawn into it, not when Godot frees the card.
            card.GetParent()?.RemoveChild(card);
            card.QueueFree();
        }
    }

    /// <summary>
    ///     Spawns every saved card entry through <paramref name="respawner" />. An entry that cannot be read or spawned
    ///     is logged and skipped.
    /// </summary>
    internal static void Respawn(SavedCardRespawner respawner, List<object> raw)
    {
        ILog.Print($"Processing {raw.Count} card entries");

        var recreatedCount = 0;
        foreach (var entry in raw)
        {
            if (TryRespawn(respawner, entry))
                recreatedCount++;
        }

        ILog.Print($"Recreated {recreatedCount} cards from save data");
    }

    private static bool TryRespawn(SavedCardRespawner respawner, object entry)
    {
        try
        {
            var saved = SavedCardReader.Read(entry);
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
}
