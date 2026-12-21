using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class SaveServiceDefaultsTest
{
    [TestCase]
    public static void TheEditorMayRevertTheTwoExportsToTheirDefaults()
    {
        AssertThat(SaveServiceDefaults.For("AutoSaveInterval")).IsEqual(10.0f);
        AssertThat(SaveServiceDefaults.For("AutoLoadOnStart")).IsEqual(true);
        AssertObject(SaveServiceDefaults.For("Name")).IsNull();
    }

    [TestCase(5.5f, 5.5f)]
    [TestCase(0.05f, 0.05f)]
    [TestCase(0f, 10f)]
    [TestCase(-3f, 10f)]
    public static void AnIntervalAboveZeroRunsAsAskedAndOtherwiseTheDefaultRuns(float requested, float run) =>
        AssertThat(SaveServiceDefaults.Interval(requested)).IsEqual(run);
}
