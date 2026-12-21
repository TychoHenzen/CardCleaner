using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     When a resting card freezes. A landing card is stopped by the floor a few frames before Jolt has pushed it back
///     out of the floor, so freezing on the first slow frame left cards sunk out of sight: the card must stay below
///     both speed thresholds for a rest time first. <see cref="CardSleepEnforcer" /> holds the seconds rested so far
///     and passes them in with each physics step.
/// </summary>
public static class SleepRule
{
    /// <summary>
    ///     Counts one physics step of <paramref name="step" /> seconds at the given velocities, on top of the
    ///     <paramref name="rested" /> seconds so far. Any step above a threshold starts the count again.
    /// </summary>
    /// <returns>The seconds rested after the step.</returns>
    public static float Rested(float rested, Vector3 linearVelocity, Vector3 angularVelocity, float step,
        float linearThreshold, float angularThreshold)
    {
        var slow = linearVelocity.LengthSquared() < linearThreshold * linearThreshold
                   && angularVelocity.LengthSquared() < angularThreshold * angularThreshold;
        return slow ? rested + step : 0f;
    }

    /// <summary>
    ///     Whether <paramref name="rested" /> seconds are enough to freeze a card that needs
    ///     <paramref name="restSeconds" />, and the seconds it carries into its next step. The freeze starts the count
    ///     again, so a card that is thrown again rests anew.
    /// </summary>
    public static RestStep Settle(float rested, float restSeconds) =>
        rested >= restSeconds ? new RestStep(0f, true) : new RestStep(rested, false);
}
