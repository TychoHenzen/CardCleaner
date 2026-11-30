using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Godot;

namespace CardCleaner.Tests.TestUtilities.Helpers;

/// <summary>
///     Reads the engine's own log file, so a test can fail on an error that
///     managed code never sees. Godot flushes that file on each error.
/// </summary>
public sealed class EngineErrorLog : IDisposable
{
    private const string LogPathSetting = "debug/file_logging/log_path";

    private readonly string _path;
    private readonly long _start;
    private long? _end;

    private EngineErrorLog(string path)
    {
        _path = path;
        _start = Length(path);
    }

    /// <summary>
    ///     Starts reading at the log's current end. Wrap the result in
    ///     <c>using</c> so it stops reading when the test is done.
    /// </summary>
    public static EngineErrorLog Capture()
    {
        var setting = ProjectSettings.GetSettingWithOverride(LogPathSetting);
        var path = ProjectSettings.GlobalizePath(setting.AsString());
        if (!File.Exists(path))
            throw new InvalidOperationException($"No engine log at {path}");
        return new EngineErrorLog(path);
    }

    /// <summary>
    ///     The log lines containing <paramref name="fragment" />, in the
    ///     order the engine wrote them.
    /// </summary>
    public IReadOnlyList<string> Matching(string fragment) =>
        Lines()
            .Where(line => line.Contains(fragment, StringComparison.Ordinal))
            .ToList();

    public void Dispose() => _end ??= Length(_path);

    private string[] Lines()
    {
        using var stream = Open(_path);
        var end = Math.Min(_end ?? stream.Length, stream.Length);
        var bytes = new byte[Math.Max(0L, end - _start)];
        stream.Position = _start;
        stream.ReadExactly(bytes);
        return Encoding.UTF8.GetString(bytes).Split('\n');
    }

    // The open stream's length, not FileInfo.Length, which can lag while
    // Godot writes.
    private static long Length(string path)
    {
        using var stream = Open(path);
        return stream.Length;
    }

    // The engine keeps the file open for writing, so share it both ways.
    // Godot has a FileAccess of its own, hence the full name.
    private static FileStream Open(string path) =>
        new(path, FileMode.Open, System.IO.FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
}
