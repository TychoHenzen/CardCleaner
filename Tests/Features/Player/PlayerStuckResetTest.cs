using System;
using System.Reflection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Player;

/// <summary>
///     <c>ResetToPosition</c> tells the player's stuck check that the player was moved, so the jump to the new
///     position does not count as distance walked. A player held still across a reset is then reported at the end of
///     the window that holds the reset, not one window later. The check is driven the way <c>_PhysicsProcess</c>
///     drives it, and the player reports to a recording reset service.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PlayerStuckResetTest
{
    private const string PlayerScene = "res://Scenes/Components/player.tscn";

    // 0.5 is exact in binary, so ten steps make exactly the detector's 5 s window.
    private const float Step = 0.5f;
    private const int WindowSteps = 10;

    private static readonly Vector3 Spawn = new(0f, 1f, 0f);
    private static readonly Vector3 Elsewhere = new(40f, 1f, -25f);

    private static readonly MethodInfo CheckStuck = typeof(PlayerController).GetMethod(
        "CheckStuck", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private RecordingResetService _resetService = null!;

    [BeforeTest]
    public void Setup()
    {
        TestServices.Reset();
        _resetService = new RecordingResetService();
        TestServices.Container.RegisterSingleton<IPlayerResetService>(_resetService);
    }

    [AfterTest]
    public void TearDown() => TestServices.Reset();

    [TestCase]
    public void APlayerHeldStillAcrossAResetIsReportedStuckAtTheEndOfTheWindowThatHoldsTheReset()
    {
        // Arrange - the player enters the tree and is injected, so it reports to the recording service
        var player = GD.Load<PackedScene>(PlayerScene).Instantiate<PlayerController>();
        player.Position = Spawn;
        AddNode(player);

        // Act - half a window at the spawn, a reset far away, then the other half of the window held still there
        HoldMovementKey(player, WindowSteps / 2);
        player.ResetToPosition(Elsewhere);
        HoldMovementKey(player, WindowSteps / 2 - 1);
        var reportedBeforeTheWindowCloses = _resetService.Requests;
        HoldMovementKey(player, 1);

        // Assert - without the detector hearing of the reset, the jump to Elsewhere counts as walked distance and
        // this window closes unreported
        AssertThat(reportedBeforeTheWindowCloses).IsEqual(0);
        AssertThat(_resetService.Requests).IsEqual(1);
    }

    // Holds the movement key for <steps> physics steps without the player moving: the stuck check of one step.
    private static void HoldMovementKey(PlayerController player, int steps)
    {
        for (var step = 0; step < steps; step++)
            CheckStuck.Invoke(player, new object[] { Step, true });
    }

    private sealed class RecordingResetService : IPlayerResetService
    {
        /// <summary>How many times the player asked to be put back on safe ground.</summary>
        public int Requests { get; private set; }

        public bool IsOnCooldown => false;

        public event Action? PlayerReset
        {
            add { }
            remove { }
        }

        public bool ResetPlayerToSafety()
        {
            Requests++;
            return true;
        }
    }
}
