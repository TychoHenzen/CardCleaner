using CardCleaner.Scripts.Features.Card.Components;
using Godot;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class SleepRuleTest
{
    private const float Step = 1f / 60f;
    private const float Threshold = 0.05f;
    private const float RestSeconds = 0.5f;

    // One physics step at the given velocities: the new rested time and whether the card freezes, the way the
    // enforcer applies them (a freeze starts the count again).
    private static RestStep Run(float rested, Vector3 linear, Vector3 angular)
    {
        var next = SleepRule.Rested(rested, linear, angular, Step, Threshold, Threshold);
        return SleepRule.ShouldFreeze(next, RestSeconds) ? new RestStep(0f, true) : new RestStep(next, false);
    }

    private sealed record RestStep(float Rested, bool Freeze);

    // Whole physics steps until the rest time is reached, counted the way the rule adds them up.
    private static int StepsToRest()
    {
        var steps = 0;
        for (var rested = 0f; rested < RestSeconds; rested += Step)
            steps++;
        return steps;
    }

    [TestCase]
    public static void OneSlowStepDoesNotFreeze()
    {
        // A landing card is slow on the step the floor stops it, while it is still inside the floor.
        AssertThat(Run(0f, Vector3.Zero, Vector3.Zero).Freeze).IsFalse();
    }

    [TestCase]
    public static void SlowForTheRestTimeFreezes()
    {
        var rested = 0f;
        for (var i = 1; i < StepsToRest(); i++)
        {
            var step = Run(rested, Vector3.Zero, Vector3.Zero);
            rested = step.Rested;
            AssertThat(step.Freeze).IsFalse();
        }

        AssertThat(Run(rested, Vector3.Zero, Vector3.Zero).Freeze).IsTrue();
    }

    [TestCase]
    public static void AFastLinearOrAngularStepStartsTheRestAgain()
    {
        AssertThat(SleepRule.Rested(0.4f, Vector3.Down, Vector3.Zero, Step, Threshold, Threshold)).IsEqual(0f);
        AssertThat(SleepRule.Rested(0.4f, Vector3.Zero, Vector3.Right, Step, Threshold, Threshold)).IsEqual(0f);
    }

    [TestCase]
    public static void AStepJustBelowBothThresholdsKeepsCounting()
    {
        var slow = new Vector3(0.04f, 0f, 0f);

        AssertThat(SleepRule.Rested(0.1f, slow, slow, Step, Threshold, Threshold)).IsEqualApprox(0.1f + Step, 1e-6f);
    }

    [TestCase]
    public static void AfterAFreezeTheCardRestsAnew()
    {
        var rested = 0f;
        for (var i = 0; i < StepsToRest(); i++)
            rested = Run(rested, Vector3.Zero, Vector3.Zero).Rested;

        AssertThat(Run(rested, Vector3.Zero, Vector3.Zero).Freeze).IsFalse();
    }

    [TestCase]
    public static void TheThresholdsAreCompared_AsSpeeds_NotSquaredSpeeds()
    {
        // 0.06 is above the 0.05 threshold although its square (0.0036) is below it.
        AssertThat(SleepRule.Rested(0.2f, new Vector3(0.06f, 0f, 0f), Vector3.Zero, Step, Threshold, Threshold))
            .IsEqual(0f);
    }
}
