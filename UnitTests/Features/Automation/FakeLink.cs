using System.Collections.Generic;
using CardCleaner.Scripts.Features.Automation;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>A connection that hands out the queued byte chunks and keeps what it is sent.</summary>
internal sealed class FakeLink : IAutomationLink
{
    public Queue<byte[]> Incoming { get; } = new();
    public List<string> Sent { get; } = [];
    public bool Closed { get; set; }

    public byte[] Receive() => Incoming.TryDequeue(out var bytes) ? bytes : [];

    public void Send(byte[] bytes) => Sent.Add(System.Text.Encoding.UTF8.GetString(bytes));
}
