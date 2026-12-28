using Godot;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>The settings file the engine reads and writes, one value at a time.</summary>
public interface IOptionsDocument
{
    Error Load(string path);
    float Number(string section, string key, float fallback);
    bool Flag(string section, string key, bool fallback);
    int Whole(string section, string key, int fallback);
    void Write(string section, string key, float value);
    void Write(string section, string key, bool value);
    void Write(string section, string key, int value);
    Error Save(string path);

    /// <summary>Renames <paramref name="source" /> over <paramref name="target" />.</summary>
    Error Replace(string source, string target);
}
