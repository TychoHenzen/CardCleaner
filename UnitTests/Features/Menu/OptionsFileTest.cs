using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Menu.Models;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Menu;

/// <summary>What the options file rules do with a readable, missing, malformed or unwritable file.</summary>
[TestSuite]
public class OptionsFileTest
{
    private const string Path = "user://options.cfg";

    private RecordingLog _log = null!;
    private ILog? _previousSink;
    private MemoryDocument _file = null!;

    [BeforeTest]
    public void Setup()
    {
        _log = new RecordingLog();
        _previousSink = ILog.Sink;
        ILog.Sink = _log;
        _file = new MemoryDocument();
    }

    [AfterTest]
    public void Teardown() => ILog.Sink = _previousSink;

    [TestCase]
    public void SavedOptionsAreWrittenThroughATempFileAndReadBack()
    {
        var options = new GameOptions
        {
            MouseSensitivity = 0.25f, InvertY = true, MasterVolume = 0.5f, MusicVolume = 0.75f, SfxVolume = 0.125f,
            Fullscreen = true, ResolutionIndex = 2, Vsync = false,
        };

        OptionsFile.Save(Path, options, _file);
        var loaded = OptionsFile.Load(Path, _file);

        AssertThat(loaded).IsEqual(options);
        AssertThat(_file.Saved).IsEqual(Path + ".tmp");
        AssertThat(_file.Replaced).IsEqual($"{Path}.tmp>{Path}");
    }

    [TestCase]
    public void SavedValuesAreClamped()
    {
        OptionsFile.Save(Path, GameOptions.Defaults with { MasterVolume = -1f, ResolutionIndex = 99 }, _file);

        var loaded = OptionsFile.Load(Path, _file);

        AssertThat(loaded.MasterVolume).IsEqual(0f);
        AssertThat(loaded.ResolutionIndex).IsEqual(3);
    }

    [TestCase]
    public void AMissingFileGivesTheDefaultsAndLogsNothing()
    {
        _file.LoadResult = Error.FileNotFound;

        AssertThat(OptionsFile.Load(Path, _file)).IsEqual(GameOptions.Defaults);
        AssertThat(_log.Calls.Count).IsEqual(0);
    }

    [TestCase]
    public void AnUnreadableOrThrowingFileGivesTheDefaultsAndWarns()
    {
        _file.LoadResult = Error.ParseError;
        var unreadable = OptionsFile.Load(Path, _file);
        _file.LoadFailure = new InvalidOperationException("bad");
        var thrown = OptionsFile.Load(Path, _file);

        AssertThat(unreadable).IsEqual(GameOptions.Defaults);
        AssertThat(thrown).IsEqual(GameOptions.Defaults);
        AssertThat(string.Join("\n", _log.Calls)).IsEqual(
            $"warning:Options file {Path} could not be read (ParseError); using defaults\n"
            + $"warning:Options file {Path} is malformed (bad); using defaults");
    }

    [TestCase]
    public void AFailedWriteOrRenameIsLoggedAndARefusedWriteRenamesNothing()
    {
        _file.SaveResult = Error.FileCantWrite;
        OptionsFile.Save(Path, GameOptions.Defaults, _file);
        AssertThat(_file.Replaced).IsNull();
        _file.SaveResult = Error.Ok;
        _file.ReplaceResult = Error.Failed;
        OptionsFile.Save(Path, GameOptions.Defaults, _file);

        AssertThat(string.Join("\n", _log.Calls)).IsEqual(
            $"error:Could not write options to {Path}.tmp (FileCantWrite)\n"
            + $"error:Could not replace {Path} with {Path}.tmp (Failed)");
    }

    private sealed class MemoryDocument : IOptionsDocument
    {
        private readonly Dictionary<string, object> _values = new();

        public Error LoadResult { get; set; }
        public Exception? LoadFailure { get; set; }
        public Error SaveResult { get; set; }
        public Error ReplaceResult { get; set; }
        public string? Saved { get; private set; }
        public string? Replaced { get; private set; }

        public Error Load(string path) => LoadFailure is { } failure ? throw failure : LoadResult;

        public float Number(string section, string key, float fallback) => Get(section, key, fallback);

        public bool Flag(string section, string key, bool fallback) => Get(section, key, fallback);

        public int Whole(string section, string key, int fallback) => Get(section, key, fallback);

        public void Write(string section, string key, float value) => _values[$"{section}/{key}"] = value;

        public void Write(string section, string key, bool value) => _values[$"{section}/{key}"] = value;

        public void Write(string section, string key, int value) => _values[$"{section}/{key}"] = value;

        public Error Save(string path)
        {
            Saved = path;
            return SaveResult;
        }

        public Error Replace(string source, string target)
        {
            Replaced = $"{source}>{target}";
            return ReplaceResult;
        }

        private T Get<T>(string section, string key, T fallback) =>
            _values.TryGetValue($"{section}/{key}", out var value) ? (T)value : fallback;
    }
}
