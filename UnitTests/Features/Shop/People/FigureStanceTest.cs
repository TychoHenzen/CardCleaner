using CardCleaner.Scripts.Features.Shop.People;
using Godot;

namespace CardCleaner.Tests.Features.Shop.People;

[TestSuite]
public class FigureStanceTest
{
    private const float Tolerance = 0.001f;

    // A person 1 m tall and 0.4 m wide, its feet at y.
    private static Aabb Person(float feet) => new(new Vector3(-0.2f, feet, -0.15f), new Vector3(0.4f, 1f, 0.3f));

    [TestCase(0f)]
    [TestCase(-0.5f)]
    [TestCase(0.25f)]
    public static void AWornModelStandsAtTheFigureHeightWithItsFeetOnTheOrigin(float feet)
    {
        var stance = FigureStance.Standing(Person(feet), 1.7f, 0f);

        var stood = stance * Person(feet);

        AssertFloat(stood.Size.Y).IsEqualApprox(1.7f, Tolerance);
        AssertFloat(stood.Position.Y).IsEqualApprox(0f, Tolerance);
    }

    [TestCase]
    public static void AWornModelIsTurnedByTheYaw()
    {
        var stance = FigureStance.Standing(Person(0f), 1f, 180f);

        // The model's own -Z, its face for this hand-built model, now points down the figure's +Z.
        var face = stance.Basis * Vector3.Forward;

        AssertThat(face.Normalized().IsEqualApprox(Vector3.Back)).IsTrue();
    }

    [TestCase]
    public static void AModelWithNoMeshIsOnlyTurned()
    {
        var stance = FigureStance.Standing(null, 1.7f, 90f);

        AssertThat(stance.Origin).IsEqual(Vector3.Zero);
        AssertFloat(stance.Basis.Scale.X).IsEqualApprox(1f, Tolerance);
    }

    [TestCase]
    public static void AModelWithNoHeightIsOnlyTurned()
    {
        var flat = new Aabb(Vector3.Zero, new Vector3(1f, 0f, 1f));

        var stance = FigureStance.Standing(flat, 1.7f, 0f);

        AssertThat(stance.Origin).IsEqual(Vector3.Zero);
        AssertFloat(stance.Basis.Scale.Y).IsEqualApprox(1f, Tolerance);
    }
}
