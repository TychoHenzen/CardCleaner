using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using Saveable;
using Saveable.Extensions;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

/// <summary>
/// Reads the committed save written by the save addon (#172 U4). The fixture holds no CLR type names, so moving the
/// save classes to another namespace cannot break a save the player already has. It is read from the project folder
/// with plain file calls, so no engine is needed; the gdUnit suites read the same file through res://.
/// </summary>
[TestSuite]
public class SavedCardReaderFixtureTest
{
    private static readonly string FixturePath = Path.Combine("Tests", "Features", "SaveSlots", "Services",
        "SaveGame", "Fixtures", "game_save_two_cards.json");

    [TestCase]
    public static void FixtureCarriesNoClrTypeNames()
    {
        AssertBool(ReadFixture().Contains("$type")).IsFalse();
    }

    [TestCase]
    public static void FixtureLoadsEverySavedCardFieldThroughTheSaveAddon()
    {
        var tree = SaveExtension.DeserializeObject<TreeSave>(ReadFixture());

        AssertBool(tree!.TryGetCollection("game_save_service", out var save)).IsTrue();
        AssertBool(save!.TryGetProperty<List<object>>("cards", out var entries)).IsTrue();
        var records = entries!.Select(SavedCardReader.Read).ToList();

        AssertThat(records).HasSize(2);
        var held = records[0]!;
        AssertThat(held.Signature!.Value.Elements).IsEqual(SavedCardFixture.HeldElements);
        AssertThat(held.Position).IsEqual(SavedCardFixture.HeldPosition);
        AssertThat(held.Rotation).IsEqual(SavedCardFixture.HeldRotation);
        AssertThat(held.ParentPath).IsEqual(SavedCardFixture.HeldParentPath);

        var placed = records[1]!;
        AssertThat(placed.Signature!.Value.Elements).IsEqual(SavedCardFixture.PlacedElements);
        AssertThat(placed.Position).IsEqual(SavedCardFixture.PlacedPosition);
        AssertThat(placed.Rotation).IsEqual(SavedCardFixture.PlacedRotation);
        AssertThat(placed.ParentPath).IsEqual(SavedCardFixture.PlacedParentPath);
    }

    private static string ReadFixture() => File.ReadAllText(Path.Combine(RepositoryRoot(), FixturePath));

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "project.godot")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("No project.godot above the test binaries");
    }
}
