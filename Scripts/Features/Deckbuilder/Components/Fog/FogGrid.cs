using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

internal sealed class FogGrid : IFogGrid
{
    private readonly Dictionary<int, FogState> _states = new();
    private readonly HashSet<int> _currentlyVisible = new();
    private readonly HashSet<int> _seen = new();
    private int _cellCount;

    public int CellCount => _cellCount;

    public IReadOnlySet<int> CurrentlyVisibleCells => _currentlyVisible;

    public IReadOnlySet<int> SeenCells => _seen;

    public void Cover(int width, int height)
    {
        Clear();
        _cellCount = width * height;
        for (var cellId = 0; cellId < _cellCount; cellId++)
            _states[cellId] = FogState.Hidden;
    }

    public void Clear()
    {
        _cellCount = 0;
        _states.Clear();
        _currentlyVisible.Clear();
        _seen.Clear();
    }

    public FogState GetState(int cellId) => _states.TryGetValue(cellId, out var state) ? state : FogState.Hidden;

    public IReadOnlyCollection<int> RevealAll()
    {
        var changed = new List<int>();
        for (var cellId = 0; cellId < _cellCount; cellId++)
        {
            if (_states[cellId] == FogState.Visible)
                continue;

            _states[cellId] = FogState.Visible;
            _seen.Add(cellId);
            _currentlyVisible.Add(cellId);
            changed.Add(cellId);
        }

        return changed;
    }

    public IReadOnlyCollection<int> HideAll()
    {
        var changed = new List<int>();
        for (var cellId = 0; cellId < _cellCount; cellId++)
        {
            if (_states[cellId] == FogState.Hidden)
                continue;

            _states[cellId] = FogState.Hidden;
            changed.Add(cellId);
        }

        _currentlyVisible.Clear();
        _seen.Clear();
        return changed;
    }

    public IReadOnlyCollection<int> Apply(IReadOnlySet<int> seenCellIds, IReadOnlySet<int> visibleCellIds)
    {
        var changed = new List<int>();
        for (var cellId = 0; cellId < _cellCount; cellId++)
        {
            var newState = StateOf(cellId, seenCellIds, visibleCellIds);
            if (newState == FogState.Visible)
                _currentlyVisible.Add(cellId);
            else
                _currentlyVisible.Remove(cellId);

            if (newState != FogState.Hidden)
                _seen.Add(cellId);

            if (newState == _states[cellId])
                continue;

            _states[cellId] = newState;
            changed.Add(cellId);
        }

        return changed;
    }

    private static FogState StateOf(int cellId, IReadOnlySet<int> seenCellIds, IReadOnlySet<int> visibleCellIds)
    {
        if (visibleCellIds.Contains(cellId))
            return FogState.Visible;

        return seenCellIds.Contains(cellId) ? FogState.Revealed : FogState.Hidden;
    }
}
