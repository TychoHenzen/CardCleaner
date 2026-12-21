using Godot;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Card.Models;
using System;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
/// Handles spawning of card instances with proper generation and setup.
/// </summary>
[Service(typeof(ICardSpawningService))]
public partial class CardSpawningService : Node, ICardSpawningService, IServiceProvider, IDependent
{
    /// <summary>
    /// Emitted when a new card is spawned, allowing other systems to connect to it
    /// </summary>
    public event Action<CardController>? CardSpawned;

    [Export] public PackedScene? CardScene;
    private ICardGenerator _generator = null!;
    private IRandom _rng = null!;
    private IServiceResolver? _services;

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        AddToGroup("service_providers");
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<IRandom>(rng => _rng = rng);
        _services.Get<ICardGenerator>(gen => _generator = gen);
    }

    public void RegisterServices(IServiceContainer container)
    {
        container.RegisterSingleton<ICardSpawningService>(this);
    }

    public Node3D? SpawnCard(CardSignature signature, Transform3D spawnTransform, Node3D parent)
        => SpawnCard(signature, null, spawnTransform, parent);

    public Node3D? SpawnCard(CardSignature signature, int? lookSeed, Transform3D spawnTransform, Node3D parent)
    {
        if (CardScene?.Instantiate() is not Node3D cardInstance)
            return null;

        // Add to parent and set transform
        parent.AddChild(cardInstance);
        cardInstance.GlobalTransform = spawnTransform;
        cardInstance.Name = CardSpawnRules.CardName;

        var look = CardSpawnRules.LookSeed(signature, lookSeed, _rng);

        // Set up card controller with signature
        if (cardInstance is CardController controller)
        {
            controller.Signature = signature;
            controller.LookSeed = look;

            // Emit signal so other systems can connect to this new card
            CallDeferred(MethodName.EmitCardSpawnedSignal, controller);
        }

        // Dressed a frame later, once the generator has been resolved and the card is ready.
        var face = cardInstance.GetNodeOrNull<CardFace>(CardSpawnRules.FaceName);
        if (face != null)
            Callable.From(() => DressFace(face, signature, look)).CallDeferred();

        return cardInstance;
    }

    public Node3D? SpawnRandomCard(Transform3D spawnTransform, Node3D parent)
    {
        return SpawnCard(CardSpawnRules.RandomSignature(_rng), spawnTransform, parent);
    }

    public Vector3 GetRandomOffset(Vector3 offsetRange)
    {
        return CardSpawnRules.RandomOffset(_rng, offsetRange);
    }

    // The card may have been freed before its deferred dressing ran.
    private void DressFace(CardFace face, CardSignature signature, int? look)
    {
        if (IsInstanceValid(face))
            face.Dress(_generator, signature, look);
    }

    private void EmitCardSpawnedSignal(CardController card)
    {
        CardSpawned?.Invoke(card);
    }
}
