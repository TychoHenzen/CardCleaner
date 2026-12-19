namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>The text of the payment screen's readouts, as plain strings the panels show.</summary>
public static class PaymentSheet
{
    /// <summary>The refusal shown under either panel.</summary>
    public const string RefusedMessage = "Not accepted. Check the amount and try again.";

    /// <summary>The card keypad's readout: what is due and what has been typed so far.</summary>
    public static string Entry(string typed, int total)
    {
        var entered = typed.Length == 0 ? "-" : typed;
        return $"Due {total}   Entered {entered}";
    }

    /// <summary>The change panel's readout: what is due, what was handed over, and the change picked.</summary>
    public static string Change(int picked, int total, int tendered) =>
        $"Due {total}   Handed {tendered}\nGive back {PaymentRules.Change(tendered, total)}   Picked {picked}";
}
