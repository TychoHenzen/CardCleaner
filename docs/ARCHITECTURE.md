# Architecture

Read this when you add or resolve a service, touch `CompositionRoot` or `ServiceHost`, or add domain code that logs or
does math. Moved out of CLAUDE.md, which keeps only the rules most tasks need. Notes about this area belong here.

## Dependency Injection

The project uses a custom DI container with no static service state: an instance-owned host and a composition root:

- **ServiceHost** (`Scripts/Core/DependencyInjection/ServiceHost.cs`): a plain class that implements
  `IServiceResolver` and owns the container and the one pending-callback queue (`Container`, `Get<T>()`, `Has<T>()`,
  `Get<T>(callback)`, `ExecutePendingCallbacks()`, `Reset()`). It exists from construction, `Reset()` replaces its
  container and clears its queue but keeps the host, and it names no feature or composition type;
  `DependencyInjectionBoundaryTest` enforces that. It does not touch `ILog.Sink`.
- **CompositionRoot** (`Scripts/Composition/CompositionRoot.cs`): the "Services" autoload. It owns one `ServiceHost`
  (`Host`) and composes it in two scopes. The **app scope** (the plain `[Service]` classes of `CardCleaner.Scripts`,
  registered lazily, then the core services) is composed synchronously in the autoload's `_Ready`, before the main
  scene's `_Ready`, and lives for the whole run: the main menu resolves it directly, and the slot it activates on
  `ActiveSaveSlot` reaches the shop. The **scene scope** (every node in the `service_providers` group) is registered
  in the deferred flush after startup and on every `SceneTree.SceneChanged`, then the pending callbacks run. When the
  current scene leaves the tree (`ChangeSceneToFile` removes it at once), `ServiceHost.LeaveScene` drops its
  registrations, restores app registrations they replaced, forgets callbacks its nodes queued, and makes every
  scanned class built from a scene service (such as `DailyBillBook`) build again in the next scene
  (`ServiceContainer.SealAppScope` / `DropSceneScope`). A scene node that needs a provider-registered service still
  uses `Get<T>(callback)`; a scanned `[Service]` must never stand in for a node a scene provides, since a scene node
  could resolve it before the provider registers (`InstantCheckout` is therefore not scanned). It also sets
  `ILog.Sink` (a static property, because `ILog`'s static helpers have no instance) when it registers `ILog`;
  production never clears it, and only `TestServices.Reset` sets it back to null. Only that autoload composes and
  injects; any other instance logs an error
  and composes nothing.
  What goes into which scope is not the node's: `CompositionFlows` (`Scripts/Composition/CompositionFlows.cs`) makes a
  plain flow that the node connects to the tree, and the node hands it the engine services (`IAppScopeEngine`) and the
  registration statics of each feature (`RandomServices`, `SafetyServices`, `TileServices`, `BiomeServices`,
  `TransitionServices`). The flow names none of those features: when it did, the dependency gate clustered it with the
  biome and tile classes and closed a module loop, so add a new data service as another static in the node's list.
- **ILog** (`Scripts/Core/Interfaces/ILog.cs`) names no Godot type: `ILog.Print` / `Warning` / `Error` go to
  `ILog.Sink` (the `LoggingService` the root installs, which prints through `GD`) and fall back to `Console.Out` /
  `Console.Error` while no sink is installed. Domain code logs through `ILog`, never `GD`. The node export check is
  the UI-layer static `NodeExports.ExportCheck` (`Scripts/Core/Utilities`).
- **CoreMath** (`Scripts/Core/Numerics/CoreMath.cs`): engine-free static math for domain code. Each member copies
  the GodotSharp 4.7.1 `Mathf` body of the overload callers bind to, and `CoreMathTest` compares each with
  `Godot.Mathf`. Domain classes call `CoreMath`, not `Mathf`; add a member only together with its first caller (an
  unused public member is a `dead-export` finding). It lives in `Core/Numerics`, not `Core/Math`, so the namespace
  does not shadow `System.Math`.
  A data struct that must stay pure data in the dependency gate (`CardSignature`) uses `System.Math` / `MathF`, not
  `CoreMath`, because a static function class is not data there.
- **ServiceContainer**: singleton registrations, plus constructor injection. `Construct<T>()` and
  `RegisterSingleton<TInterface, TImplementation>()` build a plain class through its public constructor with the most
  parameters, resolving each parameter from the container; a missing one throws `InvalidOperationException` naming
  the class and the service (`Cannot construct Foo: service IBar not registered`).
- **Lazy [Service] scan** (`ServiceClassScan.PlainServiceClassesIn` finds them, `RegisterServiceClasses` registers
  them): a non-abstract `[Service]` class that is not a Godot object is registered under its `[Service]` types (its
  interfaces when it names none). It counts as registered only once every
  parameter of its constructor is registered, so callbacks waiting for it stay pending until then; it is built once,
  on its first resolve, and shared by all its types. An explicit registration of the same type replaces it. `[Service]`
  nodes are never built by the container; `AutoServiceProvider` registers the live node.
- **Session factories**: `GameSessionService` is an `IDependent` that builds its per-session parts from two stateless
  registered factories, `ISessionFactory` (world and exploration session) and `ICombatSystemFactory` (one fight), found
  by the `[Service]` scan. UI code names the contracts `ISessionWorld`, `IExplorationSession` and `ICombatSystem`, never
  the concrete classes.
- **Node and plain model** (#585): a node keeps its exports, its lifecycle, the tree and its save forwarding; the
  logic lives in plain code that `UnitTests/` reaches without the engine. It takes one of three forms. A change that
  moves logic out states the engine-bound line share before and after, as `dotnet run --project tools/engine-share`
  prints it at each checkout: the code lines under `Scripts/` in classes that need the engine by the dependency gate's
  UI rule (`Tests/Architecture/DependencyGate/EngineShare.cs`, #747). The figures below were counted before the command
  existed, and before naming a nested Godot enum stopped counting as engine use.
  - State that lives across frames or events (`ShopDay`, `MoneyAccount`) is a plain class behind a module interface
    (`IShopDay`, `IMoneyAccount`). The node builds it with a pure static factory class (`ShopDays.Create`,
    `MoneyAccounts.Create`), holds it as the interface, exposes it as `Model` and never names the class. The gate
    counts a node that names a plain concrete class as a leaky seam, and counts an interface or a static class with no
    writable static state (the function role) as a contract. The factory is a class of its own: a static `Create` on
    the interface would name the class from its own interface, a two-class loop. A node that registers its model for
    the scene implements `IServiceProvider` and joins `service_providers` in `_Ready`; per-scene state is never a
    `[Service]`, which would make it app-wide.
  - Text and decisions with no state of their own (`DayReportSheet`, `ShopHudSheet`, `BillsSheet`, `ShopSignRules`)
    are a pure static class that takes plain values and returns what to show.
  - A screen or prop that follows a service (`ShopHud`, `ShopSign`, `BillsApp`, `DayReportPanel`) gets a presenter
    (`ShopHudPresenter` behind `IShopHudPresenter`, and so on) that owns the subscriptions, the service swaps, what
    is on screen and the clicks, and raises `Changed` (the day report raises `Showing` and `Released`). It calls the
    sheets for its text. One pure static factory builds them (`ShopDayScreens`). The node holds the presenter as
    `Model`, calls `Resolve` in `_Ready`, `Attach` in `_EnterTree` and `Detach` in `_ExitTree`, and on an event
    copies the presenter onto its controls. A presenter starts attached, so a unit test needs no node. One scene test
    (`ShopDaySceneTest`) checks that each node shows what its presenter says.
  - The game session (`GameSessionService`) and the deck builder cabinet (`DeckBuilderController`, #587) are models of
    the first form with the interface and factory pattern: `ISessionDirector` (`SessionDirectors.Create`) and `ICabinet`
    (`Cabinets.Create`). A model that needs the engine asks for it through events instead of holding a node: the session
    director raises timer and deferred-call requests, and the node's `SessionClock` and `GenerationProgressBinding`
    answer them (see `docs/GAME_SESSION_FLOW.md`). The UI clustering of the gate is sensitive to how much reference
    weight the node classes keep: a `SessionClock` that asks its owner for the deferred calls by `MethodName` kept
    `ui_up_edges` 3 and `ui_biggest_loop` 4, while a version that put the calls in the owner measured 4 and 5.
    The slice moved the share of lines that sit in classes needing the engine from 50.9% (13,680 of 26,896) on master
    `69b989cd` to 49.5% (13,389 of 27,061), counted as #585's baseline describes.
  - The deck builder's world map (#588) uses the same forms. Model: `IFogGrid` (`FogGrids.Create`) keeps which cells
    are hidden, revealed or visible, `IMockCombat` (`MockCombats.Create`) plays the mock fight, `IPathPaint`
    (`PathPaints.Create`) remembers the painted path, `ISessionStartQueue` (`SessionStartQueues.Create`) holds a session
    start that arrives before the screen is ready, and `IDeferredTiles` (`DeferredTileSets.Create`) holds the atlas
    transition tiles not created yet. Sheet: `WorldMapSheet` (status text, grid tiles, loot row), `WorldMapCameraMath`,
    `TileGeometry`, `BiomeStripLayout`, `CombatHealthSheet`, `ScreenQuad`, `ButtonRules`, `BiomePreviewRules`. Plan
    (a static class that turns a map into the cells a layer paints, plus log lines, and the node paints them):
    `TerrainTransitionPlan`, `NonTerrainTilePlan`, `BiomeOverlayPlan`, `TileDebugSample`, `AtlasTilePlan` and
    `TransitionMapReader`. `AtlasLoadOrder` holds the order `CompiledAtlasLoader` tries things in (cached build,
    mapping, texture from the resource then the file, build and cache), taking each lookup as a function.
    `WorldMapOverlayNodesTest` and `BiomePreviewHostTest` check the node wiring of every node class above;
    `UnitTests/Features/Deckbuilder` tests the rest. `CompiledAtlasSource` is a `[Service]`, so `CompositionRoot`
    resolves `ICompiledAtlasSource` and never names it.
  - The irregular world map (`Scripts/Features/Worldgen/IrregularMesh`, #589) uses the three forms. Stateless plans are
    pure static classes that return value data: `TerrainMeshPlan`, `SolidColorMeshBuilder` and `FogMeshPlan` return
    `MeshVertex2D` lists that the one engine class `VertexMeshBuilder` writes into an `ArrayMesh`;
    `MeshDebugOverlay` and `PreviewOverlay` return `DrawCommand` lists that `MeshDebugPainter` draws onto a canvas;
    `IrregularMapScreenSheet`, `CollisionOutlines`, `ViewportFraming`, `EnemyMarkers` and `WorldMapBuildPlan` hold the
    screen's text, the opaque quad outlines, the viewport size, the enemy marker lookups and what `WorldMapSession`
    builds (the start cell, the viewport parts and the fog). State is a model behind an interface:
    `IPlayerCursor` (`PlayerCursors.Create`) decides which steps are allowed for `IrregularMeshMovementController`,
    which keeps the tween, and `IMapStepDirector` (`MapStepDirectors.Create`) decides how each move of the session
    shows. The director asks for the engine through events (`MoveRequested`, `TeleportRequested`, `PlayerPlaced`,
    `FogUpdateRequested`, `EnemyRemoveRequested`, `StepShown`, `StepReported`), and `IrregularMapPresenter` answers
    them on the nodes, as `SessionClock` does for the session director. Their tests are in
    `UnitTests/Features/Worldgen/IrregularMesh`; the gdUnit suites that stay (`IrregularWorldMapScreenTest`,
    `IrregularWorldMapScreenEnemyFogTest`, `IrregularTerrainRendererTest`, `IrregularMeshCollisionShapeGeneratorTest`,
    `IrregularMeshPreviewTest`) pin the wiring. The slice moved the share of lines in classes that need the engine
    from 49.5% (13,407 of 27,102) on master `6358eb1a` to 48.2% (13,156 of 27,279), counted as #585's baseline
    describes. It left every gated number of the dependency gate where it was.
  - Input, pause, player reset and the core services (#590) follow the same forms. Stateful decisions are models behind
    an interface with a factory: `IInputRouter` (`InputRouters.Create`; `InputService` feeds it the plain values of each
    event and delegates the `IInputService` members), `IPauseModel` (`PauseModels.Create`; `PauseController` copies its
    state onto the tree and the controls and calls it from the buttons and Escape) and `IPlayerResetPolicy`
    (`PlayerResetPolicies.Create`; the cooldown and the choice of position, with the node finding and moving the
    player). Stateless decisions are static classes: `CursorModes`, `GameSettingsDefaults`, `ServiceDiscovery` (which
    types a scene node registers under), `LogLines` and `ServiceClassScan`, which finds an engine type by the namespace
    of its base classes instead of naming `GodotObject`. `LineOfSight` holds the ray rules over an `ISightProbe` that
    `RaycastVisibilityChecker` answers with the physics space, and `ProgressGate` holds when a progress report still
    counts. A node's own `[Export]` defaults and its `_PropertyCanRevert` forwarding read the plain classes. The
    classes with no decision left to move are `GodotNoiseSource`, `GodotAssetPaths`, `CollisionObjectShapes`,
    `CameraRay`, `NodeExports` (a null check and the log call), `PinnedResource` (the editor-hint check and the
    deferred pin) and the six interfaces in `Scripts/Core/Interfaces` (declarations, plus `IInteractable.Prompt`'s
    default text). The slice moved the engine-bound share from 49.4% (13,349 of 27,014 lines) to 48.5% (13,174 of
    27,141), counted as #585's baseline describes, on base `6358eb1a`. It moved no gated number: the re-record switch
    wrote nothing, so the dependency baseline file stays as recorded.
  - Shop ordering (#591) uses the sheet and plan forms and one model. Sheet: `OrderingSheet` (every line the terminal
    and the Stock app show), `StockCardRules` (what a card's button reads), `OrderingRules` (which orders are refused
    before anything is built or charged), `WholesalePrices`. Model: `IOrderCart` (`OrderCarts.Create`), which the Stock
    app and its cart panel hold instead of the class. `StockCheckoutRules.Run` runs a checkout and takes the ordering
    call as a function. Where a delivery goes is `DeliveryPlacer` (the search), `DeliveryFit` (the overlap, support
    and clearance rules), `DeliveryOccupants` (what a standing item holds up), over a `DeliveryArea` of value inputs
    (the grid's columns, rows and cell size, so no placer calls back into the marker) and `DeliveryTuning`.
    `DeliveryMarker` gathers the bodies and `DeliveryFootprints` reads the shapes off the nodes.
    The groups `DeliveryMarker.FootprintGroup` and `NoFootprintGroup` are aliases of `DeliveryTuning`'s, so
    `DeliveryFootprints` never names the marker (a mutual reference moved the UI clustering of the gate).
    `StockAppTest`, `OrderingServiceTest`, `OrderTerminalTest` and `BackofficeCatalogTest` check the node wiring;
    `UnitTests/Features/Shop/Ordering` tests the rest. The slice moved the engine-bound share from 45.8% (12,656 of
    27,628 lines) on base `8b641b7e` to 45.2% (12,530 of 27,710), counted as #585's baseline describes.
  - The shop checkout (`Scripts/Features/Shop/Checkout`, #592) uses the same forms. The sale is a model:
    `ICheckoutDesk` (`CheckoutDesks.Create`) holds the queue, the front customer's session, the cashier's claim,
    payment and the text of the register, and `CheckoutCounter` holds it as `Model`. The desk asks for the engine
    through events: `Changed` (the node sets its interaction layer and display), `BasketLaid`, `ItemScanned`,
    `BasketRejected` and `BasketCleared` (the tray adds, bags and frees the props), and it is told where the queue
    spots are (`SetQueueSpots`) and how to take a customer's item copies (`SetLookSource`, answered by the node with
    `IBasketLooks`). The screens read a session as `ICheckoutSession`, not the concrete `CheckoutSession`, which keeps
    the gate's seam rating at 0. `ITrayLayout` (`TrayLayouts.Create`) decides which spot each item takes, its height
    in the stack and which props settle when one is bagged; `IPaymentEntry` (`PaymentEntries.Create`) holds what the
    payment screen has typed, picked and said, and `CheckoutPaymentUi` copies it onto its controls on `Changed`.
    Sheets and rules: `PaymentSheet`, `CheckoutPropRules`, `StockLayout` (how a captured item lies flat) and
    `MarkerNames`. `IStockLook` is the plain view of a copy (its size); `StockItemLook` owns the nodes. Their tests are
    in `UnitTests/Features/Shop/Checkout`; `CheckoutCounterTest`, `StockItemLookTest` and `ShopCheckoutSceneTest` pin
    the wiring. The slice moved the share of lines in classes that need the engine from 45.9% (12,794 of 27,874) on
    master `8b641b7e` to 45.0% (12,637 of 28,065), counted by the rule of #585's baseline over the gate's UI classes.
    A try that moved the `IBasketLooks` call into the desk split the customer and figure classes off the checkout
    cluster and raised `ui_up_edges` to 3 and `ui_biggest_loop` to 5; the node keeps the calls to `IBasketLooks` and
    `StockItemLook`, and the gate measured 2 and 4 as before.
  - Shop furniture (#593) uses the stateless form, as static classes beside the nodes. `PlacementRules` holds the aim,
    turn and start pose, whether a pose is valid, why a box or a piece is refused (`PlacementRefusal`), what a commit
    does next (`CommitEffect`), which key hints show and the ghost tint; `PlacementKeyTable` lists the five keys that
    `PlacementKeys` binds. `FurnitureRestoreRules` judges a saved record (`RestoreVerdict`) and decides which standing
    piece a record keeps; `FurnitureNames` picks a piece name; `FurnitureBoxRules` holds when a box opens, its prompt
    and where a box stands; `FurnitureVolume` holds the collider and probe boxes and the reach; `FurnitureLookup` is the
    catalog search both catalogs share. The nodes keep the tree, physics and rendering calls. `FurnitureNodesTest`,
    `FurniturePlacementKeysTest`, `FurnitureCameraAimTest` and the two save suites pin the wiring; the rules run in
    `UnitTests/Features/Shop/Furniture`. `FurnitureSaveServiceTest` and `FurnitureSaveDeliveryTest` share
    `FurnitureSaveRig`, which keeps each under 300 lines. The slice moved the share of lines in classes that need the
    engine in `Scripts/Features/Shop/Furniture` from 84.4% (577 of 684) on master `023b0400` to 69.9% (565 of 808), and
    in all of `Scripts/` from 45.0% (12,637 of 28,065) to 44.8% (12,625 of 28,189), counted by the rule of #585's
    baseline: the gate's UI classes, and the code lines of each whole class with its partial files merged. It moved no
    gated number: the re-record switch wrote nothing, so the dependency baseline file stays as recorded.
  - Customers and people (#594) take the plain-state form without an interface, since nothing outside the node reads
    them. `CustomerVisit` is the whole visit of one customer (walk the picks, take or refuse, hand over, queue, leave)
    as a state machine: each call answers with the `VisitEffect` the node does next (`Walk`, `Act`, `FaceCounter`,
    `Handoff`, `Finish`), and the node reports back only what it alone knows (`ActStarted(seconds)`). It reads the
    shelves and the carried stock through `IVisitShelves`, which `Customer.Shelves` answers over a `ShelfOfferIndex`
    and a `CarriedStock` (a `CarryLedger` keeps the order and the offers). `WalkProgress` holds the arrive, settle,
    heading and stuck rules that `CustomerNavigator` applies to the agent and the body. `VisitBriefing` plans a visit
    from a list of offers and a list of browse points (the draws keep their order: wish, plan, payment, look) and
    `CustomerBriefing` applies the brief to the tree, the customer and its figure. `CustomerSpawning` holds the day's
    customer count, the spawn count and the random source rule, and builds the `ArrivalDriver`. `ShelfOfferRules`
    says which levels are offers. A figure is split the same way: `FigureActor` (loop, turn, action and restart
    rules), `FigureStance` (where a model stands, from its mesh box), `FigureWardrobe` (which look) and
    `FigureClipNames` (which clip plays which action). `Customer.Shelves` is an engine class nested in the node
    (`Customer.Shelves.cs`), so the gate folds its references into `Customer` and the baseline stays as it was. As a
    top-level `CustomerShelves` it split the customer and figure classes off the checkout cluster once this slice sat
    on master with #592's, and `ui_biggest_loop` read 5 against 4; nested, the gate measures 2 and 4. Merged with
    #596's pricing, shelf and screen classes, `VisitBriefing` joined the stored-item module through `ShoppingPlanner`
    and `CustomerBriefing` crossed it as a concrete class, so the seam from the UI into it rated leaky
    (`seams_leaky_or_missing` 1); `IVisitBriefing` and `VisitBriefings.Create` keep the node on contract classes and
    the gate measures 0 seams again.
    `ShelfOfferIndexSceneTest`, `PeopleLooksSceneTest`
    and the `ShopCustomer*SceneTest` suites pin the wiring; the rules are in `UnitTests/Features/Shop/Customers` and
    `UnitTests/Features/Shop/People`. The slice moved the engine-bound share from 45.0% (12,637 of 28,065 lines) on
    master `023b0400` to 44.2% (12,506 of 28,263), counted with the dependency gate's own extractor and UI rule, as
    #585's baseline describes; the same count gives #592's 12,637 of 28,065 on `023b0400`.
  - The shop staff and the restocker (`Scripts/Features/Shop/Staff` and `Restocking`, #595) use the same forms. The
    staff roster is a model, `IStaffHiring` (`StaffHirings.Create`), that `StaffService` holds as `Model`; the staff
    app is a presenter, `IStaffAppPresenter` (`StaffScreens.App`), over `StaffSheet`; the cashier's work is
    `ICashierShift` (`CashierShifts.Create`), which works through the plain `ICheckoutDesk` and asks the node for its
    figure through `Acted`. The restocker is `IRestockerBrain` (`RestockerBrains.Create`), which asks the engine for
    everything through `IRestockerWorld` (answered by the internal `RestockerWorld`) and reads a scan as
    `IRestockView`; `RestockClassifier`, `PutBackRule` and `HandsRule` are the pure judging. Their tests are in
    `UnitTests/Features/Shop/Staff` and `UnitTests/Features/Shop/Restocking`; `CashierWorkerTest`, `StaffAppTest`,
    `RestockerTest`, `RestockerCarryTest`, `RestockerScanTest` and the shop staff scene suites pin the wiring. The
    slice moved the share of lines in classes that need the engine from 44.2% (12,506 of 28,263) on master
    `eb24b669`, its base, to 43.1% (12,294 of 28,528), counted with the dependency gate's own extractor and UI rule,
    the same count as #594's bullet above, which gives the first figure for the same commit. It
    moved no gated number: the re-record switch wrote only the class lists (`RestockerIds` left the loop classes and
    `RestockerWorld` joined them, and `CartonView -> CardBlockLook` joined the up-edge pairs).
  - The shop screens, pricing, shelves, expansions, progression and building pieces (`Scripts/Features/Shop/Screens`,
    `Pricing`, `Shelves`, `Expansion`, `Progression`, `Building`, #596) use the same forms. Models behind an interface
    with a factory: `ITerminalSession` (`TerminalSessions.Create`; whether a PC terminal is open, so a second open or
    close does nothing), `IDesktopScreen` (`DesktopScreens.Create`; which app of the PC desktop is open, over the
    `DesktopApp` rows that `PcDesktop` maps to its controls), `IPriceDialog` (`PriceDialogs.Create`; the stock the
    pricing screen prices, its figures, the market button and Set price), `IXpLedger` (`XpLedgers.Create`; the XP total,
    the level and the unlocks, behind `ShopProgression`), `IExpansionBook` (`ExpansionBooks.Create`; the lots, which
    are owned, every purchase and the owned list of a save, behind `ShopExpansionService`), `IOpenLatch`
    (`LotOpening.CreateLatch`; a lot's wall opens once) and `ICloseUpTracker` (`CloseUpTrackers.Create`; when a shelf
    level closes the gap a body left). Static rules and sheets: `TerminalRules`, `ScreenFit` (where the desktop sits in
    the window), `ScreenFocus`, `ScreenPanelSpec`, `LevelBarSheet`, `XpSaveFormat`, `PriceTagSheet`, `CardMarketValue`,
    `StoredItemPrices`, `ExpansionsSheet` (the lot cards and the purchase messages), `LotOpening`, `ArtSlotRules`,
    `NavigationBake`, `TrashCanRules`, `ShelfKindRules`, `ShelfLevelRules` (where a person stands, what an aim hits and
    what a body that lands on a board does, as `BoardEntry`) and `ShelfTargetRules`. The rarity lookup stays in the
    nodes (`StockMarketValue`, `SlotPricing`), because `SignatureCardHelper` needs the engine and a plain class that
    named it would raise `refs_from_non_ui_to_ui`. The nodes keep the exact edge weights between UI classes they had:
    a try that moved the `StoredItem` price calls of `ShelfLevel` and the lot conversion of `ShopExpansionService`
    out of the UI classes split the shelf and the player off the checkout cluster and raised `ui_up_edges` to 5 and
    `ui_biggest_loop` to 5, so `StockPrices` keeps forwarding `Of` and `With` for a stored item, `ShopExpansionService`
    keeps `ToLot`, and `ShelfLevelTarget` keeps the seat loop. The gate measures 2 and 4 as before and the re-record
    switch wrote nothing. Merged with #601's `HandRoom`, the gate put `HandRoom` and `ShelfPlacementRule` in a module
    below the one that holds `StoredBox`, and the two type tests that named it raised `up_edges` to 1 and
    `biggest_loop` to 2; both now read `StoredItem.Shape`, and the gate measures 0 and 1 again. Their tests are in
    `UnitTests/Features/Shop`; `ShopProgressionSaveTest`, `LevelBarTest`, `PricingScreenTest`, `SlotPricingTest`,
    `ShopExpansionServiceTest`, `PcDesktopTest`, `PcDesktopLinkTest`, `PcScreenOverlayTest`, `ShopArtSlotTest`, the
    shelf suites and the shop scene suites pin the wiring. The slice moved the share of lines in classes that need the
    engine from 44.2% (12,506 of 28,263) on master `eb24b669`, the base of its pull request, to 43.3% (12,363 of 28,530)
    at its head, counted with the gate's own extractor and UI rule as #585's baseline describes; the same count gives
    12,637 of 28,065 on `023b0400` and 12,506 of 28,263 on `c3f0aa49`.
  - The save area (`Scripts/Features/SaveSlots`, #598) takes the plain-state form without an interface where nothing
    outside the node reads the state, and one interface where the gate asked for it. The record shapes and their checks
    are plain static classes (`ContainerRecords`, `BundleRecords`, `HandRecords`, `SavedCards`) that name only the
    vector value type; `SavedContainers`, `SavedBundles` and `SavedHand` keep the tree walks, the node construction and
    the frees, and call them. `SaveSelection` says which nodes a save writes and a load frees (from facts the nodes
    report), `SaveParts` puts and reads the parts of the save node's record, `SlotSession` holds which slot file is
    written and when (a slot whose save did not load is never written), `RespawnRules` says where a respawned card goes,
    `HandFront` follows the hand's front item through a refill, `SaveServiceDefaults` holds the exports' defaults, and
    `SlotFileRules` holds the slot file system's no-op and failure rules. What a load holds for its deferred steps is
    `IPendingRestore` (`PendingRestores.Create`): the gate rated the node's use of the plain class as a leaky seam.
    `GameSaveService.Respawner` (`GameSaveService.Respawner.cs`) is the old `SavedCardRespawner` nested in the node,
    because as a class of its own it was a loose UI class with one up edge to `DeckSlot`, which raised `ui_up_edges`
    to 3 and `ui_biggest_loop` to 5; nested, the gate measures 2 and 4 as before. The rules are in
    `UnitTests/Features/SaveSlots`; the save, reload and malformed-save suites under `Tests/Features/SaveSlots` pin the
    wiring, and `SavedCardReaderFixtureTest` moved to the unit tier. The slice moved the engine-bound share from 44.2%
    (12,506 of 28,263 lines) on master `eb24b669` to 43.3% (12,288 of 28,375), counted with the dependency gate's own
    extractor and UI rule, as #585's baseline describes; the same count gives #594's 12,506 of 28,263 on `eb24b669`. The
    six classes of the area went from 501 engine lines to 283 (`GameSaveService` 199 to 134 with the respawner nested,
    `SavedContainers` 108 to 55, `SavedHand` 81 to 43, `SavedBundles` 52 to 19, `SavedCardRespawner` 29 inside
    `GameSaveService`, `GodotSlotFileSystem` 32 to 32, whose lines now call `SlotFileRules`). `LegacyShelfSaveMigration`
    was removed by #486, so the area has six classes.
  - The card services (`Scripts/Features/Card/Services`, #599) are pure static classes and one interface, none with
    state: `CardLookPlanner` decides a card's look from its signature and look seed (rarity, which option each layer
    shows, the base type, the gems, the art effects) and answers in numbers, `CardSpawnRules` holds the spawn queue,
    the key counts, the offset, the placement and the look seed, `ResidualEnergyRules` the modifier effect, its text,
    its aspect and the two stock recipes, and `SignatureCardHelper` keeps the rarity count and the pick helpers with
    no engine type left. `CardLookPlanner` asks `ICardLookCatalog` for what only the node knows: option counts, base
    type match weights, the hash of a signature and the random source. `SignatureCardGenerator` implements it and
    puts the picked textures on the layers. Bevel map baking is `IBakeScheduler` (`BakeSchedulers.Create`): the
    queue, the two readbacks a frame, the sharing of one bake between callers; `CardEffectBakePipeline` gives it the
    readback and the texture and calls `Pump` each frame. The seed and the random source come through the catalog, and
    the planner names no hub class: a planner that called `SignatureCardHelper.ComputeSeed` and
    `RandomSources.Create` itself pulled `CardSignatureHash`, `FlavorText`, `RandomSources` and `Pcg32Random` out of the
    gradient module and into the session one, and the gate read `seams_leaky_or_missing` 1 (`ExplorationSession`) or
    `up_edges` 1, with no class of the change in the list. `SignatureCardHelper` is no longer a UI class, so it left
    `ui_loop_classes` in the baseline. `CardLookPlannerTest`, `CardSpawnRulesTest`, `ResidualEnergyRulesTest`,
    `BakeSchedulerTest` and `SignatureCardHelperTest` are in `UnitTests/Features/Card/Services`;
    `SignatureCardGeneratorTest`, `CardSpawningServiceTest`, `CardSpawnerSpecialCardTest`,
    `ResidualEnergyModifierTest` and `CardEffectNormalMapCacheTest` pin the wiring. The slice moved the engine-bound
    share from 44.2% (12,506 of 28,263 lines) on `eb24b669` to 43.7% (12,400 of 28,377), counted with the dependency
    gate's own extractor and UI rule, as #585's baseline describes.
  - The hand and the card stacks (`Scripts/Features/Hand` and `CardStacks`, #601) take the plain-state form without
    an interface: the nodes read facts off their bodies and do what a static rule class answers. `HandItems` keeps the
    stack and now also says whether a busy hand (a booster opening) takes, gives, turns or prunes. `HandRules` says
    what the hand takes and what the right button does to a container, `HandRouterRules` what the right button and a
    click may do, `HandClickRules` the store kinds, the Shift rule, the prompts and what a click on nothing does,
    `HandPoses` the layout defaults and the poses, and `HeldBodyRules` what a body gets back and where an item goes
    down. `HandPiles.Describe` turns a body into the `HeldItem` those rules read. `BundleRules`, `PileGathering`,
    `PileFaces`, `BundleShapes` and `PilePush.ShoveOf` hold what `CardBundle`, `CardPileGatherer`, `PileLook`,
    `CardBundleLook`, `CardBundler` and `LooseCards` decided. A first version gave `HandItems` the record and
    container types; the gate then clustered it with the box code and raised `up_edges`, `biggest_loop` and
    `seams_leaky_or_missing`, so `HandItems` stays free of them. Their tests are in `UnitTests/Features/Hand` and
    `UnitTests/Features/CardStacks`; `HandTest`, `HandPileTest`, `CardHighlighterContainerTest`, `CardBundlerTest`,
    `CardPileGathererTest` and `CardPileTest` pin the wiring. The slice moved the share of lines in classes that need
    the engine from 41.5% (11,936 of 28,783) on master `c0d7a9ea` to 40.8% (11,824 of 28,964), counted with the
    dependency gate's own extractor and UI rule.
  - The player, portal and signage (#602) use the same forms. Player movement, look, safe positions and reset are
    `IPlayerMotion` (`PlayerMotions.Create`), the spotlight's mode, intensity and colour are `IPlayerLight`
    (`PlayerLights.Create`, painted by `PlayerLightController`), and the aim HUD is `IAimHudPresenter`
    (`AimHudPresenters.Create`) with its words in `AimHudSheet`. The aim is `IAimModel<T>` (`AimModels.Create`): it
    asks `IAimProbe<T>`, which `InteractionSystem` answers, for everything about a target, and is generic because
    `IInteractable` names a node and is a UI class to the gate. The wall seam's phase, door and crossing are
    `ISeamDoorway` (`SeamDoorways.Create`), which takes transforms, vectors and a `fits` function for the physics
    query. `SignLayout` holds a sign's board colour, faces, rods and text fit. A scan interval constant on `AimModels`
    that `AimModel` read made a loop of the two and raised `up_edges` to 1, so the factory takes the interval. Tests are
    in `UnitTests/Features/Player/Models`, `UnitTests/Features/Portal/Models` and `UnitTests/Features/Signage`;
    `ShopScenePlayerWalkTest`, `ShopInteractionHudSceneTest`, `NoFloatingTextSceneTest` and the seam and portal scene
    suites pin the wiring. The slice moved the engine-bound share from 40.9% (11,830 of 28,902 lines) on master
    `4476615e`, its base, to 40.0% (11,653 of 29,106), counted with the dependency gate's own extractor and UI rule,
    as #585's baseline describes. It moved no gated number, so the dependency baseline is unchanged.
- **Boxes, boosters and cardboard storage (#597)** use the stateful and static forms (see `docs/CONTAINERS_AND_HAND.md`
  for each class). State is behind an interface with a factory: `ICartonStock` (`CartonStocks.Create`), `IContainerLid`
  (`ContainerLids.Create`) and `IRevealTimeline` (`RevealTimelines.Create`). Stateless decisions are static classes:
  `ContainerRules`, `CartonRules`, `StoredItemRules`, `CartonViewPlan`, `OpeningPartPose`, `ContainerSeeds` and
  `PackGenerators`. A first try had `PackGenerators.For` build the random source from a seed itself; that linked it to
  `RandomSources` and the gate then rated `ExplorationSession` a leaky seam, so the node builds the source and the
  factory only picks the generator. With `CardContainer` holding `CardPackGenerator` itself the gate rated the UI
  edge leaky, so the node names `ICardPackGenerator`. The slice moved the engine-bound share from 44.3% (12,506 of
  28,262 lines) on master `eb24b669` to 43.5% (12,365 of 28,404), counted with the dependency gate's own extractor and
  UI rule as #585's baseline describes. It moved no gated number, so the re-record switch wrote nothing and the
  dependency baseline file stays as recorded.
- **Card components, models and controllers (#600)** use only the static form, because the state in these nodes is a
  few numbers and flags. A decision is a pure static class that takes plain values (value types such as `Vector3`
  and `Rect2` are fine, `Mathf` and node types are not) and the node applies what it returns; a counter that lives
  across frames is a `readonly record struct` the node holds and replaces (`ArtEffectState`, `ReadoutWindow`), so no
  interface or factory is needed. Components: `DeckSlotRules` (stock, seats, what an entering body leads to),
  `SleepRule` (the rest counter of `CardSleepEnforcer`), `FlutterPhysics` (drag, lift and flutter torque from a
  velocity, normal, clock and noise), `ArtEffectState` and `CardMaterialRules` (request numbers and the shader
  values of `CardMaterialManager`), `CardDropRules`, `CardRendererRules`, `CardCollider`, `DropPreviewRay` and
  `CardBlockPlan`. Controllers: `BlacklightExposure` and `CardControllerRules`. Models: `CardTypeMath` (match,
  rarity and value of `BaseCardType`) and `CardLayerPlan` (the regions, sides and shader order of the card layers,
  from which `CardTemplate` builds its `LayerData`). Debug: `CardEffectComparisonSheet`, `ReadoutWindow` and the
  camera and card poses in `CardEffectComparisonLayout`. The classes with no decision left to move are
  `GemVisual`, `LayerData`, `RarityVisual` and `CardSignatureResource` (exports, defaults and the revert hooks of
  resources that stay `PinnedResource`), `CardFace` (a once-only setup guard), `ICardMaterialComponent` (an interface)
  and `CardFan` (a value record that now calls `CoreMath` and `MathF`, so it no longer counts as engine-bound). Their
  tests are in `UnitTests/Features/Card`; `CardShaderSceneTest`, `CardTemplateEdgesTest`, `CardMaterialManagerTest`,
  `CardDropperTest`, `BlacklightControllerTest` and `DeckSlotContainerTest` pin the wiring. The slice moved the
  engine-bound share from 42.4% (12,153 of 28,669 lines) on master `7cd8ba53` to 41.8% (12,055 of 28,844), counted
  with the dependency gate's own extractor and UI rule as #585's baseline describes. It moved no gated number: the
  re-record switch wrote only the class lists (`CardFan` left the UI loop classes, and the `ShelfOfferIndex` pairs
  replaced `Customer -> ShelfOfferIndex` and `CustomerBriefing -> ShelfOfferIndex` among the UI up-edge pairs).
- **Menu, automation, composition, belt and workshop (#603)** use the plain-model form with a port for what the engine
  does. Automation: each command family is a plain set (`Scripts/Features/Automation/Commands`, for example
  `MotionCommandSet`) that reads the tree through its port (`IMotionPort`), and the old class is the adapter that
  implements it, so command names and replies did not change. Menu: `MainMenus` and `OptionsScreens` hold the screens'
  decisions and `OptionsFile`, `DisplayRules`, `AudioRules` and `SaveSlotRows` the rest; `DisplayPlan` stays, because
  it is only the value of engine enums handed to the display. Composition: see above. Belt and workshop:
  `ConveyorDrive`, `CreditCardSeeding` and `WorkshopHallLayout.GridItems`. Their tests are in `UnitTests/`; the menu,
  automation, pause, composition and shop workshop scene suites pin the wiring. The slice moved the engine-bound share
  from 40.3% (11,729 of 29,082 lines) on master `5d7ca8a9` to 37.5% (11,061 of 29,486), counted with the dependency
  gate's own extractor and UI rule as #585's baseline describes. It moved no gated number: the re-record switch wrote
  only the class lists (`CartonView -> CardBlockLook` left the UI up-edge pairs).
- **Tile catalog**: the map terrain phases take an `ITileCatalog` (`Scripts/Features/Deckbuilder/Tiles`), which extends
  `IWfcTileCatalog`. The only concrete implementation is `TileCatalogData`, an immutable snapshot of the tiles in
  registry insertion order and their variation groups. `MapPipeline`, `GridTerrainPhase` and `MeshTerrainPhase` are
  `[Service]` classes that the scan builds; `MeshTerrainPhase`'s constructor that takes the ring count is internal.
  `TileCatalogData` is also a `[Service]`, with a public `TileCatalogData(ITileRegistry)` constructor that the scan
  builds once from the registered registry. `CompositionRoot` builds only the registry (`TileCatalogLoad.Load`) and
  the data it registers by instance. `TileCatalogConsumersTest` fails if a file under
  `Scripts/Features/Deckbuilder/Services` or `Scripts/Features/Worldgen/IrregularMesh` names `TileCatalogData`.
  The tile loaders (`TileCatalogLoad`, `TileDataLoader`, `TiledTilesetLoader`, `CompiledAtlasLoader`, `TileRegistry` and
  the TMX, Wang and atlas code behind them) live in `Scripts/Features/Deckbuilder/Tiles/Loading`, so `Scripts/Core`
  names no Deckbuilder type (`CoreDeckbuilderBoundaryTest`). The `tiles.json` and Tiled loaders read passability, layer
  and variation mode names through `ParseHelpers`, ignoring case: a missing or empty name loads the default (passable,
  terrain, per instance) quietly, and an unknown one loads it with a warning that names the tile and the value. The
  compiled atlas is loaded by the stateless `TileVisualLoader`, which returns a `TileVisualCatalog` that `TileRegistry`
  exposes as `Visuals` (UI users read the tileset path, atlas flag and `TilesetConfig` there). `AtlasMapping` holds no
  static cache: `Load` reads its file on
  every call, and `WorldMapComponents` passes the loaded mapping to `TerrainTransitions.Create`. The compiled
  atlas's TileSet (`CompiledAtlasLoader`, one per mapping file) creates its 25,700 transition tiles only when a cell
  first shows one (`CompiledAtlasTiles`), because creating them all took about 18 s: every cell painted on a world-map
  layer goes through `AtlasCells.Set`, never `TileMapLayer.SetCell`. `MeshStatistics` (a
  readonly struct) and `AutoTileFormatDefinition` (a sealed record) are immutable: every property is set once.
- **IServiceProvider**: Nodes implementing this interface and added to the `service_providers` group will have their
  services registered at startup
- **Tree injection**: a node implementing `IDependent` (`Scripts/Core/Interfaces`) gets `Inject(IServiceResolver)`
  from the autoload on `SceneTree.NodeAdded`: after the node's `_EnterTree`, before its `_Ready`, and again whenever it
  re-enters the tree (reparent). `Inject` only stores the resolver; the node does its wiring in `_Ready` through it.
  Nodes already in the tree when the autoload starts are injected once by a startup pass
  (`CompositionRoot.InjectExistingNodes`). The main scene has entered but is not ready then, so its nodes are
  injected before their `_Ready`; an autoload ordered before Services is already ready, so an `IDependent` must
  never be one.
  The injected resolver is the autoload's `ServiceHost`, which reads its current container at call time, so a
  resolver injected before a reset reads the replacement container and its `Get<T>(callback)` shares the one
  pending-callback queue.
- Services can use async resolution via `IServiceResolver.Get<T>(callback)` for services not yet registered

Nodes reach services only through the `IServiceResolver` they are injected with (`Get<T>()`, `Has<T>()`,
`Get<T>(callback)`); nothing in `Scripts/` looks a container up statically. Tests go through
`Tests/TestUtilities/TestServices`, which reads the autoload's host: `Container`, `Resolver` (the resolver the root
injects), `Reinitialize()` (composes the autoload again), `Reset()` (empties the container and the queue
and clears `ILog.Sink`), `RegisterGameServiceClasses(container)` (the flow's `[Service]` scan into a container),
`ExecutePendingCallbacks()` (runs the queued `Get<T>(callback)` lookups, as the root does after composing) and
`Inject(node)` for a node built outside the tree. A unit test of the host itself builds one with `new ServiceHost()`.
