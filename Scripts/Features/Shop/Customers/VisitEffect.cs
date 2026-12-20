using CardCleaner.Scripts.Features.Shop.People;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     One thing a customer's node does next. <see cref="Act" /> turns the figure toward <see cref="Face" /> and
///     <see cref="FaceCounter" /> when given, then plays <see cref="Clip" /> when there is one.
/// </summary>
internal readonly record struct VisitEffect(
    VisitEffectKind Kind,
    Vector3 Point = default,
    FigureClip? Clip = null,
    Vector3? Face = null,
    bool FaceCounter = false)
{
    public static VisitEffect None => new(VisitEffectKind.None);

    public static VisitEffect Walk(Vector3 point) => new(VisitEffectKind.Walk, point);

    public static VisitEffect Act(FigureClip? clip, Vector3? face = null, bool faceCounter = false) =>
        new(VisitEffectKind.Act, Clip: clip, Face: face, FaceCounter: faceCounter);
}
