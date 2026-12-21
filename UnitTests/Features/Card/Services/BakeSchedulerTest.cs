using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Models.EffectBaking;
using CardCleaner.Scripts.Features.Card.Services;

namespace CardCleaner.Tests.Features.Card.Services;

/// <summary>The scheduler of the card art bevel maps, driven with bakes the test completes by hand.</summary>
[TestSuite]
public class BakeSchedulerTest
{
    // Art read back in one frame.
    private const int ReadbacksPerFrame = 2;

    private sealed class Art(string name)
    {
        public string Name { get; } = name;
    }

    private sealed class Map(CardEffectNormalMap source)
    {
        public CardEffectNormalMap Source { get; } = source;
    }

    private sealed class Rig
    {
        public readonly Dictionary<Art, TaskCompletionSource<CardEffectNormalMap>> Bakes = new();
        public readonly List<Art> Started = [];
        public readonly List<(Art Art, Exception? Error)> Failures = [];
        public readonly HashSet<Art> Unbakeable = [];
        public readonly IBakeScheduler<Art, Map> Scheduler;

        public Rig()
        {
            Scheduler = BakeSchedulers.Create<Art, Map>(StartBake, source => new Map(source),
                (art, error) => Failures.Add((art, error)));
        }

        public void Finish(Art art) => Bakes[art].SetResult(new CardEffectNormalMap(1, 1, [1, 2, 3, 4]));

        private Task<CardEffectNormalMap>? StartBake(Art art)
        {
            Started.Add(art);
            if (Unbakeable.Contains(art)) return null;

            var bake = new TaskCompletionSource<CardEffectNormalMap>();
            Bakes[art] = bake;
            return bake.Task;
        }
    }

    [TestCase]
    public static void ARequestDoesNotBakeWhileTheCallerWaits()
    {
        var rig = new Rig();
        Map? map = null;

        var queued = rig.Scheduler.Request(new Art("a"), baked => map = baked);

        Assertions.AssertBool(queued).IsTrue();
        Assertions.AssertThat(rig.Started.Count).IsEqual(0);
        Assertions.AssertBool(map == null).IsTrue();
    }

    [TestCase]
    public static void AFinishedBakeIsHandedOutOnTheNextPump()
    {
        var rig = new Rig();
        var art = new Art("a");
        Map? map = null;
        rig.Scheduler.Request(art, baked => map = baked);

        Assertions.AssertBool(rig.Scheduler.Pump()).IsTrue(); // starts the bake
        Assertions.AssertBool(map == null).IsTrue();
        rig.Finish(art);
        Assertions.AssertBool(rig.Scheduler.Pump()).IsFalse(); // hands it out and has nothing left

        Assertions.AssertBool(map != null).IsTrue();
        Assertions.AssertThat(map!.Source.Rgba).IsEqual(new byte[] { 1, 2, 3, 4 });
    }

    [TestCase]
    public static void ManyRequestsForOneArtShareOneBake()
    {
        var rig = new Rig();
        var art = new Art("a");
        Map? first = null;
        Map? second = null;

        var firstQueued = rig.Scheduler.Request(art, baked => first = baked);
        var secondQueued = rig.Scheduler.Request(art, baked => second = baked);
        rig.Scheduler.Pump();
        rig.Finish(art);
        rig.Scheduler.Pump();

        Assertions.AssertBool(firstQueued).IsTrue();
        Assertions.AssertBool(secondQueued).IsFalse();
        Assertions.AssertThat(rig.Started.Count).IsEqual(1);
        Assertions.AssertBool(first != null && ReferenceEquals(first, second)).IsTrue();
    }

    [TestCase]
    public static void ABakedMapIsHandedOverAtOnce()
    {
        var rig = new Rig();
        var art = new Art("a");
        Map? first = null;
        rig.Scheduler.Request(art, baked => first = baked);
        rig.Scheduler.Pump();
        rig.Finish(art);
        rig.Scheduler.Pump();
        Map? later = null;

        var queued = rig.Scheduler.Request(art, baked => later = baked);

        Assertions.AssertBool(queued).IsFalse();
        Assertions.AssertBool(first != null && ReferenceEquals(first, later)).IsTrue();
        Assertions.AssertThat(rig.Started.Count).IsEqual(1);
    }

