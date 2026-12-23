using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Models;
using Godot;

namespace CardCleaner.Tests.Features.Player.Models;

/// <summary>
///     What is aimed at, what the prompt says and what a click does, with the router's claimed items and the other
///     interactables both judged without the engine.
/// </summary>
[TestSuite]
public class AimModelTest
{
    private const float Interval = 0.05f;
    private static readonly Vector3 Met = new(1f, 2f, 3f);

    [TestCase]
    public static void AUsableTargetInRangeIsHighlightedAndNamesItsClick()
    {
        var probe = new Probe();
        var aim = AimModels.Create(probe, Interval);
        var sign = new Thing { Prompt = "Open the shop" };

        aim.Scan(sign, Met);

        AssertThat(ReferenceEquals(aim.Target, sign)).IsTrue();
        AssertThat(aim.Prompt).IsEqual("Open the shop");
        AssertThat(aim.PromptKey).IsEqual("LMB");
        AssertThat(aim.AimPoint).IsEqual(Met);
        AssertThat(probe.Log).ContainsExactly("highlight");
    }

    [TestCase]
    public static void ATargetOutOfRangeOrRefusingAClickIsNotAimedAt()
    {
        var probe = new Probe();
        var aim = AimModels.Create(probe, Interval);

        aim.Scan(new Thing { Range = 1f, DistanceSquared = 2f }, Met);
        aim.Scan(new Thing { CanInteract = false }, Met);
        aim.Scan(new Thing { DistanceSquared = null }, Met);

        AssertThat(aim.Target == null).IsTrue();
        AssertThat(aim.Prompt).IsEqual(string.Empty);
        AssertThat(probe.Log).IsEmpty();
    }

    [TestCase]
    public static void MovingOnClearsTheOldHighlightOnce()
    {
        var probe = new Probe();
        var aim = AimModels.Create(probe, Interval);
        var first = new Thing();
        var second = new Thing();

        aim.Scan(first, Met);
        aim.Scan(first, Met);
        aim.Scan(second, Met);
        aim.Scan(null, null);

        AssertThat(probe.Log).ContainsExactly("highlight", "clear", "highlight", "clear");
        AssertThat(aim.AimPoint).IsEqual(Met);
    }

    [TestCase]
    public static void AFreedTargetReadsAsNullAndIsNotTouchedAgain()
    {
        var probe = new Probe();
        var aim = AimModels.Create(probe, Interval);
        var thing = new Thing();
        aim.Scan(thing, Met);

        thing.Alive = false;

        AssertThat(aim.Target == null).IsTrue();
        AssertThat(aim.Prompt).IsEqual(string.Empty);
        aim.Scan(null, null);
        AssertThat(probe.Log).ContainsExactly("highlight");
    }

    [TestCase]
    public static void AClaimedItemIsPromptedAndClickedThroughTheRoutersPlan()
    {
        var probe = new Probe();
        var aim = AimModels.Create(probe, Interval);
        var card = new Thing { Claimed = true, Plain = "Pick up card", Shifted = "Pick up all" };
        aim.Scan(card, Met);

        AssertThat(aim.Prompt).IsEqual("Pick up card");
        AssertThat(aim.PromptKey).IsEqual("LMB");
        aim.Click(true, false);
        aim.Click(true, true);

        AssertThat(probe.Log).ContainsExactly("highlight", "Pick up card", "Pick up all");
    }

    // E1 (#758): a target only a Shift-click takes from is prompted as Shift+LMB, and stays highlighted and takeable.
    [TestCase]
    public static void AnItemOnlyShiftCanMoveStaysTheTargetAndPromptsItsShiftClick()
    {
        var probe = new Probe();
        var aim = AimModels.Create(probe, Interval);

        aim.Scan(new Thing { Claimed = true, Shifted = "Take one" }, Met);

        AssertThat(aim.Target == null).IsFalse();
        AssertThat(aim.Prompt).IsEqual("Take one");
        AssertThat(aim.PromptKey).IsEqual("Shift+LMB");
        aim.Click(true, true);
        AssertThat(probe.Log).ContainsExactly("highlight", "Take one");
    }

    [TestCase]
    public static void AClaimedItemNoClickMovesIsNotAimedAt()
    {
        var aim = AimModels.Create(new Probe(), Interval);

        aim.Scan(new Thing { Claimed = true }, Met);

        AssertThat(aim.Target == null).IsTrue();
    }

    [TestCase]
    public static void AClickOnAnUnclaimedTargetInteractsWithItAndAReleaseDoesNothing()
    {
        var probe = new Probe();
        var aim = AimModels.Create(probe, Interval);
        aim.Scan(new Thing(), Met);

        aim.Click(false, false);
        aim.Click(true, false);

        AssertThat(probe.Log).ContainsExactly("highlight", "interact");
    }

    [TestCase]
    public static void AClickIsJudgedAgainAndFallsToTheRouterWhenNothingIsUsable()
    {
        var probe = new Probe { Nothing = "Put down" };
        var aim = AimModels.Create(probe, Interval);
        var thing = new Thing();
        aim.Scan(thing, Met);

        thing.CanInteract = false;
        aim.Click(true, false);

        AssertThat(probe.Log).ContainsExactly("highlight", "Put down");
    }

    [TestCase]
    public static void AScanIsDueTwentyTimesASecondAndKeepsTheRemainder()
    {
        var aim = AimModels.Create(new Probe(), Interval);

        AssertThat(aim.ScanDue(0.03f)).IsFalse();
        AssertThat(aim.ScanDue(0.03f)).IsTrue();
        AssertThat(aim.ScanDue(0.045f)).IsTrue();
    }

    private sealed class Thing
    {
        public bool Alive { get; set; } = true;
        public float? DistanceSquared { get; init; } = 1f;
        public float Range { get; init; } = 2f;
        public bool CanInteract { get; set; } = true;
        public bool Claimed { get; init; }
        public string? Plain { get; init; }
        public string? Shifted { get; init; }
        public string Prompt { get; init; } = "Use";
    }

    private sealed class Probe : IAimProbe<Thing>
    {
        public List<string> Log { get; } = [];

        public string? Nothing { get; init; }

        public bool IsAlive(Thing target) => target.Alive;

        public float? DistanceSquared(Thing target) => target.DistanceSquared;

        public float Range(Thing target) => target.Range;

        public bool Claims(Thing target) => target.Claimed;

        public ClickPlan? PlanFor(Thing target, Vector3 point, bool shift) =>
            Plan(shift ? target.Shifted : target.Plain);

        public ClickPlan? PlanForNothing() => Plan(Nothing);

        public bool CanInteract(Thing target) => target.CanInteract;

        public string Prompt(Thing target) => target.Prompt;

        public void Highlight(Thing target) => Log.Add("highlight");

        public void ClearHighlight(Thing target) => Log.Add("clear");

        public void Interact(Thing target) => Log.Add("interact");

        private ClickPlan? Plan(string? prompt) => prompt == null ? null : new ClickPlan(prompt, () =>
        {
            Log.Add(prompt);
            return true;
        });
    }
}
