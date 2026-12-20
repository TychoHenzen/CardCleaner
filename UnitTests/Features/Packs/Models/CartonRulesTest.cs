using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class CartonRulesTest
{
    [TestCase]
    public static void AnOpenBoxIsAimedAtItsTopFromJustBelowTheRimUp()
    {
        AssertThat(CartonRules.AimsAtOpenTop(true, CartonSpace.OutsideHeight)).IsTrue();
        AssertThat(CartonRules.AimsAtOpenTop(true, CartonSpace.OutsideHeight - 0.049f)).IsTrue();
        AssertThat(CartonRules.AimsAtOpenTop(true, CartonSpace.OutsideHeight - 0.06f)).IsFalse();
        AssertThat(CartonRules.AimsAtOpenTop(false, CartonSpace.OutsideHeight + 1f)).IsFalse();
    }

    [TestCase]
    public static void ABoxCatchesOnlyWhileItStandsInTheWorldWithItsFlapsOpen()
    {
        AssertThat(CartonRules.Catches(true, false, false, 1)).IsTrue();
        AssertThat(CartonRules.Catches(false, false, false, 1)).IsFalse();
        AssertThat(CartonRules.Catches(true, true, false, 1)).IsFalse();
        AssertThat(CartonRules.Catches(true, false, true, 1)).IsFalse();
        AssertThat(CartonRules.Catches(true, false, false, 0)).IsFalse();
    }

    [TestCase]
    public static void SpilledItemsAreSetBesideTheBoxEachAHigherStepUp()
    {
        var origin = new Vector3(1f, 2f, 3f);

        var first = CartonRules.SpillPoint(origin, Vector3.Right, 0);
        var second = CartonRules.SpillPoint(origin, Vector3.Right, 1);

        AssertThat(first).IsEqualApprox(new Vector3(1.65f, 2.08f, 3f), Vector3.One * 1e-5f);
        AssertThat(second.Y - first.Y).IsEqualApprox(0.08f, 0.0001f);
        AssertThat(second.X).IsEqual(first.X);
    }
}
