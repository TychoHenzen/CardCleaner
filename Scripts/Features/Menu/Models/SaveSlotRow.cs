using CardCleaner.Scripts.Features.SaveSlots.Models;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>One row of the slot list: its node name, its text and whether its Load button works.</summary>
public sealed record SaveSlotRow(string Name, string Text, bool CanLoad, SaveSlotInfo Slot);
