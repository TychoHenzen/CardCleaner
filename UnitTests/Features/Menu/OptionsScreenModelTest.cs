using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Menu.Models;
using NSubstitute;

namespace CardCleaner.Tests.Features.Menu;

/// <summary>What the options screen saves and applies on a change.</summary>
[TestSuite]
public class OptionsScreenModelTest
{
    private readonly List<GameOptions> _applied = [];
    private IServiceResolver _services = null!;
    private IOptionsStorage _storage = null!;
    private IOptionsScreen _screen = null!;

    [BeforeTest]
    public void Setup()
    {
        _applied.Clear();
        _services = Substitute.For<IServiceResolver>();
        _storage = Substitute.For<IOptionsStorage>();
        _storage.Load().Returns(GameOptions.Defaults with { MasterVolume = 0.25f });
        _screen = OptionsScreens.Create(_services);
        _screen.Changed += _applied.Add;
    }

    [TestCase]
    public void FillingTheControlsSavesAndAppliesNothing()
    {
        var shown = new List<GameOptions>();
        _screen.Shown += options =>
        {
            shown.Add(options);
            _screen.ControlChanged(() => options);
        };

        _screen.Use(_storage);

        AssertThat(shown.Count).IsEqual(1);
        AssertThat(shown[0].MasterVolume).IsEqual(0.25f);
        _storage.DidNotReceive().Save(Arg.Any<GameOptions>());
        AssertThat(_applied.Count).IsEqual(0);
    }

    [TestCase]
    public void AChangeBeforeThereIsAStorageDoesNothing()
    {
        var read = false;

        _screen.ControlChanged(() =>
        {
            read = true;
            return GameOptions.Defaults;
        });

        AssertBool(read).IsFalse();
        AssertThat(_applied.Count).IsEqual(0);
    }

    [TestCase]
    public void AChangeSavesAndAppliesTheClampedOptionsAndTheMouseToTheSceneSettings()
    {
        var settings = Substitute.For<IGameSettings>();
        _services.Has<IGameSettings>().Returns(true);
        _services.Get<IGameSettings>().Returns(settings);
        _screen.Use(_storage);

        _screen.ControlChanged(() => GameOptions.Defaults with { MasterVolume = 4f, InvertY = true });

        _storage.Received().Save(Arg.Is<GameOptions>(o => o.MasterVolume == 1f));
        AssertThat(_applied[0].MasterVolume).IsEqual(1f);
        AssertBool(settings.InvertY).IsTrue();
        AssertThat(settings.MouseSensitivity).IsEqual(GameOptions.Defaults.MouseSensitivity);
    }
}
