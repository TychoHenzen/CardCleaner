using CardCleaner.Scripts.Features.Deckbuilder.Controllers;
using CardCleaner.Scripts.Features.Deckbuilder.Services;

namespace CardCleaner.Tests.Features.Deckbuilder.Controllers;

/// <summary>
/// The deck builder cabinet's decisions with no node: a press of the activate button resets a finished session,
/// starts one or is refused, the map kind toggle works only while the cabinet is idle, and a change of the session's
/// state matters only while a session the cabinet started runs. Which buttons light on a screen is covered by
/// DeckBuilderControllerGridSessionTest.
/// </summary>
[TestSuite]
public class CabinetTest
{
    private const MapGenerationType Grid = MapGenerationType.RegularGrid;
    private const MapGenerationType Irregular = MapGenerationType.IrregularMesh;

    [TestCase]
    public void TheActivateButtonLightsOnlyWhenBothSlotsHoldCards()
    {
        var cabinet = Cabinets.Create();

        AssertBool(cabinet.CanActivate(true, true)).IsTrue();
        AssertBool(cabinet.CanActivate(true, false)).IsFalse();
        AssertBool(cabinet.CanActivate(false, true)).IsFalse();
        AssertBool(cabinet.CanActivate(false, false)).IsFalse();
    }

    [TestCase]
    public void AnActivatePressWithFilledSlotsStartsASessionOfThePickedKind()
    {
        var cabinet = Cabinets.Create();

        var press = cabinet.PressActivate(Irregular, true, true, true);

        AssertThat(press.Kind.ToString()).IsEqual(nameof(CabinetPressKind.Start));
        AssertThat(press.MapKind).IsEqual(Irregular);
        AssertThat(press.Refusal).IsNull();
    }

    [TestCase]
    public void AnActivatePressIsRefusedForEveryMissingPartAndSaysWhy()
    {
        var cabinet = Cabinets.Create();

        var empty = cabinet.PressActivate(Grid, false, true, true);
        var noScreen = cabinet.PressActivate(Irregular, true, false, true);
        var noPipeline = cabinet.PressActivate(Grid, true, true, false);

        AssertThat(empty.Kind.ToString()).IsEqual(nameof(CabinetPressKind.Refused));
        AssertThat(empty.Refusal).IsEqual("Button pressed but slots not properly filled!");
        AssertThat(noScreen.Kind.ToString()).IsEqual(nameof(CabinetPressKind.Refused));
        AssertThat(noScreen.Refusal).Contains("IrregularMapScreen");
        AssertThat(noPipeline.Kind.ToString()).IsEqual(nameof(CabinetPressKind.Refused));
        AssertThat(noPipeline.Refusal).Contains("IMapPipeline");
        AssertBool(cabinet.CanToggleMapKind).OverrideFailureMessage("A refused press started a session").IsTrue();
    }

    [TestCase]
    public void TheMapKindToggleIsDarkFromTheActivatePressUntilTheResetPress()
    {
        var cabinet = Cabinets.Create();
        AssertBool(cabinet.CanToggleMapKind).IsTrue();

        cabinet.PressActivate(Grid, true, true, true);
        AssertBool(cabinet.CanToggleMapKind).IsFalse();
        AssertThat(cabinet.PressMapKind(Grid)).IsNull();

        cabinet.SessionStateChanged(SessionState.SessionComplete);
        AssertBool(cabinet.CanToggleMapKind).IsFalse();

        cabinet.PressActivate(Grid, false, true, true);
        AssertBool(cabinet.CanToggleMapKind).IsTrue();
        AssertThat(cabinet.PressMapKind(Grid)).IsEqual(Irregular);
        AssertThat(cabinet.PressMapKind(Irregular)).IsEqual(Grid);
    }

    [TestCase]
    public void TheResetPressResetsTheKindThatWasStartedEvenAfterThePickedKindChanged()
    {
        var cabinet = Cabinets.Create();
        cabinet.PressActivate(Grid, true, true, true);
        cabinet.SessionStateChanged(SessionState.SessionComplete);

        var press = cabinet.PressActivate(Irregular, false, true, true);

        AssertThat(press.Kind.ToString()).IsEqual(nameof(CabinetPressKind.Reset));
        AssertThat(press.MapKind).IsEqual(Grid);
        AssertBool(cabinet.CanToggleMapKind).IsTrue();
    }

    [TestCase]
    public void ACompletedSessionAwaitsTheResetPress()
    {
        var cabinet = Cabinets.Create();
        cabinet.PressActivate(Grid, true, true, true);

        AssertThat(Reaction(cabinet, SessionState.GeneratingMap)).IsEqual(nameof(CabinetReaction.None));
        AssertThat(Reaction(cabinet, SessionState.SessionComplete)).IsEqual(nameof(CabinetReaction.AwaitMapReset));
    }

    [TestCase]
    public void ASessionThatFallsBackToWaitingReturnsTheCabinetToIdle()
    {
        var cabinet = Cabinets.Create();
        cabinet.PressActivate(Grid, true, true, true);

        AssertThat(Reaction(cabinet, SessionState.WaitingForCards)).IsEqual(nameof(CabinetReaction.ReturnedToIdle));
        AssertBool(cabinet.CanToggleMapKind).IsTrue();
    }

    [TestCase]
    public void StateChangesOfASessionTheCabinetDidNotStartAreIgnored()
    {
        var cabinet = Cabinets.Create();

        AssertThat(Reaction(cabinet, SessionState.SessionComplete)).IsEqual(nameof(CabinetReaction.None));
        AssertThat(Reaction(cabinet, SessionState.WaitingForCards)).IsEqual(nameof(CabinetReaction.None));
        AssertBool(cabinet.CanToggleMapKind).IsTrue();
    }

    // The enum is internal, so the dynamic dispatch of AssertThat cannot take it: compare its name.
    private static string Reaction(ICabinet cabinet, SessionState state) =>
        cabinet.SessionStateChanged(state).ToString();
}
