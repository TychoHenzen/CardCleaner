# Shop Progression, Day Cycle, Expansion and Staff

Read this when you change XP and unlocks, the shop day and its bills, expansion lots, staff or the people's figures.
Moved out of CLAUDE.md, which keeps only the rules most tasks need. Notes about this area belong here.

## Shop Progression

XP comes from completed customer checkouts: `CheckoutXp.For` gives max(1, paid / 10) for each paid basket.
`ShopLevelTable.Default` holds the level thresholds 0, 50, 150, 300 and 500 XP. `UnlockCatalog.Default` maps an unlock
id to its required level, and an id with no row is locked. `IShopProgression.IsUnlocked` and `RequiredLevel` are what
the stock app, expansions and staff read. `OrderingService` refuses a locked item with `OrderStatus.Locked` before
anything is charged. The XP total is saved per slot. A new unlockable adds its row to `UnlockCatalog.Default` and a test
row for it.

## Day Cycle

`ShopDay` (`Scripts/Features/Shop/Day/ShopDay.cs`), a plain class, runs the shop's day. Through `IShopDay` it
implements `IShopDayService` and `IComplaintLog` (complaints are counted for the day and reported at close). The
`ShopDayService` node builds it from its exports, ticks it each frame, registers it for the scene and saves it as the
`ISaveable` with UniqueID `shop_day`. The balance is split the same way: `MoneyAccount` is the plain `IMoneyService`,
and the `MoneyService` node registers and saves it (UniqueID `money`). `ShopClock` owns the day counter and the open or
closed state. Time moves only while the shop is open, and reaching closing time closes it once through the day.

- Settlement: `DailyBills.Settle` is the settlement rule. The carried debt is charged first, then the day's lines. Lines
  with a non-positive amount are dropped, and only what the balance covers is paid.
- Sources: `DailyBillBook` is the one aggregate of bill sources. Its constructor takes `RentBillSource`,
  `ExpansionRentBillSource` (one "Rent: [lot]" line per owned expansion lot, the only path that charges lot rent) and
  `StaffWageBillSource` (one "[Role] wage" line per hired role, the only path that charges wages). A later source is one
  more constructor parameter there, and nothing enumerates `IDailyBillSource`.
- Carried debt: unpaid bills become the day's debt. The debt is charged first at the next close, and nothing else
  carries it.
- Close order: the settlement is paid, the debt is updated, and the day advances with `ShopClock.StartNextDay`. Only
  then is the game saved through `ISaveGameCommand.ManualSave`, because the save serializes the whole tree. A save that
  fails or is unavailable logs a warning and does not roll the day back. `Closed` is raised either way.
