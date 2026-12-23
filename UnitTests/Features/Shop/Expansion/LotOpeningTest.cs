using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Expansion;

namespace CardCleaner.Tests.Features.Shop.Expansion;

[TestSuite]
public class LotOpeningTest
{
    [TestCase]
    public void ALatchOpensOnceAndStaysOpen()
    {
        IOpenLatch latch = LotOpening.CreateLatch();
        AssertThat(latch.IsOpen).IsFalse();

        AssertThat(latch.TryOpen()).IsTrue();
        AssertThat(latch.TryOpen()).IsFalse();
        AssertThat(latch.IsOpen).IsTrue();
    }

    [TestCase]
    public void ALotAlreadyOwnedOpensAtStart()
    {
        var owned = new HashSet<string>(StringComparer.Ordinal) { "side_wing_1" };

        AssertThat(LotOpening.OpensAtStart(owned, "side_wing_1")).IsTrue();
        AssertThat(LotOpening.OpensAtStart(owned, "other")).IsFalse();
    }

    [TestCase]
    public void OnlyTheViewsOwnLotOpensIt()
    {
        AssertThat(LotOpening.OpensFor("side_wing_1", "side_wing_1")).IsTrue();
        AssertThat(LotOpening.OpensFor("side_wing_1", "other")).IsFalse();
    }

    [TestCase]
    public void AViewWithNoWallNamesItself()
    {
        AssertThat(LotOpening.MissingWallMessage("LotView")).Contains("LotView").Contains("SealingWall");
    }
}
