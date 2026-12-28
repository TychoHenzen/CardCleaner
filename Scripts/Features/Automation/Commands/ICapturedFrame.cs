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
