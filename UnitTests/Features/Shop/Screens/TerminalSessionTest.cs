using CardCleaner.Scripts.Features.Shop.Screens;

namespace CardCleaner.Tests.Features.Shop.Screens;

[TestSuite]
public class TerminalSessionTest
{
    [TestCase]
    public void ASessionStartsClosed()
    {
        AssertThat(TerminalSessions.Create().IsOpen).IsFalse();
    }

    [TestCase]
    public void OpeningWhenAllowedOpensItOnce()
    {
        ITerminalSession session = TerminalSessions.Create();

        AssertThat(session.TryOpen(true)).IsTrue();
        AssertThat(session.IsOpen).IsTrue();
        AssertThat(session.TryOpen(true)).IsFalse();
    }

    [TestCase]
    public void AnOpenThatIsNotAllowedLeavesItClosed()
    {
        ITerminalSession session = TerminalSessions.Create();

        AssertThat(session.TryOpen(false)).IsFalse();
        AssertThat(session.IsOpen).IsFalse();
    }

    [TestCase]
    public void ClosingActsOnceAndOnlyWhenOpen()
    {
        ITerminalSession session = TerminalSessions.Create();
        AssertThat(session.TryClose()).IsFalse();

        session.TryOpen(true);

        AssertThat(session.TryClose()).IsTrue();
        AssertThat(session.IsOpen).IsFalse();
        AssertThat(session.TryClose()).IsFalse();
    }

    [TestCase]
    public void TheCloseActionClosesOnlyAnOpenSession()
    {
        ITerminalSession session = TerminalSessions.Create();
        AssertThat(session.ClosesOn(true)).IsFalse();

        session.TryOpen(true);

        AssertThat(session.ClosesOn(true)).IsTrue();
        AssertThat(session.ClosesOn(false)).IsFalse();
    }
}
