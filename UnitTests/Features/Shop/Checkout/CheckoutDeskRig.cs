using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Checkout;

/// <summary>
///     A checkout desk with three queue spots, a money account and a progression, shared by the desk suites so each
///     only states its scenario.
/// </summary>
internal sealed class CheckoutDeskRig
{
    public const int StartingBalance = 100;
    private const int QueueSpotCount = 3;
    private const float QueueSpotStart = 1.4f;
    private const float QueueSpotSpacing = 1.2f;

    public CheckoutDeskRig()
    {
        Money = new MoneyAccount(StartingBalance);
        Progression = new OpenProgression();
        Desk = CheckoutDesks.Create(() => "Counter");
        Desk.Money = Money;
        Desk.Progression = Progression;
        Desk.SetQueueSpots(QueueSpotCount, SpotAt);
    }

    public MoneyAccount Money { get; }

    public OpenProgression Progression { get; }

    public ICheckoutDesk Desk { get; }

    public static QueueSpot SpotAt(int index) => new(0f, 0f, QueueSpotStart + QueueSpotSpacing * index);
}
