using CardCleaner.Scripts.Features.CardStacks.Models;
using Godot;

namespace CardCleaner.Tests.Features.CardStacks.Models;

[TestSuite]
public class PilePushTest
{
    // The game's walking speed (GameSettings.MovementSpeed) along +X, into a contact whose surface faces -X.
    private static readonly Vector3 Walking = new(5f, 0f, 0f);
    private static readonly Vector3 HeadOn = new(-1f, 0f, 0f);

    // A pile of 150 cards, the mound that more than 100 loose cards turn into, gives way at a quarter of the walking
    // pace: heavy but movable, and well over the 0.5 m a second the issue asks for.
    [TestCase]
    public static void AHundredAndFiftyCardPileMovesAtAQuarterOfTheWalkingPace()
    {
        AssertThat(PilePush.Speed(Walking, HeadOn, 150)).IsEqualApprox(1.25f, 1e-4f);
        AssertThat(PilePush.Speed(Walking, HeadOn, 150)).IsGreaterEqual(PilePush.LeastSpeed);
    }

    [TestCase]
    public static void ABiggerPileMovesMoreSlowlyButNeverSlowerThanTheLeast()
    {
        AssertThat(PilePush.Speed(Walking, HeadOn, 600)).IsLess(PilePush.Speed(Walking, HeadOn, 150));
        AssertThat(PilePush.Speed(Walking, HeadOn, 1_000_000)).IsEqual(PilePush.LeastSpeed);
    }

    [TestCase]
    public static void APileNeverMovesFasterThanTheyWalkAtIt()
    {
        AssertThat(PilePush.Speed(new Vector3(0.3f, 0f, 0f), HeadOn, 150)).IsEqualApprox(0.3f, 1e-4f);
    }

    // The contact on a pile's rim leans up (the dome slopes), and still counts: it is the player's side that matters.
    [TestCase]
    public static void ARimContactThatLeansUpStillPushes()
    {
        AssertThat(PilePush.Speed(Walking, new Vector3(-0.68f, 0.73f, 0f), 150)).IsEqualApprox(1.25f, 1e-4f);
    }

    [TestCase]
    public static void NothingMovesWhenThePlayerWalksAwayFromTheContactOrAlongIt()
    {
        AssertThat(PilePush.Speed(new Vector3(-5f, 0f, 0f), HeadOn, 150)).IsEqual(0f);
        AssertThat(PilePush.Speed(new Vector3(0f, 0f, 5f), HeadOn, 150)).IsEqual(0f);
        AssertThat(PilePush.Speed(Vector3.Zero, HeadOn, 150)).IsEqual(0f);
    }

    // Standing on the pile's top is no push: the contact faces straight up.
    [TestCase]
    public static void StandingOnThePileDoesNotPushIt()
    {
        AssertThat(PilePush.Speed(Walking, Vector3.Up, 150)).IsEqual(0f);
    }

    [TestCase]
    public static void ThePushIgnoresWhatIsHappeningUpAndDown()
    {
        AssertThat(PilePush.Speed(new Vector3(5f, 3f, 0f), HeadOn, 150)).IsEqualApprox(1.25f, 1e-4f);
    }
}
