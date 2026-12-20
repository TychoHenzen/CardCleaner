using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     The decisions behind spawning cards: how many cards a key asks for, how a queue of them drains, where a card
///     lands, which signature it gets and which look seed it keeps. The spawner and the spawning service ask these
///     and do the node work. They take plain values, so a unit test needs no scene.
/// </summary>
public static class CardSpawnRules
{
    /// <summary>The name a spawned card node gets.</summary>
    public const string CardName = "Card";

    /// <summary>The name of the child that shows a card's face.</summary>
    public const string FaceName = "Face";

    /// <summary>Cards that key 1 queues.</summary>
    public const int KeyOneCount = 1;

    /// <summary>Cards that key 2 queues.</summary>
    public const int KeyTwoCount = 10;

    /// <summary>Cards that key 3 queues.</summary>
    public const int KeyThreeCount = 100;

    /// <summary>The pending count once <paramref name="count" /> more cards are queued.</summary>
    public static int Queue(int pending, int count) => pending + count;

    public static string QueuedMessage(int count, int pending) => $"Queued {count} card(s). {pending} remaining.";

    /// <summary>One card is spawned per frame while any are pending; true takes one off <paramref name="rest" />.</summary>
    public static bool TakeOne(int pending, out int rest)
    {
        rest = pending > 0 ? pending - 1 : pending;
        return pending > 0;
    }

    /// <summary>A random offset within a box of half-size <paramref name="range" /> around the origin.</summary>
    public static Vector3 RandomOffset(IRandom rng, Vector3 range)
    {
        return new Vector3(
            (rng.Randf() * 2 - 1) * range.X,
            (rng.Randf() * 2 - 1) * range.Y,
            (rng.Randf() * 2 - 1) * range.Z);
    }

    /// <summary>The spawner's transform moved by <paramref name="offset" />.</summary>
    public static Transform3D Shifted(Transform3D spawner, Vector3 offset)
    {
        spawner.Origin += offset;
        return spawner;
    }

    /// <summary>The spawner's transform, standing at <paramref name="position" /> when one is given.</summary>
    public static Transform3D At(Transform3D spawner, Vector3? position)
    {
        if (position.HasValue)
            spawner.Origin = position.Value;
        return spawner;
    }

    /// <summary>The signature of a card that nobody picked.</summary>
    public static CardSignature RandomSignature(IRandom rng) => SignatureRandom.Create(rng);

    /// <summary>The signature of the card key 4 spawns: one with magical potential.</summary>
    public static CardSignature SpecialSignature(IRandom rng) => SignatureRandom.CreateSpecial(rng);

    /// <summary>
    ///     The look seed a spawned card keeps: none for a card with magical potential, the saved one when there is
    ///     one, otherwise a fresh draw.
    /// </summary>
    public static int? LookSeed(CardSignature signature, int? saved, IRandom rng)
    {
        return CardLookSeed.Resolve(signature, saved, rng);
    }
}
