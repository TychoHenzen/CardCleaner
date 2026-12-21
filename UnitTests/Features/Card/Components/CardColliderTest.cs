using CardCleaner.Scripts.Features.Card.Components;
using Godot;

namespace CardCleaner.Tests.Features.Card.Components;

[TestSuite]
public class CardColliderTest
{
    [TestCase]
    public static void ACardLiesFlatWithItsThicknessAlongY()
    {
        AssertThat(CardCollider.BoxSize(0.32f, 0.45f, 0.005f)).IsEqual(new Vector3(0.32f, 0.005f, 0.45f));
    }

    [TestCase]
    public static void TheDefaultsAreTheBakedMeshSizeTheDebugLayoutUses()
    {
        AssertThat(CardCollider.DefaultWidth).IsEqual(0.32f);
        AssertThat(CardCollider.DefaultHeight).IsEqual(0.45f);
        AssertThat(CardCollider.DefaultThickness).IsEqual(0.005f);
    }
}
