# Feature Organization

Read this to find which `Scripts/Features` folder holds a feature, and when you touch decks or piles. Moved out of
CLAUDE.md, which keeps only the rules most tasks need. Notes about this area belong here.

Code is organized by feature under `Scripts/Features/`:
- **Card/**: Card models, controllers, components, and services (spawning, generation, rarity and flavor text, see
  Card Rarity and Flavor Text in `docs/CARDS.md`). A card on the floor offers no pick-up while the hand is full.
- **Hand/**: The player's one hand (`Hand`, `IHand`), its click router (`CardHighlighter` with `HandClickPlans`, see
  Moving items: one rule under Container Meshes and Opening in `docs/CONTAINERS_AND_HAND.md`) and the Godot-free rules
  both use: `HandItems` (order,
  front item, capacity), `HandRules`, `HandRouterRules`, `HandClickRules`, `HeldBodyRules` and `HandPoses` (what the
  nodes used to decide), `ItemTransfer` (the one move rule), `TakePolicy`, `TransferPrompt` and `HandHints`. See The
  hand under Container Meshes and Opening in `docs/CONTAINERS_AND_HAND.md`.
- **CardStacks/**: Decks and piles, both a `CardBundle` (one `RigidBody3D` in group `card_bundles` that keeps every
  card as a `StoredCard`, in the order they went in, and is an `IItemStore`). A deck is drawn as one block with a strap
  (`CardBundleLook`, its straps from `BundleShapes`). `CardBundler` (in `player.tscn`) straps the hand's cards into a
  deck on V (`card_strap`, at least
  `CardBundleRules.FewestToStrap`, 2, cards, with no drop aimed) and sets it down in front of the player; a click on a
  deck unstraps it into the hand only when every card fits, in order. A pile is a dome that grows with its count
  (`CardBundleRules.PileRadius`, `PileHeight`) and stays a pile until empty; a plain click takes its top card and
  Shift+click as many as fit in the hand, last in first. Shift and the right button carry a whole pile in an empty
  hand (see The hand in `docs/CONTAINERS_AND_HAND.md`), and a carried pile (`IsHeld`) takes in no card and joins no
  pile. A pile is a heavy physical object: its mass is `CardBundleRules.MassOf` (50 g a card), it turns about the
  vertical only (`AxisLockAngularX` and `Z`, because a convex dome rests as stably on its curved side, so a pile that
  tipped off a table could land upside down), the player pushes it by walking into it (`IPushable`, see below), and
  the left button throws a carried one (see The hand in `docs/CONTAINERS_AND_HAND.md`). A push, a fall or a throw never
  scatters its cards (`ShopPilePhysicsSceneTest`). **Pushing.** `PlayerController` sweeps the player's walk one step
  ahead (`PlayerPush.Shove`, `CharacterBody3D.TestMove`) and offers a body it would run into the push
  (`IPushable.PushedBy`). A pile answers with the speed it moves away at along the way the player walks
  (`PilePush.Speed`: a share of the walking pace of `HalfPaceCards` / (`HalfPaceCards` + count), so 150 cards move at a
  quarter of 5 m/s, never below `PilePush.LeastSpeed`, 0.5 m/s, nor above the pace), the player then walks at that pace
  and `MoveAndSlide` runs that step with `FloorMaxAngle` at `PlayerPush.WallStepFloorAngle`. Without it the player's
  rounded feet ride up the dome's rim as up a ramp and walk over the pile, since the rim's contact normal leans only 43
  degrees from straight up and 45 counts as floor. A deck, a carried pile and a pile the player stands on (a contact
  that faces straight up) are not pushed. A pile has a join area (`JoinArea`, an `Area3D` on no layer
  that watches the card layer, a few centimetres larger than the dome): a free card that touches it
  (`LooseCards.IsFree`:
  alive, on a collision layer, under no slot and no camera) joins the pile on the next physics frame, without waiting to
  come to rest (`CardPileTest`). `CardPileGatherer` (`CardPiles`, under the shop's scene root) runs every 0.5 s: more
  than `CardBundleRules.MostLooseCards` (100) loose cards at rest linked within 0.5 m (`CardClusters`) become one pile
  where they lay, a card at rest beside a pile joins it, and two piles that run into each other pour into the older one,
  the newer pile's cards laid after the older's. A pile shows a cream mound and its newest `PileFaces.FacesShown` (64)
  cards lying face up on it, each at a pose from the Godot-free `PileLayout`: card i lies on the dome the pile had at
  i + 1 cards, at a spot and turn drawn from the pile seed and i alone, so a join adds one node, a take frees one, and
  no other card moves. The pile seed is fixed when the pile is made (`PileLayout.SeedFor`, from the cards it starts
  with, never from a shared random source), kept by a merge, and saved with the pile (`Seed` in its `SavedBundles`
  record), so a reload lays the same heap. Each shown card is a `CardFace` dressed from its record's signature and look
  seed, the same face a loose card shows. A pile costs about 0.65 ms a frame whatever its size, because it draws at
  most `FacesShown` faces (an empty view took 0.59 ms, 4 piles 3.7 ms and 9 piles 6.2 ms, with vsync off);
  `Tests/Features/CardStacks/Probe/PileFrameCostProbe.tscn` measures that through the e2e
  driver (`call Build [piles, cards]`, `call Measure [frames]`, then `get FrameMs` and `GpuMs` once `Done`).
- **Deckbuilder/**: Game session management, map generation, combat, exploration
- **Worldgen/**: Procedural generation support (map pipeline, auto-tiling, biomes, gradients, blob generation)
- **Player/**: Player controller and interaction system
- **Packs/**: Card containers (a cardboard box that stores booster boxes, boosters and cards, a pack of 8 boosters, a
  booster of 8 cards, which the player reads as cardboard box, booster box and booster pack; see Container Meshes and
  Opening in `docs/CONTAINERS_AND_HAND.md`); `CardPackGenerator` makes each card special with probability 1/200 (about
  92% of boxes hold at least one) and special cards show their signature along the card edges
- **Conveyor/**: Conveyor belt mechanics
- **Portal/**: Backoffice wall seam that opens to a doorway and teleports the player (pure rules in `Models/`)
- **Pause/**: Pause menu controller
- **Shop/**: The shop game, one folder per topic with that topic's components, rules, services and screens together:
  `Building/`, `Checkout/`, `Customers/`, `Day/`, `Expansion/`, `Furniture/`, `Ordering/`, `People/`, `Pricing/`,
  `Progression/`, `Restocking/`, `Screens/`, `Shelves/` and `Staff/`. A topic's namespace is its folder
  (`CardCleaner.Scripts.Features.Shop.Checkout`) and its tests mirror it under `Tests/Features/Shop` and
  `UnitTests/Features/Shop`; test helpers that several topics share stay in the root of those folders. A topic folder
  never takes the name of a class in it (`Restocking`, not `Restocker`): a namespace of that name hides the class.

Core utilities and interfaces are in `Scripts/Core/`.

## Namespaces

A `.cs` file under `Scripts/Features` declares `CardCleaner.` plus its folder path, or a parent folder's namespace
down to its feature folder: a file in `Worldgen/Wfc/Solving` may declare `CardCleaner.Scripts.Features.Worldgen.Wfc`.
There is no `Support` suffix, so a folder named like a class in its parent folder uses the parent namespace.
`NamespaceFolderTest` (pull-request tier) names each file that breaks this. The analyzer rule IDE0130 stays a
suggestion, because it accepts only an exact match with the folder path.
