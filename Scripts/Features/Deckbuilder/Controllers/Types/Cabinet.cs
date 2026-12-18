using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;

namespace CardCleaner.Scripts.Features.Deckbuilder.Controllers;

/// <summary>The cabinet's decisions; <see cref="Cabinets.Create"/> builds it.</summary>
internal sealed class Cabinet : ICabinet
{
    private readonly CabinetCycle _cycle = new();

    public bool CanToggleMapKind => _cycle.CanToggleMapKind;

    public bool CanActivate(bool hasAbilityCards, bool hasMapCard) => hasAbilityCards && hasMapCard;

    public CabinetView ViewOf(MapGenerationType picked) =>
        new(ScreenOf(picked), MapKindToggle.Describe(picked), MapKindToggle.IsGrid(picked));

    public MapGenerationType? PressMapKind(MapGenerationType picked)
    {
        if (!_cycle.CanToggleMapKind)
            return null;

        var next = MapKindToggle.Next(picked);
        ILog.Print($"Map kind switched to {next}");
        return next;
    }

    public CabinetPress PressActivate(
        MapGenerationType picked,
        bool slotsFilled,
        bool hasIrregularScreen,
        bool hasPipeline)
    {
        ILog.Print("Activation button pressed!");

        if (_cycle.IsAwaitingReset)
        {
            ILog.Print("Resetting map view after session complete");
            var finished = _cycle.Reset();
            return new CabinetPress(CabinetPressKind.Reset, finished, ScreenOf(finished));
        }

        var refusal = CabinetCycle.StartRefusal(picked, slotsFilled, hasIrregularScreen, hasPipeline);
        if (refusal != null)
        {
            ILog.Error(refusal);
            return new CabinetPress(CabinetPressKind.Refused, picked, ScreenOf(picked), refusal);
        }

        ILog.Print($"Cards present - starting {picked} map session...");

        // Record the kind before the slots change, so every refresh from here on sees a running session.
        _cycle.Start(picked);
        return new CabinetPress(CabinetPressKind.Start, picked, ScreenOf(picked));
    }

    public CabinetReaction SessionStateChanged(SessionState newState)
    {
        if (!_cycle.IsRunning)
            return CabinetReaction.None;

        if (newState == SessionState.SessionComplete)
        {
            ILog.Print("Session complete - map revealed, awaiting reset");
            _cycle.Complete();
            return CabinetReaction.AwaitMapReset;
        }

        if (newState != SessionState.WaitingForCards)
            return CabinetReaction.None;

        ILog.Print("Session ended without completing - cabinet idle again");
        _cycle.ReturnToIdle();
        return CabinetReaction.ReturnedToIdle;
    }

    private static CabinetScreen ScreenOf(MapGenerationType kind) =>
        MapKindToggle.IsGrid(kind) ? CabinetScreen.Grid : CabinetScreen.Irregular;
}
