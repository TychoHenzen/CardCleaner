using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Models.EffectBaking;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     Decides when each art's bevel map is read back, baked and handed out. One art is baked once however many
///     callers ask, and a burst of new art is spread over frames. It never touches the engine: a frame loop calls
///     <see cref="Pump" /> once a frame and supplies the readback and the texture as functions.
/// </summary>
public interface IBakeScheduler<TArt, TMap>
    where TArt : class
    where TMap : class
{
    /// <summary>
    ///     Hands the map of <paramref name="art" /> to <paramref name="onReady" />: at once when it is baked,
    ///     otherwise from <see cref="Pump" /> once it is. True when the request queued a new bake, so the frame loop
    ///     has to run.
    /// </summary>
    bool Request(TArt art, Action<TMap> onReady);

    /// <summary>Hands out finished maps and starts the next readbacks. False once nothing is left to do.</summary>
    bool Pump();

    /// <summary>Stops handing out maps; the bakes in flight finish on their own and are dropped.</summary>
    void Cancel();
}

/// <summary>Builds the <see cref="IBakeScheduler{TArt,TMap}" /> of the card art bevel maps.</summary>
public static class BakeSchedulers
{
    /// <param name="startBake">
    ///     Reads the art back on the main thread and starts its bake, or returns null when the art cannot be baked.
    /// </param>
    /// <param name="makeMap">Turns a finished bake into what callers get, on the main thread.</param>
    /// <param name="onFailed">Called with the art and the error of a bake that threw.</param>
    public static IBakeScheduler<TArt, TMap> Create<TArt, TMap>(
        Func<TArt, Task<CardEffectNormalMap>?> startBake,
        Func<CardEffectNormalMap, TMap> makeMap,
        Action<TArt, Exception?> onFailed)
        where TArt : class
        where TMap : class
    {
        return new BakeScheduler<TArt, TMap>(startBake, makeMap, onFailed);
    }
}

internal sealed class BakeScheduler<TArt, TMap>(
    Func<TArt, Task<CardEffectNormalMap>?> startBake,
    Func<CardEffectNormalMap, TMap> makeMap,
    Action<TArt, Exception?> onFailed) : IBakeScheduler<TArt, TMap>
    where TArt : class
    where TMap : class
{
    // A readback costs about 1.5 ms (up to 10 ms) on Forward+, so a burst of new art is spread over frames.
    private const int MaxReadbacksPerFrame = 2;

    private readonly ConditionalWeakTable<TArt, Entry> _entries = new();
    private readonly Queue<Entry> _toRead = new();
    private readonly List<Entry> _baking = [];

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
        _toRead.Clear();
        _baking.Clear();
    }

    private void StartBake(Entry entry)
    {
        entry.Bake = startBake(entry.Art);
        if (entry.Bake == null)
            _entries.Remove(entry.Art);
        else
            _baking.Add(entry);
    }

    private void Finish(Entry entry)
    {
        if (!entry.Bake!.IsCompletedSuccessfully)
        {
            onFailed(entry.Art, entry.Bake.Exception);
            _entries.Remove(entry.Art);
            return;
        }

        entry.Map = makeMap(entry.Bake.Result);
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
