using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Models.EffectBaking;

namespace CardCleaner.Scripts.Features.Card.Services;

// TMap comes first, as class?: the quality gate reads a bare class constraint with a clause after it as a type.
internal sealed class BakeScheduler<TArt, TMap> : IBakeScheduler<TArt, TMap> where TMap : class? where TArt : class
{
    // A readback costs about 1.5 ms (up to 10 ms) on Forward+, so a burst of new art is spread over frames.
    private const int MaxReadbacksPerFrame = 2;

    private readonly Func<TArt, Task<CardEffectNormalMap>?> _startBake;
    private readonly Func<CardEffectNormalMap, TMap> _makeMap;
    private readonly Action<TArt, Exception?> _onFailed;
    private readonly ConditionalWeakTable<TArt, Entry> _entries = new();
    private readonly Queue<Entry> _toRead = new();
    private readonly List<Entry> _baking = [];

    public BakeScheduler(
        Func<TArt, Task<CardEffectNormalMap>?> startBake,
        Func<CardEffectNormalMap, TMap> makeMap,
        Action<TArt, Exception?> onFailed)
    {
        _startBake = startBake;
        _makeMap = makeMap;
        _onFailed = onFailed;
    }

    public bool Request(TArt art, Action<TMap> onReady)
    {
        if (_entries.TryGetValue(art, out var entry) && entry.Map != null)
        {
            onReady(entry.Map);
            return false;
        }

        var queued = entry == null;
        if (entry == null)
        {
            entry = new Entry(art);
            _entries.Add(art, entry);
            _toRead.Enqueue(entry);
        }

        entry.Waiting.Add(onReady);
        return queued;
    }

    public bool Pump()
    {
        foreach (var entry in _baking.FindAll(entry => entry.Bake!.IsCompleted))
        {
            _baking.Remove(entry);
            Finish(entry);
        }

        for (var read = 0; read < MaxReadbacksPerFrame && _toRead.Count > 0; read++)
            StartBake(_toRead.Dequeue());

        return _toRead.Count > 0 || _baking.Count > 0;
    }

    public void Cancel()
    {
        // Without this a later request would join an entry that no pass finishes.
        foreach (var entry in _toRead.Concat(_baking))
            _entries.Remove(entry.Art);

        _toRead.Clear();
        _baking.Clear();
    }

    private void StartBake(Entry entry)
    {
        entry.Bake = _startBake(entry.Art);
        if (entry.Bake == null)
            _entries.Remove(entry.Art);
        else
            _baking.Add(entry);
    }

    private void Finish(Entry entry)
    {
        if (!entry.Bake!.IsCompletedSuccessfully)
        {
            _onFailed(entry.Art, entry.Bake.Exception);
            _entries.Remove(entry.Art);
            return;
        }

        entry.Map = _makeMap(entry.Bake.Result);
        entry.Bake = null;
        foreach (var onReady in entry.Waiting)
            onReady(entry.Map);
        entry.Waiting.Clear();
    }

    private sealed class Entry(TArt art)
    {
        public TArt Art { get; } = art;
        public TMap? Map { get; set; }
        public List<Action<TMap>> Waiting { get; } = [];
        public Task<CardEffectNormalMap>? Bake { get; set; }
    }
}
