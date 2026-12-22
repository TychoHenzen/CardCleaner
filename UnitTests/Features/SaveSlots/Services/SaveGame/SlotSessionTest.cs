using System;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class SlotSessionTest
{
    [TestCase]
    public static void ASessionWithoutItsFilesSavesAndLoadsNothing()
    {
        var session = new SlotSession();
        var captured = false;
        var applied = false;

        AssertBool(session.Save(() => { captured = true; return "{}"; })).IsFalse();
        session.Load(_ => applied = true);

        AssertBool(captured).IsFalse();
        AssertBool(applied).IsFalse();
    }

    [TestCase]
    public static void ASaveWritesThePayloadToTheActiveSlotOnly()
    {
        var (session, files) = Start();

        AssertBool(session.Save(() => "{\"tree\":1}")).IsTrue();

        AssertBool(files.Exists(SaveSlotLayout.FileFor(Name("a")))).IsTrue();
        AssertBool(files.Exists(SaveSlotLayout.FileFor(Name("b")))).IsFalse();
        AssertThat(new SlotStore(files).Load(Name("a")).Envelope!.Payload).IsEqual("{\"tree\":1}");
    }

    [TestCase]
    public static void ALoadHandsTheSavedPayloadToTheCaller()
    {
        var (session, files) = Start();
        new SlotStore(files).Save(Name("a"), "{\"tree\":2}", DateTime.UtcNow);
        string? applied = null;

        session.Load(payload => applied = payload);

        AssertThat(applied).IsEqual("{\"tree\":2}");
    }

    [TestCase]
    public static void ASlotWithNoFileStartsFreshAndIsSavedByTheNextSave()
    {
        var (session, files) = Start();
        var applied = false;

        session.Load(_ => applied = true);

        AssertBool(applied).IsFalse();
        AssertBool(session.Save(() => "{}")).IsTrue();
        AssertBool(files.Exists(SaveSlotLayout.FileFor(Name("a")))).IsTrue();
    }

    [TestCase]
    public static void ARefusedSaveIsLeftAsItWasAndNothingIsApplied()
    {
        var (session, files) = Start();
        const string text = "{\"Version\":2,\"Payload\":\"{}\"}";
        files.Seed(SaveSlotLayout.FileFor(Name("a")), text);
        var applied = false;

        session.Load(_ => applied = true);

        AssertBool(applied).IsFalse();
        AssertBool(session.Save(() => "{}")).IsFalse();
        AssertThat(files.WriteCalls).IsEqual(0);
        AssertThat(files.Peek(SaveSlotLayout.FileFor(Name("a")))).IsEqual(text);
    }

    [TestCase]
    public static void ASaveWhoseLoadThrewIsLeftAsItWas()
    {
        var (session, files) = Start();
        var text = SaveEnvelope.Write("{}", DateTime.UtcNow);
        files.Seed(SaveSlotLayout.FileFor(Name("a")), text);

        session.Load(_ => throw new FormatException("bad record"));

        AssertBool(session.Save(() => "{}")).IsFalse();
        AssertThat(files.WriteCalls).IsEqual(0);
        AssertThat(files.Peek(SaveSlotLayout.FileFor(Name("a")))).IsEqual(text);
    }

    [TestCase]
    public static void AFailedLoadLogsTheKindOfErrorAndWhereItWasThrown()
    {
        var (session, files) = Start();
        files.Seed(SaveSlotLayout.FileFor(Name("a")), SaveEnvelope.Write("{}", DateTime.UtcNow));
        var log = new RecordingLog();
        var previous = ILog.Sink;
        ILog.Sink = log;
        try
        {
            session.Load(_ => ThrowTheBadRecord());
        }
        finally
        {
            ILog.Sink = previous;
        }

        var line = log.Errors.Single(error => error.StartsWith("Failed to load game", StringComparison.Ordinal));
        AssertBool(line.Contains("System.FormatException", StringComparison.Ordinal)).IsTrue();
        AssertBool(line.Contains("bad record", StringComparison.Ordinal)).IsTrue();
        AssertBool(line.Contains(nameof(ThrowTheBadRecord), StringComparison.Ordinal)).IsTrue();
    }

    [TestCase]
    public static void ALoadWithNoSceneLogsOnePlainLineAndRefusesTheNextSave()
    {
        var (session, files) = Start();
        var file = SaveSlotLayout.FileFor(Name("a"));
        var text = SaveEnvelope.Write("{}", DateTime.UtcNow);
        files.Seed(file, text);
        var log = new RecordingLog();
        var previous = ILog.Sink;
        ILog.Sink = log;
        try
        {
            session.Load(_ => throw new NoSceneToLoadException());
        }
        finally
        {
            ILog.Sink = previous;
        }

        var line = log.Errors.Single(error => error.Contains("no scene is loaded", StringComparison.Ordinal));
        AssertBool(line.Contains("Exception", StringComparison.Ordinal)).IsFalse();
        AssertBool(session.Save(() => "{}")).IsFalse();
        AssertThat(files.WriteCalls).IsEqual(0);
        AssertThat(files.Peek(file)).IsEqual(text);
    }

    private static void ThrowTheBadRecord() => throw new FormatException("bad record");

    [TestCase]
    public static void ASlotIsSavedAgainOnceItLoads()
    {
        var (session, files) = Start();
        var file = SaveSlotLayout.FileFor(Name("a"));
        files.Seed(file, "not a save");
        session.Load(_ => { });
        AssertBool(session.SaveManually(() => "{}")).IsFalse();

        files.Seed(file, SaveEnvelope.Write("{}", DateTime.UtcNow));
        session.Load(_ => { });

        AssertBool(session.SaveManually(() => "{}")).IsTrue();
    }

    [TestCase]
    public static void ASaveWhoseCaptureThrowsWritesNothingAndReportsFalse()
    {
        var (session, files) = Start();

        AssertBool(session.Save(() => throw new InvalidOperationException("no scene"))).IsFalse();

        AssertThat(files.WriteCalls).IsEqual(0);
    }

    [TestCase]
    public static void AFileThatTheTestProvidedFirstIsNotReplacedByALateProvider()
    {
        var (session, files) = Start();
        var other = new InMemorySlotFileSystem();

        session.ProvideStore(new SlotStore(other));
        session.Save(() => "{}");

        AssertBool(files.Exists(SaveSlotLayout.FileFor(Name("a")))).IsTrue();
        AssertBool(other.Exists(SaveSlotLayout.FileFor(Name("a")))).IsFalse();
    }

    // A session on slot "a" over in-memory files.
    private sealed class Rig
    {
        public Rig()
        {
            var slots = new ActiveSaveSlot();
            slots.Activate(Name("a"));
            Session.ProvideSlot(slots);
            Session.ProvideStore(new SlotStore(Files));
        }

        public SlotSession Session { get; } = new();

        public InMemorySlotFileSystem Files { get; } = new();

        public void Deconstruct(out SlotSession session, out InMemorySlotFileSystem files)
        {
            session = Session;
            files = Files;
        }
    }

    private static Rig Start() => new();

    private static SaveSlotName Name(string raw)
    {
        if (!SaveSlotName.TryCreate(raw, out var name, out var reason))
            throw new InvalidOperationException(reason);

        return name;
    }
}