    [TestCase]
    public static void ABurstOfArtIsReadBackTwoPerFrame()
    {
        var rig = new Rig();
        var arts = new[] { new Art("a"), new Art("b"), new Art("c"), new Art("d"), new Art("e") };
        foreach (var art in arts)
            rig.Scheduler.Request(art, _ => { });

        rig.Scheduler.Pump();
        Assertions.AssertThat(rig.Started.Count).IsEqual(ReadbacksPerFrame);
        rig.Scheduler.Pump();
        Assertions.AssertThat(rig.Started.Count).IsEqual(2 * ReadbacksPerFrame);
        rig.Scheduler.Pump();
        Assertions.AssertThat(rig.Started).IsEqual(new List<Art>(arts));
    }

    [TestCase]
    public static void ArtThatCannotBeReadIsDroppedAndMayBeAskedForAgain()
    {
        var rig = new Rig();
        var art = new Art("a");
        rig.Unbakeable.Add(art);
        var called = false;
        rig.Scheduler.Request(art, _ => called = true);

        var more = rig.Scheduler.Pump();
        rig.Unbakeable.Clear();
        var queuedAgain = rig.Scheduler.Request(art, _ => { });

        Assertions.AssertBool(more).IsFalse();
        Assertions.AssertBool(called).IsFalse();
        Assertions.AssertBool(queuedAgain).IsTrue();
    }

    [TestCase]
    public static void ABakeThatThrowsIsReportedAndNobodyGetsAMap()
    {
        var rig = new Rig();
        var art = new Art("a");
        var called = false;
        rig.Scheduler.Request(art, _ => called = true);
        rig.Scheduler.Pump();

        rig.Bakes[art].SetException(new InvalidOperationException("bake failed"));
        var more = rig.Scheduler.Pump();

        Assertions.AssertBool(more).IsFalse();
        Assertions.AssertBool(called).IsFalse();
        Assertions.AssertThat(rig.Failures.Count).IsEqual(1);
        Assertions.AssertBool(ReferenceEquals(rig.Failures[0].Art, art)).IsTrue();
        Assertions.AssertBool(rig.Failures[0].Error != null).IsTrue();
    }

    [TestCase]
    public static void CancellingDropsTheBakesInFlight()
    {
        var rig = new Rig();
        var art = new Art("a");
        var called = false;
        rig.Scheduler.Request(art, _ => called = true);
        rig.Scheduler.Pump();

        rig.Scheduler.Cancel();
        rig.Finish(art);
        var more = rig.Scheduler.Pump();

        Assertions.AssertBool(more).IsFalse();
        Assertions.AssertBool(called).IsFalse();
    }

    [TestCase]
    public static void ArtAskedForAgainAfterACancelIsBakedAgain()
    {
        var rig = new Rig();
        var reading = new Art("a");
        var waiting = new Art("b");
        var cancelled = false;
        rig.Scheduler.Request(reading, _ => cancelled = true);
        rig.Scheduler.Pump(); // a is baking
        rig.Scheduler.Request(waiting, _ => cancelled = true); // b is not read back yet
        rig.Scheduler.Cancel();
        var maps = 0;

        var readingQueued = rig.Scheduler.Request(reading, _ => maps++);
        var waitingQueued = rig.Scheduler.Request(waiting, _ => maps++);
        rig.Scheduler.Pump();
        rig.Finish(reading);
        rig.Finish(waiting);
        rig.Scheduler.Pump();

        Assertions.AssertBool(readingQueued).IsTrue();
        Assertions.AssertBool(waitingQueued).IsTrue();
        Assertions.AssertThat(maps).IsEqual(2);
        Assertions.AssertBool(cancelled).IsFalse();
    }
}
