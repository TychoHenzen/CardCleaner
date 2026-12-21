using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Services;
using Godot;

namespace CardCleaner.Tests.Features.Card.Services;

[TestSuite]
public class CardSpawnRulesTest
{
    [TestCase]
    public static void TheKeysQueueOneTenAndAHundredCards()
    {
        Assertions.AssertThat(CardSpawnRules.KeyOneCount).IsEqual(1);
        Assertions.AssertThat(CardSpawnRules.KeyTwoCount).IsEqual(10);
        Assertions.AssertThat(CardSpawnRules.KeyThreeCount).IsEqual(100);
    }

    [TestCase]
    public static void QueuingAddsToWhatIsPending()
    {
        Assertions.AssertThat(CardSpawnRules.Queue(5, 10)).IsEqual(15);
        Assertions.AssertString(CardSpawnRules.QueuedMessage(10, 15)).IsEqual("Queued 10 card(s). 15 remaining.");
    }

    [TestCase]
    public static void ABurstDrainsOneCardPerFrameUntilNoneIsPending()
    {
        var pending = 3;
        var spawned = 0;
        for (var frame = 0; frame < 10; frame++)
        {
            if (CardSpawnRules.TakeOne(pending, out pending))
                spawned++;
        }

        Assertions.AssertThat(spawned).IsEqual(3);
        Assertions.AssertThat(pending).IsEqual(0);
    }

    [TestCase]
    public static void NothingIsTakenFromAnEmptyQueue()
    {
        var taken = CardSpawnRules.TakeOne(0, out var rest);

        Assertions.AssertBool(taken).IsFalse();
        Assertions.AssertThat(rest).IsEqual(0);
    }

    [TestCase]
    public static void ARandomOffsetStaysWithinTheRange()
    {
        var range = new Vector3(1f, 2f, 3f);
        var rng = RandomSources.Create(42UL);

        for (var i = 0; i < 100; i++)
        {
            var offset = CardSpawnRules.RandomOffset(rng, range);
            Assertions.AssertThat(Mathf.Abs(offset.X)).IsLessEqual(range.X);
            Assertions.AssertThat(Mathf.Abs(offset.Y)).IsLessEqual(range.Y);
            Assertions.AssertThat(Mathf.Abs(offset.Z)).IsLessEqual(range.Z);
        }
    }

    [TestCase]
    public static void TheSameSeedGivesTheSameOffset()
    {
        var range = Vector3.One;

        var first = CardSpawnRules.RandomOffset(RandomSources.Create(42UL), range);
        var second = CardSpawnRules.RandomOffset(RandomSources.Create(42UL), range);

        Assertions.AssertThat(first).IsEqual(second);
    }

    [TestCase]
    public static void AZeroRangeGivesNoOffset()
    {
        Assertions.AssertThat(CardSpawnRules.RandomOffset(RandomSources.Create(1UL), Vector3.Zero))
            .IsEqual(Vector3.Zero);
    }

    [TestCase]
    public static void TwoOffsetsInARowDiffer()
    {
        var rng = RandomSources.Create(42UL);

        var first = CardSpawnRules.RandomOffset(rng, Vector3.One);
        var second = CardSpawnRules.RandomOffset(rng, Vector3.One);

        Assertions.AssertBool(first.IsEqualApprox(second)).IsFalse();
    }

    [TestCase]
    public static void ShiftingMovesTheOriginAndKeepsTheBasis()
    {
        var spawner = new Transform3D(Basis.Identity.Rotated(Vector3.Up, 1f), new Vector3(1, 2, 3));

        var shifted = CardSpawnRules.Shifted(spawner, new Vector3(0.5f, 0f, -1f));

        Assertions.AssertThat(shifted.Origin).IsEqual(new Vector3(1.5f, 2f, 2f));
        Assertions.AssertThat(shifted.Basis).IsEqual(spawner.Basis);
    }

    [TestCase]
    public static void APositionReplacesTheOriginAndNoneKeepsIt()
    {
        var spawner = new Transform3D(Basis.Identity, new Vector3(1, 2, 3));

        Assertions.AssertThat(CardSpawnRules.At(spawner, new Vector3(9, 8, 7)).Origin).IsEqual(new Vector3(9, 8, 7));
        Assertions.AssertThat(CardSpawnRules.At(spawner, null).Origin).IsEqual(spawner.Origin);
    }

    [TestCase]
    public static void ARandomCardGetsTheSignatureTheRandomSourceMakes()
    {
        var expected = SignatureRandom.Create(RandomSources.Create(42UL));

        var signature = CardSpawnRules.RandomSignature(RandomSources.Create(42UL));

        Assertions.AssertThat(signature.Elements).IsEqual(expected.Elements);
    }

    [TestCase]
    public static void TheSpecialCardHasMagicalPotential()
    {
        for (ulong seed = 1; seed <= 20; seed++)
            Assertions.AssertBool(CardSpawnRules.SpecialSignature(RandomSources.Create(seed)).HasMagicalPotential())
                .IsTrue();
    }

    [TestCase]
    public static void ZeroSignatureCardsGetDifferentLookSeeds()
    {
        var rng = RandomSources.Create(42UL);

        var first = CardSpawnRules.LookSeed(new CardSignature(), null, rng);
        var second = CardSpawnRules.LookSeed(new CardSignature(), null, rng);

        Assertions.AssertBool(first.HasValue && second.HasValue).IsTrue();
        Assertions.AssertBool(first == second).IsFalse();
    }

    [TestCase]
    public static void ASpecialSignatureCardHasNoLookSeed()
    {
        var signature = new CardSignature(new[] { 0.5f, -0.3f, 0.8f, -0.1f, 0.2f, -0.7f, 0.9f, -0.4f });

        Assertions.AssertBool(CardSpawnRules.LookSeed(signature, 7, RandomSources.Create(1UL)).HasValue).IsFalse();
    }

    [TestCase]
    public static void AnExplicitLookSeedIsKeptAndTheRandomSourceIsNotAdvanced()
    {
        var rng = RandomSources.Create(7UL);
        var expectedNext = RandomSources.Create(7UL).Randf();

        var look = CardSpawnRules.LookSeed(new CardSignature(), 555, rng);

        Assertions.AssertBool(look == 555).IsTrue();
        Assertions.AssertFloat(rng.Randf()).IsEqual(expectedNext);
    }
}
