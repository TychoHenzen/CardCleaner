using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Menu.Models;
using CardCleaner.Scripts.Features.Menu.Services;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using Godot;

namespace CardCleaner.Scripts.Features.Menu.Controllers;

/// <summary>
///     The main menu: continue, new game, load, delete, options and quit, decided by <see cref="IMainMenu" />. It
///     applies the engine-global options and lists the save slots. The saved mouse options are applied when the shop
///     starts (MouseOptionsStartup), not here.
/// </summary>
public partial class MainMenuController : Control, IDependent
{
    public const string ShopScenePath = "res://Scenes/Gameplay/ShopScene.tscn";

    // The paths name the controls inside MainMenu.tscn.
    private const string ContinuePath = "Layout/ContinueButton";
    private const string NewGamePath = "Layout/NewGameButton";
    private const string SlotListPath = "Layout/SlotList";
    private const string OptionsButtonPath = "Layout/OptionsButton";
    private const string QuitPath = "Layout/QuitButton";
    private const string MessagePath = "Layout/MessageLabel";
    private const string NewGameDialogPath = "NewGameDialog";
    private const string NameEditPath = "NewGameDialog/Content/NameEdit";
    private const string DeleteDialogPath = "DeleteDialog";
    private const string OptionsPath = "Options";

    /// <summary>
    ///     Changes the scene. Set it before the node enters the tree to replace the default; _Ready keeps a value that
    ///     is already set and otherwise uses the tree's ChangeSceneToFile.
    /// </summary>
    public Action<string>? ChangeScene;

    /// <summary>Quits the game; set before _Ready to replace the tree's Quit, the same way as ChangeScene.</summary>
    public Action? Quit;

    private IServiceResolver? _services;

    public void Inject(IServiceResolver services)
    {
        _services = services;
    }

    public override void _Ready()
    {
        var menu = MainMenus.Create(_services!.Get<ISaveSlotCatalog>(), _services.Get<IActiveSaveSlot>(),
            () => ChangeScene!(ShopScenePath));
        var store = _services.Get<OptionsStore>();
        var applier = _services.Get<OptionsApplier>();
        ChangeScene ??= path => GetTree().ChangeSceneToFile(path);
        Quit ??= () => GetTree().Quit();
        menu.MessageShown += text => GetNode<Label>(MessagePath).Text = text;
        menu.Listed += (slots, canContinue) =>
        {
            GetNode<Button>(ContinuePath).Disabled = !canContinue;
            GetNode<SlotListController>(SlotListPath).Show(slots);
        };

        GetNode<Button>(ContinuePath).Pressed += menu.ContinueGame;
        GetNode<Button>(NewGamePath).Pressed += OnNewGamePressed;
        GetNode<Button>(OptionsButtonPath).Pressed += () => GetNode<Control>(OptionsPath).Visible = true;
        GetNode<OptionsMenuController>(OptionsPath).Closed += () => GetNode<Control>(OptionsPath).Visible = false;
        GetNode<Button>(QuitPath).Pressed += () => Quit!();
        GetNode<SlotListController>(SlotListPath).LoadRequested += menu.Load;
        GetNode<SlotListController>(SlotListPath).DeleteRequested += slot => AskDelete(menu, slot);
        GetNode<ConfirmationDialog>(NewGameDialogPath).Confirmed += () =>
            menu.NewGame(GetNode<LineEdit>(NameEditPath).Text);
        // Enter in the name field confirms, as the OK button does.
        GetNode<ConfirmationDialog>(NewGameDialogPath).RegisterTextEnter(GetNode<LineEdit>(NameEditPath));
        GetNode<ConfirmationDialog>(DeleteDialogPath).Confirmed += menu.ConfirmDelete;
        GetNode<ConfirmationDialog>(DeleteDialogPath).Canceled += menu.CancelDelete;

        // Engine-global options only; the mouse options are applied when the shop starts (MouseOptionsStartup).
        menu.Guard("Could not apply the saved options.", () => applier.Apply(store.Load(), GetWindow()));
        Input.MouseMode = Input.MouseModeEnum.Visible;
        menu.Refresh();
    }

    private void OnNewGamePressed()
    {
        GetNode<LineEdit>(NameEditPath).Text = string.Empty;
        GetNode<Label>(MessagePath).Text = string.Empty;
        GetNode<ConfirmationDialog>(NewGameDialogPath).PopupCentered();
        GetNode<LineEdit>(NameEditPath).GrabFocus();
    }

    private void AskDelete(IMainMenu menu, SaveSlotInfo slot)
    {
        var dialog = GetNode<ConfirmationDialog>(DeleteDialogPath);
        dialog.DialogText = menu.AskDelete(slot);
        dialog.PopupCentered();
    }
}
