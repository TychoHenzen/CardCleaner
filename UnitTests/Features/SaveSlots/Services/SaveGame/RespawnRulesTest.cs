using System;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using Godot;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

[TestSuite]
public class RespawnRulesTest
{
    private static readonly float[] Elements = [0.1f, -0.2f, 0.3f, -0.4f, 0.5f, -0.6f, 0.7f, -0.8f];

    [TestCase("", "Node3D", false)]
    [TestCase("World/Shelf", "Node3D", true)]
    [TestCase("World/Shelf", "Missing", false)]
    [TestCase("World/Player/Camera3D", "Camera", false)]
    public static void ACardGoesUnderItsSavedParentOnlyWhenThatIsA3DNodeThatIsNotTheCamera(string path,
        string found, bool underParent)
    {
        var expected = underParent ? RespawnRules.SpawnParent.Found : RespawnRules.SpawnParent.World;

        AssertBool(RespawnRules.ParentFor(path, Enum.Parse<RespawnRules.ParentLookup>(found)) == expected).IsTrue();
    }

    [TestCase]
    public static void ACardNamesAParentOnlyWhenItsPathIsNotEmpty()
    {
        AssertBool(RespawnRules.NamesParent("")).IsFalse();
        AssertBool(RespawnRules.NamesParent("World")).IsTrue();
    }

    [TestCase]
    public static void ACardWithNoSignatureSpawnsWithABlankOneThatIsClearedAgain()
    {
        var saved = new SavedCardRecord(null, Vector3.Zero, Vector3.Zero, "");

        AssertBool(RespawnRules.ClearsSignature(saved)).IsTrue();
        AssertThat(RespawnRules.SpawnSignature(saved)).IsEqual(new CardSignature());
    }

    [TestCase]
    public static void ACardWithASignatureSpawnsWithItAndKeepsIt()
    {
        var saved = new SavedCardRecord(new CardSignature(Elements), Vector3.Zero, Vector3.Zero, "");

        AssertBool(RespawnRules.ClearsSignature(saved)).IsFalse();
        AssertThat(RespawnRules.SpawnSignature(saved).Elements).IsEqual(Elements);
    }

    [TestCase]
    public static void ACardSpawnsAtItsSavedPositionAndRotation()
    {
        var saved = new SavedCardRecord(null, new Vector3(1f, 2f, 3f), new Vector3(0f, 1.5f, 0f), "");

        var transform = RespawnRules.SpawnTransform(saved);

        AssertThat(transform.Origin).IsEqual(new Vector3(1f, 2f, 3f));
        AssertThat(transform.Basis.GetEuler().Y).IsEqualApprox(1.5f, 0.0001f);
    }
}
