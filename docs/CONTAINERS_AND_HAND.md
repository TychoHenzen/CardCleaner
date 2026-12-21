# Containers, Opening and the Hand

Read this when you touch boxes, booster boxes or boosters, opening them, the hand, or moving items between stores. Moved
out of CLAUDE.md, which keeps only the rules most tasks need. Notes about this area belong here.

## Container Meshes and Opening

The booster (`Scenes/Shop/Items/Booster.tscn`), pack (`Pack.tscn`) and cardboard box (`CardboardBox.tscn`) are built
like the card: committed meshes in `Data/Packs/Meshes/` with their materials in `Data/Packs/` (the foil wrapper
`Shaders/booster_wrapper.gdshader`, the printed board and kraft carton `Shaders/printed_board.gdshader`). Their source
is `Tests/Features/Packs/Components/ContainerMeshRecipe.cs` (test code), and `ContainerMeshBakeTest` fails when a
committed mesh differs from the recipe. To change a shape, edit the recipe, regenerate with the switch set, then run the
suite again without it:

```bash
CARDCLEANER_REGENERATE_CONTAINER_MESHES=1 <godot console exe> --headless --path . \
  -s res://addons/gdUnit4/bin/GdUnitCmdTool.gd -c --ignoreHeadlessMode -rd reports/ci \
  -a res://Tests/Features/Packs/Components/ContainerMeshBakeTest.cs
```

Never edit the mesh `.tres` files by hand. The words printed on a container (brand, count, THIS SIDE UP) are flat,
shaded `Label3D`s lying on its faces, and `StockItemLook` copies them with the meshes, so a checkout prop keeps its
print. The parts that move when a container opens (the booster's tear strip, the box's four flaps) are `OpeningPart`
nodes: each turns by `OpenRotationDegrees` about its hinge and moves by `OpenOffset` over its share of the opening
(`StartAt` to `EndAt`), and one that `VanishWhenOpen` (the torn-off strip) shrinks away. The booster box's lid is a
plain node, since a booster box empties into the hand at once.

Nothing opens on the floor: a container is opened only while the player holds it (see The hand and Opening a booster in
hand below). The one opening that plays over real time is a booster's in the hand (`BoosterReveal`); `OpeningTime` holds
the smoothstep `Ease` and the span `Fraction` it and `OpeningPart` share. `FinishOpening` ends it at once (every card in
the hand, the wrapper freed). `GameSaveService.Save` first finishes every opening (`SavedContainers.FinishOpenings`), so
a save made mid-opening stores the cards in the hand, never a half-open booster. Tests open containers in a test hand
through `InHandOpening`, and wait for a booster's opening with `ContainerOpeningWait` (bounded in wall-clock time
through `BoundedWait`, because a headless frame is not paced at the game's 60 frames a second), or end it with
`FinishOpening` when only the cards matter.

Sizes: booster 0.35 x 0.045 x 0.53 m, pack 0.38 x 0.20 x 0.55 m, box 0.80 x 0.669 x 0.86 m (`CartonSpace`: 8 mm walls,
an inside 0.784 x 0.645 x 0.844 m, tall enough for four stacks of 128 cards). The product shelf's seats
sit at z 0.055, so a pack fits on its 0.671 m deep boards.

**Names.** The player reads a `Box` as a cardboard box, a `Pack` as a booster box and a `Booster` as a booster pack
(`CardContainerKindText.NameOf`, display only). The id of a kind, its item id in `BackofficeCatalog.tres` and the key
its wholesale cost is read under, is `ProductIds.IdOf` (`cardboard_box`, `pack`, `booster`), so renaming what the
player reads never touches a catalog row or a save.

