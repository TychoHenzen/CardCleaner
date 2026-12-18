using CardCleaner.Scripts.Features.Deckbuilder.Controllers;
using CardCleaner.Scripts.Features.Deckbuilder.Services;

namespace CardCleaner.Tests.Features.Deckbuilder.Controllers;

/// <summary>
/// The deck builder cabinet's decisions with no node: a press of the activate button resets a finished session,
/// starts one or is refused, the map kind toggle works only while the cabinet is idle, and a change of the session's
/// state matters only while a session the cabinet started runs. Each picked kind has its screen, status text and
/// biome preview rule, and each press names the screen of the kind it starts, resets or refuses. Which buttons light
/// on a screen is covered by DeckBuilderControllerGridSessionTest.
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
    public void EachPickedKindShowsItsOwnScreenAndNamesItself()
    {
        var cabinet = Cabinets.Create();

        var grid = cabinet.ViewOf(Grid);
        var irregular = cabinet.ViewOf(Irregular);

        AssertThat(grid.Shown.ToString()).IsEqual(nameof(CabinetScreen.Grid));
        AssertThat(grid.KindText).IsEqual(MapKindToggle.Describe(Grid));
        AssertThat(irregular.Shown.ToString()).IsEqual(nameof(CabinetScreen.Irregular));
        AssertThat(irregular.KindText).IsEqual(MapKindToggle.Describe(Irregular));
    }

    [TestCase]
    public void OnlyTheGridViewHasTheBiomePreview()
    {
        var cabinet = Cabinets.Create();

        AssertBool(cabinet.ViewOf(Grid).ShowsBiomePreview).IsTrue();
        AssertBool(cabinet.ViewOf(Irregular).ShowsBiomePreview).IsFalse();
    }

    [TestCase]
    public void EveryPressNamesTheScreenOfItsKind()
    {
        var cabinet = Cabinets.Create();

        var refused = cabinet.PressActivate(Irregular, false, true, true);
        var started = cabinet.PressActivate(Irregular, true, true, true);
        cabinet.SessionStateChanged(SessionState.SessionComplete);
        var reset = cabinet.PressActivate(Grid, false, true, true);

        AssertThat(refused.Screen.ToString()).IsEqual(nameof(CabinetScreen.Irregular));
        AssertThat(started.Screen.ToString()).IsEqual(nameof(CabinetScreen.Irregular));
        AssertThat(reset.Screen.ToString()).IsEqual(nameof(CabinetScreen.Irregular));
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
        AssertThat(press.Screen.ToString()).IsEqual(nameof(CabinetScreen.Grid));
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
