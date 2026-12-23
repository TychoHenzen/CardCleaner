using System;
using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>
///     How a pile gives way when the player walks into it: along the floor, the way the player walks, at a share of
///     their walking pace that falls as the pile grows. A pile reads as heavy but movable: a pile of
///     <see cref="HalfPaceCards" /> cards moves at half the pace, and a pile of any size at least at
///     <see cref="LeastSpeed" />.
/// </summary>
public static class PilePush
{
    /// <summary>The slowest a pile is pushed while the player walks straight at it, in metres per second.</summary>
    public const float LeastSpeed = 0.5f;

    /// <summary>A pile of this many cards gives way at half the walking pace.</summary>
    public const float HalfPaceCards = 50f;

    // A contact whose surface leans less than this far from straight up (its flat part, as a unit vector) is the
    // player standing on the pile, not walking at it.
    private const float SideContact = 0.3f;

    /// <summary>The share of the walking pace a pile of <paramref name="count" /> cards moves at.</summary>
    public static float Share(int count) => HalfPaceCards / (HalfPaceCards + Math.Max(1, count));

    /// <summary>
    ///     The speed a pile of <paramref name="count" /> cards moves away at along the way the player walks
    ///     (<paramref name="walking" />, level), never faster than the player walks. Zero when the player does not
    ///     walk into the contact whose surface faces <paramref name="normal" /> (towards the player), or stands on the
    ///     pile.
    /// </summary>
    public static float Speed(Vector3 walking, Vector3 normal, int count)
    {
        var away = new Vector3(-normal.X, 0f, -normal.Z);
        var pace = new Vector3(walking.X, 0f, walking.Z).Length();
        if (away.Length() < SideContact || pace <= 0f || new Vector3(walking.X, 0f, walking.Z).Dot(away) <= 0f)
            return 0f;

        return Math.Min(pace, Math.Max(LeastSpeed, pace * Share(count)));
    }

    /// <summary>
    ///     How a push by a player walking <paramref name="walking" /> into the contact <paramref name="normal" />
    ///     changes a pile moving at <paramref name="velocity" />: the pile goes exactly the way the player walks,
    ///     whatever the facets of its hull do to it where the player's rounded body touches it, so a push a little off
    ///     its middle does not slew it round. It keeps its fall, and a pile already moving that fast along the push is
    ///     left as it is. A deck, and a pile the hand carries, do not move.
    /// </summary>
    public static Shove ShoveOf(bool isPile, bool held, Vector3 walking, Vector3 normal, Vector3 velocity, int count)
    {
        var speed = isPile && !held ? Speed(walking, normal, count) : 0f;
        if (speed <= 0f)
            return new Shove(0f, null);

        var direction = new Vector3(walking.X, 0f, walking.Z).Normalized();
        return velocity.Dot(direction) < speed
            ? new Shove(speed, new Vector3(direction.X * speed, velocity.Y, direction.Z * speed))
            : new Shove(speed, null);
    }

    /// <summary>The speed a pile is pushed at, and its new velocity, or null when it keeps the one it has.</summary>
    public readonly record struct Shove(float Speed, Vector3? Velocity);
}
