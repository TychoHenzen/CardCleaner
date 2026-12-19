using CardCleaner.Scripts.Features.Pause.Models;
using Godot;

namespace CardCleaner.Tests.Features.Pause.Models;

[TestSuite]
public class CursorModesTest
{
    [TestCase]
    public void TheCursorShowsWhileAnyoneHoldsAClaimAndIsCapturedOtherwise()
    {
        Assertions.AssertThat(CursorModes.For(true)).IsEqual(Input.MouseModeEnum.Visible);
        Assertions.AssertThat(CursorModes.For(false)).IsEqual(Input.MouseModeEnum.Captured);
    }
}
