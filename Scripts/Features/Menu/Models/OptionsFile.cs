using System;
using CardCleaner.Scripts.Core.Interfaces;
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

/// <summary>
///     Reads and writes <see cref="GameOptions" />. Load never throws: a missing, unreadable or malformed file yields
///     the defaults. Save writes a temp file and renames it over the target.
/// </summary>
public static class OptionsFile
{
    public const string DefaultPath = "user://settings.cfg";
    private const string Section = "options";

    public static GameOptions Load(string path, IOptionsDocument document)
    {
        try
        {
            var error = document.Load(path);
            if (error == Error.Ok)
                return Read(document);

            // No file yet is the normal first start: the defaults are the intended result, so only other errors warn.
            if (error != Error.FileNotFound)
                ILog.Warning($"Options file {path} could not be read ({error}); using defaults");

            return GameOptions.Defaults;
        }
        catch (Exception ex)
        {
            ILog.Warning($"Options file {path} is malformed ({ex.Message}); using defaults");
            return GameOptions.Defaults;
        }
    }

    public static void Save(string path, GameOptions options, IOptionsDocument document)
    {
        var clean = options.Clamped();
        document.Write(Section, "mouse_sensitivity", clean.MouseSensitivity);
        document.Write(Section, "invert_y", clean.InvertY);
        document.Write(Section, "master_volume", clean.MasterVolume);
        document.Write(Section, "music_volume", clean.MusicVolume);
        document.Write(Section, "sfx_volume", clean.SfxVolume);
        document.Write(Section, "fullscreen", clean.Fullscreen);
        document.Write(Section, "resolution_index", clean.ResolutionIndex);
        document.Write(Section, "vsync", clean.Vsync);

        var tempPath = path + ".tmp";
        var saveError = document.Save(tempPath);
        if (saveError != Error.Ok)
        {
            ILog.Error($"Could not write options to {tempPath} ({saveError})");
            return;
        }

        var renameError = document.Replace(tempPath, path);
        if (renameError != Error.Ok)
            ILog.Error($"Could not replace {path} with {tempPath} ({renameError})");
    }

    private static GameOptions Read(IOptionsDocument file)
    {
        var defaults = GameOptions.Defaults;
        return new GameOptions
        {
            MouseSensitivity = file.Number(Section, "mouse_sensitivity", defaults.MouseSensitivity),
            InvertY = file.Flag(Section, "invert_y", defaults.InvertY),
            MasterVolume = file.Number(Section, "master_volume", defaults.MasterVolume),
            MusicVolume = file.Number(Section, "music_volume", defaults.MusicVolume),
            SfxVolume = file.Number(Section, "sfx_volume", defaults.SfxVolume),
            Fullscreen = file.Flag(Section, "fullscreen", defaults.Fullscreen),
            ResolutionIndex = file.Whole(Section, "resolution_index", defaults.ResolutionIndex),
            Vsync = file.Flag(Section, "vsync", defaults.Vsync),
        }.Clamped();
    }
}
