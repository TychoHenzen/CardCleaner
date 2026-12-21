using System;
using CardCleaner.Scripts.Features.Signage;
using Godot;

namespace CardCleaner.Tests.Features.Signage;

/// <summary>
///     A sign prints its text just off its board, on the front and, for a two-sided board, on the back facing the other
///     way. Its rods rise from the top edge and its post drops from the bottom edge.
/// </summary>
[TestSuite]
public class SignLayoutTest
{
    private static readonly Vector2 Board = new(1.6f, 0.4f);

    [TestCase]
    public static void TheFrontStandsJustOffTheBoardAndWrapsInsideIt()
    {
        var faces = SignLayout.Faces(Board, 0.03f, 0.004f, false, false);

        AssertThat(faces.Count).IsEqual(1);
        AssertThat(faces[0].Name).IsEqual("Front");
        AssertFloat(faces[0].Position.Z).IsGreater(0.015f);
        AssertFloat(faces[0].Turn).IsEqual(0f);
        AssertFloat(faces[0].Width * 0.004f).IsLess(Board.X);
        AssertThat(faces[0].Shaded).IsTrue();
    }

    [TestCase]
    public static void ATwoSidedBoardPrintsTheBackFacingTheOtherWay()
    {
        var faces = SignLayout.Faces(Board, 0.03f, 0.004f, true, false);

        AssertThat(faces.Count).IsEqual(2);
        AssertThat(faces[1].Name).IsEqual("Back");
        AssertFloat(faces[1].Position.Z).IsEqualApprox(-faces[0].Position.Z, 0.0001f);
        AssertFloat(faces[1].Turn).IsEqualApprox(MathF.PI, 0.0001f);
    }

    [TestCase]
    public static void AScreenGlowsOnADarkPanel()
    {
        var painted = new Color(0.5f, 0.6f, 0.7f);

        AssertThat(SignLayout.Faces(Board, 0.03f, 0.004f, false, true)[0].Shaded).IsFalse();
        AssertThat(SignLayout.BoardColor(false, painted)).IsEqual(painted);
        AssertThat(SignLayout.BoardColor(true, painted)).IsEqual(new Color(0.02f, 0.03f, 0.03f));
    }

    [TestCase]
    public static void HangingRodsRiseFromTheTopEdgeInsideTheEnds()
    {
        var size = new Vector2(1.2f, 0.4f);

        var rods = SignLayout.Rods(SignMount.Hanging, 0.6f, size);

        AssertThat(rods.Count).IsEqual(2);
        AssertFloat(rods[0].Position.X).IsEqualApprox(-0.45f, 0.001f);
        AssertFloat(rods[1].Position.X).IsEqualApprox(0.45f, 0.001f);
        foreach (var rod in rods)
        {
            AssertFloat(rod.Position.Y - 0.3f).IsEqualApprox(0.2f, 0.001f);
            AssertFloat(rod.Position.Y + 0.3f).IsEqualApprox(0.8f, 0.001f);
        }
    }

    [TestCase]
    public static void ANarrowSignHangsItsRodsAQuarterInFromEachEnd()
    {
        var rods = SignLayout.Rods(SignMount.Hanging, 0.6f, new Vector2(0.4f, 0.2f));

        AssertFloat(rods[1].Position.X).IsEqualApprox(0.1f, 0.001f);
    }

    [TestCase]
    public static void APostDropsFromTheBottomEdge()
    {
        var rods = SignLayout.Rods(SignMount.Post, 0.3f, new Vector2(0.4f, 0.2f));

        AssertThat(rods.Count).IsEqual(1);
        AssertFloat(rods[0].Position.Y + 0.15f).IsEqualApprox(-0.1f, 0.001f);
        AssertFloat(rods[0].Position.Y - 0.15f).IsEqualApprox(-0.4f, 0.001f);
    }

    [TestCase]
    public static void AWallSignOrAMountOfNoLengthBuildsNoRods()
    {
        AssertThat(SignLayout.Rods(SignMount.Wall, 1f, Board).Count).IsEqual(0);
        AssertThat(SignLayout.Rods(SignMount.Hanging, 0f, Board).Count).IsEqual(0);
    }

    [TestCase]
    public static void ATextFitsInsideTheMarginsAndTheHeight()
    {
        // 0.004 m a pixel: the printable width of 1.6 m is 0.92 of it, and the height is the board's.
        AssertThat(SignLayout.Fits(new Vector2(367f, 100f), 0.004f, Board)).IsTrue();
        AssertThat(SignLayout.Fits(new Vector2(369f, 100f), 0.004f, Board)).IsFalse();
        AssertThat(SignLayout.Fits(new Vector2(100f, 101f), 0.004f, Board)).IsFalse();
    }
}
