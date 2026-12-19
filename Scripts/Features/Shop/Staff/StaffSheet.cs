namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>The text of the staff app: its cards and the message line after a hire or a dismissal.</summary>
public static class StaffSheet
{
    /// <summary>The message line when there is no staff service to ask.</summary>
    public const string Unavailable = "Staff are unavailable right now.";

    /// <summary>The card of one role: its name, fee, wage, lock note while locked, and which button it offers.</summary>
    public static StaffCard Card(StaffRoleView view) => new(
        view,
        view.Role.DisplayName,
        $"Fee: {view.Role.HireFee}",
        $"Wage: {view.Role.DailyWage} per day",
        view.Unlocked ? null : LockText(view.RequiredLevel),
        view.Hired,
        view.Unlocked);

    // The level the role needs while the shop is below it. A role with no unlock row reads as plainly locked.
    public static string LockText(int? requiredLevel) =>
        requiredLevel is int level ? $"Locked: level {level}" : "Locked";

    public static string HireMessage(StaffResult result, StaffRoleView view)
    {
        var name = view.Role.DisplayName;
        return result switch
        {
            StaffResult.Hired => $"Hired {name}.",
            StaffResult.Locked => view.RequiredLevel is int level
                ? $"Reach shop level {level} to hire {name}."
                : $"{name} is not open to hire yet.",
            StaffResult.CannotAfford => $"Not enough money: {view.Role.HireFee} needed.",
            StaffResult.AlreadyHired => $"{name} is already hired.",
            StaffResult.UnknownRole => "That role does not exist.",
            _ => "The hire was refused.",
        };
    }

    public static string DismissMessage(StaffResult result, StaffRoleView view)
    {
        var name = view.Role.DisplayName;
        return result switch
        {
            StaffResult.Dismissed => $"Dismissed {name}.",
            StaffResult.NotHired => $"{name} is not hired.",
            StaffResult.UnknownRole => "That role does not exist.",
            _ => "The dismissal was refused.",
        };
    }
}
