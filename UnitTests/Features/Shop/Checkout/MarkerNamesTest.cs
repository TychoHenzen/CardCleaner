using CardCleaner.Scripts.Features.Shop.Checkout;

namespace CardCleaner.Tests.Features.Shop.Checkout;

[TestSuite]
public class MarkerNamesTest
{
    [TestCase]
    public void TheNumberAfterThePrefixIsTheIndex()
    {
        AssertThat(MarkerNames.IndexAfter("QueueSlot0", "QueueSlot")).IsEqual(0);
        AssertThat(MarkerNames.IndexAfter("QueueSlot12", "QueueSlot")).IsEqual(12);
    }

    [TestCase]
    public void ANameWithAnotherPrefixOrNoNumberHasNoIndex()
    {
        AssertThat(MarkerNames.IndexAfter("ItemSpot1", "QueueSlot")).IsEqual(-1);
        AssertThat(MarkerNames.IndexAfter("QueueSlot", "QueueSlot")).IsEqual(-1);
        AssertThat(MarkerNames.IndexAfter("QueueSlotLeft", "QueueSlot")).IsEqual(-1);
    }

    [TestCase]
    public void NoMarkersIsAnErrorNamingTheCounterAndThePrefix()
    {
        AssertThat(MarkerNames.MissingMessage("Counter", "QueueSlot", 0)).Contains("Counter").Contains("QueueSlot");
        AssertThat(MarkerNames.MissingMessage("Counter", "QueueSlot", 2)).IsNull();
    }
}
