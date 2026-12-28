using System.Text.Json.Nodes;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The Shift, Ctrl and Alt a command asks to hold.</summary>
public sealed record KeyModifiers(bool Shift, bool Ctrl, bool Alt)
{
    public static readonly KeyModifiers None = new(false, false, false);

    public static KeyModifiers From(JsonObject? args) =>
        args == null ? None : new KeyModifiers(args.Flag("shift"), args.Flag("ctrl"), args.Flag("alt"));
}
