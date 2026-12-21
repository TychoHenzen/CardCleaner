# Persistence

Read this when you add saved state or change saving, loading, save slots or a saved node. Moved out of CLAUDE.md, which
keeps only the rules most tasks need. Notes about this area belong here.

Uses the Saveable addon (`addons/saveable/`) with Newtonsoft.Json. Implement `ISaveable` interface with `UniqueID`, `Load(NodeSave)`, and `Save(NodeSave)` methods. The shop's `GameSaveService` (`Scripts/Features/SaveSlots/Services/SaveGame`, with the `Saved*` classes that write and read the cards, containers, decks, piles and hand) autosaves the active slot on a timer and on the pause menu's Save button (`ISaveGameCommand.ManualSave`).

The final save runs on the window's close request (`NotificationWMCloseRequest`), never as the shop leaves the tree:
Godot takes a scene's later children out first, so that save lost loose items a load had put under the root. Quit to
menu saves before changing scene; e2e `quit` sends the request.

`GameSaveService.Load` reads and checks the container, deck and pile, and hand records first (`SaveParts.ReadAll`,
which calls `ContainerRecords.Parse`, `BundleRecords.Parse` and `HandRecords.Parse`), so a malformed one throws before
anything is freed. Then each part is restored in its own step: the hand deferred (`RestoreHand`), containers and decks
and piles under the scene (`RestoreUnderWorld`), and the cards through `ReplaceCards`, which frees the scene's cards at
once and respawns the saved ones deferred, after the hand (`RecreateCards`), skipping a card record it cannot read. A
new part read before anything is freed gets a `<Part>Records` class (plain, no node: its record shape, `RecordOf` and
`Parse`), a `Saved<Part>` class for the node side (`Capture` and `Restore`), and one read line and one restore line
in `Load`.

The save area follows the node and plain split of `docs/ARCHITECTURE.md` (#598). The node classes (`GameSaveService`,
`SavedContainers`, `SavedBundles`, `SavedHand`, `GameSaveService.Respawner`, `GodotSlotFileSystem`) keep the tree, the
engine calls and the lifecycle. Plain classes hold the rest: the record shapes and their checks (`ContainerRecords`,
`BundleRecords`, `HandRecords`, `SavedCards`), what a save writes and a load frees (`SaveSelection`), the parts of the
save node's record (`SaveParts`), which slot file is written and when (`SlotSession`), what a load holds for its
deferred steps (`IPendingRestore`, built by `PendingRestores`), where a respawned card goes (`RespawnRules`), which
place the hand's front item takes (`HandFront`), the exports' defaults (`SaveServiceDefaults`) and the slot file
system's no-op and failure rules (`SlotFileRules`). Their tests are in `UnitTests/Features/SaveSlots`; the
`SaveSlot*`, `HandSaveTest`, `CardBundleSaveTest`, `SealedBoxSaveTest`, `GameSaveServiceLoadTest` and
`ShopLeaveSaveTest` suites save and reload a scene and pin the wiring. `PendingRestore` sits behind `IPendingRestore`
because the gate rates a node that names a plain class holding state as a leaky seam; `GameSaveService.Respawner` is
nested in the node because as a class of its own it went loose in the UI view and raised `ui_up_edges` to 3 and
`ui_biggest_loop` to 5.

A slot whose save was refused, or whose load threw, is not written until it loads (`GameSaveService.LoadGame`), so the
fresh or partly loaded scene never replaces that file (`SaveSlotAutosaveTest`). The autosave and the Save button then
fail, and Quit to menu, which leaves only after a save went through, stays in the shop. Closing the window leaves the
file as it was. A load that only skips a record with a log line, such as an unreadable card, is not a failed load.
A furniture entry that is present but is not a JSON list does fail it (`FurnitureSaveCodec.Decode` throws before any
piece or box is touched), so the shop keeps its starting furniture and the slot keeps the list
(`FurnitureSlotSaveSceneTest`).
The same holds for the bought storefront lots (`owned`), the hired staff (`hired`), the shop XP (`xp`) and the shop day
(`day`) with its debt (`debt`): an entry that is there but is not a JSON list of ids, or not a whole number, throws a
`FormatException` before the service changes (`SavedIdList.Read`, `ShopProgression.Load`, `DaySaveFormat.Read`), so the
slot keeps it (`ShopUnreadableEntrySaveSceneTest`). An entry that is absent (an older save) loads as a fresh shop, and an
unknown id in a readable list is logged and dropped. A whole-number XP outside the range is clamped, not refused. The
game writes the day and the debt together, so a save with neither loads as day 1 with no debt, but one with only one of
them fails the load. A day or debt beyond the int range (2147483647 either way) fails the load too, because clamping it
would leave a debt of two billion; a whole day below 1 or debt below 0 is clamped, with a warning.

