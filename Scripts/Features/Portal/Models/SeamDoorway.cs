using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Portal.Models;

internal sealed class SeamDoorway : ISeamDoorway
{
    private const float LandingStep = 0.25f;
    private const int LandingAttempts = 5;
    private const float ClosedDoorScaleX = 0.05f;

    private bool _warnedNoExit;
    private bool _refusedThisOpening;
    private bool _doorOpen;
    private bool _eyeWasInFront;

    public SeamPhase Phase { get; private set; } = SeamPhase.Hidden;

    public bool GlowShown => Phase == SeamPhase.Glowing;

    public bool IsOpen => Phase == SeamPhase.Open;

    public int CrossingCount { get; private set; }

    public bool PassedThrough { get; private set; }

    public void Restore(object? saved) => PassedThrough = saved is true;

    public bool IsTriggered(bool alwaysOpen, bool inBackoffice, IEnumerable<CardSignature> carried) =>
        alwaysOpen || SeamTriggerRule.ShouldShow(inBackoffice, PassedThrough, carried);

    public bool Advance(bool triggered, Vector3 playerOffset, float openRange, float closeRange)
    {
        var distance = new Vector2(playerOffset.X, playerOffset.Z).Length();
        var next = SeamPhaseRule.Next(Phase, triggered, distance, openRange, closeRange);
        if (next == Phase)
            return false;

        ILog.Print($"Wall seam {Phase} -> {next}");
        Phase = next;
        if (next != SeamPhase.Open)
            _refusedThisOpening = false;
        return true;
    }

    public DoorwayPassage? Passage(Transform3D entry, Transform3D? wayOut, bool doorVisible,
        DoorwayOpening opening) =>
        doorVisible && wayOut is { } way ? new DoorwayPassage(entry, way, opening) : null;

    public DoorMove? MoveDoor(bool open, bool animate)
    {
        if (animate && open == _doorOpen)
            return null;

        _doorOpen = open;
        return new DoorMove(open ? 1f : ClosedDoorScaleX, animate, open);
    }

    public bool WantsCrossing(float eyeDepth, Transform3D doorway, Vector3 eye, DoorwayOpening opening)
    {
        if (eyeDepth > 0f)
        {
            _eyeWasInFront = true;
            return false;
        }

        if (!PortalTransform.HasCrossed(doorway, eye, opening))
        {
            _eyeWasInFront = false;
            return false;
        }

        return Phase == SeamPhase.Open && _eyeWasInFront;
    }

    public SeamCrossing? Cross(Transform3D entry, Transform3D? wayOut, Transform3D player, Vector3 velocity,
        Func<Vector3, bool> fits)
    {
        if (wayOut is not { } way)
        {
            if (!_warnedNoExit)
                ILog.Warning("Wall seam has no Exit; the doorway leads nowhere");
            _warnedNoExit = true;
            return null;
        }

        var landing = PortalTransform.Map(player, entry, way);
        if (ClearSpotNear(landing.Origin, fits) is not { } spot)
        {
            if (!_refusedThisOpening)
                ILog.Warning($"Wall seam crossing refused: no room to land near {landing.Origin}");
            _refusedThisOpening = true;
            return null;
        }

        CrossingCount++;
        PassedThrough = true;
        _eyeWasInFront = false;
        ILog.Print($"Wall seam crossed: player moved to {spot}");
        return new SeamCrossing(new Transform3D(landing.Basis, spot),
            PortalTransform.MapVelocity(velocity, entry, way));
    }

    // The first landing candidate the player's shape fits at, or null when every one is blocked.
    private static Vector3? ClearSpotNear(Vector3 landing, Func<Vector3, bool> fits)
    {
        for (var attempt = 0; attempt < LandingAttempts; attempt++)
        {
            var spot = PortalTransform.Candidate(landing, attempt, LandingStep);
            if (fits(spot))
                return spot;
        }

        return null;
    }
}
