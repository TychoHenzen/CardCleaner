using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Reads the controls of the running tree for the UI commands.</summary>
public sealed class UiList(Node host) : IUiPort
{
    private SceneTree Tree => host.GetTree();

    public IReadOnlyList<UiControl> VisibleControls() =>
        Tree.Root.FindChildren("*", "Control", true, false).OfType<Control>().Where(c => c.IsVisibleInTree())
            .Select(Read).ToList();

    public UiControl? At(string path) =>
        AutomationView.ResolveNode(Tree, path) switch
        {
            Control control => Read(control),
            { } other => new UiControl(other.GetPath().ToString(), other.GetClass(), null, default, false, false, null),
            null => null
        };

    public void SignalPressed(string path) =>
        Tree.Root.GetNode<BaseButton>(path).EmitSignal(BaseButton.SignalName.Pressed);

    private UiControl Read(Control control)
    {
        var viewport = control.GetViewport();
        return new UiControl(control.GetPath().ToString(), control.GetClass(), Textual(control),
            control.GetGlobalRect(), control is BaseButton, control is BaseButton { Disabled: true },
            viewport == Tree.Root ? null : viewport.GetPath().ToString());
    }

    private static string? Textual(Control control) =>
        control switch
        {
            Button button => button.Text,
            Label label => label.Text,
            LineEdit edit => edit.Text,
            RichTextLabel rich => rich.GetParsedText(),
            _ => null
        };
}
