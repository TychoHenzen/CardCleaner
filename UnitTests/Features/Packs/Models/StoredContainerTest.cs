using System;
using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class StoredContainerTest
{
    private const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";

    private static readonly StoredContainer Booster = new(BoosterScene, CardContainerKind.Booster, 1UL, null);

    [TestCase]
    public static void ACardboardBoxCannotBeBuiltAsAStoredContainer()
    {
        AssertThrown(() => _ = new StoredContainer(BoosterScene, CardContainerKind.Box, 1UL, null))
            .IsInstanceOf<ArgumentOutOfRangeException>();
    }

    [TestCase]
    public static void ACopyCannotTurnAStoredContainerIntoACardboardBox()
    {
        AssertThrown(() => _ = Booster with { Kind = CardContainerKind.Box })
            .IsInstanceOf<ArgumentOutOfRangeException>();
    }

    [TestCase]
    public static void ABoosterAndABoosterBoxTakeTheirOwnShapes()
    {
        AssertThat(Booster.Shape).IsEqual(ItemShape.Booster);
        AssertThat((Booster with { Kind = CardContainerKind.Pack }).Shape).IsEqual(ItemShape.Pack);
    }
}
