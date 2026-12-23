using System.Threading.Tasks;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine calls the screenshot command makes.</summary>
public interface ICapturePort
{
    /// <summary>True when no renderer draws a frame.</summary>
    bool Headless { get; }

    /// <summary>Null when there is no node at the path, else whether that node is a viewport.</summary>
    bool? IsViewport(string path);

    /// <summary>
    ///     The next drawn frame of the viewport at <paramref name="viewportPath" /> (the window when null), or null
    ///     when the viewport gave no image.
    /// </summary>
    Task<ICapturedFrame?> Capture(string? viewportPath);
}
