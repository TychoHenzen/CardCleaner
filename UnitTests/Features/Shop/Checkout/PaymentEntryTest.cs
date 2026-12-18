using System.Linq;
using CardCleaner.Scripts.Features.Shop.Checkout;

namespace CardCleaner.Tests.Features.Shop.Checkout;

[TestSuite]
public class PaymentEntryTest
{
    private IPaymentEntry _entry = null!;

    [BeforeTest]
    public void Setup() => _entry = PaymentEntries.Create();

    [TestCase]
    public void NothingIsOpenAtFirst()
    {
        AssertThat(_entry.Readout).IsNull();
        AssertThat(_entry.Typed).IsEqual(string.Empty);
        AssertThat(_entry.Message).IsEqual(string.Empty);
    }

    [TestCase]
    public void ACardSaleShowsTheKeypadAndWhatIsDue()
    {
        _entry.Open(Session(PaymentMethod.Card));

        AssertThat(_entry.ShowsKeypad).IsTrue();
        AssertThat(_entry.Readout).IsEqual("Due 7   Entered -");
    }

    [TestCase]
    public void ACashSaleShowsTheChangePanel()
    {
        var session = Session(PaymentMethod.Cash);
        _entry.Open(session);

        AssertThat(_entry.ShowsKeypad).IsFalse();
        AssertThat(_entry.Readout).IsEqual(PaymentSheet.Change(0, 7, session.Tendered));
    }

    [TestCase]
    public void TypedDigitsReadOutAndMakeTheAmount()
    {
        _entry.Open(Session(PaymentMethod.Card));

        _entry.AppendDigit(1);
        _entry.AppendDigit(2);

        AssertThat(_entry.Typed).IsEqual("12");
        AssertThat(_entry.TypedAmount).IsEqual(12);
        AssertThat(_entry.Readout).IsEqual("Due 7   Entered 12");
    }

    [TestCase]
    public void TheKeypadTakesNoMoreThanSixDigits()
    {
        _entry.Open(Session(PaymentMethod.Card));

        for (var digit = 0; digit < 9; digit++)
            _entry.AppendDigit(digit);

        AssertThat(_entry.Typed.Length).IsEqual(6);
    }

    [TestCase]
    public void NothingTypedIsTheAmountZero()
    {
        _entry.Open(Session(PaymentMethod.Card));

        AssertThat(_entry.TypedAmount).IsEqual(0);
    }

    [TestCase]
    public void ClearTypedEmptiesTheDigits()
    {
        _entry.Open(Session(PaymentMethod.Card));
        _entry.AppendDigit(5);

        _entry.ClearTyped();

        AssertThat(_entry.Typed).IsEqual(string.Empty);
    }

    [TestCase]
    public void PickedChangeIsSummedInTheReadoutAndHandedOutAsACopy()
    {
        var session = Session(PaymentMethod.Cash);
        _entry.Open(session);

        _entry.AddPick(2);
        _entry.AddPick(1);

        AssertThat(_entry.Picked.ToArray()).ContainsExactly(2, 1);
        AssertThat(_entry.Readout).IsEqual(PaymentSheet.Change(3, 7, session.Tendered));
        AssertThat(ReferenceEquals(_entry.Picked, _entry.Picked)).IsFalse();
    }

    [TestCase]
    public void ClearPicksPutsEveryPickBack()
    {
        _entry.Open(Session(PaymentMethod.Cash));
        _entry.AddPick(5);

        _entry.ClearPicks();

        AssertThat(_entry.Picked.Count).IsEqual(0);
    }

    [TestCase]
    public void ARefusedCardPaymentClearsTheDigitsAndSaysSo()
    {
        _entry.Open(Session(PaymentMethod.Card));
        _entry.AppendDigit(9);

        _entry.RefuseCard();

        AssertThat(_entry.Typed).IsEqual(string.Empty);
        AssertThat(_entry.Message).IsEqual(PaymentSheet.RefusedMessage);
    }

    [TestCase]
    public void ARefusedCashPaymentPutsThePicksBackAndSaysSo()
    {
        _entry.Open(Session(PaymentMethod.Cash));
        _entry.AddPick(1);

        _entry.RefuseCash();

        AssertThat(_entry.Picked.Count).IsEqual(0);
        AssertThat(_entry.Message).IsEqual(PaymentSheet.RefusedMessage);
    }

    [TestCase]
    public void TheMessageClearsOnTheNextDigitOrPick()
    {
        _entry.Open(Session(PaymentMethod.Card));
        _entry.RefuseCard();
        _entry.AppendDigit(1);
        AssertThat(_entry.Message).IsEqual(string.Empty);

        _entry.Open(Session(PaymentMethod.Cash));
        _entry.RefuseCash();
        _entry.AddPick(1);
        AssertThat(_entry.Message).IsEqual(string.Empty);
    }

    [TestCase]
    public void OpeningAgainStartsOverAndResetForgetsTheSale()
    {
        _entry.Open(Session(PaymentMethod.Card));
        _entry.AppendDigit(4);
        _entry.Open(Session(PaymentMethod.Card));
        AssertThat(_entry.Typed).IsEqual(string.Empty);

        _entry.AppendDigit(4);
        _entry.Reset();

        AssertThat(_entry.Typed).IsEqual(string.Empty);
        AssertThat(_entry.Readout).IsNull();
    }

    [TestCase]
    public void EveryChangeIsAnnounced()
    {
        var raised = 0;
        _entry.Changed += () => raised++;

        _entry.Open(Session(PaymentMethod.Card));
        _entry.AppendDigit(1);
        _entry.ClearTyped();
        _entry.Reset();

        AssertThat(raised).IsEqual(4);
    }

    private static CheckoutSession Session(PaymentMethod method) =>
        new(new[] { new CheckoutItem(0, 3), new CheckoutItem(1, 4) }, method);
}
