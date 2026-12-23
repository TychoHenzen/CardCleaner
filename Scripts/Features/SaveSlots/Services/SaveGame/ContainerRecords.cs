using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;
using Saveable.Extensions;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The slot record of one sealed container, as plain data: what <see cref="SavedContainers" /> writes from a
///     container node and reads back before it frees anything. Names no node, only the vector value type.
/// </summary>
internal static class ContainerRecords
{
    /// <summary>One sealed container read back from a slot, every field already checked.</summary>
    internal sealed record Saved(
        string ScenePath,
        CardContainerKind Kind,
        ulong? Seed,
        Vector3 Position,
        Vector3 Rotation,
        bool LidOpen = false,
        int? Price = null,
        IReadOnlyList<StoredItem>? Contents = null);

    // One sealed container as it is written to a slot. Position and Rotation are typed object, as the card records
    // are: a Vector3 cannot be read back into a typed property, so they are read through SavedCardReader like cards.
    private sealed class ContainerRecord
    {
        public string ScenePath { get; set; } = "";
        public string Kind { get; set; } = "";
        public string? Seed { get; set; }
        public object? Position { get; set; }
        public object? Rotation { get; set; }
        public bool LidOpen { get; set; }
        public object? Price { get; set; }

        // What a cardboard box holds, in the order it went in; null for a fresh box, which still holds what it came
        // with (drawn from its seed), and for every other container.
        public List<SavedStoredItems.Record>? Contents { get; set; }
    }

    /// <summary>The record to write for one sealed container.</summary>
    internal static object RecordOf(Saved container) => new ContainerRecord
    {
        ScenePath = container.ScenePath,
        Kind = container.Kind.ToString(),
        Seed = container.Seed?.ToString(CultureInfo.InvariantCulture),
        Position = container.Position,
        Rotation = container.Rotation,
        LidOpen = container.LidOpen,
        Price = container.Price,
        Contents = container.Contents?.Select(SavedStoredItems.RecordOf).ToList()
    };

    /// <summary>
    ///     Checks every container record of a slot and returns them. Throws <see cref="FormatException" /> on the
    ///     first malformed one, so a caller that parses before it frees anything keeps the scene intact.
    /// </summary>
    internal static List<Saved> Parse(List<object> raw)
    {
        var records = SaveExtension.DeserializeObject<List<ContainerRecord>>(SaveExtension.SerializeObject(raw))
                      ?? new List<ContainerRecord>();
        return records.Select(ParseOne).ToList();
    }

    private static Saved ParseOne(ContainerRecord record)
    {
        var kind = ParseKind(record);
        var seed = ParseSeed(record);
        var position = SavedCardReader.GetVector3FromData(record.Position
            ?? throw new FormatException($"Container from {record.ScenePath} has no position"));
        var rotation = SavedCardReader.GetVector3FromData(record.Rotation
            ?? throw new FormatException($"Container from {record.ScenePath} has no rotation"));
        return new Saved(record.ScenePath, kind, seed, position, rotation, record.LidOpen,
            SavedStoredItems.ParsePrice(record.Price, "container"), ParseContents(record, kind));
    }

    // Only a cardboard box holds stored items; every item must be readable, or the record is malformed.
    private static List<StoredItem>? ParseContents(ContainerRecord record, CardContainerKind kind)
    {
        if (record.Contents == null)
            return null;

        if (kind != CardContainerKind.Box)
            throw new FormatException($"Container from {record.ScenePath} is a {kind} and cannot hold stored items");

        return record.Contents.Select(item => SavedStoredItems.Parse(item, $"Cardboard box from {record.ScenePath}"))
            .ToList();
    }

    private static CardContainerKind ParseKind(ContainerRecord record)
    {
        if (Enum.TryParse<CardContainerKind>(record.Kind, out var kind) && Enum.IsDefined(kind))
            return kind;

        throw new FormatException($"Container from {record.ScenePath} has unknown kind '{record.Kind}'");
    }

    private static ulong? ParseSeed(ContainerRecord record)
    {
        if (record.Seed == null)
            return null;

        if (ulong.TryParse(record.Seed, NumberStyles.None, CultureInfo.InvariantCulture, out var seed))
            return seed;

        throw new FormatException($"Container from {record.ScenePath} has unreadable seed '{record.Seed}'");
    }
}
