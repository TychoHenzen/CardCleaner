using System;

namespace CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     A saved game was asked to load while no scene is the game's current scene, so there is nothing to restore it
///     into. <see cref="SlotSession" /> logs it as one plain line and leaves the slot marked as not loaded.
/// </summary>
internal sealed class NoSceneToLoadException()
    : InvalidOperationException("the game was not loaded because no scene is loaded");
