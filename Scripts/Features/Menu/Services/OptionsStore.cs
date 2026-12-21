using System;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Menu.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Menu.Services;

/// <summary>
///     Keeps <see cref="GameOptions" /> in a ConfigFile, under the rules of <see cref="OptionsFile" />.
/// </summary>
// ASSUMPTION: registered under its own type (no interface), because a [Service] with no types names no
// registration; the applier and the menu resolve OptionsStore directly. Medium risk: revisit if a contract is wanted.
[Service(typeof(OptionsStore))]
public class OptionsStore : IOptionsStorage
{
    private readonly string _path;

    // The container builds the public constructor, and it resolves every parameter from the container.
    // A string path is not a service, so the path lives in an internal constructor that only tests call.
    public OptionsStore() : this(OptionsFile.DefaultPath)
    {
    }

    internal OptionsStore(string path)
    {
        _path = path;
    }

    public GameOptions Load() => Read();

    public void Save(GameOptions options)
    {
        using var document = new Document();
        OptionsFile.Save(_path, options, document);
    }

    private GameOptions Read()
    {
        using var document = new Document();
        return OptionsFile.Load(_path, document);
    }

    private sealed class Document : IOptionsDocument, IDisposable
    {
        private readonly ConfigFile _file = new();

        public void Dispose() => _file.Dispose();

        public Error Load(string path) => _file.Load(path);

        public float Number(string section, string key, float fallback) =>
            _file.GetValue(section, key, fallback).AsSingle();

        public bool Flag(string section, string key, bool fallback) => _file.GetValue(section, key, fallback).AsBool();

        public int Whole(string section, string key, int fallback) => _file.GetValue(section, key, fallback).AsInt32();

        public void Write(string section, string key, float value) => _file.SetValue(section, key, value);

        public void Write(string section, string key, bool value) => _file.SetValue(section, key, value);

        public void Write(string section, string key, int value) => _file.SetValue(section, key, value);

        public Error Save(string path) => _file.Save(path);

        public Error Replace(string source, string target) =>
            DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(source), ProjectSettings.GlobalizePath(target));
    }
}
