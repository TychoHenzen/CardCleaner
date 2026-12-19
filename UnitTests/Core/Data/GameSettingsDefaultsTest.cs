using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.Enumeration;

namespace CardCleaner.Tests.Core.Data;

[TestSuite]
public class GameSettingsDefaultsTest
{
    [TestCase]
    public void DefaultValues_AreReasonable()
    {
        Assertions.AssertFloat(GameSettingsDefaults.MovementSpeed).IsEqual(5.0f);
        Assertions.AssertFloat(GameSettingsDefaults.JumpVelocity).IsEqual(10.0f);
        Assertions.AssertFloat(GameSettingsDefaults.MouseSensitivity).IsEqual(0.1f);
        Assertions.AssertFloat(GameSettingsDefaults.MinPitch).IsEqual(-80f);
        Assertions.AssertFloat(GameSettingsDefaults.MaxPitch).IsEqual(80f);
        Assertions.AssertThat(GameSettingsDefaults.InvertY).IsFalse();
        Assertions.AssertThat(GameSettingsDefaults.CurrentLightMode).IsEqual(LightMode.Off);
        Assertions.AssertFloat(GameSettingsDefaults.LightIntensity).IsEqual(1.5f);
    }

    [TestCase]
    public void PitchBounds_AreValid()
    {
        Assertions.AssertThat(GameSettingsDefaults.MinPitch).IsLess(GameSettingsDefaults.MaxPitch);
        Assertions.AssertThat(GameSettingsDefaults.MinPitch).IsBetween(-90f, 0f);
        Assertions.AssertThat(GameSettingsDefaults.MaxPitch).IsBetween(0f, 90f);
    }

    [TestCase]
    public void EverySettingRevertsToItsDefault()
    {
        Assertions.AssertThat(GameSettingsDefaults.For(nameof(GameSettingsDefaults.MovementSpeed))).IsEqual(5.0f);
        Assertions.AssertThat(GameSettingsDefaults.For(nameof(GameSettingsDefaults.JumpVelocity))).IsEqual(10.0f);
        Assertions.AssertThat(GameSettingsDefaults.For(nameof(GameSettingsDefaults.MouseSensitivity))).IsEqual(0.1f);
        Assertions.AssertThat(GameSettingsDefaults.For(nameof(GameSettingsDefaults.MinPitch))).IsEqual(-80f);
        Assertions.AssertThat(GameSettingsDefaults.For(nameof(GameSettingsDefaults.MaxPitch))).IsEqual(80f);
        Assertions.AssertThat(GameSettingsDefaults.For(nameof(GameSettingsDefaults.InvertY))).IsEqual(false);
        Assertions.AssertThat(GameSettingsDefaults.For(nameof(GameSettingsDefaults.CurrentLightMode))).IsEqual(0);
        Assertions.AssertThat(GameSettingsDefaults.For(nameof(GameSettingsDefaults.LightIntensity))).IsEqual(1.5f);
    }

    [TestCase]
    public void ANameThatIsNoSettingHasNoDefault()
    {
        Assertions.AssertThat(GameSettingsDefaults.For("Name")).IsNull();
    }
}
