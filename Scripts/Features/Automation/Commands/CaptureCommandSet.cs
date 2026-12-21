using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>One drawn frame read back from a viewport.</summary>
public interface ICapturedFrame
{
    int Width { get; }
    int Height { get; }
    void Resize(int width, int height);
    Error SavePng(string path);
}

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

/// <summary>
///     Saves what the main viewport drew. Needs a real renderer; a headless run has nothing to read back.
/// </summary>
public static class CaptureCommandSet
{
    private const int MinimumWidth = 16;

    public static void Register(ICommandTable table, ICapturePort capture) =>
        table.Add(new AutomationCommand("screenshot",
            "{path: absolute .png, width?: px (scaled, keeps aspect), viewport?: SubViewport path} saves the next "
            + "drawn frame of the window, or of one SubViewport (a PC screen, a card render)",
            args => Screenshot(capture, args)));

    private static async Task<JsonNode?> Screenshot(ICapturePort capture, JsonObject args)
    {
        var path = TargetPath(args);
        if (capture.Headless)
            throw new AutomationException("this run is headless: there is no rendered frame to capture");

        var frame = await capture.Capture(SourceViewport(capture, args))
                    ?? throw new AutomationException("the viewport returned no image");
        if (args.OptionalNumber("width") is { } width)
            ScaleDown(frame, width);
        var error = frame.SavePng(path);
        if (error != Error.Ok)
            throw new AutomationException($"saving {path} failed: {error}");
        return new JsonObject { ["path"] = path, ["width"] = frame.Width, ["height"] = frame.Height };
    }

    private static string TargetPath(JsonObject args)
    {
        var path = args.RequiredString("path");
        if (!Path.IsPathRooted(path) && !path.StartsWith("user://", StringComparison.Ordinal))
            throw new AutomationException("\"path\" must be absolute or user://");
        return path;
    }

    private static string? SourceViewport(ICapturePort capture, JsonObject args)
    {
        if (args.OptionalString("viewport") is not { } path)
            return null;
        var isViewport = capture.IsViewport(path) ?? throw new AutomationException($"no node at {path}");
        return isViewport ? path : throw new AutomationException($"{path} is not a Viewport");
    }

    private static void ScaleDown(ICapturedFrame frame, double width)
    {
        if (width < MinimumWidth || width >= frame.Width)
            return;
        frame.Resize((int)width, (int)(frame.Height * width / frame.Width));
    }
}
