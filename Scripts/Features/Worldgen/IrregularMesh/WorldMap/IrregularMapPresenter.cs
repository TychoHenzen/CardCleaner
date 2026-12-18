using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// What the irregular screen shows of one session: the map view and the player sprite. A plain
/// <see cref="IMapStepDirector"/> decides how every move shows (a smooth step from cell to cell, fog waiting for the
/// player, each move reported once); this class applies its requests to the nodes and reports what they did.
/// </summary>
internal sealed class IrregularMapPresenter
{
    private readonly IMapStepDirector _director;

    private WorldMapSession? _view;

    // stepShown gets the cell and world position of each move once the player shows there.
    internal IrregularMapPresenter(SessionViewLink link, Action<int, Vector2> stepShown)
    {
        _director = MapStepDirectors.Create(() => link.OwnsSession);
        _director.MoveRequested += cell => _view?.Movement?.MoveToCell(cell);
        _director.TeleportRequested += cell => _view?.Movement?.TeleportToCell(cell);
        _director.PlayerPlaced += PlaceSprite;
        _director.FogUpdateRequested += (seen, visible) => _view?.FogOfWar?.UpdateVisibility(seen, visible);
        _director.EnemyRemoveRequested += cell => _view?.RemoveEnemyAt(cell);
        _director.StepShown += stepShown;
        _director.StepReported += link.ReportStepShown;
    }

    internal Sprite2D? PlayerSprite { get; set; }

    internal IIrregularMesh? Mesh { get; private set; }

    internal IMapData? MapData { get; private set; }

    internal IrregularMeshFogOfWar? FogOfWar => _view?.FogOfWar;

    internal bool HasView => _view != null;

    internal void ShowMap(IMeshGeneratedMap map, WorldMapSettings settings)
    {
        CloseView();
        Mesh = map.RawMesh;
        var view = new WorldMapSession(settings, map);
        _view = view;
        MapData = view.MapData;

        var startCell = view.Build();
        if (view.Movement is { } movement)
        {
            movement.PositionUpdated += _director.PositionUpdated;
            movement.MovementCompleted += OnMovementCompleted;
        }

        _director.Open(view.MapData, view.Movement?.Cursor, view.FogOfWar != null);
        PlaceSprite(view.MapData.GetCellCenter(startCell));
        GD.Print($"[IrregularWorldMapScreen] {IrregularMapScreenSheet.MapShownText(map.RawMesh)}");
    }

    internal void CloseView()
    {
        if (_view?.Movement is { } movement)
        {
            movement.PositionUpdated -= _director.PositionUpdated;
            movement.MovementCompleted -= OnMovementCompleted;
        }

        _view?.Close();
        _view = null;
        Mesh = null;
        MapData = null;
        _director.Close();
    }

    internal void RevealAll() => _view?.RevealAll();

    internal void ReleaseSession() => _director.ReleaseSession();

    internal void OnPlayerMoved(Vector2 worldPos) => _director.PlayerMoved(worldPos);

    internal void OnVisibilityUpdated(IReadOnlySet<int> seenCells, IReadOnlySet<int> visibleCells) =>
        _director.VisibilityUpdated(seenCells, visibleCells);

    internal void OnEnemyDefeated(int cellId) => _director.EnemyDefeated(cellId);

    private void OnMovementCompleted(int cellId, Vector2 worldPos) => _director.MovementCompleted(cellId);

    private void PlaceSprite(Vector2 worldPos)
    {
        if (PlayerSprite != null)
            PlayerSprite.Position = worldPos;
    }
}
