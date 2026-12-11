using System;
using System.Linq;
using Godot;

namespace CardCleaner.Tests.Features.Shop;

/// <summary>
///     Where a card body shows its art: the middle of the art's top edge (<paramref name="Top" />), the card's centre
///     (<paramref name="Centre" />) and the direction its face looks (<paramref name="Face" />), read from the real
///     card mesh, not from an axis a test picks. The top edge is where the card texture starts (the smallest UV v of
///     the card mesh), so a card shown upside down reads as one.
/// </summary>
public readonly record struct CardFacePoints(Vector3 Top, Vector3 Centre, Vector3 Face)
{
    private const string CardMeshPath = "res://Data/Card/CardMesh.tres";
    private const string CardScenePath = "res://Scenes/Components/CardShader.tscn";
    private const string CardFaceScenePath = Scripts.Features.Card.Components.CardFace.ScenePath;
    private const string CardFaceNode = "Face";
    private const string CardMeshNode = "OuterBox_Baked";

    /// <summary>The points of <paramref name="card" />, in <paramref name="frame" />.</summary>
    public static CardFacePoints In(Node3D frame, Node3D card)
    {
        var toFrame = frame.GlobalTransform.AffineInverse() * card.GlobalTransform;
        var (top, centre, face) = OnBody.Value;
        return new CardFacePoints(toFrame * top, toFrame * centre, (toFrame.Basis * face).Normalized());
    }

    // The same three in the card body's frame, read from the real card: its mesh resource and the transform of the
    // mesh node in the card scene. A test card carries no mesh, so its body stands in for the real one.
    private static readonly Lazy<CardFacePoints> OnBody = new(() =>
    {
        var mesh = GD.Load<ArrayMesh>(CardMeshPath);
        var arrays = mesh.SurfaceGetArrays(0);
        var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var uvs = arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var topV = uvs.Min(uv => uv.Y);
        var edge = vertices.Where((_, i) => uvs[i].Y <= topV + 0.0001f).ToList();
        var top = edge.Aggregate(Vector3.Zero, (sum, v) => sum + v) / edge.Count;

        var onBody = CardMeshNodeTransform();
        return new CardFacePoints(onBody * top, onBody * mesh.GetAabb().GetCenter(), onBody.Basis * Vector3.Up);
    });

    // The mesh lies in the card's face scene, which the card scene instances as its Face child.
    private static Transform3D CardMeshNodeTransform() =>
        StoredTransform(CardScenePath, CardFaceNode) * StoredTransform(CardFaceScenePath, CardMeshNode);

    private static Transform3D StoredTransform(string scene, string nodeName)
    {
        var state = GD.Load<PackedScene>(scene).GetState();
        for (var node = 0; node < state.GetNodeCount(); node++)
        {
            if (state.GetNodeName(node) != nodeName)
                continue;
            for (var property = 0; property < state.GetNodePropertyCount(node); property++)
            {
                if (state.GetNodePropertyName(node, property) == Node3D.PropertyName.Transform)
                    return state.GetNodePropertyValue(node, property).AsTransform3D();
            }

            return Transform3D.Identity;
        }

        throw new InvalidOperationException($"{scene} has no {nodeName}");
    }
}
