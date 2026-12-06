using System.Collections.Generic;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;

namespace CardCleaner.Tests.Features.Worldgen.Wfc.Constraints.Spatial;

[TestSuite]
public class CoherenceNeighborScannerTest
{
    private WfcNeighborListTopology _star = null!;

    [BeforeTest]
    public void Setup()
    {
        _star = new WfcNeighborListTopology(
            new[] { new[] { 1, 2, 3 }, new[] { 0 }, new[] { 0 }, new[] { 0 } }, new[] { "grass", "dirt" });
    }

    [TestCase]
    public void Scan_WithNeighborInfo_ReturnsThePrecomputedValues()
    {
        var none = new Dictionary<int, string>();
        var context = new WfcConstraintContext
        {
            CellId = 0, TileId = "grass", Topology = _star,
            NeighborInfo = new CollapsedNeighborInfo
            {
                Neighbors = none, WindowNeighbors = none, SameTypeCount = 3, HasCollapsedNeighbor = true
            }
        };

        var scan = CoherenceNeighborScanner.Scan(context, null);

        AssertInt(scan.LargestMatchingRegion).IsEqual(3);
        AssertBool(scan.HasAnyCollapsedNeighbor).IsTrue();
    }

    [TestCase]
    public void Scan_WithoutNeighborInfo_CountsNeighborsCollapsedToTheTile()
    {
        _star.GetCell(1).CollapseTo("grass");
        _star.GetCell(2).CollapseTo("dirt");
        _star.GetCell(3).CollapseTo("grass");

        var scan = ScanCenter("grass");

        AssertInt(scan.LargestMatchingRegion).IsEqual(2);
        AssertBool(scan.HasAnyCollapsedNeighbor).IsTrue();
    }

    [TestCase]
    public void Scan_WithOnlyAnotherTileCollapsed_ReportsACollapsedNeighbor()
    {
        _star.GetCell(2).CollapseTo("dirt");

        var scan = ScanCenter("grass");

        AssertInt(scan.LargestMatchingRegion).IsEqual(0);
        AssertBool(scan.HasAnyCollapsedNeighbor).IsTrue();
    }

    [TestCase]
    public void Scan_WithNothingCollapsed_ReportsNoCollapsedNeighbor()
    {
        var scan = ScanCenter("grass");

        AssertInt(scan.LargestMatchingRegion).IsEqual(0);
        AssertBool(scan.HasAnyCollapsedNeighbor).IsFalse();
    }

    private CoherenceNeighborScan ScanCenter(string tileId)
    {
        var context = new WfcConstraintContext { CellId = 0, TileId = tileId, Topology = _star };
        return CoherenceNeighborScanner.Scan(context, null);
    }
}
