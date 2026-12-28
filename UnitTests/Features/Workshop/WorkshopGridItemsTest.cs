using System.Linq;
using CardCleaner.Scripts.Features.Workshop.Models;
using Godot;

namespace CardCleaner.Tests.Features.Workshop;

/// <summary>The cells the workshop grid fills for a layout.</summary>
[TestSuite]
public class WorkshopGridItemsTest
{
    [TestCase]
    public void EveryWallCellIsFilledThenEveryLintelCellOnTheWallLayer()
    {
        var layout = WorkshopHallLayout.Default;

        var items = layout.GridItems().ToList();

        AssertThat(items.Count).IsEqual(layout.Walls.Count + layout.Lintels.Count);
        AssertBool(items.All(i => i.Cell.Y == WorkshopHallLayout.WallLayer)).IsTrue();
        AssertBool(items.Take(layout.Walls.Count).All(i =>
            i.Item == WorkshopHallLayout.WallItem && layout.Walls.Contains(new Vector2I(i.Cell.X, i.Cell.Z))))
            .IsTrue();
        AssertBool(items.Skip(layout.Walls.Count).All(i =>
            i.Item == WorkshopHallLayout.LintelItem && layout.Lintels.Contains(new Vector2I(i.Cell.X, i.Cell.Z))))
            .IsTrue();
    }
}
