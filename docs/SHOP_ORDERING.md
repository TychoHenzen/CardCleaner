# Backoffice PC Ordering

Read this when you change the backoffice PC, its desktop apps, ordering or delivery. Moved out of CLAUDE.md, which keeps
only the rules most tasks need. Notes about this area belong here.

The PC in the shop backoffice (`World/Markers/PcLocation/PcTerminal`, a child of the PC marker) is a `ScreenTerminal`:
it opens and closes the PC, claims the cursor, freezes the player (`PlayerController.ControlEnabled` is false while it
is open) and closes on Escape or the taskbar Close button, which restores both. It has a `PcDesktopLink` child and no
ordering screen of its own. Ordering happens in the Stock app, a `StockApp` Control under `PcDesktopViewport` that lists
the `OrderCatalog` assigned to its `Catalog` export (`Data/Shop/BackofficeCatalog.tres`) as cards, and delivers to its
`DeliveryPoint` export. A card shows the item thumbnail (a placeholder tile when it has none), name and price. An Add
button puts one unit in the cart (`OrderCart`); an item above the shop level (`IShopProgression.RequiredLevel`) reads
`Level n` and is disabled, and an item with no scene or no positive price reads `Unavailable` and logs a warning. An
empty or missing catalog shows `Nothing to order.`. Checkout (`CheckoutPlan`) refuses an empty cart, a locked line or a
total above the balance and charges nothing then. Otherwise it orders every unit through `IOrderingService` with the
app's `DeliveryPoint`, or with none, which delivers to the ordering service's own marker, so the item scenes
(`Scenes/Shop/Items/*.tscn`) appear in that marker's grid of slots that never overlap. A `DeliveryMarker` sets its own
grid (`Columns` along X, `Rows` along Z, `CellSize`, and `MaxStackHeight` under the ceiling); one that sets none gets 3
x 2 cells of 2.3 x 1.5 m, sized for shelves. In the shop the Stock app delivers to `World/Markers/StockDeliveryPoint` (4
x 3 cells of 0.9 m, stacks up to 1.5 m) and the Furniture app, which sets none, to `World/Markers/DeliveryPoint`; a
`Sign` board on the wall above each names it. An item is stacked on earlier deliveries only where, seen from above,
every one of its shapes lies on a shape whose top is the stack top (`DeliveryMarker.Supported`, 0.05 m tolerance), so a
shelf box never rests on a booster and nothing hangs in the air; when no slot is left the order fails with
`OrderStatus.DeliveryFull`, which the app reads as "The delivery area is full. Move delivered items off it first." The
area also counts what it did not deliver: before each placement it asks the physics space for every `RigidBody3D`
(stock, a loose card, a pile, a box, the frozen content of a placed shelf) and every `CharacterBody3D` on a collision
layer (the player) over its cells, besides its own deliveries (`DeliveryMarker.Track`, for a body the space has not
reported yet), so an order or a packed furniture box never lands inside something the player set down there; the room's
static bodies, and the customers and the restocker, who are on no layer, take no cell. A unit that is not delivered
stops the run, leaves the rest in the cart and keeps Checkout enabled for a retry. Ordering uses `IMoneyService`
(balance, `TrySpend`) and `IOrderingService`. `OrderingService` is a node under the scene's `Services` provider that
implements `IOrderingService` itself. `MoneyService`, a node under the same provider, does not implement
`IMoneyService`: it builds a plain model, `MoneyAccounts.Create(StartingBalance)` (`MoneyService.Model`), and registers
that model as `IMoneyService`. `StockApp` is split into `StockCardGrid` (the cards), `StockCartPanel` (cart rows, total,
message, Checkout) and `StockOutcomeText` (the sentences). The starting balance is `MoneyService.StartingBalance`; the
balance is saved with the slot (`MoneyService` is an `ISaveable` that stores it under `balance`), so a reload restores
it.

The shop PC is a desktop used fullscreen. The `PcTerminal` in `Scenes/Gameplay/ShopScene.tscn` has a `PcDesktopLink`
child that holds the `PcDesktop` (`Scenes/Shop/PcDesktop.tscn`, drawn in the 1280 x 720 `PcDesktopViewport` SubViewport
that the 3D monitor also shows), the `ScreenCamera` and the `PcScreenOverlay` sibling (a CanvasLayer at layer 8, below
the pause menu). On `Opened` the link swings the `ScreenCamera` from the player's view to the monitor
(`PcDesktopLink.FocusSeconds`) and activates the overlay, which draws the SubViewport over the whole window (scaled to
fit, centred, black bars where the aspect differs) and pushes every mouse and key event into it at the matching pixel
(`PcScreenOverlay.TryMapToPixel`); Escape is left for the terminal, which closes the PC. On `Closed` it hides the
overlay and gives the player camera back. The terminal itself is a plain `ScreenTerminal`, whose `OnOpening` shows
nothing, so the desktop is the PC's only screen. Every Control in the game uses `Data/Ui/GameTheme.tres`
(`gui/theme/custom` in `project.godot`). `PcDesktop` has one export per app, `StockApp`, `FurnitureApp` and `BillsApp`,
and one icon per app; an icon whose app is not assigned stays disabled, and the taskbar Home button returns to the
icons. `BillsApp` lists the day's bills from `IDailyBillBook.LinesFor(IShopDayService.Day)`. To sell other items on the
desktop, add a catalog and a `StockApp` node; to add an app, add one export and one row in `PcDesktop.IconRows`, which
the icon wiring and `ResetToDesktop` both read, so Home closes the new app with no other edit. The workshop terminal is
still an `OrderTerminal` (a `ScreenTerminal` subclass) with its own overlay `OrderTerminalUi` and no `PcDesktopLink`, so
it lists its `Catalog` as buttons; for another overlay terminal add an `OrderTerminal`, an `OrderTerminalUi` and an
`OrderCatalog`.

**Stack limit and ceiling.** A delivery area's `MaxStackHeight` reaches no higher than the underside of what is over
its ground slots, measured from the marker; a limit equal to that underside is allowed. The furniture area
(`World/Markers/DeliveryPoint`) stops at 3.5 m, where the shop roof's ceiling starts. `ShopDeliveryCeilingSceneTest`
casts rays up from every ground slot of every `DeliveryMarker` in the shop scene, the workshop's included, and fails
when a limit reaches higher.

**Fallen items.** `FallenItemReturn` (`Scripts/Features/Shop/Ordering`, the `FallenItems` node under the shop's scene
root) brings back, each physics frame, every card, container (cardboard box, booster box, booster) and deck or pile
under its parent that has fallen below `WorldLimits.FallLimitY` (y -50). It moves the same node, so its price, contents
and pile seed stay as they were: upright and at rest onto the next free cell of its `DeliveryPoint`
(`StockDeliveryPoint`) that `DeliveryMarker.FindPlacement` gives, as a delivery would, or, when the area has no cell
for it, let go over the marker at its `MaxStackHeight`, and it logs a warning naming where the item fell. The area
counts an item it delivered only while a shape of it reaches the marker's ground (`DeliveryMarker` leaves out a shape
whose
top is more than 0.05 m below it), so the item that fell holds no cell and can come back onto the cell it fell through,
at lift 0, instead of being stacked on its own fallen self. An item that
is frozen, on no collision layer or under a camera (held) is left alone, and without a `DeliveryPoint` nothing is
brought back. A load needs no guard of its own: a save made after a return holds no position below the limit, and a
load restores items under the scene root, where the return finds any that fall on the next physics frame.
