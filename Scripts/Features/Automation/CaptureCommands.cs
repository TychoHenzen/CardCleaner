using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Reads a drawn frame back from a viewport of the running game for the screenshot command.</summary>
public sealed class CaptureCommands(Node host) : ICapturePort
{
    public bool Headless => DisplayServer.GetName() == "headless";

    public bool? IsViewport(string path) =>
        AutomationView.ResolveNode(host.GetTree(), path) is { } node ? node is Viewport : null;

    public async Task<ICapturedFrame?> Capture(string? viewportPath)
    {
        var tree = host.GetTree();
        var viewport = viewportPath == null
            ? tree.Root
            : (Viewport)AutomationView.ResolveNode(tree, viewportPath)!;
        await host.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var image = viewport.GetTexture().GetImage();
        return image == null ? null : new Frame(image);
    }

    private sealed class Frame(Image image) : ICapturedFrame
    {
        public int Width => image.GetWidth();

        public int Height => image.GetHeight();

        public void Resize(int width, int height) => image.Resize(width, height, Image.Interpolation.Bilinear);

        public Error SavePng(string path)
        {
            var folder = System.IO.Path.GetDirectoryName(ProjectSettings.GlobalizePath(path));
            if (!string.IsNullOrEmpty(folder))
                System.IO.Directory.CreateDirectory(folder);
            return image.SavePng(path);
        }
    }
}
