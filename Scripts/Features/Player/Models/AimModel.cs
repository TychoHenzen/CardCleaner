using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

internal sealed class AimModel<T>(IAimProbe<T> probe, float scanInterval) : IAimModel<T>
    where T : class
{
    private T? _target;
    private float _timeSinceLastScan;

    public T? Target => _target != null && probe.IsAlive(_target) ? _target : null;

    public Vector3 AimPoint { get; private set; }

    public string Prompt => Target is not { } target ? string.Empty
        : probe.Claims(target) ? RoutedClick(target)?.Plan.Prompt ?? string.Empty
        : probe.Prompt(target);

    public string PromptKey => Target is { } target && probe.Claims(target)
        ? RoutedClick(target)?.Key ?? AimHudSheet.ClickKey
        : AimHudSheet.ClickKey;

    public bool ScanDue(float delta)
    {
        _timeSinceLastScan += delta;
        if (_timeSinceLastScan < scanInterval)
            return false;

        _timeSinceLastScan -= scanInterval; // Preserve fractional remainder to prevent drift
        return true;
    }

    public void Scan(T? hit, Vector3? point)
    {
        if (point is { } met)
            AimPoint = met;

        Retarget(hit != null && IsUsable(hit) ? hit : null);
    }

    public void Click(bool pressed, bool shift)
    {
        if (!pressed)
            return;

        // Judged again at the click: the target can change between scans.
        if (Target is not { } target || !IsUsable(target))
            probe.PlanForNothing()?.Apply();
        else if (probe.Claims(target))
            probe.PlanFor(target, AimPoint, shift)?.Apply();
        else
            probe.Interact(target);
    }

    private void Retarget(T? candidate)
    {
        var current = Target;
        if (ReferenceEquals(candidate, current))
        {
            _target = current;
            return;
        }

        if (current != null)
            probe.ClearHighlight(current);
        _target = candidate;
        if (candidate != null)
            probe.Highlight(candidate);
    }

    private bool IsUsable(T target) =>
        probe.IsAlive(target) && IsInRange(target)
                              && (probe.Claims(target) ? RoutedClick(target) != null : probe.CanInteract(target));

    private bool IsInRange(T target)
    {
        var range = probe.Range(target);
        return probe.DistanceSquared(target) <= range * range;
    }

    // The plain click's plan, or the Shift-click's when only that moves anything (a deck bigger than the hand's room,
    // an empty hand on the free part of a stocked level), so a target a Shift-click takes from stays the target. The
    // key is the click that carries the plan out.
    private (ClickPlan Plan, string Key)? RoutedClick(T target)
    {
        if (probe.PlanFor(target, AimPoint, false) is { } plain)
            return (plain, AimHudSheet.ClickKey);

        return probe.PlanFor(target, AimPoint, true) is { } shifted
            ? (shifted, AimHudSheet.ShiftClickKey)
            : null;
    }
}
