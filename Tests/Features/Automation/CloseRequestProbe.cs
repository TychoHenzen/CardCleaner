using System.Collections.Generic;
using Godot;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>A test node that records in its log each window close request it gets.</summary>
public partial class CloseRequestProbe : Node
{
    public const string Received = "close request";

    public List<string> Log { get; } = new();

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
            Log.Add(Received);
    }
}
