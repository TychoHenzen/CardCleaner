using System.Collections.Generic;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh;

/// <summary>
/// EnemyMarkers: which marker belongs to a cell, and which markers show.
/// </summary>
[TestSuite]
public class EnemyMarkersTest
{
    [TestCase]
    public void TheIndexIsThePositionOfTheMarkerOnTheCell()
    {
        AssertThat(EnemyMarkers.IndexOf(new[] { 5, 2, 9 }, 9)).IsEqual(2);
        AssertThat(EnemyMarkers.IndexOf(new[] { 5, 2, 2 }, 2)).IsEqual(1);
    }

    [TestCase]
    public void ACellWithNoMarkerHasNoIndex()
    {
        AssertThat(EnemyMarkers.IndexOf(new[] { 5, 2 }, 7)).IsEqual(-1);
        AssertThat(EnemyMarkers.IndexOf(new int[0], 0)).IsEqual(-1);
    }

    [TestCase]
    public void OnlyMarkersOnCellsInSightShow()
    {
        var fog = new IrregularMeshFogOfWar(new IrregularMeshMapData(IrregularTestMeshes.TwoByTwo()));
        fog.UpdateVisibility(new HashSet<int> { 0, 1, 2 }, new HashSet<int> { 1 });

        var visibility = EnemyMarkers.Visibility(new[] { 0, 1, 3 }, fog);

        AssertThat(visibility).ContainsExactly(false, true, false);
    }
}
