using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Services;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Components;

/// <summary>
///     The look of a pile: a cream mound that follows the count, with its newest
///     <see cref="PileFaces.FacesShown" /> cards lying
///     face up on top, each at its <see cref="PileLayout" /> pose. Each shown card is a <see cref="CardFace" />, the
///     same face a loose card shows, dressed from the card's signature and look seed, so a card looks the same in the
///     pile as out of it. Each face is kept while its card stays among the newest, so a join adds one face and a take
///     frees one, and no other card moves or is dressed again. Every part collides with nothing.
/// </summary>
public partial class PileLook : Node3D, IDependent
{
    private static readonly Lazy<PackedScene> FaceScene = new(() => GD.Load<PackedScene>(CardFace.ScenePath));

    private readonly SphereMesh _moundMesh = new() { IsHemisphere = true };
    private readonly Dictionary<int, CardFace> _shown = new();

    // The card each shown face is waiting to be dressed as, until the generator is resolved.
    private readonly Dictionary<CardFace, StoredCard> _undressed = new();

    private IServiceResolver? _services;
    private ICardGenerator? _generator;

    public PileLook()
    {
        AddChild(new MeshInstance3D
        {
            Name = "Mound",
            Mesh = _moundMesh,
            MaterialOverride = CardBlockLook.EdgeMaterial(),
        });
    }

    /// <summary>The face drawn for each shown card, by its index in join order.</summary>
    public IReadOnlyDictionary<int, CardFace> Shown => _shown;

    public void Inject(IServiceResolver services) => _services = services;

    // A pile is built before it enters the tree, so its first faces are dressed once the generator is resolved.
    public override void _Ready() => _services?.Get<ICardGenerator>(generator =>
    {
        // The pile may have been taken empty and freed before the generator was registered.
        if (!IsInstanceValid(this))
            return;

        _generator = generator;
        foreach (var (face, card) in _undressed.ToList())
            Dress(face, card);
    });

    /// <summary>
    ///     Shows <paramref name="cards" /> (in join order) laid with <paramref name="seed" />: frees the faces of
    ///     cards that left or dropped out of the newest <see cref="PileFaces.FacesShown" />, and adds one for each card
    ///     that joined them.
    /// </summary>
    public void Show(IReadOnlyList<StoredCard> cards, int seed)
    {
        var count = cards.Count;
        var mound = PileFaces.Mound(count);
        (_moundMesh.Radius, _moundMesh.Height) = (mound.Radius, mound.Height);

        foreach (var gone in PileFaces.Gone(_shown.Keys, count))
        {
            // Nothing else holds a shown face: freed at once, so no old card waits outside the tree.
            _undressed.Remove(_shown[gone]);
            _shown[gone].Free();
            _shown.Remove(gone);
        }

        foreach (var index in PileFaces.Missing(_shown.Keys, count))
        {
            var face = FaceScene.Value.Instantiate<CardFace>();
            face.Name = $"Card{index}";
            face.Transform = PileLayout.PoseOf(seed, index);
            AddChild(face);
            _shown[index] = face;
            Dress(face, cards[index]);
        }
    }

    private void Dress(CardFace face, StoredCard card)
    {
        if (_generator == null)
        {
            _undressed[face] = card;
            return;
        }

        _undressed.Remove(face);
        face.Dress(_generator, BundleRules.SignatureOf(card), card.LookSeed);
    }
}
