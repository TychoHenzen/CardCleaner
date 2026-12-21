using System;
using System.Text.Json.Nodes;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>What the centre ray of the camera meets.</summary>
public sealed record ViewHit(JsonNode? Collider, Vector3 Position);

/// <summary>Where the camera is, where it looks and what it looks at.</summary>
public sealed record ViewReading(Vector3 Camera, Vector3 Forward, ViewHit? Hit);

/// <summary>Angles of the active camera and the reply that describes its view.</summary>
public static class ViewMath
{
    public const string PlayerGroup = "player";
    public const float LookRayMeters = 50f;

    /// <summary>
    ///     Yaw in degrees (0 looks along -Z, positive turns left) and pitch in degrees (positive looks up).
    /// </summary>
    public static Vector2 YawPitch(Vector3 forward)
    {
        var dir = forward.Normalized();
        var yaw = Degrees(CoreMath.Atan2(-dir.X, -dir.Z));
        var pitch = Degrees(MathF.Asin(CoreMath.Clamp(dir.Y, -1f, 1f)));
        return new Vector2(yaw, pitch);
    }

    /// <summary>
    ///     The signed smallest angle from <paramref name="from" /> to <paramref name="to" />, in degrees.
    /// </summary>
    public static float AngleDelta(float from, float to)
    {
        var turn = (((to - from + 180f) % 360f) + 360f) % 360f;
        return CoreMath.IsEqualApprox(turn, 360f) ? -180f : turn - 180f;
    }

    public static JsonObject Describe(ViewReading reading)
    {
        var angles = YawPitch(reading.Forward);
        var view = new JsonObject
        {
            ["camera"] = AutomationJson.Of(reading.Camera),
            ["yaw"] = Math.Round(angles.X, 2),
            ["pitch"] = Math.Round(angles.Y, 2)
        };
        if (reading.Hit is { } hit)
        {
            view["looking_at"] = hit.Collider;
            view["hit"] = AutomationJson.Of(hit.Position);
        }

        return view;
    }

    private static float Degrees(float radians) => radians * (180f / MathF.PI);
}
