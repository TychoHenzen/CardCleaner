using System;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Models;

/// <summary>Text and decisions of the world map screen: its status line, grid map, tiles and loot row.</summary>
[TestSuite]
public class WorldMapSheetTest
{
    [TestCase]
    public static void EachSessionStateGivesItsStatusLine()
    {
        AssertThat(WorldMapSheet.StatusFor(SessionState.GeneratingMap)).IsEqual("Generating map...");
        AssertThat(WorldMapSheet.StatusFor(SessionState.Exploring)).IsEqual("Exploring map...");
        AssertThat(WorldMapSheet.StatusFor(SessionState.InCombat)).IsEqual("Combat started!");
        AssertThat(WorldMapSheet.StatusFor(SessionState.GeneratingLoot)).IsEqual("Generating loot...");
        AssertThat(WorldMapSheet.StatusFor(SessionState.SessionComplete)).IsEqual("Session complete!");
        AssertThat(WorldMapSheet.StatusFor(SessionState.WaitingForCards)).IsEqual("Status: WaitingForCards");
    }

    [TestCase]
    public static void AFinishedFightSaysWhoWon()
    {
        AssertThat(WorldMapSheet.CombatEndStatus(true)).IsEqual("Victory! Generating loot...");
        AssertThat(WorldMapSheet.CombatEndStatus(false)).IsEqual("Defeat!");
    }

    [TestCase]
    public static void TheStartMessageCountsSeedCardsAndAbilities()
    {
        AssertThat(WorldMapSheet.StartMessage(3, 2))
            .IsEqual("Initializing simple map screen with 3 seed card(s) and 2 abilities");
    }

    [TestCase]
    public static void AGridMapPassesAndAnyOtherMapThrows()
    {
        var grid = Substitute.For<IGridGeneratedMap>();

        AssertThat(WorldMapSheet.RequireGridMap(grid)).IsSame(grid);
        AssertThrown(() => WorldMapSheet.RequireGridMap(Substitute.For<IGeneratedMap>()))
            .IsInstanceOf<InvalidOperationException>()
            .HasMessage("The session's generator returned no grid map");
    }

    [TestCase]
    public static void ThePathAndTheTargetBecomeGridTiles()
    {
        var grid = Substitute.For<IGridMapData>();
        grid.CellIdToPosition(Arg.Any<int>()).Returns(call => new Vector2I(call.Arg<int>(), 0));

        var (path, target) = WorldMapSheet.PathTiles(grid, [4, 5], 9);
        var (_, noTarget) = WorldMapSheet.PathTiles(grid, [], null);

        AssertThat(path.ToArray()).ContainsExactly(new Vector2I(4, 0), new Vector2I(5, 0));
        AssertThat(target).IsEqual(new Vector2I(9, 0));
        AssertThat(noTarget).IsNull();
    }

    [TestCase]
    public static void ThePlayerTokenSitsAtTheCentreOfTheTileTheWorldPositionIsOn()
    {
        var grid = Substitute.For<IGridMapData>();
        grid.WorldToGrid(new Vector2(1.5f, 2.5f)).Returns(new Vector2I(3, 4));

        var position = WorldMapSheet.PlayerTokenPosition(grid, new Vector2(1.5f, 2.5f), 16);

        AssertThat(position).IsEqual(new Vector2(56, 72));
    }

    [TestCase]
    public static void LootCardsLieInARowAlongTheLootPointsXAxis()
    {
        var lootPoint = new Transform3D(Basis.Identity, new Vector3(1, 2, 3));

        var origins = WorldMapSheet.LootCardOrigins(lootPoint, 3);

        AssertThat(origins.ToArray())
            .ContainsExactly(new Vector3(1, 2, 3), new Vector3(1.5f, 2, 3), new Vector3(2, 2, 3));
    }
}
