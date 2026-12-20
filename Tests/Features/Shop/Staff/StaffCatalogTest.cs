using System.Collections.Generic;
using System.Linq;
using Godot;
using CardCleaner.Scripts.Features.Shop.Staff;

namespace CardCleaner.Tests.Features.Shop.Staff;

[TestSuite]
[RequireGodotRuntime]
public class StaffCatalogTest
{
    private const string ShippedCatalogPath =
        "res://Data/Shop/StaffCatalog.tres";

    [TestCase]
    public static void Shipped_catalog_has_the_cashier_then_the_restocker_with_default_values()
    {
        var roles = GD.Load<StaffCatalog>(ShippedCatalogPath).ToRoles();

        AssertThat(roles.Count).IsEqual(2);
        AssertThat(roles.Keys.ToList())
            .IsEqual(new List<string> { StaffDefaults.CashierId, StaffDefaults.RestockerId });
        AssertThat(roles[StaffDefaults.CashierId]).IsEqual(StaffDefaults.Cashier());
        AssertThat(roles[StaffDefaults.RestockerId]).IsEqual(StaffDefaults.Restocker());
    }
}
