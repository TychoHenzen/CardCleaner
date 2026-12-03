using System;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>
///     A booster pack or booster box: the scene it is built from, the seed of what it opens into (null when it draws
///     from the shared random source), and the price the player set on it.
///     A cardboard box is a <see cref="StoredBox" />, never this record.
/// </summary>
public sealed record StoredContainer(string ScenePath, CardContainerKind Kind, ulong? Seed, int? Price) : StoredItem
{
    private readonly CardContainerKind _kind = PackOrBooster(Kind);

    public CardContainerKind Kind
    {
        get => _kind;
        init => _kind = PackOrBooster(value);
    }

    public override ItemShape Shape => Kind == CardContainerKind.Pack ? ItemShape.Pack : ItemShape.Booster;

    private static CardContainerKind PackOrBooster(CardContainerKind kind) =>
        kind is CardContainerKind.Pack or CardContainerKind.Booster
            ? kind
            : throw new ArgumentOutOfRangeException(nameof(kind), kind, "A cardboard box is a StoredBox.");
}
