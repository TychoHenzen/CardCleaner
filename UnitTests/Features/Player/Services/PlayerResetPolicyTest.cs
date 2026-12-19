using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Services;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Player.Services;

[TestSuite]
public class PlayerResetPolicyTest
{
    private static readonly Vector3 Safe = new(0f, 1f, 0f);
    private static readonly Vector3 Spawn = new(5f, 1f, 5f);

    private IPlayerResetPolicy _policy = null!;

    [BeforeTest]
    public void Setup() => _policy = PlayerResetPolicies.Create();

    [TestCase]
    public void ThePlanIsTheLastSafePosition()
    {
        var plan = _policy.Plan(() => true, Tracker(Safe, Spawn));

        Assertions.AssertThat(plan).IsEqual(Safe);
    }

    [TestCase]
    public void ThePlanFallsBackToTheSpawnWhenNoSafePositionIsKnown()
    {
        var plan = _policy.Plan(() => true, Tracker(null, Spawn));

        Assertions.AssertThat(plan).IsEqual(Spawn);
    }

    [TestCase]
    public void ThereIsNoPlanWithoutAPosition()
    {
        Assertions.AssertThat(_policy.Plan(() => true, Tracker(null, null))).IsNull();
    }

    [TestCase]
    public void ThereIsNoPlanWithoutAPlayerOrATracker()
    {
        Assertions.AssertThat(_policy.Plan(() => false, Tracker(Safe, Spawn))).IsNull();
        Assertions.AssertThat(_policy.Plan(() => true, null)).IsNull();
    }

    [TestCase]
    public void AStartedResetBlocksTheNextOneUntilTheCooldownRunsOut()
    {
        _policy.Started(Safe);
        var searched = false;

        var plan = _policy.Plan(() => searched = true, Tracker(Safe, Spawn));

        Assertions.AssertThat(plan).IsNull();
        Assertions.AssertBool(_policy.IsOnCooldown).IsTrue();
        Assertions.AssertBool(searched).IsFalse(); // The player is not even searched for during the cooldown

        _policy.Tick(1.5f);
        Assertions.AssertBool(_policy.IsOnCooldown).IsTrue();

        _policy.Tick(0.6f);
        Assertions.AssertBool(_policy.IsOnCooldown).IsFalse();
        Assertions.AssertThat(_policy.Plan(() => true, Tracker(Safe, Spawn))).IsEqual(Safe);
    }

    private static ISafePositionTracker Tracker(Vector3? lastSafe, Vector3? spawn)
    {
        var tracker = Substitute.For<ISafePositionTracker>();
        tracker.GetLastSafePosition().Returns(lastSafe);
        tracker.GetSpawnPosition().Returns(spawn);
        return tracker;
    }
}
