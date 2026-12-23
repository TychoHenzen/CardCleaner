namespace CardCleaner.Scripts.Features.Automation;

public static class ViewAims
{
    public static IViewAim Create(IAimRig rig, IFrameClock clock, IPointer mouse) =>
        new ViewAimModel(rig, clock, mouse);
}
