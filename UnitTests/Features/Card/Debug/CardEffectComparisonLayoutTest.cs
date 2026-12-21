using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Debug;
using CardCleaner.Scripts.Features.Card.Models.Effects;
using Godot;

namespace CardCleaner.Tests.Features.Card.Debug;

[TestSuite]
public class CardEffectComparisonLayoutTest
{
    private static readonly Vector2 CardSize =
        new(CardEffectComparisonLayout.CardWidth, CardEffectComparisonLayout.CardHeight);

    private static Rect2 CardRect(Vector2 center)
    {
        return new Rect2(center - CardSize / 2f, CardSize);
    }

    private static IEnumerable<Vector2> AllCenters(int batchCount)
    {
        foreach (var rarity in Enum.GetValues<CardRarity>())
        foreach (var tier in Enum.GetValues<IntensityTier>())
            yield return CardEffectComparisonLayout.CellCenter(rarity, tier);
        for (var i = 0; i < batchCount; i++)
            yield return CardEffectComparisonLayout.BatchCenter(i);
    }

    [TestCase]
    public static void RaritiesRunLeftToRightAndTiersTopToBottom()
    {
        var commonDormant = CardEffectComparisonLayout.CellCenter(CardRarity.Common, IntensityTier.Dormant);
        var rareDormant = CardEffectComparisonLayout.CellCenter(CardRarity.Rare, IntensityTier.Dormant);
        var commonIntense = CardEffectComparisonLayout.CellCenter(CardRarity.Common, IntensityTier.Intense);

        AssertThat(rareDormant.X).IsGreater(commonDormant.X);
        AssertThat(rareDormant.Y).IsEqual(commonDormant.Y);
        AssertThat(commonIntense.Y).IsLess(commonDormant.Y);
        AssertThat(commonIntense.X).IsEqual(commonDormant.X);
    }

    [TestCase]
    public static void NoCardOverlapsAnotherCardOrALabel()
    {
        var cards = AllCenters(100).Select(CardRect).ToArray();
        var labels = AllCenters(0).Select(CardEffectComparisonLayout.LabelArea).ToArray();

        for (var i = 0; i < cards.Length; i++)
        {
            for (var j = i + 1; j < cards.Length; j++)
                AssertThat(cards[i].Intersects(cards[j])).OverrideFailureMessage($"cards {i} and {j}").IsFalse();
            foreach (var label in labels)
                AssertThat(cards[i].Intersects(label)).OverrideFailureMessage($"card {i} and a label").IsFalse();
        }
    }

    [TestCase(0)]
    [TestCase(10)]
    [TestCase(100)]
    public static void TheBoundsHoldEveryCardAndLabel(int batchCount)
    {
        var bounds = CardEffectComparisonLayout.Bounds(batchCount).Grow(0.0001f);

        foreach (var center in AllCenters(batchCount))
            AssertThat(bounds.Encloses(CardRect(center))).IsTrue();
        foreach (var center in AllCenters(0))
            AssertThat(bounds.Encloses(CardEffectComparisonLayout.LabelArea(center))).IsTrue();
    }

    [TestCase(16f / 9f)]
    [TestCase(4f / 3f)]
    [TestCase(9f / 16f)]
    public static void TheCameraDistanceFitsTheBoundsTightlyAtAnyAspect(float aspect)
    {
        const float fov = 35f;
        var size = CardEffectComparisonLayout.Bounds(0).Size;

        var distance = CardEffectComparisonLayout.CameraDistance(size, fov, aspect);

        var halfHeight = distance * Mathf.Tan(Mathf.DegToRad(fov) / 2f);
        var visible = new Vector2(halfHeight * aspect, halfHeight) * 2f;
        AssertThat(visible.X).IsGreaterEqual(size.X);
        AssertThat(visible.Y).IsGreaterEqual(size.Y);
        // Tight on the binding side: the margin is the only slack.
        var slack = Mathf.Min(visible.X / size.X, visible.Y / size.Y);
        AssertThat(slack).IsLessEqual(1f + 2f * CardEffectComparisonLayout.FrameMargin + 0.001f);
    }

    [TestCase]
    public static void TheBatchCyclesThroughEveryRarityAndTier()
    {
        var cellCount = CardEffectComparisonGrid.Cells.Count;
        var cells = CardEffectComparisonGrid.Cells
            .Select(cell => CardEffectComparisonGrid.SignatureFor(cell.Rarity, cell.Tier).ToDebugString())
            .ToHashSet();

        var batch = Enumerable.Range(0, cellCount)
            .Select(i => CardEffectComparisonLayout.BatchSignature(i).ToDebugString())
            .ToHashSet();

        AssertThat(batch.SetEquals(cells)).IsTrue();
        AssertThat(CardEffectComparisonLayout.BatchSignature(cellCount).ToDebugString())
            .IsEqual(CardEffectComparisonLayout.BatchSignature(0).ToDebugString());
    }

    [TestCase]
    public static void TheCameraStandsInFrontOfTheMiddleOfTheContent()
    {
        var pose = CardEffectComparisonLayout.CameraPose(new Vector2(1920f, 1080f), 40f, 10);

        var bounds = CardEffectComparisonLayout.Bounds(10);
        AssertThat(pose).IsNotNull();
        AssertThat(pose!.Value.Origin.X).IsEqualApprox(bounds.GetCenter().X, 1e-5f);
        AssertThat(pose.Value.Origin.Y).IsEqualApprox(bounds.GetCenter().Y, 1e-5f);
        AssertThat(pose.Value.Origin.Z).IsGreater(0f);
    }

    [TestCase]
    public static void AViewportWithNoHeightGetsNoCameraPose()
    {
        AssertThat(CardEffectComparisonLayout.CameraPose(new Vector2(1920f, 0f), 40f, 0)).IsNull();
    }

    [TestCase]
    public static void ACardStandsUpAtItsCellFacingTheCamera()
    {
        var pose = CardEffectComparisonLayout.CardPose(new Vector2(0.4f, -0.6f));

        AssertThat(pose.Origin).IsEqual(new Vector3(0.4f, -0.6f, 0f));
        // Its face normal (+Y when it lies flat) points at the camera along +Z.
        AssertThat((pose.Basis * Vector3.Up).IsEqualApprox(Vector3.Back)).IsTrue();
    }

    [TestCase]
    public static void ALabelHangsAtTheTopOfItsAreaUnderTheCard()
    {
        var center = new Vector2(0.4f, -0.6f);

        var anchor = CardEffectComparisonLayout.LabelAnchor(center);

        AssertThat(anchor.X).IsEqual(0.4f);
        AssertThat(anchor.Y).IsEqual(CardEffectComparisonLayout.LabelArea(center).End.Y);
        AssertThat(anchor.Z).IsEqual(0f);
    }
}
