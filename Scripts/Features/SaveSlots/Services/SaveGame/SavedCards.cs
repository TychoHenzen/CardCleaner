using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The record a slot keeps of one card lying in the scene; <see cref="SavedCardReader" /> reads it back.
/// </summary>
internal static class SavedCards
{
    /// <summary>The record for a card with the given facts; its signature is null when the card has none.</summary>
    internal static Dictionary<string, object?> RecordOf(float[]? signatureElements, int? lookSeed, int? price,
        Vector3 position, Vector3 rotation, string? parentPath) => new()
    {
        ["signature_elements"] = signatureElements,
        ["look_seed"] = lookSeed,
        ["price"] = price,
        ["position"] = position,
        ["rotation"] = rotation,
        ["parentPath"] = parentPath ?? ""
    };
}
