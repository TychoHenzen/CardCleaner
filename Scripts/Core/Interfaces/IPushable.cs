using Godot;

namespace CardCleaner.Scripts.Core.Interfaces;

/// <summary>
///     A body the player shoves along by walking into it (a card pile). The player's movement offers every such body
///     it is about to run into the push, and the body decides whether and how fast it gives way.
/// </summary>
public interface IPushable
{
    /// <summary>
    ///     The player, walking at <paramref name="walking" /> (the velocity they ask for, in metres per second), is
    ///     about to run into this body, and the contact's surface faces <paramref name="normal" /> (world space, away
    ///     from this body and towards the player). The body moves away the way the player walks, and returns its speed
    ///     in metres per second; the player then walks at that pace and meets the body as a wall for this step, rather
    ///     than climbing onto it. Returns 0 when the body does not give way, and the player meets it as any other
    ///     solid.
    /// </summary>
    float PushedBy(Vector3 walking, Vector3 normal);
}
