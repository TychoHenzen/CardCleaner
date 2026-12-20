using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using Godot;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class SavedCardsTest
{
    private static readonly float[] Elements = [0.1f, -0.2f, 0.3f, -0.4f, 0.5f, -0.6f, 0.7f, -0.8f];

    [TestCase]
    public static void ACardRecordReadsBackEveryFieldItWrote()
    {
        var written = SavedCards.RecordOf(Elements, 42, 6, new Vector3(1f, 2f, 3f), new Vector3(0f, 1f, 0f),
            "/root/World/Shelf");

        var read = SavedCardReader.Read(written)!;

        AssertThat(read.Signature!.Value.Elements).IsEqual(Elements);
        AssertThat(read.LookSeed).IsEqual(42);
        AssertThat(read.Price).IsEqual(6);
        AssertThat(read.Position).IsEqual(new Vector3(1f, 2f, 3f));
        AssertThat(read.Rotation).IsEqual(new Vector3(0f, 1f, 0f));
        AssertThat(read.ParentPath).IsEqual("/root/World/Shelf");
    }

    [TestCase]
    public static void ACardWithNoSignatureSeedPriceOrParentKeepsThemAbsent()
    {
        var written = SavedCards.RecordOf(null, null, null, Vector3.Zero, Vector3.Zero, null);

        AssertThat(written.Keys).Contains("signature_elements", "look_seed", "price");
        var read = SavedCardReader.Read(written)!;

        AssertBool(read.Signature.HasValue).IsFalse();
        AssertObject(read.LookSeed).IsNull();
        AssertObject(read.Price).IsNull();
        AssertThat(read.ParentPath).IsEqual("");
    }
}
