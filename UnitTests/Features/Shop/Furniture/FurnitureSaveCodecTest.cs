using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Shop.Furniture;

[TestSuite]
public class FurnitureSaveCodecTest
{
    [TestCase]
    public static void RoundTripKeepsEveryField()
    {
        var records = new List<FurnitureRecord>
        {
            new("shelf_unit", 8f, 6f, 1, false),
            new("shelf_unit", 3.5f, 2f, 0, true),
        };

        var decoded = FurnitureSaveCodec.Decode(FurnitureSaveCodec.Encode(records));

        AssertInt(decoded.Count).IsEqual(2);
        AssertString(decoded[0].Id).IsEqual("shelf_unit");
        AssertFloat(decoded[0].X).IsEqual(8f);
        AssertFloat(decoded[0].Z).IsEqual(6f);
        AssertInt(decoded[0].QuarterTurns).IsEqual(1);
        AssertBool(decoded[0].IsBox).IsFalse();
        AssertString(decoded[1].Id).IsEqual("shelf_unit");
        AssertFloat(decoded[1].X).IsEqual(3.5f);
        AssertFloat(decoded[1].Z).IsEqual(2f);
        AssertInt(decoded[1].QuarterTurns).IsEqual(0);
        AssertBool(decoded[1].IsBox).IsTrue();
    }

    // A furniture entry that is no JSON list fails the load. Read as an empty list, it would clear the shop.
    [TestCase(null)]
    [TestCase("")]
    [TestCase("not a list")]
    [TestCase("{not json")]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("[{\"Id\": \"shelf_unit\"},")]
    [TestCase("[] and more")]
    public static void TextThatIsNoListFailsTheDecode(string? json)
    {
        AssertThrown(() => FurnitureSaveCodec.Decode(json)).IsInstanceOf<FormatException>();
    }

    [TestCase]
    public static void AnEmptyListDecodesToNoRecords()
    {
        AssertInt(FurnitureSaveCodec.Decode("[]").Count).IsEqual(0);
    }

    [TestCase]
    public static void OneBadRecordIsSkippedAndTheOthersSurvive()
    {
        const string json = """
            [
              { "Id": "shelf_unit", "X": 8, "Z": 6, "QuarterTurns": 1, "IsBox": false },
              { "Id": "shelf_unit", "X": "abc", "Z": 6, "QuarterTurns": 0, "IsBox": false },
              null,
              5,
              { "X": 1, "Z": 2, "QuarterTurns": 0, "IsBox": false },
              { "Id": "shelf_unit", "X": 3.5, "Z": 2, "QuarterTurns": 0, "IsBox": true }
            ]
            """;
        var sink = new RecordingLog();
        var previous = ILog.Sink;
        ILog.Sink = sink;
        try
        {
            var decoded = FurnitureSaveCodec.Decode(json);

            AssertInt(decoded.Count).IsEqual(2);
            AssertFloat(decoded[0].X).IsEqual(8f);
            AssertFloat(decoded[1].X).IsEqual(3.5f);
            AssertInt(sink.Errors.Count).IsEqual(4);
            AssertBool(sink.Errors[0].Contains("record 1")).IsTrue();
        }
        finally
        {
            ILog.Sink = previous;
        }
    }
}
