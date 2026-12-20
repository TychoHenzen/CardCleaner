using System;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.People;

namespace CardCleaner.Tests.Features.Shop.People;

[TestSuite]
public class FigureClipNamesTest
{
    private static readonly FigureClipNames Names = new("a", "b", "c", "d", "e");

    [TestCase(FigureClip.Idle, "a")]
    [TestCase(FigureClip.Walk, "b")]
    [TestCase(FigureClip.PickUp, "c")]
    [TestCase(FigureClip.HandOver, "d")]
    [TestCase(FigureClip.Refuse, "e")]
    public static void EachClipHasItsOwnName(FigureClip clip, string name)
    {
        AssertThat(Names.For(clip)).IsEqual(name);
    }

    [TestCase]
    public static void EveryClipHasAName()
    {
        var names = Enum.GetValues<FigureClip>().Select(Names.For).ToList();

        AssertThat(names.Distinct().Count()).IsEqual(names.Count);
    }

    [TestCase]
    public static void AClipOutsideTheEnumIsRefused()
    {
        AssertThrown(() => Names.For((FigureClip)99)).IsInstanceOf<ArgumentOutOfRangeException>();
    }

    [TestCase]
    public static void TheIdleAndWalkClipsAreTheOnesThatLoop()
    {
        AssertThat(FigureMotion.LoopClips).ContainsExactly(FigureClip.Idle, FigureClip.Walk);
    }
}
