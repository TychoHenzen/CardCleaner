using CardCleaner.Scripts.Core.Data;

namespace CardCleaner.Tests.Core.Data;

[TestSuite]
public class WorldLimitsTest
{
    [TestCase]
    public static void TheLimitIsFiftyMetresBelowTheFloor() => AssertThat(WorldLimits.FallLimitY).IsEqual(-50f);

    [TestCase]
    public static void OnlyAHeightBelowTheLimitHasFallen()
    {
        AssertBool(WorldLimits.HasFallen(-50.001f)).IsTrue();
        AssertBool(WorldLimits.HasFallen(-227232f)).IsTrue();
        AssertBool(WorldLimits.HasFallen(-50f)).IsFalse();
        AssertBool(WorldLimits.HasFallen(-10f)).IsFalse();
        AssertBool(WorldLimits.HasFallen(0f)).IsFalse();
    }
}
