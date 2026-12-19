
namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>What the restocker does with a container it carries and cannot shelve: put it back, or set it down.</summary>
[TestSuite]
public class RestockerBrainPutBackTest : RestockerBrainTestBase
{
    [TestCase]
    public void A_carried_pack_with_no_free_slot_walks_to_a_rack_level_and_is_shelved_there()
    {
        _world.Carrying = true;

        _brain.Advance(Tick);
        AssertThat(_world.Calls).Contains("beginputback");
        AssertThat(_world.Calls).Contains($"walkto:{FakeRestockerWorld.RackPoint.X}");

        _world.Arrive();

        AssertThat(_world.Count("finishputback")).IsEqual(1);
        AssertThat(_world.Count("setdown")).IsEqual(0);
    }

    [TestCase]
    public void The_put_back_walk_blocks_further_scans_until_it_ends()
    {
        _world.Carrying = true;
        _brain.Advance(Tick);

        _brain.Advance(Tick);

        AssertThat(_world.Count("gather")).IsEqual(1);
        AssertThat(_world.Count("walk")).IsEqual(2);
    }

    [TestCase]
    public void A_carried_pack_with_no_rack_level_is_set_down()
    {
        _world.Carrying = true;
        _world.RackStandPoint = null;

        _brain.Advance(Tick);

        AssertThat(_world.Count("setdown")).IsEqual(1);
        AssertThat(_world.Count("walkto")).IsEqual(0);
    }

    [TestCase]
    public void A_rack_level_that_refuses_the_pack_sets_it_down()
    {
        _world.Carrying = true;
        _world.FinishWorks = false;
        _brain.Advance(Tick);

        _world.Arrive();

        AssertThat(_world.Count("setdown")).IsEqual(1);
    }

    [TestCase]
    public void A_blocked_put_back_walk_still_tries_to_shelve()
    {
        _world.Carrying = true;
        _brain.Advance(Tick);

        _world.Block();

        AssertThat(_world.Count("finishputback")).IsEqual(1);
    }
}
