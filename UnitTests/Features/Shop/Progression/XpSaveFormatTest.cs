using System;
using System.Numerics;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Tests.Features.Shop.Progression;

[TestSuite]
public class XpSaveFormatTest
{
    [TestCase]
    public void ASaveWithNoXpEntryStartsAtZero()
    {
        AssertThat(XpSaveFormat.Read(false, null)).IsEqual(0);
    }

    [TestCase]
    public void AWholeNumberOfAnyIntegerTypeReadsAsItself()
    {
        AssertThat(XpSaveFormat.Read(true, 120L)).IsEqual(120);
        AssertThat(XpSaveFormat.Read(true, 60)).IsEqual(60);
        AssertThat(XpSaveFormat.Read(true, new BigInteger(7))).IsEqual(7);
    }

    [TestCase]
    public void NegativeXpReadsAsZero()
    {
        AssertThat(XpSaveFormat.Read(true, -40L)).IsEqual(0);
    }

    // An entry that is there but is not a whole number fails the load, so the slot is not written over it (#704).
    [TestCase("many")]
    [TestCase("")]
    [TestCase("12")]
    [TestCase(12.5)]
    [TestCase(true)]
    public void AnXpThatIsNoWholeNumberThrows(object value)
    {
        AssertThrown(() => XpSaveFormat.Read(true, value)).IsInstanceOf<FormatException>();
    }

    [TestCase]
    public void ANullXpThrows()
    {
        AssertThrown(() => XpSaveFormat.Read(true, null)).IsInstanceOf<FormatException>();
    }

    // Whole, so readable: clamped into the range, however far out of the range of a long it lies.
    [TestCase]
    public void AWholeXpBeyondALongReadsClampedAtBothEnds()
    {
        AssertThat(XpSaveFormat.Read(true, BigInteger.Pow(10, 30))).IsEqual(XpSaveFormat.MaxXp);
        AssertThat(XpSaveFormat.Read(true, -BigInteger.Pow(10, 30))).IsEqual(0);
        AssertThat(XpSaveFormat.Read(true, long.MaxValue)).IsEqual(XpSaveFormat.MaxXp);
    }
}
