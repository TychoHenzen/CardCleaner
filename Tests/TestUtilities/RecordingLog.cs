using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Tests.TestUtilities;

/// <summary>
///     The one recording <see cref="ILog" /> of the tests: it prints nothing and keeps what it was asked to log. Both
///     <c>LogError</c> overloads record the message and drop the exception. It names no Godot type, so the unit tier
///     uses it too. It does not install itself: a test sets <see cref="ILog.Sink" /> and restores it.
/// </summary>
public sealed class RecordingLog : ILog
{
    /// <summary>Every call in order, as <c>message:</c>, <c>warning:</c> or <c>error:</c> and its text.</summary>
    public List<string> Calls { get; } = new();

    public List<string> Warnings { get; } = new();

    public List<string> Errors { get; } = new();

    public void LogMessage(string message) => Calls.Add($"message:{message}");

    public void LogWarning(string message)
    {
        Calls.Add($"warning:{message}");
        Warnings.Add(message);
    }

    public void LogError(string message)
    {
        Calls.Add($"error:{message}");
        Errors.Add(message);
    }

    public void LogError(string message, Exception exception) => LogError(message);
}
