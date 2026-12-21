using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Portal.Models;
using Godot;

namespace CardCleaner.Tests.Features.Portal.Models;

/// <summary>When the wall seam glows and opens, how its door moves and when a player goes through.</summary>
[TestSuite]
public class SeamDoorwayTest
{
    private const float OpenRange = 3.5f;
    private const float CloseRange = 4.5f;

    private static readonly DoorwayOpening Opening = new(1f, -1.5f, 1.2f);
    private static readonly Transform3D Entry = Transform3D.Identity;
    private static readonly Transform3D Exit = new(Basis.Identity, new Vector3(10f, 0f, 0f));
    private static readonly Transform3D Walker = new(Basis.Identity, new Vector3(0f, 0f, -0.1f));
    private static readonly Vector3 InFront = new(0f, 0f, 0.5f);
    private static readonly Vector3 Past = new(0f, 0f, -0.1f);

    [TestCase]
    public static void ASpecialCardInTheBackofficeTriggersTheSeamAndAnAlwaysOpenOneNeedsNothing()
    {
        var special = new CardSignature().With(3, 0.4f);
        var seam = SeamDoorways.Create();

        AssertThat(seam.IsTriggered(false, true, [special])).IsTrue();
        AssertThat(seam.IsTriggered(false, true, [])).IsFalse();
        AssertThat(seam.IsTriggered(false, false, [special])).IsFalse();
        AssertThat(seam.IsTriggered(true, false, [])).IsTrue();
    }

    [TestCase]
    public static void OnlyATrueSavedValueCountsAsPassedThrough()
    {
        var seam = SeamDoorways.Create();

        seam.Restore(true);
        AssertThat(seam.PassedThrough).IsTrue();
        AssertThat(seam.IsTriggered(false, true, [])).IsTrue();
        seam.Restore("true");
        AssertThat(seam.PassedThrough).IsFalse();
        seam.Restore(null);
        AssertThat(seam.PassedThrough).IsFalse();
    }

    [TestCase]
    public static void TheSeamGlowsFromAfarAndStaysOpenUntilThePlayerIsBeyondTheCloseRange()
    {
        var seam = SeamDoorways.Create();
        AssertThat(seam.Phase).IsEqual(SeamPhase.Hidden);

        // Only the horizontal distance counts.
        AssertThat(seam.Advance(true, new Vector3(4f, 9f, 0f), OpenRange, CloseRange)).IsTrue();
        AssertThat(seam.Phase).IsEqual(SeamPhase.Glowing);
        AssertThat(seam.Advance(true, new Vector3(3f, 0f, 0f), OpenRange, CloseRange)).IsTrue();
        AssertThat(seam.Phase).IsEqual(SeamPhase.Open);
        AssertThat(seam.Advance(true, new Vector3(4f, 0f, 0f), OpenRange, CloseRange)).IsFalse();
        AssertThat(seam.Advance(false, new Vector3(4f, 0f, 0f), OpenRange, CloseRange)).IsTrue();
        AssertThat(seam.Phase).IsEqual(SeamPhase.Hidden);
    }

    [TestCase]
    public static void TheCrackGlowsOnlyWhileShutAndTheWallIsOpenOnlyInTheOpenPhase()
    {
        var seam = SeamDoorways.Create();
        AssertThat(seam.GlowShown).IsFalse();
        AssertThat(seam.IsOpen).IsFalse();

        seam.Advance(true, new Vector3(4f, 0f, 0f), OpenRange, CloseRange);
        AssertThat(seam.GlowShown).IsTrue();
        AssertThat(seam.IsOpen).IsFalse();

        seam.Advance(true, Vector3.Zero, OpenRange, CloseRange);
        AssertThat(seam.GlowShown).IsFalse();
        AssertThat(seam.IsOpen).IsTrue();
    }

    [TestCase]
    public static void TheFarSideShowsOnlyThroughAVisibleDoorThatLeadsSomewhere()
    {
        var seam = SeamDoorways.Create();

        AssertThat(seam.Passage(Entry, Exit, true, Opening)).IsEqual(new DoorwayPassage(Entry, Exit, Opening));
        AssertThat(seam.Passage(Entry, Exit, false, Opening).HasValue).IsFalse();
        AssertThat(seam.Passage(Entry, null, true, Opening).HasValue).IsFalse();
    }