- Report: `DayReport` is the plain record of a close. `DayReportSheet` turns it into the lines a reader sees: the title,
  a column of signed figures (takings with a plus; the carried debt and each bill with a minus; the unpaid debt only
  when there is some; the day's net) and one line per complaint reason. `DayReportPanel` shows that sheet when `Closed`
  is raised, claims the cursor and holds player control until Continue is pressed, then releases both. Before it shows,
  it closes every open `IModalScreen` (`Scripts/Features/Shop/Screens`, group `modal_screens`): the shop and workshop
  PCs (`ScreenTerminal`) and the payment screen (`CheckoutPaymentUi`). The PC overlay draws above the report and takes
  every click, and each screen gives the player's controls back as it closes, so they must close before the report
  freezes the player. A new screen that claims the cursor and freezes the player implements `IModalScreen` and joins the
  group in `_EnterTree`.
- Arrivals: `ArrivalSchedule.Build` cuts the day from opening to half an hour before closing into one equal slice per
  customer and draws each arrival inside its own slice, so the first customer comes soon after opening and arrivals
  never bunch up.
- Load: a saved `shop_day` (day and debt) restores the clock closed at opening time, so a load never reopens the shop or
  shows the report again. A save with neither a day nor a debt entry (an older save) loads as day 1 with no debt. A day
  or debt that is there but cannot be read (text, an empty value, a fraction, or a whole number beyond the int range of
  2147483647 either way), or a save that holds only one of the two (the game always writes them together), throws a
  `FormatException` before the day changes (`DaySaveFormat.Read`), so the load fails, the player sees no message, and
  the slot keeps both entries until it loads, as for the lots, staff and XP (`docs/PERSISTENCE.md`). A whole day below 1
  or debt below 0 is clamped and logged as a warning. `DayState` does the parsing.
- Godot-free models: `ShopDay`, `MoneyAccount`, `ShopClock`, `DailyBills`, `DayReport`, `DayState`, `DailyBillBook`,
  `RentBillSource`, the sheets (`DayReportSheet`, `ShopHudSheet`, `BillsSheet`, `ShopSignRules` with its
  `ShopSignFace`), the presenters (`ShopHudPresenter`, `ShopSignPresenter`, `BillsPresenter`, `DayReportPresenter`,
  built by `ShopDayScreens`) and the interfaces name no Godot or Node type except the `Color` value type, and their
  tests are in `UnitTests/`.
  `ShopDayService`, `MoneyService`, `ShopSign`, `ShopHud`, `BillsApp` and `DayReportPanel` are the Godot-facing
  parts (see Node and plain model in `docs/ARCHITECTURE.md`).

## Storefront Expansion

The storefront grows by buying lots, rows of `ExpansionLot` in `Data/Shop/ExpansionLots.tres`, bought in `Order`.
`ExpansionPlan` is the Godot-free rule: it holds the lots and the owned ids, `Next` is the first unowned lot, and
`Decide` returns a `PurchaseOutcome` (a lot needs its `UnlockId` unlocked in `IShopProgression`, enough money, and every
earlier lot owned). `ShopExpansionService` is `IShopExpansion` (UniqueID `expansions`): `TryBuy` spends through
`IMoneyService` only on a bought outcome, then raises `Opened`, on which `ExpansionLotView` turns the lot's wall off,
hides the wall's buy notice (`Sign`) and rebakes the navigation mesh. Its save stores the owned ids, and a load ignores
unknown ids. The Expansions app (`ExpansionsApp`, opened by the PC desktop's `ExpansionsIcon`) lists the lots with their
price, rent, extra customers and state, and offers Buy only on the next lot; a refusal shows its reason in the app's
message line. `FurnitureSaveService` and `FurniturePlacementController` read the floor furniture may stand on through
`IShopExpansion` (`ExpansionFloor.For`); the save service resolves it from its injected resolver when it loads, so the
expansion's own save entry has to load first (it sits before `FurnitureSave` in the Services provider).

## Staff

`StaffRole`, `StaffDefaults`, `StaffRoster`, `StaffResult` and `CashierPlan` are the Godot-free rules. `StaffService` is
`IStaffService` (UniqueID `staff`): it reads the roles from `Data/Shop/StaffCatalog.tres`, refuses a role whose unlock
id is not unlocked in `IShopProgression` (the cashier's `staff_cashier` row in `UnlockCatalog.Default` needs shop level
2), charges the hire fee through `IMoneyService` only after the roster accepts the hire, and saves the hired role ids. A
load drops unknown and repeated ids with a warning and keeps the valid ones. `StaffWageBillSource` supplies one wage
line per hired role to `DailyBillBook`. `CashierWorker` (a child of `World/Storefront/CheckoutCounter`) shows
`CashierFigure` while the cashier is hired. While the shop is open and the tree runs, it claims the front waiting
customer through `CheckoutCounter.TryClaim`, scans on `CashierPlan`'s timings and pays through the counter's own
`PayCard` and `PayCash`, so money and XP follow the player's path. A claim makes the counter refuse player scans with a
message and skip `PaymentReady`; a customer who leaves or a shop that closes ends it, and a dismissal lets the claimed
customer finish. The Staff app is the `StaffApp` export and `StaffIcon` row of `PcDesktop`; it shows each role's fee,
wage and level lock, and a refused hire shows its reason in the message line.

The restocker is the second role in `Data/Shop/StaffCatalog.tres`, hired from the same Staff app at shop level 3
(`staff_restocker`), paid by the same `StaffWageBillSource` ("Restocker wage") and saved in the same roster. The
`Restocker` node (`World/RightStorage/Restocker`, `Scenes/Shop/Restocker.tscn`) works only while the role is hired, the
shop is open and the tree is not paused; its start position is its home. `RestockPlanner` and `RestockerJob`
(Godot-free) decide, `Restocker` drives with `CustomerNavigator`, and `RestockerScan` gathers the stock and the shelf
levels with room (`FreeSlot`, one per level, with the stock it holds and its count of empty seats). It moves unopened
packs and boosters from storage racks and from the floor near a shelf onto product-shelf levels, a part-filled level of
the same product before an empty one, and unpacks a cardboard box at the emptiest product shelf (`CardShelf.TryUnpack`)
only when enough seats are free for its booster boxes (`RestockPlanner.FreeSlotsToUnpack`, `SeatsForBoxContents`):
`BoxUnpackThreshold`, or the number of booster boxes and boosters left in the box when that is fewer, so a box one shelf
took part of is finished at the next. The default threshold is 8, a box's worth, counted across every product shelf, so
the shipped shop unpacks a full box once half of its one product shelf (16 seats) is free. Only the empty seats of a
level that takes a booster box count toward unpacking, since a booster box fills a seat alone and a level of boosters
holds one kind. Hand-to-level moves are records, but the restocker carries bodies: it locks what it carries into a level
as a body. Ids handed to the planner are stable per node (`RestockerIds`), so the job's blocked pairs stay correct
across scans. A target that is lost blocks that pair for `RestockerJob.BlockSeconds`; a walk with no path also blocks
the source against the target's whole shelf for as long (`RestockStep.ShelfId`), since every level of a shelf stands in
the same place. A container that nothing can use (a box below the threshold, an emptied box, a pack no level has room
for) goes back to its rack level, or another rack level with room, or is set down loose; an emptied box waits there for
the player to throw it away. It never takes stock the player holds. A container it carries is off every collision layer,
as a player-held one is, so a seat's trigger cannot lock it back (`DeckSlot` also ignores a queued entry for a body on
no layer). A container it carries at save time is saved as a loose container, and the restocker reloads at home with
empty hands.

Node and plain split (#595): `StaffService`, `StaffApp`, `CashierWorker` and `Restocker` hold only exports, lifecycle,
the tree and their save forwarding, and each holds a plain `Model`. `IStaffHiring` (`StaffHirings.Create`) is the
roster,
the hire rules and the saved ids, and `StaffService` forwards to it and reads and writes its list in the save.
`StaffRoles.Build` turns the authored `IStaffRoleSource` records (`StaffRoleData` implements it) into roles.
`IStaffAppPresenter` (`StaffScreens.App`) holds the cards and the message line from `StaffSheet`, and `StaffApp` draws
them. `ICashierShift` (`CashierShifts.Create`) claims, scans and pays through the checkout desk (`ICheckoutDesk`) and
raises `Acted` for the figure. `IRestockerBrain` (`RestockerBrains.Create`) scans, plans, fetches and puts back through
`IRestockerWorld`, which `RestockerWorld` answers with the tree, `RestockerHands`, `RestockerScan` and the navigation
agent; `RestockClassifier`, `PutBackRule` and `HandsRule` are its judging. The unit tests are in
`UnitTests/Features/Shop/Staff` and `UnitTests/Features/Shop/Restocking`; `CashierWorkerTest`, `StaffAppTest`,
`RestockerTest`, `RestockerCarryTest`, `RestockerScanTest` and the shop staff scene suites pin the wiring.

**People.** Customers, the cashier and the restocker are drawn by a `HumanFigure` node named `Figure`
(`Scripts/Features/Shop/People`). It wears one look from `Data/Shop/PeopleLooks.tres` (a `FigureLooks`: the model paths,
the names of the idle, walk, pick-up, hand-over and refuse clips in them, and the yaw that turns a model to face the
body's -Z), scaled to `Height` (1.7 m) with its feet on the node's origin. A customer draws its look from the briefing's
seeded random source after every other draw (`CustomerBriefing`), so a seed still plans the same visit; the restocker
and the cashier wear the fixed `Look` set in their scenes. The body's owner calls `Follow` every physics frame: the body
turns toward its walk, or, standing, toward the point it was told to face, at most `TurnDegreesPerSecond`, and the
figure loops idle or walk, the walk played at the body's speed (`FigureLooks.WalkClipSpeed`). `Act` plays a one-shot
clip and returns its length: a customer stands still that long to pick an item up, hand its basket over or refuse a
price (`Customer.ActThen`), and the cashier acts on each scan and payment without waiting. The rules are the Godot-free
`FigureMotion`. A look whose model file is missing logs a warning and keeps the capsule `Placeholder`, so the scenes
still load without the assets.
