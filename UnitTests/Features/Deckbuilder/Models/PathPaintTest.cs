using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Models;

/// <summary>The exploration path overlay erases the cells it painted before it paints the next path.</summary>
[TestSuite]
public class PathPaintTest
{
    private static readonly Vector2I[] Path = [new(1, 1), new(2, 1)];

    [TestCase]
    public static void TheFirstPathErasesNothingAndPaintsPathCellsThenTheTarget()
    {
        var repaint = PathPaints.Create().Replace(Path, new Vector2I(3, 1));

        AssertThat(repaint.Erase.Count).IsEqual(0);
        AssertThat(repaint.Paint.Select(cell => (cell.Cell, cell.TileId)).ToArray()).ContainsExactly(
            (new Vector2I(1, 1), "debug_path"), (new Vector2I(2, 1), "debug_path"),
            (new Vector2I(3, 1), "debug_target"));
    }

    [TestCase]
    public static void TheNextPathErasesEveryCellTheLastOneTouched()
    {
        var paint = PathPaints.Create();
        paint.Replace(Path, new Vector2I(3, 1));

        var repaint = paint.Replace([new Vector2I(5, 5)], null);

        AssertThat(repaint.Erase.ToArray()).ContainsExactlyInAnyOrder(
            new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(3, 1));
        AssertThat(repaint.Paint.Count).IsEqual(1);
    }

    [TestCase]
    public static void ForgettingTheCellsStopsTheNextPathErasingThem()
    {
        var paint = PathPaints.Create();
        paint.Replace(Path, null);

        paint.Forget();

        AssertThat(paint.Replace(Path, null).Erase.Count).IsEqual(0);
    }
}
