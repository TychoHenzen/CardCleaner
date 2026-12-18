using System;
using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     What the payment screen holds while it is open: the digits typed on the keypad, the change picked, the message
///     under the panels and the text of the panel in use. <see cref="CheckoutPaymentUi" /> holds it as <c>Model</c>
///     and copies it onto its controls on <see cref="Changed" />.
/// </summary>
public interface IPaymentEntry
{
    /// <summary>The digits typed so far.</summary>
    string Typed { get; }

    /// <summary>The amount the typed digits make, or 0 when there are none.</summary>
    int TypedAmount { get; }

    /// <summary>The coins and notes picked so far, in the order they were picked.</summary>
    IReadOnlyCollection<int> Picked { get; }

    /// <summary>The line under the panels: empty, or why a payment was refused.</summary>
    string Message { get; }

    /// <summary>True for the card keypad, false for the change panel.</summary>
    bool ShowsKeypad { get; }

    /// <summary>The readout of the panel in use, or null while no sale is open.</summary>
    string? Readout { get; }

    /// <summary>Raised after every change to what the screen shows.</summary>
    event Action? Changed;

    /// <summary>Starts an entry for <paramref name="session" />, with nothing typed or picked.</summary>
    void Open(ICheckoutSession session);

    /// <summary>Forgets the sale and everything entered.</summary>
    void Reset();

    /// <summary>Types a digit, up to the longest total the keypad takes.</summary>
    void AppendDigit(int digit);

    /// <summary>Clears the typed digits.</summary>
    void ClearTyped();

    /// <summary>Picks one coin or note of change.</summary>
    void AddPick(int denomination);

    /// <summary>Puts every picked coin and note back.</summary>
    void ClearPicks();

    /// <summary>A card payment was refused: clears what was typed and says so.</summary>
    void RefuseCard();

    /// <summary>A cash payment was refused: puts the picks back and says so.</summary>
    void RefuseCash();
}
