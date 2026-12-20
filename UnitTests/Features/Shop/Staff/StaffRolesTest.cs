using System.Linq;
using CardCleaner.Scripts.Features.Shop.Staff;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>How the authored roles become role records: the id keys and the roles that are skipped.</summary>
[TestSuite]
public class StaffRolesTest
{
    [TestCase]
    public void Repeated_and_empty_ids_are_skipped()
    {
        var sources = new[]
        {
            StaffKit.Source("cashier", "Cashier"),
            StaffKit.Source("cashier", "Second cashier"),
            StaffKit.Source("", "Nameless"),
            StaffKit.Source("   ", "Blank"),
            StaffKit.Source("stocker", "Stocker"),
        };

        var roles = StaffRoles.Build(sources);

        AssertThat(roles.Count).IsEqual(2);
        AssertThat(roles["cashier"].DisplayName).IsEqual("Cashier");
        AssertThat(roles["stocker"].DisplayName).IsEqual("Stocker");
    }

    [TestCase]
    public void A_missing_source_is_skipped()
    {
        var roles = StaffRoles.Build([null, StaffKit.Source("cashier", "Cashier")]);

        AssertThat(roles.Keys.ToList()).IsEqual(new System.Collections.Generic.List<string> { "cashier" });
    }

    [TestCase]
    public void No_sources_give_no_roles()
    {
        AssertThat(StaffRoles.Build([]).Count).IsEqual(0);
    }

    [TestCase]
    public void A_role_carries_every_authored_field()
    {
        var role = StaffRoles.From(StaffKit.Source("cashier", "Cashier"));

        AssertThat(role).IsEqual(new StaffRole("cashier", "Cashier", "staff_cashier", 10, 1, 1f, 1f, 1f));
    }
}
