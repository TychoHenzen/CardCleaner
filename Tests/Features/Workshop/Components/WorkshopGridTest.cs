using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Workshop.Components;
using CardCleaner.Scripts.Features.Workshop.Models;
using Godot;

namespace CardCleaner.Tests.Features.Workshop.Components;

/// <summary>
/// The workshop grid converts world positions to cells and back through its own transform, so it keeps
/// working when the grid is moved or turned.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WorkshopGridTest
{
    private const string GridScenePath = "res://Scenes/Workshop/WorkshopGrid.tscn";
    private const float Tolerance = 0.0001f;
    private const float CellEdge = 0.2f;

    private WorkshopGrid _grid = null!;
    private Node3D _parent = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _parent = new Node3D { Position = new Vector3(60f, 0f, -4f) };
        _grid = GD.Load<PackedScene>(GridScenePath).Instantiate<WorkshopGrid>();
        _parent.AddChild(_grid);
        AddNode(_parent);
        await ISceneRunner.SyncPhysicsFrame;
    }

    [TestCase]
    public void GridCoordinatesMatchGridMapForBoundariesAndNegativeCells()
    {
        var coordinates = new GridCoordinates(new Vector3(CellEdge, CellEdge, CellEdge));
        var gridMap = new GridMap { CellSize = new Vector3(CellEdge, CellEdge, CellEdge) };
        try
        {
            for (var i = -60; i <= 60; i++)
            {
                var onBoundary = new Vector3(i * CellEdge, -i * CellEdge, i * CellEdge * 0.5f);
                var inside = onBoundary + new Vector3(0.07f, -0.03f, 0.09f);

                AssertThat(coordinates.LocalToCell(onBoundary)).IsEqual(gridMap.LocalToMap(onBoundary));
                AssertThat(coordinates.LocalToCell(inside)).IsEqual(gridMap.LocalToMap(inside));
            }

            foreach (var cell in new[] { new Vector3I(30, -1, 4), new Vector3I(-9, 0, -12) })
                AssertThat(coordinates.CellToLocal(cell).IsEqualApprox(gridMap.MapToLocal(cell))).IsTrue();
        }
        finally
        {
            gridMap.Free();
        }
    }

    [TestCase]
    public void CoordinatesUseTheGridMapCellSize()
    {
        AssertThat(_grid.Coordinates.CellSize).IsEqual(_grid.CellSize);
    }

    [TestCase]
    public void WorldToCellAgreesWithGridMapThroughAMovedParent()
    {
        var worlds = new[]
        {
            new Vector3(66.1f, 0.05f, -4.0f), new Vector3(59.9f, -0.15f, -9.7f), new Vector3(85.3f, 0.5f, 3.3f)
        };
        foreach (var world in worlds)
            AssertThat(_grid.WorldToCell(world)).IsEqual(_grid.LocalToMap(_grid.ToLocal(world)));
    }

    [TestCase]
    public void CellToWorldRoundTripsThroughAMovedAndTurnedGrid()
    {
        _grid.Position = new Vector3(0.6f, 0f, -1.4f);
        _grid.RotationDegrees = new Vector3(0f, 90f, 0f);

        foreach (var cell in new[] { new Vector3I(30, -1, 0), new Vector3I(-4, 0, 12) })
        {
            var world = _grid.CellToWorld(cell);

            AssertThat(_grid.WorldToCell(world)).IsEqual(cell);
            AssertThat(world.IsEqualApprox(_grid.ToGlobal(_grid.MapToLocal(cell)))).IsTrue();
        }
    }

    [TestCase]
    public void WorldPositionOfABuiltCellMapsBackToThatCell()
    {
        foreach (var cell in _grid.GetUsedCells())
        {
            AssertThat(_grid.WorldToCell(_grid.CellToWorld(cell))).IsEqual(cell);
            break;
        }

        AssertBool(_grid.GetUsedCells().Count > 0).IsTrue();
    }

    [TestCase]
    public void FloorSlabTopAndWallCellBottomSitAtGroundLevelOfTheWorkshop()
    {
        var floor = _grid.GetNode<CollisionShape3D>("Floor/CollisionShape3D");
        var slabTop = floor.GlobalPosition.Y + ((BoxShape3D)floor.Shape).Size.Y / 2f;
        var wallCell = _grid.GetUsedCells()[0];

        AssertBool(Mathf.Abs(slabTop - _parent.Position.Y) < Tolerance).IsTrue();
        AssertBool(Mathf.Abs(_grid.CellToWorld(wallCell).Y - _grid.CellSize.Y / 2f - _parent.Position.Y) < Tolerance)
            .IsTrue();
    }
}
