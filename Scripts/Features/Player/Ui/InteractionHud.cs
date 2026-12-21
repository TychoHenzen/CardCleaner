using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Pause.Models;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Scripts.Features.Player.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Ui;

/// <summary>
///     The player's aim HUD: a crosshair in the middle of the screen, the click prompt of the object under it
///     ("LMB Pick up card", or "Shift+LMB" for what only a Shift-click does), and a row of key hints at the bottom
///     from <see cref="IControlHints" />. It hides while anything holds the cursor (a menu, the PC, the payment screen)
///     and never takes mouse input.
/// </summary>
public partial class InteractionHud : Control, IDependent
{
    private const float DotRadius = 3f;
    private const float RingRadius = 9f;
    private const float RingWidth = 2f;
    private const int PromptOffset = 30;
    private const int HintBottomMargin = 28;
    private const int FontSize = 18;
    private static readonly Color DotColour = new(1f, 1f, 1f, 0.9f);
    private static readonly Color ShadowColour = new(0f, 0f, 0f, 0.55f);
    private static readonly Color RingColour = new(0.98f, 0.82f, 0.35f, 0.95f);

    private IServiceResolver? _services;
    private HBoxContainer _prompt = null!;
    private Label _promptKey = null!;
    private Label _promptText = null!;
    private HBoxContainer _hintRow = null!;
    private bool _built;

    /// <summary>What the HUD shows.</summary>
    internal IAimHudPresenter Model { get; } = AimHudPresenters.Create();

    /// <summary>The player's interaction ray, whose target the prompt describes.</summary>
    [Export]
    public InteractionSystem? Interaction { get; set; }

    /// <summary>The prompt text shown now, or empty when nothing is aimed at.</summary>
    internal string PromptText => _prompt.Visible ? _promptText.Text : string.Empty;

    /// <summary>The key shown beside the prompt now, or empty when nothing is aimed at.</summary>
    internal string PromptKeyText => _prompt.Visible ? _promptKey.Text : string.Empty;

    /// <summary>The hints shown now, as "Key: action" lines.</summary>
    internal IReadOnlyList<string> HintLines
    {
        get
        {
            var lines = new List<string>();
            foreach (var chip in _hintRow.GetChildren())
                if (chip.GetMeta(HintMeta, "").AsString() is { Length: > 0 } line)
                    lines.Add(line);
            return lines;
        }
    }

    private const string HintMeta = "hint";

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        Build();
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        Model.HintsChanged += ShowHints;
        _services.Get<ICursorOwner>(Model.UseCursor);
        _services.Get<IControlHints>(Model.UseHints);
    }

    public override void _ExitTree() => Model.Detach();

    // A HUD that leaves and re-enters the tree must listen again.
    public override void _EnterTree() => Model.Attach();

    public override void _Process(double delta)
    {
        var shown = Model.IsShownTo(this);
        if (Visible != shown)
            Visible = shown;
        if (!shown)
            return;

        ShowPrompt();
        if (Model.Aim(Interaction?.Target != null))
            QueueRedraw();
    }

    // The interaction system's prompt and its key, which the hand router decides for the items it claims.
    private void ShowPrompt()
    {
        var prompt = Interaction?.Prompt ?? string.Empty;
        _prompt.Visible = AimHudSheet.ShowsPrompt(prompt);
        if (_promptText.Text != prompt)
            _promptText.Text = prompt;
        var key = Interaction?.PromptKey ?? AimHudSheet.ClickKey;
        if (_promptKey.Text != key)
            _promptKey.Text = key;
    }

    public override void _Draw()
    {
        var centre = Size / 2f;
        DrawCircle(centre, DotRadius + 1.5f, ShadowColour);
        DrawCircle(centre, DotRadius, DotColour);
        if (!Model.HasTarget)
            return;
        DrawArc(centre, RingRadius, 0f, Mathf.Tau, 32, ShadowColour, RingWidth + 2f, true);
        DrawArc(centre, RingRadius, 0f, Mathf.Tau, 32, RingColour, RingWidth, true);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
            QueueRedraw();
    }

    private void Build()
    {
        if (_built)
            return;
        _built = true;

        _prompt = new HBoxContainer { Name = "Prompt", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        _prompt.AddThemeConstantOverride("separation", 8);
        _prompt.SetAnchorsPreset(LayoutPreset.Center);
        _prompt.GrowHorizontal = GrowDirection.Both;
        _prompt.OffsetTop = PromptOffset;
        _prompt.OffsetBottom = PromptOffset;
        var keyChip = KeyChip(AimHudSheet.ClickKey);
        _promptKey = keyChip.GetChild<Label>(0);
        _prompt.AddChild(keyChip);
        _promptText = ShadowedLabel(string.Empty);
        _prompt.AddChild(_promptText);
        AddChild(_prompt);

        _hintRow = new HBoxContainer { Name = "Hints", MouseFilter = MouseFilterEnum.Ignore };
        _hintRow.AddThemeConstantOverride("separation", 24);
        _hintRow.SetAnchorsPreset(LayoutPreset.CenterBottom);
        _hintRow.GrowHorizontal = GrowDirection.Both;
        _hintRow.GrowVertical = GrowDirection.Begin;
        _hintRow.OffsetTop = -HintBottomMargin;
        _hintRow.OffsetBottom = -HintBottomMargin;
        AddChild(_hintRow);
    }

    private void ShowHints()
    {
        Build();
        foreach (var chip in _hintRow.GetChildren())
        {
            _hintRow.RemoveChild(chip);
            chip.QueueFree();
        }

        foreach (var hint in Model.Hints)
        {
            var item = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            item.AddThemeConstantOverride("separation", 8);
            item.SetMeta(HintMeta, AimHudSheet.HintLine(hint));
            item.AddChild(KeyChip(hint.Key));
            item.AddChild(ShadowedLabel(hint.Action));
            _hintRow.AddChild(item);
        }
    }

    private static PanelContainer KeyChip(string key)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.95f, 0.95f, 0.97f, 0.95f),
            ContentMarginLeft = 8,
            ContentMarginRight = 8,
            ContentMarginTop = 1,
            ContentMarginBottom = 1,
        };
        style.SetCornerRadiusAll(4);
        var chip = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        chip.AddThemeStyleboxOverride("panel", style);
        var label = new Label { Text = key, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", new Color(0.08f, 0.09f, 0.12f));
        label.AddThemeFontSizeOverride("font_size", FontSize - 2);
        chip.AddChild(label);
        return chip;
    }

    private static Label ShadowedLabel(string text)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.85f));
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }
}
