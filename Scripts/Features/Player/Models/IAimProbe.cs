using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>
///     What the aim needs to know about a target and do to it. The interaction system answers on the nodes and hands
///     the clicks of the items the hand can move to the click router.
/// </summary>
public interface IAimProbe<in T>
    where T : class
{
    /// <summary>False for a target that has been freed since it was found.</summary>
    bool IsAlive(T target);

    /// <summary>The squared distance from the eye to the target, or null without an eye.</summary>
    float? DistanceSquared(T target);

    /// <summary>How far away the target can be clicked from.</summary>
    float Range(T target);

    /// <summary>Whether the click router decides the clicks on the target.</summary>
    bool Claims(T target);

    /// <summary>The router's click on a claimed target, or null when it moves nothing now.</summary>
    ClickPlan? PlanFor(T target, Vector3 point, bool shift);

    /// <summary>The router's click made while nothing usable is aimed at, or null when it does nothing.</summary>
    ClickPlan? PlanForNothing();

    /// <summary>Whether a target the router does not claim accepts a click now.</summary>
    bool CanInteract(T target);

    /// <summary>What a click on an unclaimed target does.</summary>
    string Prompt(T target);

    void Highlight(T target);

    void ClearHighlight(T target);

    void Interact(T target);
}
