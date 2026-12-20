using System;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Models.EffectBaking;

namespace CardCleaner.Scripts.Features.Card.Services;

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
        where TArt : notnull
        where TMap : notnull
    {
        return new BakeScheduler<TArt, TMap>(startBake, makeMap, onFailed);
    }
}
