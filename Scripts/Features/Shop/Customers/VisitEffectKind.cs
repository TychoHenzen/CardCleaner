namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>What a customer's node does next, as <see cref="CustomerVisit" /> asks.</summary>
internal enum VisitEffectKind
{
    /// <summary>Nothing: the customer stands, or waits for a timer.</summary>
    None,

    /// <summary>Walk to <see cref="VisitEffect.Point" />.</summary>
    Walk,

    /// <summary>Face, and play a clip; then report how many seconds it lasts to <c>ActStarted</c>.</summary>
    Act,

    /// <summary>Face the checkout counter.</summary>
    FaceCounter,

    /// <summary>Give the basket to the checkout.</summary>
    Handoff,

    /// <summary>The visit is over: raise Finished and free the node.</summary>
    Finish,
}
