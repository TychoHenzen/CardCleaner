# Workshop

Read this when you change the workshop, its layout, seams or cabinet. Moved out of CLAUDE.md, which keeps only the rules
most tasks need. Notes about this area belong here.

The workshop (`Scenes/Components/Workshop.tscn`, instanced in `ShopScene.tscn`) is one 40 x 40 m warehouse: the cabinet room in the centre, a 3.2 m hallway or hall leaving each of its sides, ordering rooms (order office, delivery bay) to the west and build rooms to the east. The backoffice seam (a `PortalDoorway`, `Scenes/Portal/PortalDoorway.tscn`) only shows while the player stands in the backoffice holding a special card (press 4 in the shop to spawn one) and leads to `WorkshopEntry`. Once the player has walked through it on a save, it shows in the backoffice with any hand (`WallSeam.PassedThrough`, saved with the slot under `wall_seam:<path>`), so a card left in the workshop cannot lock them out; coming back through `ReturnSeam` alone does not count. The seam still opens within 3.5 m and falls back to a glow past 4.5 m; the always-open `ReturnSeam` on the cabinet room's south wall leads back to `World/Markers/ShopReturn`. `ReturnSeam` is a node of `ShopScene.tscn` (a `PortalDoorway` instance under `World/Workshop`), not of `Workshop.tscn`, because the shop decides where the door leads.

The workshop is the arcade, and it lies underground: `World/Workshop` in `ShopScene.tscn` sits at y -10, so its floor is
at y -10 and the top of its ceiling at -5.8, below the grass `Neighbourhood/Ground` that covers its whole footprint (x
40..80, z -24..16) and the solid slab `Neighbourhood/GroundBody` that carries the player over it (bottom at y -1.05,
4.75 m above the ceiling, so keep that gap). Nothing of it shows from the street. Keep it above `WorldLimits.FallLimitY`
(-50): below that the player is reset and an item is brought back to the delivery point
(`ShopArcadeBelowGroundSceneTest`). Every position inside it is the workshop's own, so `WorkshopEntry`, the delivery
marker and the seams follow when the node moves.

An open doorway is a bare opening on the wall's face, 2 m wide and 2.7 m tall from the floor, with a thin glowing edge
on its sides and top and no archway; the seam's glowing crack shows only while it is shut. The opening shows the far
side live: its `DoorwayView` (`Scripts/Features/Portal/Components`) renders the world into a screen-sized HDR
`SubViewport` from a camera that stands where the current camera will stand after crossing (`PortalTransform.Map`,
the teleport's own mapping), with its near plane at the far opening (`PortalView.NearPlane`) so a wall behind the far
marker is cut away. The surface (`Shaders/portal_view.gdshader`, on visual layer 20, which no doorway camera renders)
reads that picture at each pixel's screen position. The picture is rendered with a linear tonemapper and no glow, so
the screen's own tonemapper and glow apply to it once, and the player's flashlight is copied onto the doorway camera,
so crossing changes nothing on screen. It renders only while the door is visible, the camera stands in front of it and
the opening is in the camera's frustum. The shop's `Seam` sits 0.2 m behind its `SeamLocation` marker, on the main
face of the backoffice wall's art (`ShopPortalViewSceneTest` pins that), which is also where the eye crosses. The art's
lips stand 4 cm proud of that face along the bottom and top, and the surface quad stands 0.1 mm in front of it: the
wider that gap, the more of the art shows beside the clipped surface, in a turned view in the last 5 cm. At 0.1 mm
it is a hairline about a pixel wide.

The player crosses when their eye (the camera's position, not the body's centre) reaches the doorway's plane inside the
opening (`PortalTransform.HasCrossed`), and only when it came from the room side. In that plane the wall around the
opening is seen edge-on, so none of it is on screen at the crossing, whatever the player's offset, turn or screen shape
(`ShopPortalViewSceneTest` walks in 0.8 m off-centre, turned 30 degrees and on a 32:9 screen). That needs the
capsule (radius 0.5) to get that far, so each opening is a real gap in the wall's collision. Eye and body share an axis,
so the eye can reach the opening's edge only where the capsule fits: 0.5 m from the middle.
- The shop's back wall (`World/Walls/BackWall`) has a gap from x 11 to 13 and a `SeamLintel` shape over it. The
  `SeamPlug` shape (`WallSeam.Plug`) fills the gap, so the wall stays solid unless the player holds a special card and
  the seam has opened (`Disabled` only while its phase is `Open`).
- The workshop's way back has a permanent gap: `WorkshopHallLayout` clears the wall cells from x -4.8 to -2.8 in the
  cabinet room's south wall and fills them with `LintelItem` cells (`Data/Workshop/WorkshopMeshLibrary.tres`, item 2),
  which span from 2.7 m up to the ceiling. The floor slab runs on under the gap into the storeroom.
- The doorway's `Recess` mesh is a 0.2 m deep box just inside the opening with its faces turned inwards and the same
  picture on it. Where the camera's near plane (0.05 m) has passed through the surface just before the eye reaches the
  plane, it still fills the opening, so the picture does not flicker to the wall behind it. In the shop the art's
  main face is the plane itself, so the art is clipped with the surface and nothing of it stands in front of the box.

The walls are a 0.2 m `GridMap` (`WorkshopGrid`) baked from the spec in `Scripts/Features/Workshop/Models/WorkshopHallLayout.cs`. To change the layout, edit the spec, then press "Bake Layout" on the `WorkshopGrid` node in the inspector and save the scene; `WorkshopGridSceneContractTest` fails while the baked cells differ from the spec. Section markers under `WorkshopGrid/Sections` carry each room's sign (a hanging two-sided `SignBoard` that faces along the doorway the player enters through from the cabinet room) and light.

The cabinet, holders, button and wires are `Scenes/Workshop/CabinetAssembly.tscn`, shared by the workshop's cabinet and the orderable `ArcadeCabinet`. The map screens stay on the workshop cabinet only, because they are wired to its `DeckbuilderController`.