    [TestCase]
    public static void AnAnimatedDoorMoveIsMadeOnlyWhenTheDoorChanges()
    {
        var seam = SeamDoorways.Create();

        AssertThat(seam.MoveDoor(false, false)).IsEqual(new DoorMove(0.05f, false, false));
        AssertThat(seam.MoveDoor(false, true).HasValue).IsFalse();
        AssertThat(seam.MoveDoor(true, true)).IsEqual(new DoorMove(1f, true, true));
        AssertThat(seam.MoveDoor(true, true).HasValue).IsFalse();
        AssertThat(seam.MoveDoor(false, true)).IsEqual(new DoorMove(0.05f, true, false));
    }

    [TestCase]
    public static void OnlyAPlayerWhoCameFromTheRoomSideThroughAnOpenDoorCrosses()
    {
        var seam = Open();

        AssertThat(seam.WantsCrossing(Past.Z, Entry, Past, Opening)).IsFalse();
        AssertThat(seam.WantsCrossing(InFront.Z, Entry, InFront, Opening)).IsFalse();
        AssertThat(seam.WantsCrossing(Past.Z, Entry, Past, Opening)).IsTrue();
    }

    [TestCase]
    public static void AnEyeThatLeavesTheOpeningBehindTheWallNoLongerCrosses()
    {
        var seam = Open();
        seam.WantsCrossing(InFront.Z, Entry, InFront, Opening);
        var beside = new Vector3(2f, 0f, -0.1f);

        AssertThat(seam.WantsCrossing(beside.Z, Entry, beside, Opening)).IsFalse();
        AssertThat(seam.WantsCrossing(Past.Z, Entry, Past, Opening)).IsFalse();
    }

    [TestCase]
    public static void AShutSeamLetsNobodyThrough()
    {
        var seam = SeamDoorways.Create();
        seam.WantsCrossing(InFront.Z, Entry, InFront, Opening);

        AssertThat(seam.WantsCrossing(Past.Z, Entry, Past, Opening)).IsFalse();
    }

    [TestCase]
    public static void CrossingCarriesThePlayerToTheExitAndCountsIt()
    {
        var seam = Open();
        seam.WantsCrossing(InFront.Z, Entry, InFront, Opening);

        var crossing = seam.Cross(Entry, Exit, Walker, Vector3.Back, _ => true)!.Value;

        AssertThat(crossing.Landing.Origin).IsEqual(new Vector3(10f, 0f, -0.1f));
        AssertThat(crossing.Velocity).IsEqual(Vector3.Back);
        AssertThat(seam.CrossingCount).IsEqual(1);
        AssertThat(seam.PassedThrough).IsTrue();
        AssertThat(seam.WantsCrossing(Past.Z, Entry, Past, Opening)).IsFalse();
    }

    [TestCase]
    public static void ABlockedLandingTriesHigherSpotsBeforeItRefuses()
    {
        var seam = Open();

        var higher = seam.Cross(Entry, Exit, Walker, Vector3.Zero, spot => spot.Y > 0.6f);
        AssertFloat(higher!.Value.Landing.Origin.Y).IsEqualApprox(0.75f, 0.001f);

        var tries = 0;
        var refused = seam.Cross(Entry, Exit, Walker, Vector3.Zero, _ =>
        {
            tries++;
            return false;
        });

        AssertThat(refused.HasValue).IsFalse();
        AssertThat(tries).IsEqual(5);
        AssertThat(seam.CrossingCount).IsEqual(1);
    }

    [TestCase]
    public static void ASeamWithNoExitLeadsNowhere()
    {
        var seam = Open();

        AssertThat(seam.Cross(Entry, null, Walker, Vector3.Zero, _ => true).HasValue).IsFalse();
        AssertThat(seam.PassedThrough).IsFalse();
    }

    private static ISeamDoorway Open()
    {
        var seam = SeamDoorways.Create();
        seam.Advance(true, Vector3.Zero, OpenRange, CloseRange);
        return seam;
    }
}
