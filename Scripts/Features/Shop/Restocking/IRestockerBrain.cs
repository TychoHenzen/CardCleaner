using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Staff;

namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>
///     The hired restocker's decisions as plain state. While it is hired, the shop is open and the tree is not
///     paused, it takes a pack or booster from a storage rack (or off the floor) to a product-shelf slot with room (a
///     booster may top up a booster stack), or sets a box down at a product shelf and unpacks it there.
///     <see cref="RestockPlanner" /> decides each move and <see cref="RestockerJob" /> tracks the walk. Idle, it
///     returns to where the scene placed it. The <c>Restocker</c> node holds it, builds it with
///     <see cref="RestockerBrains" /> and steps it each physics frame.
/// </summary>
public interface IRestockerBrain
{
    /// <summary>The engine side. Nothing happens until it is set.</summary>
    IRestockerWorld? World { get; set; }

    /// <summary>The staff that say whether the restocker is hired.</summary>
    IStaffService? Staff { get; set; }

    /// <summary>Says whether the shop is open.</summary>
    IShopDayService? Day { get; set; }

    /// <summary>Seconds between two scans while idle.</summary>
    float ScanSeconds { get; set; }

    /// <summary>Free product-shelf seats needed before a box is unpacked (see <see cref="RestockPlanner" />).</summary>
    int BoxUnpackThreshold { get; set; }

    /// <summary>The job phase.</summary>
    RestockerPhase Phase { get; }

    /// <summary>True while the restocker role is hired.</summary>
    bool Hired { get; }

    /// <summary>Advances the restocker by one physics step (a restocker body steps it each frame).</summary>
    void Advance(double delta);

    /// <summary>
    ///     Sets what it carries down at its feet, unfrozen, where the next scan finds it as a loose source, and
    ///     forgets its walk, so nothing stays parked in a hidden hand.
    /// </summary>
    void StandDown();
}
