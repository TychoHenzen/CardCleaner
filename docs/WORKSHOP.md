# Workshop

Read this when you change the workshop, its layout, seams or cabinet. Moved out of CLAUDE.md, which keeps only the rules
most tasks need. Notes about this area belong here.

The workshop (`Scenes/Components/Workshop.tscn`, instanced in `ShopScene.tscn`) is one 40 x 40 m warehouse: the cabinet room in the centre, a 3.2 m hallway or hall leaving each of its sides, ordering rooms (order office, delivery bay) to the west and build rooms to the east. The backoffice seam (a `PortalDoorway`, `Scenes/Portal/PortalDoorway.tscn`) only shows while the player stands in the backoffice holding a special card (press 4 in the shop to spawn one) and leads to `WorkshopEntry`; the always-open `ReturnSeam` on the cabinet room's south wall leads back to `World/Markers/ShopReturn`. `ReturnSeam` is a node of `ShopScene.tscn` (a `PortalDoorway` instance under `World/Workshop`), not of `Workshop.tscn`, because the shop decides where the door leads.

The workshop is the arcade, and it lies underground: `World/Workshop` in `ShopScene.tscn` sits at y -10, so its floor is
at y -10 and the top of its ceiling at -5.8, below the grass `Neighbourhood/Ground` that covers its whole footprint
(x 40..80, z -24..16). Nothing of it shows from the street. Keep it above `WorldLimits.FallLimitY` (-50): below that the
player is reset and an item is brought back to the delivery point (`ShopArcadeBelowGroundSceneTest`). Every position
inside it is the workshop's own, so `WorkshopEntry`, the delivery marker and the seams follow when the node moves.

The walls are a 0.2 m `GridMap` (`WorkshopGrid`) baked from the spec in `Scripts/Features/Workshop/Models/WorkshopHallLayout.cs`. To change the layout, edit the spec, then press "Bake Layout" on the `WorkshopGrid` node in the inspector and save the scene; `WorkshopGridSceneContractTest` fails while the baked cells differ from the spec. Section markers under `WorkshopGrid/Sections` carry each room's sign (a hanging two-sided `SignBoard` that faces along the doorway the player enters through from the cabinet room) and light.

The cabinet, holders, button and wires are `Scenes/Workshop/CabinetAssembly.tscn`, shared by the workshop's cabinet and the orderable `ArcadeCabinet`. The map screens stay on the workshop cabinet only, because they are wired to its `DeckbuilderController`.
