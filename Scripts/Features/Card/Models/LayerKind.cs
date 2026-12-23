namespace CardCleaner.Scripts.Features.Card.Models;

/// <summary>The layers a card face is drawn from. The gem sockets and the gems come in eight each.</summary>
public enum LayerKind
{
    CardBase,
    Border,
    Corners,
    ImageBackground,
    DescriptionBox,
    Art,
    Banner,
    Symbol,
    EnergyFill1,
    EnergyFill2,
    EnergyContainer,
    GemSocket,
    Gem
}
