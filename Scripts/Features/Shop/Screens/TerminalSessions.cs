namespace CardCleaner.Scripts.Features.Shop.Screens;

/// <summary>Builds terminal sessions, so a node holds an <see cref="ITerminalSession" /> and never names the
/// class.</summary>
public static class TerminalSessions
{
    /// <summary>A closed session.</summary>
    public static ITerminalSession Create() => new TerminalSession();
}
