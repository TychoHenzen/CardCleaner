using System;
using System.Threading.Tasks;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>One connection of a client: raw bytes in, raw bytes out.</summary>
public interface IAutomationLink
{
    /// <summary>True once the connection is gone for good.</summary>
    bool Closed { get; }

    /// <summary>The bytes that arrived since the last call; empty when nothing did or the link is not up.</summary>
    byte[] Receive();

    /// <summary>Sends the bytes; does nothing when the link is not up.</summary>
    void Send(byte[] bytes);
}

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

public static class AutomationInboxes
{
    public static IAutomationInbox Create(Func<AutomationRequest, Task<string>> execute) =>
        new AutomationInbox(execute);
}
