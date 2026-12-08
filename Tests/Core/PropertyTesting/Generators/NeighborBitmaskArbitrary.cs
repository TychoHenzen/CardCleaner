using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using FsCheck;

namespace CardCleaner.Tests.Core.PropertyTesting.Generators;

/// <summary>
///     FsCheck generators for neighbor bitmask values used in auto-tiling.
///     Provides generators for valid and raw Blob47 values.
/// </summary>
public static class NeighborBitmaskArbitrary
{
    /// <summary>
    ///     Generator for valid Blob47 bitmasks (only the 47 valid values).
    /// </summary>
    public static Gen<int> Blob47 =>
        Gen.Elements(NeighborBitmask8.GetValid47Masks().ToArray());

    /// <summary>
    ///     Generator for raw 8-bit bitmasks [0, 255] - useful for testing normalization.
    /// </summary>
    public static Gen<int> Blob47Raw =>
        Gen.Choose(0, 255);

    public static Arbitrary<int> Blob47Arbitrary =>
        Arb.From(Blob47, ShrinkBlob47);

    private static IEnumerable<int> ShrinkBlob47(int bitmask)
    {
        if (bitmask == 0) yield break;

        var validMasks = new HashSet<int>(NeighborBitmask8.GetValid47Masks());

        yield return 0;

        for (var i = 0; i < 8; i++)
        {
            var bit = 1 << i;
            if ((bitmask & bit) != 0)
            {
                var candidate = NeighborBitmask8.NormalizeToBlobMask(bitmask & ~bit);
                if (candidate != bitmask && validMasks.Contains(candidate))
                    yield return candidate;
            }
        }
    }

    public static void Register() { }

    private sealed class NeighborBitmaskArbitraryProvider
    {
        public static Arbitrary<int> Blob47Bitmask() => Blob47Arbitrary;
    }
}
