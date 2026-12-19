using System.Collections.Generic;
using CardCleaner.Scripts.Features.Pause.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using NSubstitute;

namespace CardCleaner.Tests.Features.Pause.Models;

[TestSuite]
public class PauseModelTest
{
    private CursorClaims _claims = null!;
    private ICursorOwner _cursor = null!;
    private IPauseModel _model = null!;

    [BeforeTest]
    public void Setup()
    {
        _claims = new CursorClaims();
        _cursor = new ClaimsCursor(_claims);
        _model = PauseModels.Create();
        _model.Attach(_cursor, null);
    }

    [TestCase]
    public void AModelStartsUnpausedWithTheHudShowing()
    {
        Assertions.AssertBool(_model.Paused).IsFalse();
        Assertions.AssertBool(_model.MenuVisible).IsFalse();
        Assertions.AssertBool(_model.HudVisible).IsTrue();
        Assertions.AssertBool(_model.OptionsVisible).IsFalse();
        Assertions.AssertThat(_model.SaveStatus).IsNull();
    }

    [TestCase]
    public void EscapePausesShowsTheMenuAndHoldsACursorClaim()
    {
        _model.EscapePressed(false);

        Assertions.AssertBool(_model.Paused).IsTrue();
        Assertions.AssertBool(_model.MenuVisible).IsTrue();
        Assertions.AssertBool(_model.HudVisible).IsFalse();
        Assertions.AssertBool(_claims.HasClaims).IsTrue();
    }

    [TestCase]
    public void EscapeWhilePausedResumesAndReleasesTheClaim()
    {
        _model.EscapePressed(false);
        _model.EscapePressed(true);

        Assertions.AssertBool(_model.Paused).IsFalse();
        Assertions.AssertBool(_model.MenuVisible).IsFalse();
        Assertions.AssertBool(_model.HudVisible).IsTrue();
        Assertions.AssertBool(_claims.HasClaims).IsFalse();
    }

    [TestCase]
    public void EscapeWithAForeignClaimDoesNotPause()
    {
        _claims.Claim(new object());

        _model.EscapePressed(false);

        Assertions.AssertBool(_model.Paused).IsFalse();
        Assertions.AssertBool(_model.MenuVisible).IsFalse();
    }

    [TestCase]
    public void EscapeWhilePausedResumesEvenWithAForeignClaim()
    {
        _model.EscapePressed(false);
        _claims.Claim(new object());

        _model.EscapePressed(true);

        Assertions.AssertBool(_model.Paused).IsFalse();
    }

    [TestCase]
    public void WithoutACursorServiceItStillPausesAndResumes()
    {
        var model = PauseModels.Create();

        model.EscapePressed(false);
        Assertions.AssertBool(model.Paused).IsTrue();

        model.EscapePressed(true);
        Assertions.AssertBool(model.Paused).IsFalse();
    }

    [TestCase]
    public void ResumingClosesTheOptionsScreen()
    {
        _model.Pause();
        _model.OpenOptions();
        Assertions.AssertBool(_model.OptionsVisible).IsTrue();

        _model.Unpause();

        Assertions.AssertBool(_model.OptionsVisible).IsFalse();
    }

    [TestCase]
    public void CloseOptionsHidesOnlyTheOptionsScreen()
    {
        _model.Pause();
        _model.OpenOptions();

        _model.CloseOptions();

        Assertions.AssertBool(_model.OptionsVisible).IsFalse();
        Assertions.AssertBool(_model.Paused).IsTrue();
    }

    [TestCase]
    public void SaveReportsSavedOrFailedAndNoSaveCommandIsAFailure()
    {
        var save = Substitute.For<ISaveGameCommand>();
        save.ManualSave().Returns(true);
        _model.Attach(_cursor, save);

        _model.SavePressed();
        Assertions.AssertThat(_model.SaveStatus).IsEqual("Saved");

        save.ManualSave().Returns(false);
        _model.SavePressed();
        Assertions.AssertThat(_model.SaveStatus).IsEqual("Save failed");

        _model.Attach(_cursor, null);
        _model.SavePressed();
        Assertions.AssertThat(_model.SaveStatus).IsEqual("Save failed");
    }

    [TestCase]
    public void QuitToMenuLeavesAfterASuccessfulSaveAndResumes()
    {
        var save = Substitute.For<ISaveGameCommand>();
        save.ManualSave().Returns(true);
        _model.Attach(_cursor, save);
        _model.Pause();

        var leave = _model.QuitToMenuPressed();

        Assertions.AssertBool(leave).IsTrue();
        Assertions.AssertBool(_model.Paused).IsFalse();
        Assertions.AssertThat(_model.SaveStatus).IsEqual("Saved");
    }

    [TestCase]
    public void QuitToMenuStaysPausedWhenTheSaveFails()
    {
        var save = Substitute.For<ISaveGameCommand>();
        save.ManualSave().Returns(false);
        _model.Attach(_cursor, save);
        _model.Pause();

        var leave = _model.QuitToMenuPressed();

        Assertions.AssertBool(leave).IsFalse();
        Assertions.AssertBool(_model.Paused).IsTrue();
        Assertions.AssertThat(_model.SaveStatus).IsEqual("Save failed - not leaving");
    }

    [TestCase]
    public void EveryChangeRaisesChanged()
    {
        var raised = 0;
        _model.Changed += () => raised++;

        _model.Pause();
        _model.OpenOptions();
        _model.CloseOptions();
        _model.Unpause();

        Assertions.AssertThat(raised).IsEqual(4);
    }

    [TestCase]
    public void PausedChanged_CarriesTheNewValue_EvenWhenTheModelAlreadyHadIt()
    {
        var seen = new List<bool>();
        _model.PausedChanged += seen.Add;

        // The tree was paused by another writer, so the model's own Paused is still false
        _model.EscapePressed(true);
        _model.Pause();
        _model.Pause();
        _model.OpenOptions();
        _model.Unpause();

        Assertions.AssertThat(seen).IsEqual(new List<bool> { false, true, true, false });
    }

    private sealed class ClaimsCursor(CursorClaims claims) : ICursorOwner
    {
        public void Claim(object owner) => claims.Claim(owner);

        public void Release(object owner) => claims.Release(owner);

        public bool HasClaimOtherThan(object owner) => claims.HasClaimOtherThan(owner);
    }
}
