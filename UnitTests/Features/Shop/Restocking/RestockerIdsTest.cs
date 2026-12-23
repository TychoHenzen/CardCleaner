using CardCleaner.Scripts.Features.Shop.Restocking;

namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>The planner's ids: counted up in the order nodes are first seen, and kept across scans.</summary>
[TestSuite]
public class RestockerIdsTest
{
    [TestCase]
    public void Ids_follow_the_order_nodes_are_first_seen()
    {
        var ids = new RestockerIds();

        AssertThat(ids.For(900)).IsEqual(0);
        AssertThat(ids.For(100)).IsEqual(1);
        AssertThat(ids.For(500)).IsEqual(2);
    }

    [TestCase]
    public void A_node_keeps_its_id_when_an_earlier_one_leaves()
    {
        var ids = new RestockerIds();
        ids.For(900);
        var second = ids.For(100);

        // The first node is gone, so the next scan asks only for the second.
        AssertThat(ids.For(100)).IsEqual(second);
        AssertThat(ids.For(500)).IsEqual(2);
    }
}
