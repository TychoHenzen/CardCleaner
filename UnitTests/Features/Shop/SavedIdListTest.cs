using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop;
using Saveable;

namespace CardCleaner.Tests.Features.Shop;

[TestSuite]
public class SavedIdListTest
{
    private const string Key = "owned";

    [TestCase]
    public static void AListOfIdsIsRead()
    {
        var read = SavedIdList.Read(WithEntry("[\"a\",\"b\"]"), Key, "Test");

        AssertThat(read).IsEqual(new List<string> { "a", "b" });
    }

    [TestCase]
    public static void AnEmptyListIsRead()
    {
        var read = SavedIdList.Read(WithEntry("[]"), Key, "Test");

        AssertThat(read).IsEqual(new List<string>());
    }

    // No entry is an older save, which loads as a fresh shop. It is not a damaged one.
    [TestCase]
    public static void ASaveWithNoEntryReadsAsNull()
    {
        AssertThat(SavedIdList.Read(new NodeSave(), Key, "Test")).IsNull();
    }

    // Read as an empty list, any of these would write a shop with nothing in it over the player's entry.
    [TestCase("not a list")]
    [TestCase("")]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("[1,2]")]
    [TestCase("[\"a\",")]
    [TestCase("[] and more")]
    public static void TextThatIsNoListOfIdsFailsTheRead(string json)
    {
        AssertThrown(() => SavedIdList.Read(WithEntry(json), Key, "Test")).IsInstanceOf<FormatException>();
    }

    [TestCase]
    public static void ANullEntryFailsTheRead()
    {
        var save = new NodeSave();
        save.SetOrAddProperty<string?>(Key, null);

        AssertThrown(() => SavedIdList.Read(save, Key, "Test")).IsInstanceOf<FormatException>();
    }

    // A hand-edited save may hold the list itself, not the text that Save writes.
    [TestCase]
    public static void AListThatIsNotTextFailsTheRead()
    {
        var save = new NodeSave();
        save.SetOrAddProperty(Key, new List<string> { "a" });

        AssertThrown(() => SavedIdList.Read(save, Key, "Test")).IsInstanceOf<FormatException>();
    }

    [TestCase]
    public static void ANumberEntryFailsTheRead()
    {
        var save = new NodeSave();
        save.SetOrAddProperty(Key, 7L);

        AssertThrown(() => SavedIdList.Read(save, Key, "Test")).IsInstanceOf<FormatException>();
    }

    // The failed load logs nothing but the message, so the message says which save it was.
    [TestCase]
    public static void TheFailureMessageNamesTheSave()
    {
        AssertThat(Message(() => SavedIdList.Read(WithEntry("not a list"), Key, "Expansion")))
            .StartsWith("Expansion save is unreadable: ");
    }

    private static string Message(Action action)
    {
        try
        {
            action();
        }
        catch (FormatException ex)
        {
            return ex.Message;
        }

        return "no exception";
    }

    private static NodeSave WithEntry(string json)
    {
        var save = new NodeSave();
        save.SetOrAddProperty(Key, json);
        return save;
    }
}
