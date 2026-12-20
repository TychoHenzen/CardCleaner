namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     One role card of the staff app: the text on it, whether it offers Dismiss (hired) or Hire, and whether Hire is
///     enabled. <see cref="View" /> is the role as it stood when the card was built, which the messages read.
/// </summary>
public sealed record StaffCard(
    StaffRoleView View,
    string Name,
    string FeeText,
    string WageText,
    string? LockText,
    bool Hired,
    bool CanHire);
