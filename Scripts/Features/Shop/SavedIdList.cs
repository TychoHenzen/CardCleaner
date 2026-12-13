using System;
using System.Collections.Generic;
using System.Text.Json;
using Saveable;

namespace CardCleaner.Scripts.Features.Shop;

/// <summary>
///     Reads a list of ids that a shop service saved as one JSON text (the owned lots, the hired roles). The save file
///     is user data, so an entry that is there but cannot be read fails the load, and the slot is not written over it.
/// </summary>
public static class SavedIdList
{
    /// <summary>
    ///     The ids saved under <paramref name="key" />, or null when the save has no such entry (an older save, which
    ///     loads as a fresh shop). Throws <see cref="FormatException" /> when the entry is there but is not a string
    ///     holding a JSON list of ids (damaged, null, or another kind of value), so the load fails instead of taking
    ///     it for a shop with nothing in it. The message names <paramref name="what" />, because the failed load logs
    ///     nothing but the message.
    /// </summary>
    public static List<string>? Read(NodeSave save, string key, string what)
    {
        if (!save.Properties.ContainsKey(key))
            return null;

        try
        {
            // A missing or null text is read as "", which the parser refuses, so it fails like any other damage.
            var json = save.GetProperty<string>(key);
            return JsonSerializer.Deserialize<List<string>>(json ?? string.Empty)
                ?? throw new FormatException($"{what} save is unreadable: the entry is the text null, not a list");
        }
        catch (Exception ex) when (ex is JsonException or Newtonsoft.Json.JsonException)
        {
            // The parser's words go into the message, because the failed load logs nothing but the message. No inner
            // exception, as in FurnitureSaveCodec: gdUnit's AssertThrown reports the inner one in place of this one.
            throw new FormatException($"{what} save is unreadable: {ex.Message}");
        }
    }
}
