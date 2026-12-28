using CardCleaner.Scripts.Features.Workshop.Models;

namespace CardCleaner.Tests.Features.Workshop;

/// <summary>When the workshop seats its credit card.</summary>
[TestSuite]
public class CreditCardSeedingTest
{
    [TestCase]
    public void TheCardIsSeatedOnceAndOnlyWhileWiredInTheTree()
    {
        AssertBool(CreditCardSeeding.IsDue(true, false, true)).IsTrue();
        AssertBool(CreditCardSeeding.IsDue(false, false, true)).IsFalse();
        AssertBool(CreditCardSeeding.IsDue(true, true, true)).IsFalse();
        AssertBool(CreditCardSeeding.IsDue(true, false, false)).IsFalse();
    }
}
