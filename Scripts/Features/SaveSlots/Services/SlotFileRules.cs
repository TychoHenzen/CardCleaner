using System;
using System.Collections.Generic;
using System.IO;

namespace CardCleaner.Scripts.Features.SaveSlots.Services;

/// <summary>
///     The decisions of the slot file system that need no engine: when a delete or a folder create has nothing to do,
///     what a failed step throws, and what a folder listing that did not open holds. <see cref="GodotSlotFileSystem" />
///     asks the engine for the facts and applies the answers.
/// </summary>
internal static class SlotFileRules
{
    /// <summary>A delete of something that is neither a file nor a folder is no error, it has nothing to do.</summary>
    internal static bool DeleteHasWork(bool fileExists, bool folderExists) => fileExists || folderExists;

    /// <summary>A create of a folder that is already there has nothing to do.</summary>
    internal static bool CreateHasWork(bool folderExists) => !folderExists;

    /// <summary>The failure of opening <paramref name="path" /> for writing.</summary>
    internal static IOException OpenForWriteFailed(string path, string error) =>
        new($"Could not open {path} for writing: {error}.");

    /// <summary>The failure of one step on <paramref name="path" /> (write, delete, create), or null when it went.</summary>
    internal static IOException? StepFailed(string step, string path, bool ok, string error) =>
        ok ? null : new IOException($"Could not {step} {path}: {error}.");

    /// <summary>The folders a listing found, or none when the folder could not be opened.</summary>
    internal static IReadOnlyList<string> FoldersOrNone(string[]? listed) => listed ?? Array.Empty<string>();
}
