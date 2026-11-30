using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Tests.TestUtilities.Helpers;

/// <summary>
///     Records the errors and warnings the engine logs while it is alive, so a test can fail on one that raises nothing
///     in managed code (a signal disconnected that was never connected). Godot calls a registered logger on the thread
///     that logs, so the list sits behind a lock. Dispose unregisters it.
/// </summary>
public sealed partial class EngineErrorLog : Logger
{
    private readonly object _gate = new();
    private readonly List<string> _messages = [];
    private bool _registered;

    /// <summary>Starts recording. Wrap the result in <c>using</c> so the logger is unregistered again.</summary>
    public static EngineErrorLog Capture()
    {
        var log = new EngineErrorLog { _registered = true };
        OS.AddLogger(log);
        return log;
    }

    /// <summary>The recorded messages containing <paramref name="fragment" />, in the order they were logged.</summary>
    public IReadOnlyList<string> Matching(string fragment)
    {
        lock (_gate)
            return _messages.Where(message => message.Contains(fragment, StringComparison.Ordinal)).ToList();
    }

    public override void _LogError(string function, string file, int line, string code, string rationale,
        bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        lock (_gate)
            _messages.Add($"{rationale} | {code} | {file}:{line}");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _registered)
        {
            _registered = false;
            OS.RemoveLogger(this);
        }

        base.Dispose(disposing);
    }
}
