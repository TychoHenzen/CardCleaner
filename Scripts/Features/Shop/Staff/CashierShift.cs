using System;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.People;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>The rules of <see cref="ICashierShift" />. The plan's timings are those of the hired cashier role.</summary>
internal sealed class CashierShift : ICashierShift
{
    private CashierPlan? _plan;
    private ICheckoutCustomer? _customer;

    public IStaffService? Staff { get; set; }

    public IShopDayService? Day { get; set; }

    public bool Hired => Staff?.IsHired(StaffRoleIds.Cashier) ?? false;

    public bool Serving => _customer != null;

    public event Action<FigureClip>? Acted;

    public void Advance(double delta, ICheckoutDesk desk)
    {
        if (_customer != null && !KeepClaim(desk))
            EndClaim(desk);
        if (_customer == null && !TryStartClaim(desk))
            return;

        if (_plan is { } plan)
            DoAction(desk, plan, plan.Advance((float)delta));
    }

    private bool KeepClaim(ICheckoutDesk desk)
    {
        // ASSUMPTION (Low): a shop that closes mid-sale drops the claim and leaves the half-scanned sale for the
        // player to finish, because the shop's close should not take a payment on its own.
        return Day is { IsOpen: true } && desk.Session != null && _customer is { Waiting: true }
            && ReferenceEquals(desk.Front, _customer);
    }

    private bool TryStartClaim(ICheckoutDesk desk)
    {
        if (HiredCashier() is not { } role || Day is not { IsOpen: true })
            return false;
        if (desk.Front is not { Waiting: true } front || front.Basket.Items.Count < 1)
            return false;
        if (!desk.TryClaim(this))
            return false;

        _customer = front;
        _plan = new CashierPlan(role);
        _plan.Begin(front.Basket.Items.Count);
        return true;
    }

    // The hired cashier role as the staff catalog defines it, or null when the cashier is not hired.
    private StaffRole? HiredCashier() =>
        Staff?.HiredRoles.FirstOrDefault(role => role.Id == StaffRoleIds.Cashier);

    private void DoAction(ICheckoutDesk desk, CashierPlan plan, CashierAction action)
    {
        switch (action)
        {
            case CashierAction.Scan:
                Acted?.Invoke(FigureClip.PickUp);
                if (!desk.Scan(plan.ScanIndex, this))
                {
                    ILog.Error($"Cashier could not scan item {plan.ScanIndex}");
                    EndClaim(desk);
                }
                break;
            case CashierAction.Pay:
                Acted?.Invoke(FigureClip.HandOver);
                TakePayment(desk);
                EndClaim(desk);
                break;
        }
    }

    /// <summary>Takes the payment once. A refused payment is logged and never retried.</summary>
    private void TakePayment(ICheckoutDesk desk)
    {
        if (_customer is null || desk.Session is not { } session)
        {
            ILog.Error("Cashier had no sale to pay for");
            return;
        }

        var paid = _customer.Method == PaymentMethod.Card
            ? desk.PayCard(session.Total, this)
            : desk.PayCash(PaymentRules.ChangeParts(PaymentRules.Change(session.Tendered, session.Total)), this);
        if (!paid)
            ILog.Error("Cashier could not take the payment");
    }

    private void EndClaim(ICheckoutDesk desk)
    {
        desk.ReleaseClaim(this);
        _plan = null;
        _customer = null;
    }
}
