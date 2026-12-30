# Nine Mile Creek, pass 1: what the game side needs

Source: `docs/art/rigs/nine-mile-creek-1/` (its README says how it is built and what still reads wrong). Nothing here has run in the
game: there was no Unity, GPU or C# toolchain, and no game test was run.

Facts for every picture (size, ground point, footprint, lamps, sha256) are in that folder's `manifest.json`. Places are in
`plan/nmcMainStreet.plan.json` and `plan/nmcWharf.plan.json`: id, picture, position, facing, season, footprint, and what each row replaces.
The pictures themselves are not committed. `bake.cjs <outDir>` writes them; the importer adds the metas (32 px to the metre, point
filter, no compression, pivot = the ground point).

## Line for `docs/art/rigs/README.md`

> `nine-mile-creek-1/`: Nine Mile Creek pass 1. Shopfronts, roofs, sheds, street and wharf furniture, winter pieces and the plan. Global
> `NineMileCreek1`; built on the plaza kit's builder; dir 4 only.

## Which picture replaces which

| Old | New | Notes |
|---|---|---|
| `Town/msBlock_*.png` and `_night` (15 buildings) | `nmTown_<building>.png`, `_night` | Same ground point, footprint, door places and sign words |
| `MainStreetShops/NmcMainStreet_chandlery.png`, `_night` | `nmTown_chandlery`, `_night` | Ground point still the middle of its 9 x 7 m. The sign sits about 0.9 m higher; the hanging sign board and loft windows are gone, a dormer is new |
| `NmcWharf_shed_*`, `_bait_shed`, `_trap_store` and `_glow` (sheets of 8 facings) | `nmShed_<owner>`, `_night` | **One facing (dir 4) instead of eight.** The record only uses dir 4 |
| `msBandstand_*`, `msFountain_*` | `nm_Bandstand_summer`, `_bare`, `_midwinter`; `nm_Fountain`, `nm_Fountain_dry` | Same place, one shown at a time by season |
| 61 `trapStack` rows | 34 rows of seven pictures | `replaces` lists the old ids each one takes over; three more are under `removed` |
| `prop.nmc_buoys_marie`, `prop.nmc_nets_a`, `prop.nmc_baskets` | taken into the buoy and net corners | Listed under `removed` |
| `Wharf/Decor/<key>`, all 61 | `nm_clean_<key>` | Same model and ground point, drawn without dither, at dir 4. Other harbours that use other facings need those drawn the same way (`cleanDecor(key, dir)`) |

Pictures grow only where this list says so. No street building grows upward past its old ground point or top edge. They are narrower
where a cafe table used to be part of the picture. The sheds that grow: **Leo's** by an outside stair, 1.1 m past the east wall;
**Ross's** by a lean-to, 1.6 m past the east wall; **the trap store** by a lean-to, 1.6 m past the west wall. Yvette's and Dan's have a
clothes line 1.6 m past the west wall. These need their own blocks; the main footprints are unchanged.

## Footprints that block walking

`foot` in the plan is width by depth in metres, centred on the position. Exceptions: a street building's position is the middle of its
**front**, so its box runs north from there. Rows with `blocks: false` are walked over (deck marks, hatches, slush) or hang overhead.

## Seasons and states

| `season` | Shown |
|---|---|
| `always` | all year |
| `bare` | whenever no snow lies (deck marks, outdoor racks) |
| `summer`, `autumn` | May to October; September to November |
| `shoulder` | spring and autumn: neither summer nor snow |
| `winter` | snow lies: banks, heaps, the tree, winter planters, drained fountain |
| `parade` | the dressed evening, on top of `winter`: ropes, braziers, lanterns, bulb strings, garlands, dressed windows |
| `closed hours` | blinds and cards; replaces the night picture's window light with a dim one |

A dressing is laid over its building at the same position (`nmTown_<b>_<season>`), and over the night picture with `_night`. The houses,
the terrace, the post office and the visitor centre have no shop window, so some of their seasons do not exist; the plan names only those that do.

## Lamps

`lamps` in the manifest: position in metres from the ground point, kind, colour and reach. All are incandescent, as the town's rustic era
asks. Shop signs keep two goosenecks each. A lit brazier (`nm_Brazier_fire`) also has `smokeM` and a flicker flag. Bulb strings give
both ends, sag and every bulb (`string`), matching `lit-sign-sidecar.md`'s `stringLights`. The dressed tree lists its bulbs (`bulbsM`) and
its star. The bulb pictures show unlit glass; if the game draws its own strings, use the anchors and leave the pictures out.

## Order of work, so the town is whole after every step

1. **Street buildings and their loose things together.** Swap the 15 blocks and the chandlery, and in the same step place the plan's
   `thing` rows. Swapping only the buildings leaves the pavement empty, because their benches and boards were part of the old pictures.
2. **The sheds,** with the three new side blocks.
3. **The deck:** trap stacks (remove the 61, place the 34), then corners, deck marks and places to sit. Apply the three `moved` rows here.
4. **Square and kerb,** with the bandstand and fountain states.
5. **Winter** rows, tied to snow on the ground.
6. **Parade** rows and the midwinter dressings.

Snow being added to today's roofs must be made again from the new pictures. Roofs now carry chimneys, hatches, a pigeon loft and wash lines,
and it was cut to the old outlines. `nm_snowcap_*` covers loose pieces only.

## Memory, as loaded (uncompressed)

| Part | MB |
|---|---|
| Street buildings, day and night | 23.2 (the pictures they replace: 24.7) |
| Sheds, day and night | 6.3 (the sheets they replace: 88.1) |
| Dressings, one season at a time | 1.1 to 5.0 |
| Every loose piece, the 61 cleaned decor pictures and the snow caps | 3.6 |
| **New on top of today, worst season** | **8.6** |

## Not checked

- Not walked in the game. The plan's clear ways are tested as boxes against the records' own roads, doors, berths, ladders and crane.
- **Where owners and shopkeepers stand.** The records hold no such list that I found. The plan keeps 2.6 m clear before each shed door
  and 1.5 m before each shop door. If the game has its own spots, compare them.
- Sorting. A street building sorts on its front wall line, as the plaza kit advises. The awnings reach 0.8 m in front of it, so somebody
  close to the wall is drawn over the awning's edge.
- `Water Street` in the task text is given at y 241 to 231. That is the line of the shop fronts; the record's street centre is y 230 to 222.
- The task text lists the ten sheds' presets with `fishPlant`. The ten use `iceHouse` (the bait shed); `fishPlant` is the cold store, an
  eleventh building, which is not changed here.

## Settled at the review of this pass

1. The shops' loose things leave the building pictures.
2. The old decor is redrawn flat everywhere, all 61.
3. Leo's stair and the two lean-tos may stand outside the old footprints.
4. The owners' buoys use the colours the game already has for their boats. All eight owners have a scheme, so no colour of this kit's own is
   left on a shed wall.

The deck's worn lanes, truck ruts, joints, decked panels and wet patches are flat marks (`blocks: false`) and are hidden under snow.