Save slots (`Scripts/Features/SaveSlots`) live under `user://saves/<slot>/save.json` (`SaveSlotLayout`). Each file is a `SaveEnvelope` at version 1. `SlotStore` writes `save.json.tmp` first and renames it into place, so a crash leaves the previous save intact. `SlotStore` also implements `ISaveSlotCatalog`, and a slot without a readable `save.json` is listed as unreadable. Slot names (`SaveSlotName`) are 1 to 32 characters of letters, digits, spaces, `-` and `_`, and cannot be `con`, `prn`, `aux` or `nul` (compared without case). `ActiveSaveSlot` starts on the `default` slot until one is selected. A first save that fails removes the slot it started. A booster still opening in the hand when the game saves is finished first, so its cards are saved instead of it. A `CardContainer` draws a content seed only when a save asks for one (`SeedForSave`); the seed is saved with the slot, so the same seed opens the same cards after a reload, and an unseeded booster box or booster opens from the shared random source as before. Each later stateful slice adds its own saved state to the envelope and a round-trip test that saves, reloads and compares it. Prices live with the stock, never with a price tag: a card's own price (`CardController.ShopPrice`) is saved with the card (`price` in its record) and a booster's or pack's (`CardContainer.ShopPrice`) with the container (`Price` in its `SavedContainers` record), and each comes back with its item into its slot. A save that still holds an old tag markup (an id starting `slot_price:`) loads with that entry ignored, so its stock asks the market price, and a corrupt price logs a warning and falls back to the market price.

Decks and piles save under `bundles` in `GameSaveService`'s record (`SavedBundles`): each with its kind, pose and every
card in order (and a pile its seed, so it reloads the same heap), a card written the same way a cardboard box writes one (`SavedStoredItems`, which both share). A load
parses every record before it frees anything, then replaces the scene's decks and piles with the saved ones under the
current scene's root (`CardBundleSaveTest`). A record with an unknown kind, no cards or anything but cards fails the
load, which logs the error. A pile the hand carries is no pile lying in the scene: it saves with the hand, as a `Pile`
item of its cards in order and its seed (`SavedHand`), and comes back into the hand (`HandSaveTest`).

Furniture saves under UniqueID `furniture` (`FurnitureSaveService`) as one JSON string of `FurnitureRecord` entries: every
placed piece with its pose and node name, the scene's starting pieces included, and unopened furniture boxes with their
position. A load makes the furniture match the records: a standing piece whose record has its name and item is kept and
moved to the saved pose (so its price tags and stock load onto the same nodes), a record with no such piece makes a new
one, and a standing piece no record keeps is freed. Boxes are always replaced, and the navigation mesh is rebaked once. A
save without furniture records leaves the scene as authored, and a record that cannot be read, or has an unknown id or a
non-finite coordinate, is skipped with an error. A record whose pose no longer fits (a piece that grew since the save, a
lot not owned, an overlap) logs an error and comes back as its box on a free cell of the delivery area
(`FurnitureBoxSpawn.OnDeliveryArea`), so no update deletes a piece the player bought. Those boxes are placed after
every other furniture record is restored, so none takes the cell of a saved furniture box or piece.
`FurnitureSaveService` is an `ILoadsFirst`
(`addons/saveable`), so `SaveSystem` loads it before the rest of the tree and the restored shelves are in the tree when
their price tags and cards load. A restored piece keeps its saved name under `World/Furniture`
(`PlacedFurniture.StandUnder`; a new piece takes the first free `Furniture<n>`), which keeps those node-path save ids
stable, and restored boxes are tracked by the `DeliveryMarker` so a new order avoids them. Stock on a placed shelf
(cards and containers) is saved by `GameSaveService`, not in the furniture record, at the seat it is locked on.

A card or container saved on a slot's seat (`DeckSlot.SeatAt`, the nearest seat within 5 cm) is locked back into that
slot while the save loads (`SavedContainers.Restore`, `GameSaveService.Respawner`), before any physics step, lower seats
first.
The slot's trigger cannot do it: a seat can lie inside its shelf's solid collider (the product shelf's does), which
pushes a free body off the seat, and out of the trigger, on the first step.
`ShelfStockSaveTest.StockIsBackInItsSlotsBeforeAnyPhysicsStep` pins it. The load first takes the scene's own cards and
containers out of the tree at once (`RemoveChild`, then `QueueFree`), and a slot releases any locked body that leaves the
tree, so a card-shelf slot, which holds one card, is free again before the saved copy of its card respawns
(`GameSaveServiceLoadTest.ReloadingPutsTheSavedCopyOfAShelvedCardIntoItsOneCardSlot`).

The game is not released, so no player has an old save to protect. A change that moves or renames a saved node,
or moves a seat by more than 5 cm, gets no migration step: a save from before it may load that stock loose, or not
at all. New saved state still gets its round-trip test.
