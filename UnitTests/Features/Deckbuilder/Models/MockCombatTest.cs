using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Models;

namespace CardCleaner.Tests.Features.Deckbuilder.Models;

/// <summary>The mock combat of the world map: each round one side hits the other until a side has no health.</summary>
[TestSuite]
public class MockCombatTest
{
    [TestCase]
    public static void AHighRollMakesThePlayerAttackForTheDamageRolled()
    {
        var round = MockCombats.Create().PlayRound(new Dice(0.9f, 10));

        AssertThat(round.Action).IsEqual("Player attacks!");
        AssertThat(round.EnemyHealth).IsEqual(20);
        AssertThat(round.PlayerHealth).IsEqual(50);
        AssertThat(round.PlayerWon).IsNull();
        AssertThat(round.EndMessage).IsNull();
    }

    [TestCase]
    public static void ALowRollMakesTheEnemyAttack()
    {
        var round = MockCombats.Create().PlayRound(new Dice(0.5f, 7));

        AssertThat(round.Action).IsEqual("Enemy attacks!");
        AssertThat(round.PlayerHealth).IsEqual(43);
        AssertThat(round.EnemyHealth).IsEqual(30);
        AssertThat(round.PlayerMaxHealth).IsEqual(50);
        AssertThat(round.EnemyMaxHealth).IsEqual(30);
    }

    [TestCase]
    public static void ThePlayerWinsWhenTheEnemyRunsOutOfHealth()
    {
        var combat = MockCombats.Create();
        var dice = new Dice(0.9f, 15);

        var first = combat.PlayRound(dice);
        var second = combat.PlayRound(dice);

        AssertThat(first.PlayerWon).IsNull();
        AssertThat(second.PlayerWon).IsEqual(true);
        AssertThat(second.EndMessage).IsEqual("Victory!");
    }

    [TestCase]
    public static void TheEnemyWinsWhenThePlayerRunsOutOfHealth()
    {
        var combat = MockCombats.Create();
        var dice = new Dice(0.1f, 10);

        CombatRound? last = null;
        for (var i = 0; i < 5; i++)
            last = combat.PlayRound(dice);

        AssertThat(last!.PlayerWon).IsEqual(false);
        AssertThat(last.EndMessage).IsEqual("Defeat!");
    }

    private sealed class Dice(float roll, int damage) : IRandom
    {
        public ulong Seed { get; set; }

        public uint Randi() => 0;

        public float Randf() => roll;

        public int RandiRange(int minimum, int maximum) => damage;

        public float RandfRange(float minimum, float maximum) => minimum;

        public float Randfn(float mean, float deviation) => mean;

        public void Randomize()
        {
        }
    }
}
