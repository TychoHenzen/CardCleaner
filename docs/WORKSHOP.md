# Workshop

Read this when you change the workshop, its layout, seams or cabinet. Moved out of CLAUDE.md, which keeps only the rules
most tasks need. Notes about this area belong here.

The workshop (`Scenes/Components/Workshop.tscn`, instanced in `ShopScene.tscn`) is one 40 x 40 m warehouse: the cabinet room in the centre, a 3.2 m hallway or hall leaving each of its sides, ordering rooms (order office, delivery bay) to the west and build rooms to the east. The backoffice seam (a `PortalDoorway`, `Scenes/Portal/PortalDoorway.tscn`) only shows while the player stands in the backoffice holding a special card (press 4 in the shop to spawn one) and leads to `WorkshopEntry`; the always-open `ReturnSeam` on the cabinet room's south wall leads back to `World/Markers/ShopReturn`. `ReturnSeam` is a node of `ShopScene.tscn` (a `PortalDoorway` instance under `World/Workshop`), not of `Workshop.tscn`, because the shop decides where the door leads.

An open doorway is a bare opening on the wall's face, 2 m wide and 2.7 m tall from the floor, with a thin glowing edge
on its sides and top and no archway; the seam's glowing crack shows only while it is shut. The opening shows the far
side live: its `DoorwayView` (`Scripts/Features/Portal/Components`) renders the world into a screen-sized HDR
`SubViewport` from a camera that stands where the current camera will stand after crossing (`PortalTransform.Map`,
the teleport's own mapping), with its near plane at the far opening (`PortalView.NearPlane`) so a wall behind the far
marker is cut away. The surface (`Shaders/portal_view.gdshader`, on visual layer 20, which no doorway camera renders)
reads that picture at each pixel's screen position. The picture is rendered with a linear tonemapper and no glow, so
the screen's own tonemapper and glow apply to it once, and the player's flashlight is copied onto the doorway camera,
so crossing changes nothing on screen. The player crosses within 0.6 m of the wall, where the opening fills a 75
degree 16:9 view. It renders only while the door is visible, the camera stands in front of it and the opening is in
the camera's frustum. The shop's `Seam` sits 0.1 m behind its `SeamLocation` marker, on the backoffice wall's face.

The walls are a 0.2 m `GridMap` (`WorkshopGrid`) baked from the spec in `Scripts/Features/Workshop/Models/WorkshopHallLayout.cs`. To change the layout, edit the spec, then press "Bake Layout" on the `WorkshopGrid` node in the inspector and save the scene; `WorkshopGridSceneContractTest` fails while the baked cells differ from the spec. Section markers under `WorkshopGrid/Sections` carry each room's sign (a hanging two-sided `SignBoard` that faces along the doorway the player enters through from the cabinet room) and light.

The cabinet, holders, button and wires are `Scenes/Workshop/CabinetAssembly.tscn`, shared by the workshop's cabinet and the orderable `ArcadeCabinet`. The map screens stay on the workshop cabinet only, because they are wired to its `DeckbuilderController`.
