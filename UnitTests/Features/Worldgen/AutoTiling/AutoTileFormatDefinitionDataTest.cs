using System.Collections.Generic;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.AutoTiling;

[TestSuite]
public class AutoTileFormatDefinitionDataTest
{
    [TestCase]
    public void TwoDefinitionsBuiltFromTheSameInputsAreEqual()
    {
        var first = CreateFormat();
        var second = CreateFormat();

        AssertBool(first.Equals(second)).IsTrue();
        AssertInt(first.GetHashCode()).IsEqual(second.GetHashCode());
    }

    [TestCase]
    public void DefinitionsDifferingInNameBitmasksOrVariantsAreNotEqual()
    {
        var baseline = CreateFormat();
        var otherName = new AutoTileFormatDefinition(
            "other_format", BitmaskType.Edge4, new HashSet<int> { 0, 1, 2 }, Variants(new Vector2I(2, 0)));
        var otherBitmasks = new AutoTileFormatDefinition(
            "test_format", BitmaskType.Edge4, new HashSet<int> { 0, 1, 3 }, Variants(new Vector2I(2, 0)));
        var otherVariant = new AutoTileFormatDefinition(
            "test_format", BitmaskType.Edge4, new HashSet<int> { 0, 1, 2 }, Variants(new Vector2I(9, 9)));

        AssertBool(baseline.Equals(otherName)).IsFalse();
        AssertBool(baseline.Equals(otherBitmasks)).IsFalse();
        AssertBool(baseline.Equals(otherVariant)).IsFalse();
    }

    private static Dictionary<int, VariantDefinition> Variants(Vector2I third) => new()
    {
        [0] = new(new Vector2I(0, 0)),
        [1] = new(new Vector2I(1, 0)),
        [2] = new(third),
    };

    private static AutoTileFormatDefinition CreateFormat()
    {
        var bitmasks = new HashSet<int> { 0, 1, 2 };
        return new AutoTileFormatDefinition("test_format", BitmaskType.Edge4, bitmasks, Variants(new Vector2I(2, 0)));
    }
}
