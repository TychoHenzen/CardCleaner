using CardCleaner.Scripts.Features.Automation;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The launch argument of an automated run and the mouse mode it keeps.</summary>
[TestSuite]
public class AutomationLaunchRulesTest
{
    [TestCase]
    public void PortArgumentIsReadOnlyWhenValid()
    {
        AssertThat(AutomationLaunchRules.ParsePort(["--other", "--automation-port=4711"])).IsEqual(4711);
        AssertThat(AutomationLaunchRules.ParsePort(["--automation-port=0"])).IsNull();
        AssertThat(AutomationLaunchRules.ParsePort(["--automation-port=70000"])).IsNull();
        AssertThat(AutomationLaunchRules.ParsePort(["--automation-port=-5"])).IsNull();
        AssertThat(AutomationLaunchRules.ParsePort([])).IsNull();
    }

    [TestCase]
    public void OnlyADebugBuildHonoursThePort()
    {
        AssertThat(AutomationLaunchRules.RequestedPort(true, ["--automation-port=4711"])).IsEqual(4711);
        AssertThat(AutomationLaunchRules.RequestedPort(false, ["--automation-port=4711"])).IsNull();
    }

    [TestCase]
    public void OnlyAnAutomatedRunKeepsThePointerVisibleUnlessAHiddenOneIsWanted()
    {
        AssertBool(AutomationLaunchRules.KeepsPointerVisible(true, false)).IsTrue();
        AssertBool(AutomationLaunchRules.KeepsPointerVisible(true, true)).IsFalse();
        AssertBool(AutomationLaunchRules.KeepsPointerVisible(false, false)).IsFalse();
    }
}
