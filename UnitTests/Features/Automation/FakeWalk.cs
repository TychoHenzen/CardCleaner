using CardCleaner.Scripts.Features.Automation;
using Godot;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>A player that walks towards where the camera looks while forward is held, 100 ms per frame.</summary>
internal sealed class FakeWalk(TurningRig rig) : IWalkBody
{
    private int _framesWalked;

    public Vector3 Position { get; private set; }
    public int ResetCount { get; private set; }
    public float Speed { get; set; } = 0.5f;

    /// <summary>After this many walked frames, the player is reset; 0 never.</summary>
    public int ResetAfterFrames { get; set; }

    public bool Holding { get; private set; }
    public string LastAction { get; private set; } = "";
    public ulong Ticks { get; private set; }

    public void Forward(string action, bool pressed, float strength)
    {
        LastAction = action;
        Holding = pressed;
    }

    public void Step()
    {
        Ticks += 100;
        if (!Holding)
            return;
        var forward = rig.CameraForward!.Value;
        var flat = new Vector3(forward.X, 0, forward.Z);
        Position += flat.Normalized() * Speed;
        if (++_framesWalked != ResetAfterFrames)
            return;
        ResetCount++;
        Position = Vector3.Zero;
    }
}
