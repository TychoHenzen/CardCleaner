using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Saveable.Extensions;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>Turns the shop's furniture records into the JSON text a save slot holds, and back.</summary>
public static class FurnitureSaveCodec
{
    public static string Encode(IReadOnlyList<FurnitureRecord> records) => SaveExtension.SerializeObject(records);

    /// <summary>
    ///     The records in <paramref name="json" />. Throws <see cref="FormatException" /> when the text is not a JSON
    ///     list (null, empty or damaged), so a load fails instead of taking it for a shop without furniture. A record
    ///     inside the list that cannot be read (wrong type, no id, null) logs an error naming its index and is skipped,
    ///     so it never costs the other records.
    /// </summary>
    public static IReadOnlyList<FurnitureRecord> Decode(string? json)
    {
        var entries = ReadEntries(json);
        var serializer = JsonSerializer.Create(SaveExtension.Settings);
        var records = new List<FurnitureRecord>();
        for (var index = 0; index < entries.Count; index++)
        {
            if (TryRead(entries[index], serializer) is { } record)
            {
                records.Add(record);
                continue;
            }

            ILog.Error($"Furniture record {index} is unreadable; skipped");
        }

        return records;
    }

    private static JArray ReadEntries(string? json)
    {
        try
        {
            return JArray.Parse(json ?? "");
        }
        catch (JsonException ex)
        {
            // The parser's words go into the message, because the failed load logs nothing but the message.
            throw new FormatException($"Furniture save is unreadable: {ex.Message}");
        }
    }

    private static FurnitureRecord? TryRead(JToken entry, JsonSerializer serializer)
    {
        try
        {
            var record = entry.ToObject<FurnitureRecord>(serializer);
            return string.IsNullOrEmpty(record?.Id) ? null : record;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidCastException or OverflowException)
        {
            return null;
        }
    }
}
