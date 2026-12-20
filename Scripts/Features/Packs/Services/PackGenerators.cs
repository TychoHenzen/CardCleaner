using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Packs.Services;

/// <summary>Picks where a container's cards come from.</summary>
public static class PackGenerators
{
    /// <summary>
    ///     A test-set <paramref name="given" /> generator, else one drawing from the source <paramref name="random" />
    ///     builds (asked only when there is no given generator).
    /// </summary>
    public static ICardPackGenerator For(ICardPackGenerator? given, Func<IRandom> random) =>
        given ?? new CardPackGenerator(random());
}
