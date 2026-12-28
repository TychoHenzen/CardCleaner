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
