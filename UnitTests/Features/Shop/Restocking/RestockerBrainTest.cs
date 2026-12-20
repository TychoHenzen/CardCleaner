using CardCleaner.Scripts.Features.Shop.Restocking;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>
///     The restocker's decisions over a scripted world: when it scans, what it fetches and where it goes, and what it
///     does when the shop closes, the tree pauses, the restocker is dismissed or a target goes missing.
/// </summary>
[TestSuite]
public class RestockerBrainTest : RestockerBrainTestBase
{
    [TestCase]
    public void Idle_restocker_scans_after_the_scan_interval_and_walks_to_the_source()
    {
        _world.OfferOnePack();

        _brain.Advance(0.2);
        AssertThat(_world.Count("gather")).IsEqual(0);

        _brain.Advance(0.4);

        AssertThat(_world.Count("gather")).IsEqual(1);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.ToSource);
        AssertThat(_world.Calls).Contains($"walkto:{FakeRestockerWorld.SourcePoint.X}");
    }

    [TestCase]
    public void A_pack_goes_from_the_source_to_the_shelf_and_the_job_ends()
    {
        _world.OfferOnePack();
        _brain.Advance(Tick);

        _world.Arrive();
        AssertThat(_world.Count("take")).IsEqual(1);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.ToShelf);
        AssertThat(_world.Calls).Contains($"walkto:{FakeRestockerWorld.SlotPoint.X}");

        _world.Arrive();
        AssertThat(_world.Count("shelve")).IsEqual(1);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
    }

    [TestCase]
    public void The_walk_runs_each_step_while_a_job_is_on_and_not_while_idle()
    {
        _world.OfferOnePack();
        _brain.Advance(0.1);
        AssertThat(_world.Count("walk")).IsEqual(0);

        _brain.Advance(Tick);
        _brain.Advance(0.1);

        AssertThat(_world.Count("walk")).IsEqual(2);
    }

    [TestCase]
    public void Closed_shop_leaves_the_restocker_where_it_stands()
    {
        _world.OfferOnePack();
        _day.IsOpen = false;

        _brain.Advance(Tick);
        _brain.Advance(Tick);

        AssertThat(_world.Calls.Count).IsEqual(0);
    }

    [TestCase]
    public void Paused_tree_leaves_the_restocker_where_it_stands()
    {
        _world.OfferOnePack();
        _world.Paused = true;

        _brain.Advance(Tick);

        AssertThat(_world.Calls.Count).IsEqual(0);
    }

    [TestCase]
    public void Unhired_restocker_never_scans()
    {
        _world.OfferOnePack();
        _staff.HiredIds.Clear();

        _brain.Advance(Tick);

        AssertBool(_brain.Hired).IsFalse();
        AssertThat(_world.Calls.Count).IsEqual(0);
    }

    [TestCase]
    public void Without_a_world_nothing_happens()
    {
        _brain.World = null;

        _brain.Advance(Tick);

        AssertThat(_world.Calls.Count).IsEqual(0);
    }

    [TestCase]
    public void Nothing_to_restock_away_from_home_walks_home_once()
    {
        _world.Position = new Vector3(5f, 0f, 0f);
        _world.Home = Vector3.Zero;

        _brain.Advance(Tick);
        _brain.Advance(Tick);

        AssertThat(_world.Count("walkto")).IsEqual(1);
        AssertThat(_world.Calls).Contains("walkto:0");

        _world.Arrive();
        _world.Position = Vector3.Zero;
        _brain.Advance(Tick);
        AssertThat(_world.Count("walkto")).IsEqual(1);
    }

    [TestCase]
    public void Nothing_to_restock_at_home_stays_put()
    {
        _world.Position = new Vector3(0.5f, 0f, 0f);

        _brain.Advance(Tick);

        AssertThat(_world.Count("walkto")).IsEqual(0);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
    }

    [TestCase]
    public void A_source_that_cannot_be_taken_abandons_the_job_and_blocks_the_pair_for_a_while()
    {
        _world.OfferOnePack();
        _world.TakeWorks = false;
        _brain.Advance(Tick);

        _world.Arrive();

        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
        _brain.Advance(Tick);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
    }

    [TestCase]
    public void A_shelf_level_that_is_gone_abandons_the_job()
    {
        _world.OfferOnePack();
        _world.SlotStandPointValue = null;
        _brain.Advance(Tick);

        _world.Arrive();

        AssertThat(_world.Count("take")).IsEqual(1);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
    }

    [TestCase]
    public void A_shelf_that_refuses_the_pack_abandons_the_job()
    {
        _world.OfferOnePack();
        _world.ShelveWorks = false;
        _brain.Advance(Tick);
        _world.Arrive();

        _world.Arrive();

        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
    }

    [TestCase]
    public void A_blocked_walk_during_a_job_abandons_it()
    {
        _world.OfferOnePack();
        _brain.Advance(Tick);

        _world.Block();

        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
    }

    // Every level of a shelf stands in one place, so a walk with no path blocks the shelf, not just the level.
    [TestCase]
    public void A_blocked_walk_keeps_the_unreachable_shelf_out_of_the_next_plan()
    {
        _world.OfferOnePackAndTwoLevelsOfOneShelf();
        _brain.Advance(Tick);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.ToSource);

        _world.Block();
        _brain.Advance(Tick);

        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
        AssertThat(_world.Count("walkto")).IsEqual(1);
    }

    [TestCase]
    public void A_carried_pack_whose_shelf_is_unreachable_goes_back_to_the_rack_instead_of_another_level()
    {
        _world.OfferOnePackAndTwoLevelsOfOneShelf();
        _world.Carrying = true;
        _brain.Advance(Tick);
        _world.Block();

        _brain.Advance(Tick);

        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
        AssertThat(_world.Count("beginputback")).IsEqual(1);
        AssertThat(_world.Calls).Contains($"walkto:{FakeRestockerWorld.RackPoint.X}");
    }

    [TestCase]
    public void StandDown_sets_the_load_down_and_drops_the_walk_without_blocking_the_pair()
    {
        _world.OfferOnePack();
        _brain.Advance(Tick);

        _brain.StandDown();

        AssertThat(_world.Count("setdown")).IsEqual(1);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
        _brain.Advance(Tick);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.ToSource);
    }
}
