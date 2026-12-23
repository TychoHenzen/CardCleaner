using System.Collections.Generic;
using Godot;
using CardCleaner.Scripts.Features.Shop.Checkout;

namespace CardCleaner.Scripts.Features.Shop.Customers;

public partial class Customer
{
    /// <summary>
    ///     The shelves and the carried stock of one customer, as <see cref="IVisitShelves" /> for its
    ///     <see cref="CustomerVisit" />: it reads the levels through the <see cref="ShelfOfferIndex" /> the visit was
    ///     briefed with and keeps the stock in a <see cref="CarriedStock" />. It also keeps the still copies of the
    ///     basket until the counter takes them. It is nested in the node, so the dependency gate counts its
    ///     references as the customer's own.
    /// </summary>
    private sealed class Shelves : IVisitShelves
    {
        private readonly CarriedStock _carried = new();
        private ShelfOfferIndex? _offers;
        private List<StockItemLook?> _looks = new();

        public int CarriedCount => _carried.Count;

        /// <summary>Reads the levels through <paramref name="offers" /> from now on.</summary>
        public void Use(ShelfOfferIndex offers) => _offers = offers;

        public Vector3? ApproachPointFor(string offerId) => _offers?.ApproachPointFor(offerId);

        public Vector3? StockedLevelAt(string offerId) =>
            _offers?.LevelFor(offerId) is { Count: > 0 } level ? level.GlobalPosition : null;

        public bool TryTake(ShelfOffer offer) =>
            _offers?.LevelFor(offer.OfferId) is { } level && _carried.TryTake(level, offer);

        public void ReturnToSlots() => _carried.ReturnToSlots();

        public IReadOnlyList<ShelfOffer> HandOver()
        {
            var offers = _carried.Offers();
            _looks = _carried.Looks();
            _carried.Free();
            return offers;
        }

        /// <summary>
        ///     The copies of the handed-over items; the caller owns them, and a second call returns none.
        /// </summary>
        public IReadOnlyList<StockItemLook?> TakeLooks()
        {
            var looks = _looks;
            _looks = new List<StockItemLook?>();
            return looks;
        }

        /// <summary>Frees what is carried and the copies the counter never took.</summary>
        public void Free()
        {
            _carried.Free();
            foreach (var look in TakeLooks())
                look?.Discard();
        }
    }
}
