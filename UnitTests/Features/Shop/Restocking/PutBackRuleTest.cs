using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Restocking;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>Which rack level a carried container goes back to.</summary>
[TestSuite]
public class PutBackRuleTest
{
    private static readonly List<Vector3> Levels = [new(10f, 0f, 0f), new(2f, 0f, 0f), new(-5f, 0f, 0f)];

    [TestCase]
    public void The_level_the_container_came_from_wins_when_it_still_fits()
    {
        AssertThat(PutBackRule.Choose(Levels, 0, Vector3.Zero)).IsEqual(0);
    }

    [TestCase]
    public void Without_an_origin_the_nearest_fitting_level_wins()
    {
        AssertThat(PutBackRule.Choose(Levels, -1, Vector3.Zero)).IsEqual(1);
        AssertThat(PutBackRule.Choose(Levels, -1, new Vector3(-6f, 0f, 0f))).IsEqual(2);
    }

    [TestCase]
    public void On_a_tie_the_earlier_level_wins()
    {
        var tied = new List<Vector3> { new(3f, 0f, 0f), new(-3f, 0f, 0f) };

        AssertThat(PutBackRule.Choose(tied, -1, Vector3.Zero)).IsEqual(0);
    }

    [TestCase]
    public void No_fitting_level_gives_minus_one()
    {
        AssertThat(PutBackRule.Choose([], -1, Vector3.Zero)).IsEqual(-1);
    }
}
