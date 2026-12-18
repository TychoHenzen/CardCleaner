using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// The irregular screen's sheet: status text, step text, the map check and the loot row.
/// </summary>
[TestSuite]
public class IrregularMapScreenSheetTest
{
    [TestCase]
    public void EachSessionStateThatShowsTextHasItsStatusLine()
    {
        AssertThat(IrregularMapScreenSheet.StatusText(SessionState.GeneratingMap)).IsEqual("Generating map...");
        AssertThat(IrregularMapScreenSheet.StatusText(SessionState.Exploring)).IsEqual("Exploring map...");
        AssertThat(IrregularMapScreenSheet.StatusText(SessionState.InCombat)).IsEqual("Combat started!");
        AssertThat(IrregularMapScreenSheet.StatusText(SessionState.GeneratingLoot)).IsEqual("Generating loot...");
        AssertThat(IrregularMapScreenSheet.StatusText(SessionState.SessionComplete)).IsEqual("Session complete!");
    }

    [TestCase]
    public void AStateWithNoTextLeavesTheStatusAlone()
    {
        AssertThat(IrregularMapScreenSheet.StatusText(SessionState.WaitingForCards)).IsNull();
    }

    [TestCase]
    public void AStepNamesTheCellAndItsPositionToOneDecimal()
    {
        AssertThat(IrregularMapScreenSheet.StepText(4, new Vector2(1.26f, 2f))).StartsWith("Cell: 4 Pos: (1");
    }

    [TestCase]
    public void AMeshMapIsAccepted()
    {
        var map = Substitute.For<IMeshGeneratedMap>();

        AssertThat(IrregularMapScreenSheet.RequireMeshMap(map)).IsSame(map);
    }

    [TestCase]
    public void AnyOtherMapThrows()
    {
        var map = Substitute.For<IGeneratedMap>();

        AssertThrown(() => IrregularMapScreenSheet.RequireMeshMap(map))
            .IsInstanceOf<InvalidOperationException>()
            .HasMessage("The session's generator returned no irregular mesh map");
    }

    [TestCase]
    public void LootCardsLieInARowAlongTheLootPointsXAxis()
    {
        var lootPoint = new Transform3D(Basis.Identity.Rotated(Vector3.Up, Mathf.Pi / 2), new Vector3(1, 2, 3));

        var origins = IrregularMapScreenSheet.LootOrigins(lootPoint, 3);

        AssertThat(origins.Length).IsEqual(3);
        AssertThat(origins[0]).IsEqual(new Vector3(1, 2, 3));
        var step = lootPoint.Basis.Orthonormalized().X * IrregularMapScreenSheet.LootCardSpacing;
        AssertThat(origins[2].DistanceTo(new Vector3(1, 2, 3) + step * 2)).IsEqualApprox(0f, 0.0001f);
    }

    [TestCase]
    public void NoLootMakesNoRow()
    {
        AssertThat(IrregularMapScreenSheet.LootOrigins(Transform3D.Identity, 0).Length).IsEqual(0);
    }

    [TestCase]
    public void ShowingAMapLogsItsStatistics()
    {
        var text = IrregularMapScreenSheet.MapShownText(IrregularTestMeshes.TwoByTwo());

        AssertThat(text).StartsWith("Showing map: ");
    }
}
