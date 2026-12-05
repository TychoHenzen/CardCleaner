namespace CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;

/// <summary>
/// Measures how strongly a candidate tile extends existing regions around a cell.
/// </summary>
internal static class CoherenceNeighborScanner
{
    internal static CoherenceNeighborScan Scan(WfcConstraintContext context, RegionTracker? regionTracker)
    {
        // A grid measures the sizes of the same-tile regions among the cell's face neighbors.
        if (context.Topology is WfcGrid grid)
            return ScanGrid(context, grid, regionTracker!);

        // Non-grid topology: the same-type count stands in for the region size (a mesh simplification).
        return new CoherenceNeighborScan(
            context.CountSameTypeNeighbors(),
            context.NeighborInfo?.HasCollapsedNeighbor ?? context.Topology.HasCollapsedNeighbor(context.CellId));
    }

    private static CoherenceNeighborScan ScanGrid(
        WfcConstraintContext context,
        WfcGrid grid,
        RegionTracker regionTracker)
    {
        var largestMatchingRegion = 0;
        var hasAnyCollapsedNeighbor = false;
        var position = grid.CellIdToPosition(context.CellId);

        foreach (var neighbor in grid.GetNeighbors(position))
        {
            var neighborTile = grid.GetCollapsedTileAt(neighbor);
            if (neighborTile == null)
                continue;

            hasAnyCollapsedNeighbor = true;
            if (neighborTile != context.TileId)
                continue;

            var regionSize = regionTracker.GetRegionSize(neighbor);
            if (regionSize > largestMatchingRegion)
                largestMatchingRegion = regionSize;
        }

        return new CoherenceNeighborScan(largestMatchingRegion, hasAnyCollapsedNeighbor);
    }
}
