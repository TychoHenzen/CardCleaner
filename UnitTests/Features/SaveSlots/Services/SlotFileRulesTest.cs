using System.IO;
using CardCleaner.Scripts.Features.SaveSlots.Services;

namespace CardCleaner.Tests.Features.SaveSlots.Services;

[TestSuite]
public class SlotFileRulesTest
{
    [TestCase(false, false, false)]
    [TestCase(true, false, true)]
    [TestCase(false, true, true)]
    [TestCase(true, true, true)]
    public static void ADeleteHasWorkOnlyWhereAFileOrAFolderIsThere(bool file, bool folder, bool work) =>
        AssertBool(SlotFileRules.DeleteHasWork(file, folder)).IsEqual(work);

    [TestCase]
    public static void AFolderThatIsThereNeedsNoCreate()
    {
        AssertBool(SlotFileRules.CreateHasWork(true)).IsFalse();
        AssertBool(SlotFileRules.CreateHasWork(false)).IsTrue();
    }

    [TestCase]
    public static void AStepThatWentLeavesNoFailure() =>
        AssertObject(SlotFileRules.StepFailed("write", "user://a.json", true, "Ok")).IsNull();

    [TestCase]
    public static void AStepThatFailedNamesTheStepThePathAndTheError()
    {
        var failure = SlotFileRules.StepFailed("delete", "user://a.json", false, "Busy");

        AssertThat(failure).IsInstanceOf<IOException>();
        AssertThat(failure!.Message).IsEqual("Could not delete user://a.json: Busy.");
    }

    [TestCase]
    public static void AFileThatCannotOpenForWritingNamesThePathAndTheError() =>
        AssertThat(SlotFileRules.OpenForWriteFailed("user://a.json", "FileNoPermission").Message)
            .IsEqual("Could not open user://a.json for writing: FileNoPermission.");

    [TestCase]
    public static void AFolderThatCouldNotOpenListsNothing()
    {
        AssertThat(SlotFileRules.FoldersOrNone(null)).IsEmpty();
        AssertThat(SlotFileRules.FoldersOrNone(["a", "b"])).ContainsExactly("a", "b");
    }
}
