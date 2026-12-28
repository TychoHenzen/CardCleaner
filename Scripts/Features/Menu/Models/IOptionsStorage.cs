namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>Where the options are kept between runs.</summary>
public interface IOptionsStorage
{
    GameOptions Load();
    void Save(GameOptions options);
}
