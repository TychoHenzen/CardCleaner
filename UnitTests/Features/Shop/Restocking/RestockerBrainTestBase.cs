using CardCleaner.Scripts.Features.Shop.Restocking;
using CardCleaner.Scripts.Features.Shop.Staff;

namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>The scripted world, hired restocker and open shop that the restocker brain suites share.</summary>
public abstract class RestockerBrainTestBase
{
    private protected const double Tick = 0.6;

    private protected FakeRestockerWorld _world = null!;
    private protected IRestockerBrain _brain = null!;
    private protected FakeStaffService _staff = null!;
    private protected FakeShopDayService _day = null!;

    [BeforeTest]
    public void Setup()
    {
        _world = new FakeRestockerWorld();
        _staff = new FakeStaffService(StaffDefaults.Restocker());
        _staff.HiredIds.Add(StaffRoleIds.Restocker);
        _day = new FakeShopDayService { IsOpen = true };
        _brain = RestockerBrains.Create();
        _brain.Staff = _staff;
        _brain.Day = _day;
        _brain.World = _world;
    }
}
