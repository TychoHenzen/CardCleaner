using System;
using System.Diagnostics;

namespace CardCleaner.Scripts.Core.Services;

/// <summary>How a log line reads: the caller's prefix, the severity words and the exception text.</summary>
public static class LogLines
{
    public static string Message(string prefix, string message) => $"[{prefix}] {message}";

    public static string Warning(string prefix, string message) => $"[{prefix}] WARNING: {message}";

    public static string Error(string prefix, string message) => $"[{prefix}] ERROR: {message}";

    public static string Error(string prefix, string message, Exception exception) =>
        $"[{prefix}] ERROR: {message}\n{exception}";

    /// <summary>
    ///     The calling class and method, <paramref name="skipFrames" /> frames above this one. A caller passes the
    ///     frames between itself and the code it names (the log method and the ILog helper), plus this one.
    /// </summary>
    public static string CallerPrefix(int skipFrames)
    {
        var caller = new StackTrace().GetFrame(skipFrames)?.GetMethod();
        return $"{caller?.DeclaringType?.Name ?? "Unknown"}:{caller?.Name ?? "Unknown"}";
    }
}
