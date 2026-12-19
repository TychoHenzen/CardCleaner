using System;
using System.Collections.Generic;
using System.Linq;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

internal sealed class TrayLayout : ITrayLayout
{
    private readonly List<Entry> _entries = new();

    public TrayLaid Lay(IReadOnlyList<CheckoutItem> items, IReadOnlyList<IStockLook?> looks,
        int spotCount)
    {
        var placements = new List<TrayPlacement>();
        var stacked = new float[Math.Max(spotCount, 1)];
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var spot = spotCount == 0 ? 0 : item.Id % spotCount;
            var look = index < looks.Count ? looks[index] : null;
            var height = CheckoutPropRules.SizeOf(look?.Size).Y;
            placements.Add(new TrayPlacement(item.Id, spot, stacked[spot], look, spotCount > 0));
            _entries.Add(new Entry(item.Id, spot, height) { Rest = stacked[spot] });
            stacked[spot] += height + TrayLayouts.StackGap;
        }

        var spare = looks.Skip(items.Count).OfType<IStockLook>().ToList();
        return new TrayLaid(placements, spare);
    }

    public TrayScan? Scan(int itemId)
    {
        if (_entries.FirstOrDefault(entry => entry.ItemId == itemId) is not { } bagged)
            return null;

        var drop = bagged.Height + TrayLayouts.StackGap;
        var settles = new List<TraySettle>();
        foreach (var above in _entries.Where(entry =>
                     entry.Spot == bagged.Spot && !entry.Scanned && entry.Rest > bagged.Rest))
        {
            above.Rest -= drop;
            settles.Add(new TraySettle(above.ItemId, drop));
        }

        bagged.Scanned = true;
        return new TrayScan(settles);
    }

    public void Clear() => _entries.Clear();

    private sealed class Entry(int itemId, int spot, float height)
    {
        public int ItemId { get; } = itemId;
        public int Spot { get; } = spot;
        public float Height { get; } = height;
        public float Rest { get; set; }
        public bool Scanned { get; set; }
    }
}
