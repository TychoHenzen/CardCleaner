namespace CardCleaner.Scripts.Features.Automation;

public static class Pointers
{
    public static IPointer Create(IPointerDevice device, IFrameClock clock) => new Pointer(device, clock);
}
