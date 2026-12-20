using Godot;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>What a cardboard box does with the world around it, as plain rules over values.</summary>
public static class CartonRules
{
    // How far below the rim an aim still counts as aimed at the open top.
    private const float OpenTopMargin = 0.05f;

    // A spilled item is set down beside the box, one a little higher than the last.
    private const float SpillSide = 0.65f;
    private const float SpillStep = 0.08f;

    /// <summary>
    ///     True when a point on the box, at height <paramref name="localY" /> in the box's frame, is aimed at its open
    ///     top, where a click puts the hand's item: the flaps are open and the point lies near the rim or above it.
    /// </summary>
    public static bool AimsAtOpenTop(bool lidOpen, float localY) =>
        lidOpen && localY >= CartonSpace.OutsideHeight - OpenTopMargin;

    // A box catches what lands on it only while it stands in the world (not carried, not on a cleared layer) with its
    // flaps open.
    // ASSUMPTION: a shut box catches nothing (Risk Low), so a delivery stacked on a sealed carton stays on top of it.
    public static bool Catches(bool lidOpen, bool opened, bool held, uint collisionLayer) =>
        lidOpen && !opened && !held && collisionLayer != 0;

    /// <summary>
    ///     Where the <paramref name="index" />-th spilled item is set down: beside the box along its
    ///     <paramref name="sideAxis" />, one step higher than the one before.
    /// </summary>
    public static Vector3 SpillPoint(Vector3 boxOrigin, Vector3 sideAxis, int index) =>
        boxOrigin + sideAxis * SpillSide + Vector3.Up * (SpillStep * (index + 1));
}
