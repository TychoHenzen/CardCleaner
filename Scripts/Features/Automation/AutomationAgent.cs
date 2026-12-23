using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     The "Automation" autoload. It does nothing unless the run was started with <c>-- --automation-port=N</c> in a
///     debug build (<see cref="AutomationLaunch" />). Then it listens on 127.0.0.1:N for JSON lines
///     (<see cref="AutomationProtocol" />) and runs each command in order on the main thread, also while the tree is
///     paused. tools/e2e/e2e.mjs is the client; tools/e2e/README.md lists the commands.
/// </summary>
public partial class AutomationAgent : Node
{
    private const string Loopback = "127.0.0.1";

    private IAutomationInbox? _inbox;
    private TcpServer? _server;

    public override void _Ready()
    {
        if (AutomationLaunch.Port is not { } port)
        {
            SetProcess(false);
            return;
        }

        ProcessMode = ProcessModeEnum.Always;
        _inbox = AutomationInboxes.Create(new AutomationCommands(this).Execute);
        _server = new TcpServer();
        var error = _server.Listen((ushort)port, Loopback);
        if (error != Error.Ok)
        {
            ILog.Error($"automation: cannot listen on {Loopback}:{port}: {error}");
            SetProcess(false);
            return;
        }

        ILog.Print($"automation: listening on {Loopback}:{port}");
    }

    public override void _Process(double delta)
    {
        while (_server!.IsConnectionAvailable())
            _inbox!.Add(new Link(_server.TakeConnection()));
        _inbox!.Pump();
    }

    public override void _ExitTree() => _server?.Stop();

    /// <summary>One TCP connection as the inbox reads and answers it.</summary>
    private sealed class Link(StreamPeerTcp peer) : IAutomationLink
    {
        public bool Closed => peer.GetStatus() is StreamPeerTcp.Status.None or StreamPeerTcp.Status.Error;

        public byte[] Receive()
        {
            peer.Poll();
            if (peer.GetStatus() != StreamPeerTcp.Status.Connected)
                return Array.Empty<byte>();
            var available = peer.GetAvailableBytes();
            return available > 0 ? peer.GetData(available)[1].AsByteArray() : Array.Empty<byte>();
        }

        public void Send(byte[] bytes)
        {
            peer.Poll();
            if (peer.GetStatus() == StreamPeerTcp.Status.Connected)
                peer.PutData(bytes);
        }
    }
}
