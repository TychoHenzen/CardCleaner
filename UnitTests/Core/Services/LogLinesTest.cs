using System;
using CardCleaner.Scripts.Core.Services;

namespace CardCleaner.Tests.Core.Services;

[TestSuite]
public class LogLinesTest
{
    [TestCase]
    public void LinesCarryThePrefixAndTheSeverityWords()
    {
        Assertions.AssertThat(LogLines.Message("A:b", "hi")).IsEqual("[A:b] hi");
        Assertions.AssertThat(LogLines.Warning("A:b", "hi")).IsEqual("[A:b] WARNING: hi");
        Assertions.AssertThat(LogLines.Error("A:b", "hi")).IsEqual("[A:b] ERROR: hi");
    }

    [TestCase]
    public void AnErrorLineCarriesTheException()
    {
        var line = LogLines.Error("A:b", "hi", new InvalidOperationException("boom"));

        Assertions.AssertThat(line.StartsWith("[A:b] ERROR: hi\n")).IsTrue();
        Assertions.AssertThat(line.Contains("InvalidOperationException: boom")).IsTrue();
    }

    [TestCase]
    public void TheCallerPrefixNamesTheClassAndMethodThatCalledIt()
    {
        // Frame 0 is CallerPrefix itself, so frame 1 is this method.
        Assertions.AssertThat(LogLines.CallerPrefix(1))
            .IsEqual($"{nameof(LogLinesTest)}:{nameof(TheCallerPrefixNamesTheClassAndMethodThatCalledIt)}");
    }

    [TestCase]
    public void AFrameBeyondTheStackNamesUnknown()
    {
        Assertions.AssertThat(LogLines.CallerPrefix(10_000)).IsEqual("Unknown:Unknown");
    }
}
