using CardCleaner.Scripts.Core.Resources;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>The furniture the shop knows about, looked up by item id.</summary>
[GlobalClass]
public partial class FurnitureCatalog : PinnedResource
{
    [Export]
    public FurnitureItem[] Items { get; set; } = [];

    /// <summary>The first item with this id (ordinal comparison), or null when none has it.</summary>
    public FurnitureItem? Find(string id) => FurnitureLookup.Find(Items, item => item.Id, id);
}
