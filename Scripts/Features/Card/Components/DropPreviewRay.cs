using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>The aim line a <see cref="DropPreview" /> draws from the held cards to where they would land.</summary>
public static class DropPreviewRay
{
    /// <summary>How far the aim line reaches when nothing is in the way, in metres.</summary>
    public const float Length = 100f;

    /// <summary>The name of the child that draws the line.</summary>
    public const string MeshNode = "PreviewMesh";

    /// <summary>The far end of a line from <paramref name="origin" /> along <paramref name="direction" />.</summary>
    public static Vector3 End(Vector3 origin, Vector3 direction) => origin + direction * Length;

    /// <summary>Where the line stops: at the hit when the ray found one, else at its far end.</summary>
    public static Vector3 Stop(Vector3 end, Vector3? hit) => hit ?? end;
}
