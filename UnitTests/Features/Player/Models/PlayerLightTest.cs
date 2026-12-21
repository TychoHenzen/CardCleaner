using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Models;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Player.Models;

/// <summary>The spotlight's modes, intensity and colour, as the game settings give them.</summary>
[TestSuite]
public class PlayerLightTest
{
    [TestCase]
    public static void TheLightCyclesFromOffThroughBlacklightAndFlashlight()
    {
        var (light, settings) = Light(LightMode.Off);
        var painted = 0;
        light.Changed += () => painted++;

        light.Cycle();
        AssertThat(settings.CurrentLightMode).IsEqual(LightMode.Blacklight);
        light.Cycle();
        AssertThat(settings.CurrentLightMode).IsEqual(LightMode.Flashlight);
        light.Cycle();

        AssertThat(settings.CurrentLightMode).IsEqual(LightMode.Off);
        AssertThat(painted).IsEqual(3);
    }

    [TestCase]
    public static void BlacklightIsPurpleAndFlashlightIsWarmAtTheSettingsIntensity()
    {
        var (light, settings) = Light(LightMode.Blacklight);
        settings.LightIntensity = 2f;

        var black = light.Look!.Value;
        settings.CurrentLightMode = LightMode.Flashlight;
        var flash = light.Look!.Value;

        AssertThat(black).IsEqual(new LightLook(true, new Color(0.4f, 0.2f, 1f), 2f));
        AssertThat(flash).IsEqual(new LightLook(true, new Color(1f, 0.95f, 0.8f), 2f));
    }

    [TestCase]
    public static void AnOffLightIsUnlitAndThereIsNoLightWithoutSettings()
    {
        var (light, _) = Light(LightMode.Off);

        AssertThat(light.Look!.Value.Lit).IsFalse();
        AssertThat(PlayerLights.Create().Look.HasValue).IsFalse();
    }

    [TestCase]
    public static void BrighterAndDimmerStepByAFifthWithinTheLimits()
    {
        var (light, settings) = Light(LightMode.Flashlight);
        settings.LightIntensity = 1f;
        var painted = 0;
        light.Changed += () => painted++;

        light.Brighter();
        AssertFloat(settings.LightIntensity).IsEqualApprox(1.2f, 0.001f);
        light.Dimmer();
        AssertFloat(settings.LightIntensity).IsEqualApprox(1f, 0.001f);
        AssertThat(painted).IsEqual(2);

        for (var step = 0; step < 30; step++)
            light.Brighter();
        AssertThat(settings.LightIntensity).IsEqual(5f);
        for (var step = 0; step < 30; step++)
            light.Dimmer();
        AssertFloat(settings.LightIntensity).IsEqualApprox(0.1f, 0.001f);
    }

    [TestCase]
    public static void ChangingTheIntensityOfAnOffLightRepaintsNothing()
    {
        var (light, settings) = Light(LightMode.Off);
        var painted = 0;
        light.Changed += () => painted++;

        light.Brighter();

        AssertThat(painted).IsEqual(0);
        AssertFloat(settings.LightIntensity).IsEqualApprox(1.2f, 0.001f);
    }

    private static Lamp Light(LightMode mode)
    {
        var settings = Substitute.For<IGameSettings>();
        settings.CurrentLightMode = mode;
        settings.LightIntensity = 1f;
        var light = PlayerLights.Create();
        light.UseSettings(settings);
        return new Lamp(light, settings);
    }

    private readonly record struct Lamp(IPlayerLight Light, IGameSettings Settings);
}
