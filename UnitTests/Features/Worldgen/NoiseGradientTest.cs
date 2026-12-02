using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Worldgen;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen;

/// <summary>
/// The first sample builds the noise source from NoiseSeed and NoiseScale, so both are init-only: a set after that
/// sample would change nothing.
/// </summary>
[TestSuite]
public class NoiseGradientTest
{
    [TestCase]
    public static void SeedAndScaleCanOnlyBeSetAtConstruction()
    {
        AssertBool(IsInitOnly(nameof(NoiseGradient.NoiseSeed))).IsTrue();
        AssertBool(IsInitOnly(nameof(NoiseGradient.NoiseScale))).IsTrue();
    }

    [TestCase]
    public static void TheFirstSampleBuildsTheNoiseSourceOnceFromTheSeedAndScale()
    {
        var noise = new RecordingNoise();
        NoiseGradient gradient = new(noise.Build) { NoiseSeed = 7, NoiseScale = 0.25f };

        gradient.GetSignatureAt(new Vector2I(1, 2), new Vector2I(10, 10));
        gradient.GetSignatureAt(new Vector2I(3, 4), new Vector2I(10, 10));

        AssertInt(noise.Builds.Count).IsEqual(1);
        AssertInt(noise.Builds[0].Seed).IsEqual(7);
        AssertFloat(noise.Builds[0].Scale).IsEqual(0.25f);
    }

    private static bool IsInitOnly(string propertyName) =>
        typeof(NoiseGradient).GetProperty(propertyName)!.SetMethod!.ReturnParameter.GetRequiredCustomModifiers()
            .Any(modifier => modifier.FullName == "System.Runtime.CompilerServices.IsExternalInit");

    // A noise source that is flat at Level and records every build the gradient asks its factory for.
    private sealed class RecordingNoise : INoiseSource
    {
        public List<(int Seed, float Scale)> Builds { get; } = new();
        public float Level { get; init; }

        public INoiseSource Build(int seed, float scale)
        {
            Builds.Add((seed, scale));
            return this;
        }

        public float GetNoise2D(float x, float y) => Level;
    }
}
