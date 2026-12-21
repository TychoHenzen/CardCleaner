using System;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     Decides when each art's bevel map is read back, baked and handed out. One art is baked once however many
///     callers ask, and a burst of new art is spread over frames. It never touches the engine: a frame loop calls
///     <see cref="Pump" /> once a frame and supplies the readback and the texture as functions.
/// </summary>
public interface IBakeScheduler<TArt, TMap> where TMap : class? where TArt : class
{
    /// <summary>
    ///     Hands the map of <paramref name="art" /> to <paramref name="onReady" />: at once when it is baked,
    ///     otherwise from <see cref="Pump" /> once it is. True when the request queued a new bake, so the frame loop
    ///     has to run.
    /// </summary>
    bool Request(TArt art, Action<TMap> onReady);

    /// <summary>Hands out finished maps and starts the next readbacks. False once nothing is left to do.</summary>
    bool Pump();

    /// <summary>
    ///     Stops handing out maps; the bakes in flight finish on their own and are dropped. An art that had no map yet
    ///     is forgotten, so a later request bakes it again.
    /// </summary>
    void Cancel();
}
