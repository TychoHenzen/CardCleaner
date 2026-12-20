namespace CardCleaner.Scripts.Features.Shop.Screens;

/// <summary>Which app of the PC desktop is open. Only an installed app can open.</summary>
public interface IDesktopScreen
{
    /// <summary>True while the app frame is shown over the icons.</summary>
    bool WindowVisible { get; }

    /// <summary>True when the app has a scene to show.</summary>
    bool IsInstalled(DesktopApp app);

    /// <summary>True while the app is the open one.</summary>
    bool IsShown(DesktopApp app);

    /// <summary>Shows the app, after hiding any other. Does nothing for an app that is not installed.</summary>
    void Open(DesktopApp app);

    /// <summary>Hides the open app and the frame.</summary>
    void Reset();
}
