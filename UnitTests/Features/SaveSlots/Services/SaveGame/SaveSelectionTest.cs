using System.Linq;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class SaveSelectionTest
{
    [TestCase]
    public static void ACardUnderTheCameraIsLeftOutOfTheCardList()
    {
        AssertBool(SaveSelection.SavesWithCards(underCamera: true)).IsFalse();
        AssertBool(SaveSelection.SavesWithCards(underCamera: false)).IsTrue();
    }

    [TestCase(false, "res://Scenes/Shop/Items/Booster.tscn", true)]
    [TestCase(true, "res://Scenes/Shop/Items/Booster.tscn", false)]
    [TestCase(false, "", false)]
    [TestCase(false, null, false)]
    public static void OnlyAShutContainerFromASceneFileIsSealed(bool opened, string? scene, bool sealedOne) =>
        AssertBool(SaveSelection.IsSealedContainer(opened, scene)).IsEqual(sealedOne);

    [TestCase("res://Scenes/Shop/Items/Booster.tscn", true)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public static void AContainerFromASceneFileIsFreedByALoad(string? scene, bool freed) =>
        AssertBool(SaveSelection.IsSceneContainer(scene)).IsEqual(freed);

    [TestCase]
    public static void AHeldContainerIsSavedWithTheHandNotTheContainerList()
    {
        AssertBool(SaveSelection.SavesWithContainers(isHeld: true)).IsFalse();
        AssertBool(SaveSelection.SavesWithContainers(isHeld: false)).IsTrue();
    }

    [TestCase(true, false, 3, false, true)]
    [TestCase(false, false, 3, false, false)]
    [TestCase(true, true, 3, false, false)]
    [TestCase(true, false, 0, false, false)]
    [TestCase(true, false, 3, true, false)]
    public static void OnlyANonEmptyBundleLyingInTheTreeIsLoose(bool inTree, bool queued, int count, bool held,
        bool loose) =>
        AssertBool(SaveSelection.IsLooseBundle(inTree, queued, count, held)).IsEqual(loose);

    [TestCase]
    public static void ContainersAreLockedFromTheLowestSeatUp()
    {
        var order = SaveSelection.InSeatOrder([("c", 2), ("a", 0), ("b", 1)]).ToList();

        AssertThat(order).ContainsExactly("a", "b", "c");
    }
}
