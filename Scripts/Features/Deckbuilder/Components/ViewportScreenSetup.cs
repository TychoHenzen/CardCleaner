using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// Sets up a 3D mesh and material to display a SubViewport texture in world space.
/// Reusable component for both SimpleWorldMapScreen and IrregularWorldMapScreen.
/// </summary>
public static class ViewportScreenSetup
{
    /// <summary>
    /// Create a custom mesh with explicit UV coordinates for proper texture mapping.
    /// </summary>
    /// <param name="screenMesh">The MeshInstance3D to set up.</param>
    /// <param name="width">Half-width of the quad.</param>
    /// <param name="height">Half-height of the quad.</param>
    public static void SetupScreenMesh(MeshInstance3D screenMesh, float width = 2.6665f, float height = 1.5f)
    {
        // Create a custom mesh with explicit UV coordinates
        var arrayMesh = new ArrayMesh();
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);

        arrays[(int)Mesh.ArrayType.Vertex] = ScreenQuad.Vertices(width, height);
        arrays[(int)Mesh.ArrayType.TexUV] = ScreenQuad.Uvs();
        arrays[(int)Mesh.ArrayType.Normal] = ScreenQuad.Normals();
        arrays[(int)Mesh.ArrayType.Index] = ScreenQuad.Indices();

        // Create the mesh surface
        arrayMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);

        // Assign the custom mesh
        screenMesh.Mesh = arrayMesh;
    }

    /// <summary>
    /// Create a material that displays the viewport texture on the mesh.
    /// </summary>
    /// <param name="viewport">The SubViewport to display.</param>
    /// <param name="screenMesh">The MeshInstance3D to apply the material to.</param>
    public static void SetupScreenMaterial(SubViewport viewport, MeshInstance3D screenMesh)
    {
        // Create a completely new material to avoid any conflicts
        var material = new StandardMaterial3D();

        // Set up the material properties for proper viewport display
        material.AlbedoTexture = viewport.GetTexture();
        material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        material.DisableReceiveShadows = true;
        material.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        material.CullMode = BaseMaterial3D.CullModeEnum.Disabled; // Show both sides

        // Critical: Ensure proper UV mapping
        material.Uv1Scale = Vector3.One;
        material.Uv1Offset = -Vector3.One;

        // Force the material as an override
        screenMesh.MaterialOverride = material;
    }
}
