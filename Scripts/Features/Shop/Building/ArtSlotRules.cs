using System;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Building;

/// <summary>When a shop art slot loads its mesh and when its graybox placeholder shows.</summary>
public static class ArtSlotRules
{
    /// <summary>The scale of a slot that sets none.</summary>
    public const float DefaultArtScale = 1.0f;

    /// <summary>How rough the pack atlas material is.</summary>
    public const float PackMaterialRoughness = 0.9f;

    /// <summary>The name of the child that holds the loaded mesh.</summary>
    public const string ArtNodeName = "Art";

    /// <summary>
    ///     True when an edit of the slot's properties reloads the preview: only in the editor, and only once the
    ///     slot is in the tree. While a scene loads, Godot sets the exports before the node is in the tree, so
    ///     nothing reloads then and _Ready does the first load.
    /// </summary>
    public static bool ReloadsInEditor(bool editorHint, bool insideTree) => editorHint && insideTree;

    /// <summary>True when the slot names a mesh file that exists.</summary>
    public static bool CanLoad(string artPath, Func<string, bool> exists) =>
        !string.IsNullOrEmpty(artPath) && exists(artPath);

    /// <summary>The graybox stands in only while no pack mesh is loaded.</summary>
    public static bool PlaceholderShown(bool artLoaded) => !artLoaded;

    /// <summary>
    ///     What the editor's save notifications do to the placeholder: show it before the save, so the scene
    ///     stores visible, and put it back in step with the art after. Null for any other notification.
    /// </summary>
    public static bool? PlaceholderOnSave(bool preSave, bool postSave, bool artLoaded)
    {
        if (preSave)
            return true;
        return postSave ? PlaceholderShown(artLoaded) : null;
    }

    /// <summary>The scale of the loaded mesh.</summary>
    public static Vector3 ArtScaleOf(float scale) => Vector3.One * scale;

    /// <summary>True when at least one mesh took the pack material.</summary>
    public static bool Textured(int meshesCovered) => meshesCovered > 0;
}
