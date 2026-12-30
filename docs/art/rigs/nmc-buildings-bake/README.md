# Nine Mile Creek building bakes: the fish plant and the community hall

This bake supplies the exterior and walk-in sprites for the two existing prefabs.
See [plant and hall placement](../../nmc-plant-and-hall.md) for dressing and verification.

## Files

| File | What it is |
|---|---|
| `../nmc-fish-plant-kit/nmcFishPlant.js` | The fish plant model (#1203), with staff door openings aligned in the bake. |
| `../nmc-community-hall-kit/nmcCommunityHall.js` | The parish hall model with the parish lot name. It draws through the plant kit's rasteriser and light, using the set pieces kit's ramps. |
| `bake.cjs` | Writes the sprites below, their `.meta` files and one sidecar per building. A re-bake keeps the GUIDs and sprite ids. |
| `contact-sheet.cjs` | The review sheet: 1x and 2x, roof on and roof hidden, beside the wharf cold store. It also draws massing proposals for the two wholesalers. These are review props only, not kit pieces. |

Run from the repository root (Node 18+, built-ins only; the sheet also needs Chrome):

```
node docs/art/rigs/nmc-buildings-bake/bake.cjs
node docs/art/rigs/nmc-buildings-bake/contact-sheet.cjs <outDir> <path to the real NmcWharf_cold_store.png>
```

Output, in `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/`:

| Sprite | Size (px) | Pivot (px from top-left) | Goes on |
|---|---|---|---|
| `NmcFishPlant_exterior` | 1653 x 788 | 785, 471 | the fish plant's `Shell` |
| `NmcFishPlant_cutaway` | 1549 x 619 | 773, 319 | the fish plant's `Interior` |
| `NmcFishPlant_exterior_signglow` | 1653 x 788 | 785, 471 | over the fish plant's `Shell`, at night: the lit sign's glow (face and letters only, flat colour; data in the sidecar's `sprites.exterior.signs`) |
| `NmcCommunityHall_exterior` | 463 x 581 | 250, 386 | the hall's `Shell` |
| `NmcCommunityHall_cutaway` | 447 x 423 | 250, 228 | the hall's `Interior` |

Import settings: PPU 32, point filter, no compression, no mipmaps. Each sprite's pivot is the building's centre on the
ground, which is the prefab root, so it sits at local (0, 0). Both buildings are baked under the sky every Nine Mile
Creek sheet uses (14:00, cloud 0.1, wind 0.3), at camera dir 4.

## Mapping onto PR 1276's shells

Both prefabs are `Assets/_Project/Prefabs/Buildings/NineMileCreek/<Name>.prefab`. Each root carries a
`BuildingInterior` whose `_shell` is the `Shell` child's SpriteRenderer and whose room is the `Interior` child's.
`BuildingInterior` hides the shell while the player is inside (ADR 0036) and shows the room in its place.

Both children use white tint, unit scale and the ground centre as the pivot.
The exterior sorts at the south wall foot (plant -9.000, hall -5.785).
The room uses `InteriorCatalog.RoomSortingOrder`. The dressing passes clear the markers
and fit separate equipment sprites. Keep the working colliders and fixtures.

| | Fish plant | Community hall |
|---|---|---|
| Centre (world) | (-265, -40) | (-153, 62.5) |
| Footprint | 48 m east-west x 28 m north-south | 12 m east-west x 18 m north-south (the shell's facing 2) |
| Door | South wall, world (-245, -49). The half-glazed door under the red porch roof, with the name board on the eave above it. | West wall, 0.5 m north of centre, world (-159, 62.82). Under the gabled entry hood, with the stoop, two steps and the door lamp. Square on to the lot's west gate. |
| Landing / back side | East gable: intake I1 and I2 roller doors and the outbound door under the canopy; the ice plant penthouse and chute over the east end | The gym in the north-east, with its doorway at 5 m north in the back wall. The kitchen and washroom open off the hall. |

## The fish plant at kit 1.1.0

The plant now bakes despeckled (the kit's own render). Its boards carry gooseneck lamps, published as light anchors
for the game to light; no lamp light is painted into the art. It has no night picture of its own: the warm window glass
at night comes from the shared warm-glass pass. The full import list, including the lamp anchors and the interior
pieces, is `docs/art/nmc-fish-plant-import-list.md`.

## Known limits

- At this camera, east and west walls are seen edge on. The plant's intake doors and the hall's front door read only
  from what sticks out of the wall.
- The roof-hidden sprites are floor plans, not furnished rooms. The plant's south doors are still drawn shut in its cut.
- The cut walls sit on the room's sorting order, so a partition never draws over the player.
