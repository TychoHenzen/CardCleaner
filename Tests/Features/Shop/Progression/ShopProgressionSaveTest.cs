using System;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.Shop.Progression;
using CardCleaner.Tests.Features.SaveSlots;
using CardCleaner.Tests.Features.SaveSlots.Services;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Progression;

[TestSuite]
[RequireGodotRuntime]
public class ShopProgressionSaveTest
{
    private const int FirstAward = 1200;
    private const int SecondAward = 100;
    private const int ThirdAward = 1100;

    [TestCase]
    public void SavedXpRestoresOnAFreshNode()
    {
        var first = AutoFree(new ShopProgression());
        first.AwardCheckout(FirstAward);
        var save = new NodeSave();
        first.Save(save);

        var second = AutoFree(new ShopProgression());
        second.Load(save);

        AssertThat(second.Xp).IsEqual(120);
        AssertThat(second.Level).IsEqual(2);
    }

    // An entry that is there but is not a whole number fails the load, so the slot is not written over it (#704).
    [TestCase("many")]
    [TestCase("")]
    [TestCase("12")]
    [TestCase(12.5)]
    [TestCase(true)]
    public void AnXpThatIsNoWholeNumberFailsTheLoadAndKeepsTheXp(object value)
    {
        var progression = AutoFree(new ShopProgression());
        progression.AwardCheckout(FirstAward);
        var save = new NodeSave();
        save.SetOrAddProperty("xp", value);

        AssertThrown(() => progression.Load(save)).IsInstanceOf<FormatException>();

        AssertThat(progression.Xp).IsEqual(120);
    }

    [TestCase]
    public void AwardingACheckoutRaisesProgressChangedOnceAndANonPositiveOneNone()
    {
        var progression = AutoFree(new ShopProgression());
        var changes = 0;
        progression.ProgressChanged += () => changes++;

        progression.AwardCheckout(500);
        progression.AwardCheckout(0);
        progression.AwardCheckout(-5);

        AssertThat(changes).IsEqual(1);
        AssertThat(progression.Xp).IsEqual(50);
    }

    [TestCase]
    public void LoadRaisesProgressChangedExactlyOnce()
    {
        var progression = AutoFree(new ShopProgression());
        var save = new NodeSave();
        save.SetOrAddProperty("xp", 60L);
        var changes = 0;
        progression.ProgressChanged += () => changes++;

        progression.Load(save);

        AssertThat(changes).IsEqual(1);
    }

    [TestCase]
    public async Task EachSlotRestoresItsOwnXp()
    {
        using var scene = new SaveWorld("ShopProgressionWorld");
        var slots = new ActiveSaveSlot();
        var progression = new ShopProgression { Name = "Progression" };
        scene.World.AddChild(progression);
        scene.Add(new GameSaveService(new InMemorySlotFileSystem(), slots) { AutoLoadOnStart = false });
        AddNode(scene.World, autoFree: false);
        scene.Enter();

        progression.AwardCheckout(SecondAward);
        SaveWorld.Activate(slots, "b");
        scene.Service!.SaveGame();

        progression.AwardCheckout(ThirdAward);
        SaveWorld.Activate(slots, "a");
        scene.Service!.SaveGame();

        SaveWorld.Activate(slots, "b");
        scene.Service!.LoadGame();
        await SaveWorld.TwoFrames();
        AssertThat(progression.Xp).IsEqual(10);
        AssertThat(progression.Level).IsEqual(1);

        SaveWorld.Activate(slots, "a");
        scene.Service!.LoadGame();
        await SaveWorld.TwoFrames();
        AssertThat(progression.Xp).IsEqual(120);
        AssertThat(progression.Level).IsEqual(2);
    }
}
