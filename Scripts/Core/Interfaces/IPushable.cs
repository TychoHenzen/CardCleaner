using Godot;

namespace CardCleaner.Scripts.Core.Interfaces;

/// <summary>A body the player shoves along by walking into it (a card pile).</summary>
public interface IPushable
{
    /// <summary>
    ///     The player, walking at <paramref name="walking" />, is about to run into this body, whose contact surface
    ///     faces <paramref name="normal" />. Returns the speed it moves away at the way they walk, which they then keep
    ///     to; 0 when it does not give way.
    /// </summary>
    float PushedBy(Vector3 walking, Vector3 normal);
}
