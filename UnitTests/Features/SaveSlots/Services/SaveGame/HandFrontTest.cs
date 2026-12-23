using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class HandFrontTest
{
    [TestCase]
    public static void TheFrontIsTheLastPlaceWhenTheSavedFrontItemIsTaken()
    {
        var front = new HandFront(2);

        front.Taken(0, 1);
        front.Taken(1, 2);
        AssertBool(front.HasFront).IsFalse();
        front.Taken(2, 3);

        AssertBool(front.HasFront).IsTrue();
        AssertThat(front.Index).IsEqual(2);
    }

    [TestCase]
    public static void AnItemLeftOutMovesTheFrontToItsNewPlace()
    {
        var front = new HandFront(2);

        // The item saved at 1 could not be built, so the saved front lands in place 1.
        front.Taken(0, 1);
        front.Taken(2, 2);

        AssertThat(front.Index).IsEqual(1);
    }

    [TestCase]
    public static void AFrontItemThatWasNeverTakenLeavesNoFront()
    {
        var front = new HandFront(1);

        front.Taken(0, 1);

        AssertBool(front.HasFront).IsFalse();
        AssertThat(front.Index).IsEqual(-1);
    }
}