**The hand.** The player has one hand, `Hand` (`IHand`, `Scripts/Features/Hand/Components`, in `player.tscn`), over the
Godot-free `HandItems`: cards and sealed containers in one stack, whose top item is the front item that every hand
action applies to. A taken item goes on top, so the last one taken is the front, and the items under it keep their
order. A card or a booster pack takes one place and the hand holds at most `HandItems.MostPlaces` (100); a booster box
or a cardboard box is taken only into an empty hand and is then its only item, carried level.
So is a pile (`CardBundle`, see `docs/FEATURES.md`): Shift and the right button on an aimed pile with an empty hand
pick it up whole (`HandClickPlans.WholePile`), with every card, and with anything in the hand they do what the right
button does without Shift. A carried pile hangs level and straight ahead, its near rim 0.5 m in front of the eye and
its top 20 degrees below the middle of the view whatever its size (`HandPoses.PileHoldPose`), so the room stays in
sight above it; it takes in no loose card and joins no other pile (`CardBundle.IsHeld`), no click takes a card out of
it or puts one in, and Q sets it down whole, level and turned to the player's heading, further out than other items
when its rim would come within 0.8 m of the eye's line down, measured level so a view looking down never sets it on
the player (`HandPoses.PileSetDownPoint`). `ShopPileCarrySceneTest` covers it in the shop. The left button, on nothing
usable, throws a carried pile (`IHand.ThrowPile`, planned by `HandClickPlans.ForNothing`, so a target the router has a
plan for still wins the click): it leaves level, turned to the player's heading, from where it hangs, short of any wall
or furniture on the line from the eye (`SightStop.LetGo`) and passing through the player until it is clear of them
(`PlayerPassThrough`), at `PileThrow.Speed` along the view and a little above it (the player's strength of 37.5 kg
m/s over the pile's mass, 5 m/s for 150 cards, between 2 and 8 m/s), and lands, rests and is one pile again, so the
hand is empty. `ShopPilePhysicsSceneTest` covers the throw, a throw at a near wall and the hints in the shop.
Cards and booster packs fan out together in front of the camera, the bottom of the stack at the left end and the top
at the right end (`CardFan` over the Godot-free `HandFan`: the spread widens to 50 degrees over the first ten items,
and later items close the gaps instead), with the top item raised out of the fan. Each item lies in front of the one
under it by the thickness of both and a clear gap (`HandStackDepth`, `Hand.FanGap`, 2 mm; a held body's thickness is
the span of every shown mesh and label it draws, `HandLayout.SlabOf`, so a card's text, 3.5 mm out of its face, counts),
so a 45 mm booster pack never cuts through a card and no two faces meet at one depth, which made them flicker. The top
item lies at the fan's own depth and the items under it recede, so a full hand of booster packs keeps its front in
view. The wheel turns the stack (`hand_next`, wheel up, sends the top
item to the bottom and brings the one under it up; `hand_previous` brings the bottom item up), Q sets the front item
down in front of the player (`PutFrontDown`), and the right button acts on the front item (`UseFront`): it swings a
cardboard box's flaps, empties a booster box into the hand, opens a booster pack, or on a card starts a card drop. A
held body is frozen, on no collision layer, under the hand anchor (the player's camera). The hand's key chips come from
one list, `HandHints`, for whatever is in front (with an empty hand aiming at a pile, also Shift+RMB; a carried pile
names Q putting it down and LMB throwing it). A save stores
the hand as one ordered record under `hand`, with the front item marked (`SavedHand`); a reload builds every item,
gives it back to the hand in the saved order and turns the stack until the saved front item is on top again
(`HandSaveTest`); a carried pile is saved as its cards in order and its seed. The scene's own card and container lists
leave out what the hand holds.

**Setting down while looking down.** Q sets the front item down 1.5 m along the view. At the lowest pitch (80 degrees
down) that point lies 0.26 m from the player's axis, inside their 0.5 m body, and an item set down there shoved the
player 0.35 m. So `SightStop.SetDownAhead` moves the item out along the player's heading, level, until all of it lies
0.05 m past the body (`HandPoses.SetDownPoint`: `PlayerRadius`, `PlayerClearance` and how far the item reaches back
towards the player). A cardboard box or a booster box, which the hand carries level, goes down level and turned to the
heading, so it stands and its footprint is known; a card or a booster pack may land any way up, so it is measured as
far round as its farthest corner. The point keeps its height and the item falls from there. With room to spare (a
level look sets it 1.5 m ahead) nothing moves, and a pile keeps its own larger gap (`PileSetDownPoint`, which shares
the move). X, an aimed drop and a strapped deck are not moved out. `ShopPutDownLookingDownSceneTest` covers it in the
shop and `HandPosesTest` (unit tier) the point.

**Letting go near a wall.** Q, X, an aimed card drop and a strapped deck (V) let their item go through
`SightStop.LetGo`. It casts the line of sight from the eye to where the item was meant to go (for a card laid for a
drop, the line along the view through its place in the stack), and when something solid the player cannot walk through
is nearer, a wall or a piece of furniture (anything on the world layer that is not a rigid body), it pulls the item back
along that line until all of its collision box is in front. Loose items are rigid bodies, so a pile, deck or box never
shortens the distance, and a shelf the item is aimed into, one of whose seats would take it there, does not either. In
open space nothing changes. A player pressed against a wall leaves no room between the two, so an item that was pulled
back passes through the player (`PlayerPassThrough`, a child of the item) until it is no longer over, under or inside
them: without that it came to rest on their shoulders or shoved them. The click that sets down an open box's last item
(`PutOneDown`) aims at a level surface and does not go through this. `ShopPutDownAtWallSceneTest` covers it in the shop.

**Moving items: one rule.** Every move between the hand and a store goes through `ItemTransfer` (Godot-free,
`Scripts/Features/Hand/Models`) over `IItemStore` (`Scripts/Core/Interfaces`: `Count`, `Peek`, `CanPut`, `Put`,
`TakeLast`), which the hand, a pile or deck, an open cardboard box (`CartonStorage`) and a shelf level all implement.
The part of the store the aim hits decides (`AimPart`): a click on stock takes by the store's `TakePolicy` (`One` for a
pile, an open box and a shelf level; `WholeIfFits` for a deck) when the hand has room, and a click on free space puts
the hand's front item when the store accepts it. Shift+click takes as many as the hand has room for, at most
`ItemTransfer.MostPerShiftClick` (100). Piles and decks have no free space: they grow only from dropped cards and from
strapping. A cardboard box moves as a record too (`StoredBox`: its scene, seed, what it holds and whether its flaps are
open; the side it arrives on builds it again as a new body), so it goes on and off a rack level through the same rule,
and never into another box. While the front item is an open cardboard box, the box is the source instead of the hand
(the same `ItemTransfer.Decide` and `Apply`, through `IPickingStore`, so a click on a rack level stocks the box's last
booster box even when cards lie on top of it, on any part of the level, and Shift changes nothing), a click on nothing
sets its last item down where the aim meets a level surface within 4.5 m
(`IHand.PutOneDown`), and the trash can takes only an empty cardboard box (`DecideTrash`). The player's
`CardHighlighter` is the one hand router (`IClickRouter`, plans in `HandClickPlans`): `InteractionSystem` asks it about
every target it claims, and a plan carries the prompt and the move together, so the prompt (`TransferPrompt`) names
exactly what the click does and a click that would move nothing offers no prompt. A target the router claims (a shelf
level's `ShelfLevelTarget`, a loose card or container) has `CanInteract` false on its own. A `ShelfLevelTarget` covers a
whole level on a product shelf and a storage rack, and one place on the card table (`Place`, a `PlaceStore`): there a
plain click moves the card of that place only, and Shift takes by level from a stocked place
(`HandClickRules.ShiftTakesLevel`), except with an open cardboard box in front, where Shift changes nothing, so a place that
already holds a card offers no put. A Shift take names the furniture by the name it is bought under: `HandClickRules`
maps a level's `ShelfKind` to a `StoreKind` (`CardTable`, `StorageRack`, and `ShelfLevel` for a product shelf), and
`TransferPrompt` prints "Take 5 cards from the card table (5 in it)", "...from the storage rack..." or "...from the
shelf..."; a put and a one-item pick-up name no furniture. `ItemTransfer.Apply` moves
records; picking up, setting down and throwing away a body in the world are carried out by the caller.

**Cardboard box storage.** A cardboard box is storage: it never opens whole (`EmptyIntoHand` and `OpenInHand` refuse it)
and is never freed when it empties. What it holds is its `Storage` child (`CartonStorage`) over the Godot-free,
immutable `BoxContents` (`Scripts/Features/Packs/Models`): `StoredItem` records in the order they went in (a
`StoredCard` keeps the card's signature, look seed and price, a `StoredContainer` a booster's or booster box's scene,
kind, seed and price), each placed by `BoxPacker` inside `CartonSpace.Interior` so no two overlap. Cards go into four
pinwheel stacks, filled one stack at a time, so an empty box takes at least 512 cards (a sealed box's worth); containers
are still placed by a corner search, so cards beside containers fit fewer. A delivered box holds eight booster boxes and
stays fresh (`IsFresh`, no seed drawn) until anything goes in or out; the first change makes them items, the i-th seeded
with `ChildSeed(seed, i)`; the last in comes out first, so the first out gets `ChildSeed(seed, 0)`. While a box stands
free in the world with its flaps open, a card, a booster or a sealed booster box nothing was taken from that lands on
its top goes in where the packer finds room (`TryPut`, from a shape query over the box's top every physics frame); what
does not fit stays where it lies, and a shut box takes nothing in. Items come out last in, first out (see Moving items:
one rule): a click on an open box standing in the world takes its last item into the hand, and Shift+click as many as
the hand has room for; with the open box in hand, a click on a shelf level stocks the last item that level takes, and a
click on nothing sets the last item down; the restocker's `CardShelf.TryUnpack` (`MoveInto`) moves items into every free
seat that takes one, nothing spilled. Taking out an item from under others packs the later ones again, and one that no
longer fits is set down beside the box. An open box shows what it holds (`CartonView`: a still copy of each container
and one block for each of the four card stacks, built again on every change, colliding with nothing). An emptied box
stays in hand until the player throws it in the trash can (`TrashCan`, `World/RightStorage/TrashCan`), which takes only
an empty cardboard box. A cardboard box moves on and off a rack level as a record (see Moving items: one rule). A save
stores a box's list under `Contents` once it changed, and a fresh box saves none and reloads fresh
(`SealedBoxSaveTest`).

**Opening a booster in hand.** A booster pack joins the hand's fan beside any cards held (a booster box or cardboard box
needs an empty hand). The right button on a booster pack in front opens it (`CardContainer.OpenInHand`, run by
`BoosterReveal` and timed by the Godot-free `BoosterRevealPlan`, under two seconds): the booster comes to the middle of
the view, its strip tears off, the eight cards rise out one at a time into a fan (`CardFan`, the same pose math as the
hand's fan), the empty wrapper shrinks away, and after a short look the cards slide into the hand's fan on top of the
items already held, in the order they left the booster, so the last card out is the front. The cards come from the
booster's seed (`PackGenerators.For`), spawned under the camera, frozen and with their `CardCollision` off,
so they never touch the world. A booster opens only while the hand has room for its eight cards once the booster has
left it (`IHand.FrontBoosterFits`). While it runs the hand is busy (`IHand.IsOpening`): it takes, gives and uses
nothing, no click is routed, and no key chips show. A save finishes the reveal first
(`SavedContainers.FinishOpenings`), so its cards are saved in the hand and no booster is stored.

**Node and plain split (#597).** The six classes of `Scripts/Features/Packs/Components` that used to hold the rules keep
only node work; the decisions live in plain code in `Packs/Models` (and `PackGenerators` in `Packs/Services`),
tested in `UnitTests/Features/Packs`. `CartonStorage` holds an `ICartonStock` (`CartonStocks.Create`): what the box
holds, fresh or packed, which bodies found no room, and taking an item out through a `give` callback (the store's
`Put`, or building the body on the floor), answered with a `CartonTake` that lists the items to spill. The stock
raises `Changed` and the node's `CartonView` redraws from `CartonViewPlan.Of`, a list of entries (a scene copy or
a card block, each with its pose). `CartonRules` holds the aim, catch and spill rules, and `StoredItemRules` which
bodies a box keeps. `CardContainer` asks `ContainerRules` (what may open, empty, take one), swings its flaps with an
`IContainerLid` (`ContainerLids.Create`), draws and derives seeds through `ContainerSeeds.ForSave` and `ChildOf`,
and rolls booster cards through an `ICardPackGenerator` that `PackGenerators.For` picks (the interface, not
`CardPackGenerator`, so the gate sees no leaky seam from the UI). `BoosterReveal` asks an `IRevealTimeline`
(`RevealTimelines.Create`, with `BoosterRevealPlan`) what each frame does (a `RevealStep`: cards to release,
spreading or sliding, give, start the slide) and applies it to the nodes; `OpeningPart` poses itself through
`OpeningPartPose.At`. `CartonStorageTest`, `CardContainerTest`, `BoosterRevealTest`, `ContainerLidTest` and the shop
pack scene suites pin the wiring.
