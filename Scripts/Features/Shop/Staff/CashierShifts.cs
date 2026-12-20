namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>Builds the plain cashier model behind the cashier worker node.</summary>
public static class CashierShifts
{
    public static ICashierShift Create() => new CashierShift();
}
