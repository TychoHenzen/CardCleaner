namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>Builds the presenter behind the staff app node, so the node holds an interface and never the class.</summary>
public static class StaffScreens
{
    public static IStaffAppPresenter App() => new StaffAppPresenter();
}
