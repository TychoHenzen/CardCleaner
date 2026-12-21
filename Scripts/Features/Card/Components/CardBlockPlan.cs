using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>The measurements of the block <see cref="CardBlockLook" /> draws for a neat stack of cards.</summary>
public static class CardBlockPlan
{
    /// <summary>Where the card back art is.</summary>
    public const string CardBackPath = "res://Assets/Graphics/Card back.png";

    private const float BackLift = 0.0005f;

    /// <summary>The cream of the cards' edges.</summary>
    public static readonly Color EdgeColor = new(0.93f, 0.91f, 0.86f);

    /// <summary>The blue shown for the back when the art is not there (a clone without the assets).</summary>
    public static readonly Color PlainBackColor = new(0.16f, 0.2f, 0.36f);

    /// <summary>The card back covers the top face of a block of <paramref name="size" />.</summary>
    public static Vector2 BackSize(Vector3 size) => new(size.X, size.Z);

    /// <summary>
    ///     Where the card back lies for a block placed at <paramref name="at" />: on its top face, lifted a hair so the
    ///     two do not fight over the same pixels.
    /// </summary>
    public static Transform3D BackPose(Transform3D at, Vector3 size) =>
        at.TranslatedLocal(Vector3.Up * (size.Y / 2f + BackLift));
}
