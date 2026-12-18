using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Enumeration;
using Godot;

namespace CardCleaner.Tests.Core;

/// <summary>
///     The core nodes read their plain classes: a settings node starts at the defaults and reverts to them in the
///     editor, and a service provider node reverts its own setting. The rules themselves are in the unit tier.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CoreNodeWiringTest
{
    [TestCase]
    public void AGameSettingsNodeStartsAtTheDefaults()
    {
        var settings = Assertions.AddNode(new GameSettings());

        Assertions.AssertFloat(settings.MovementSpeed).IsEqual(GameSettingsDefaults.MovementSpeed);
        Assertions.AssertFloat(settings.JumpVelocity).IsEqual(GameSettingsDefaults.JumpVelocity);
        Assertions.AssertFloat(settings.MouseSensitivity).IsEqual(GameSettingsDefaults.MouseSensitivity);
        Assertions.AssertFloat(settings.MinPitch).IsEqual(GameSettingsDefaults.MinPitch);
        Assertions.AssertFloat(settings.MaxPitch).IsEqual(GameSettingsDefaults.MaxPitch);
        Assertions.AssertThat(settings.InvertY).IsEqual(GameSettingsDefaults.InvertY);
        Assertions.AssertThat(settings.CurrentLightMode).IsEqual(LightMode.Off);
        Assertions.AssertFloat(settings.LightIntensity).IsEqual(GameSettingsDefaults.LightIntensity);
    }

    [TestCase]
    public void AGameSettingsNodeRevertsASettingToItsDefault()
    {
        var settings = Assertions.AddNode(new GameSettings());
        var name = new StringName(nameof(GameSettings.MovementSpeed));

        Assertions.AssertBool(settings._PropertyCanRevert(name)).IsTrue();
        Assertions.AssertFloat((float)settings._PropertyGetRevert(name)).IsEqual(GameSettingsDefaults.MovementSpeed);
        Assertions.AssertBool(settings._PropertyCanRevert(new StringName(nameof(GameSettings.CurrentLightMode)))).IsTrue();
        Assertions.AssertInt((int)settings._PropertyGetRevert(new StringName(nameof(GameSettings.CurrentLightMode))))
            .IsEqual((int)LightMode.Off);
        Assertions.AssertBool(settings._PropertyCanRevert(new StringName("NotASetting"))).IsFalse();
    }

    [TestCase]
    public void AServiceProviderNodeRevertsItsDebugLoggingSetting()
    {
        var provider = Assertions.AddNode(new AutoServiceProvider());
        var name = new StringName(nameof(AutoServiceProvider.EnableDebugLogging));

        Assertions.AssertBool(provider.EnableDebugLogging).IsEqual(ServiceDiscovery.DefaultEnableDebugLogging);
        Assertions.AssertBool(provider._PropertyCanRevert(name)).IsTrue();
        Assertions.AssertBool((bool)provider._PropertyGetRevert(name)).IsTrue();
    }
}
