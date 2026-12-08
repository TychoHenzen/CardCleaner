using CardCleaner.Scripts.Features.Worldgen.Wfc;

namespace CardCleaner.Tests.Features.Worldgen.Wfc;

[TestSuite]
public class WfcMapGeneratorDefaultsTest
{
    [TestCase]
    public static void OptionalConstraints_AreOnByDefault()
    {
        var generator = new WfcMapGenerator(new WfcAdjacencyRules(new[] { ("grass", "water") }));

        AssertThat(generator.EnableDiminishingReturns).IsTrue();
        AssertThat(generator.EnableSpatialCoherence).IsTrue();
        AssertThat(generator.EnableCompactness).IsTrue();
    }
}
