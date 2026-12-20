using System;
using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

internal sealed class PaymentEntry : IPaymentEntry
{
    private const int MaxDigits = 6;

    private readonly List<int> _picks = new();
    private ICheckoutSession? _session;

    public string Typed { get; private set; } = string.Empty;

    public int TypedAmount => int.TryParse(Typed, out var typed) ? typed : 0;

    // The screen receives a copy of the picks, so it never holds the entry's own list.
    public IReadOnlyCollection<int> Picked => _picks.ToArray();

    public string Message { get; private set; } = string.Empty;

    public bool ShowsKeypad { get; private set; } = true;

    // Only the panel in use has a readout: a card session hands over no cash, so it has no change to show.
    public string? Readout => _session switch
    {
        null => null,
        { Method: PaymentMethod.Card } card => PaymentSheet.Entry(Typed, card.Total),
        var cash => PaymentSheet.Change(_picks.Sum(), cash.Total, cash.Tendered)
    };

    public event Action? Changed;

    public void Open(ICheckoutSession session)
    {
        _session = session;
        Typed = string.Empty;
        _picks.Clear();
        Message = string.Empty;
        ShowsKeypad = session.Method == PaymentMethod.Card;
        Changed?.Invoke();
    }

    public void Reset()
    {
        _session = null;
        Typed = string.Empty;
        _picks.Clear();
        Message = string.Empty;
        Changed?.Invoke();
    }

    public void AppendDigit(int digit)
    {
        if (Typed.Length >= MaxDigits)
            return;

        Typed += digit.ToString();
        Message = string.Empty;
        Changed?.Invoke();
    }

    public void ClearTyped()
    {
        Typed = string.Empty;
        Changed?.Invoke();
    }

    public void AddPick(int denomination)
    {
        _picks.Add(denomination);
        Message = string.Empty;
        Changed?.Invoke();
    }

    public void ClearPicks()
    {
        _picks.Clear();
        Changed?.Invoke();
    }

    public void RefuseCard()
    {
        Typed = string.Empty;
        Message = PaymentSheet.RefusedMessage;
        Changed?.Invoke();
    }

    public void RefuseCash()
    {
        _picks.Clear();
        Message = PaymentSheet.RefusedMessage;
        Changed?.Invoke();
    }
}
