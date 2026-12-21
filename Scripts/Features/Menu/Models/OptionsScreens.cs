using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Menu.Models;

public static class OptionsScreens
{
    public static IOptionsScreen Create(IServiceResolver services) => new OptionsScreenModel(services);
}
