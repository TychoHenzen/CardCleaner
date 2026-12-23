namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     The queue of the automation agent: buffers each connection into lines, runs them one at a time in arrival order
///     and replies on the connection that sent each.
/// </summary>
public interface IAutomationInbox
{
    void Add(IAutomationLink link);

    /// <summary>Reads every link, forgets the finished ones and starts the queue when it is idle.</summary>
    void Pump();
}
