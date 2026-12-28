using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine calls the raw input commands make.</summary>
public interface IInputPort
{
    Key Keycode(string name);
    string KeyName(Key code);
    bool HasAction(string name);
    void Send(KeyEdge key);
    void SendAction(string name, bool pressed, float strength);
}
