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

    [TestCase]
    public void LoadingASaveWithNoXpEntryStartsAtZero()
    {
        var progression = AutoFree(new ShopProgression());
        progression.AwardCheckout(FirstAward);

        progression.Load(new NodeSave());

        AssertThat(progression.Xp).IsEqual(0);
        AssertThat(progression.Level).IsEqual(1);
    }

    [TestCase]
    public void NegativeXpLoadsAsZero()
    {
        var progression = AutoFree(new ShopProgression());
        var save = new NodeSave();
        save.SetOrAddProperty("xp", -40L);

        progression.Load(save);

        AssertThat(progression.Xp).IsEqual(0);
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
    public void ANullXpFailsTheLoad()
    {
        var progression = AutoFree(new ShopProgression());
        var save = new NodeSave();
        save.SetOrAddProperty<string?>("xp", null);

        AssertThrown(() => progression.Load(save)).IsInstanceOf<FormatException>();
    }

    // Whole, so readable: clamped into the range as before, however far out of the range of a long it lies.
    [TestCase]
    public void AWholeXpBeyondALongLoadsClampedAtBothEnds()
    {
        var progression = AutoFree(new ShopProgression());
        var save = new NodeSave();
        save.SetOrAddProperty("xp", System.Numerics.BigInteger.Pow(10, 30));
        progression.Load(save);
        AssertThat(progression.Xp).IsEqual(int.MaxValue / 2);

        save.SetOrAddProperty("xp", -System.Numerics.BigInteger.Pow(10, 30));
        progression.Load(save);
        AssertThat(progression.Xp).IsEqual(0);
    }

    [TestCase]
    public void HugeXpLoadsClampedToTheCeiling()
    {
        var progression = AutoFree(new ShopProgression());
        var save = new NodeSave();
        save.SetOrAddProperty("xp", long.MaxValue);

        progression.Load(save);

        AssertThat(progression.Xp).IsEqual(int.MaxValue / 2);
        AssertThat(progression.Level).IsEqual(5);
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
