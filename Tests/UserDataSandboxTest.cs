using System;
using System.IO;
using Godot;

namespace CardCleaner.Tests;

/// <summary>
/// Godot's user:// is the folder the game saves to, so a suite that composes the shop reads and rewrites the player's
/// save slots and settings unless Godot was started with its own user data folder. Run-GdUnit.ps1 gives every test
/// attempt one and names it in an environment variable. This suite fails when user:// is outside the runner's folder.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class UserDataSandboxTest
{
    // Keep this name identical to $UserDataVariable in Scripts/ci/Run-GdUnit.ps1.
    private const string SandboxVariable = "CARDCLEANER_GDUNIT_USERDATA";

    private const string NotSet = SandboxVariable + " is not set: Godot was not started by Run-GdUnit.ps1 or the"
        + " docs/TESTING.md one-liner, so a test can overwrite the player's saves.";

    private static string SandboxFolder()
    {
        string named = OS.GetEnvironment(SandboxVariable);
        AssertThat(!string.IsNullOrEmpty(named)).OverrideFailureMessage(NotSet).IsTrue();
        return Path.GetFullPath(named);
    }

    [TestCase]
    public static void UserDataLivesInsideTheFolderTheRunnerNamed()
    {
        string sandbox = SandboxFolder().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        string user = Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        AssertThat(user.StartsWith(sandbox, StringComparison.OrdinalIgnoreCase))
            .OverrideFailureMessage($"user:// is {user}, outside {sandbox}")
            .IsTrue();
    }

    [TestCase]
    public static void AFileWrittenToUserIsFoundInsideTheFolderTheRunnerNamed()
    {
        string sandbox = SandboxFolder();
        string probe = "sandbox-probe-" + Guid.NewGuid().ToString("N") + ".txt";
        using (var file = Godot.FileAccess.Open("user://" + probe, Godot.FileAccess.ModeFlags.Write))
        {
            file.StoreString("probe");
        }

        string[] found = Directory.GetFiles(sandbox, probe, SearchOption.AllDirectories);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath("user://" + probe));
        AssertInt(found.Length).OverrideFailureMessage($"{probe} not found under {sandbox}").IsEqual(1);
    }
}
