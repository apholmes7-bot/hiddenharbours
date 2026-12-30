# Land animals 1: what the game side needs

For whoever takes `docs/art/rigs/land-animals-1/` into the game. The art session had no Unity and no C#: the notes on code come from
reading main at `e8646a78`, and no game test was run.

**Each animal stands alone.** Take the fox and the hare first; they are the ones the first week on St Peters needs.

## Since the second pass

- **Every sheet has new pixels; nothing else about them changed.** Ids, states, cells, pivots, row and column order, frame times, habits, places and vectors are as they were.
- **Two new sheets:** `props/foxDen_spring.png` and `props/foxDen_autumn.png`, same cut and pivot as `foxDen` (summer) and `foxDen_snow`. Swap them with the season. One sheet
  for the whole year still works.
- **Keep tall grass away from the lookouts.** Middle and tall meadow grass (`plants-land-6`) standing within about a metre south of an animal covers a hare, raccoon or beaver
  completely. The standing places and lookouts need short or no grass there, or no photograph can be taken.
- **One check fails since other work landed, not through this pass:** a street brazier (`prop.nmc1_street_brazier_2`) now stands on the raccoon's way `eb-s1` in the town. The
  places were not to be touched here, so `checks/run.js` ends with that one failure. Move the brazier or the point `s1` in `places/points.json`.

## Decided by the director, 2026-12-23

1. **A beaver dam may raise the river pool later,** as its own piece of work. Not in this kit; nothing here waits for it.
2. **The coyote comes every third night, and now and then in between,** as `habits/coyote.json` has it.
3. **A photo request shall be able to ask for a moment by name.** See "The camera", point 4: that is game-side work.
4. **One fox is silver,** the one at Nine Mile Creek. It is drawn and placed.

## Sheets

Rows are headings, clockwise from north; columns are in the contract beside each sheet. 32 px to the metre, point filter, no mip maps.
No sheet carries a ground shadow: the game casts it.

| Sheet | Cell, pivot from top left | Columns | Size |
|---|---|---|---|
| `RedFox` | 64, (32,46) | 54 | 3456 x 512 |
| `RedFox_silver`: a **second sheet**, same frames, for the one fox at Nine Mile Creek | 64, (32,46) | 54 | 3456 x 512 |
| `SnowshoeHare` | 48, (24,35) | 43 | 2064 x 384 |
| `SnowshoeHare_winter`: a **second sheet**, same frames, for Hard Winter | 48, (24,35) | 43 | 2064 x 384 |
| `Raccoon` | 64, (32,46) | 54 | 3456 x 512 |
| `Beaver` | 64, (32,46) | 42 | 2688 x 512 |
| `Beaver_water`: a **second sheet** for the swimming states, with half-clear pixels | 64, (32,46) | 29 | 1856 x 512 |
| `Coyote` | 64, (32,46) | 51 | 3264 x 512 |

- The white coat is a sheet, **not a tint** (`Coats` on the seal's asset will not do). `schedule` says which with `coat`.
- The silver fox is the same species id as the red one. `schedule` answers `coat: "silver"` for its place.
- `drag` moves tail first: its position goes against its heading (`backward` in the contract).
- `pounce` and `climb` carry `travel`: how far the pivot moves, and between which frames. `schedule` already does it.
- On a bin the pivot is the surface under the raccoon's feet. `perch` in the place file gives point and height; add the height (times
  cos 40) when a state has `perch: true`.

## Ids, all proposals

`wildlife.red_fox`, `wildlife.snowshoe_hare`, `wildlife.raccoon`, `wildlife.beaver`, `wildlife.coyote`, and the `den.*` ids in `places/`.
Only `wildlife.grey_seal` exists today.

## The camera

**What works with today's five poses.** Every state names the one that fits (`camera` in the contract): at ease is Resting, watching is
Alert, running or climbing is Sliding, swimming is Swimming, going under is Diving. With only that, the animals can be photographed.

**What needs a change:**

1. The camera scores only animals on its list. Add the five to `Subjects` in `PhotoCamera.asset`, with one and several
   ("snowshoe hare", "snowshoe hares").
2. The words fit a seal: "sliding in" is wrong for a running fox.
3. **Poses are saved in photographs as numbers.** New ones may only be **added at the end** (5 and up). Then also:
   - `WildlifeSighting.OnLand` is `Pose <= Sliding`, so a new pose on land would count as in the water. `Visible` hides only Diving.
   - `PhotoCameraDef.PoseCount`, `PoseQuality` and `PoseWords` are five long and validated.
   - `SaveMigration` turns any number above Diving into Diving: an old limit there would spoil new photographs.
4. **The moments.** `PhotoRequestDef` asks for a kind and a count. It cannot ask for a place, an hour or an act. "The pounce" needs the
   name of the moment (`schedule` returns it) carried from the sighting into the photograph's row and matched by the request. It is
   one new field on each. This is decided; the form is yours. We suggest a string id such as `moment.fox_pounce`, not a pose.

## The habits

`habits.js` is plain and has no packages; copy it function by function. The hash is `SealHash` bit for bit, with eleven new salts, 0x71
to 0x7B. Test the copy against `habits/vectors/`: hashes, states, frames, headings and phases exact, places within 1 mm.

- **One producer per region** with a fixed pool (`WildlifePresences` allows 16 producers). Most drawn at once: St Peters 2 foxes and
  6 hares; Nine Mile Creek 1 fox, 4 raccoons, 2 beavers, 1 coyote.
- **Not given to animals today, and needed:** `onPath` (is the player on a path, and going along it), rain, snow, visibility, vehicles.
  Without `onPath` a passer-by at 3 m/s counts as a threat.
- `closingSpeed` is the **player's own** speed toward the animal, never the animal's. Standing still must give 0.
- The order each step: `schedule`, then `react`; while the phase is calm draw the schedule; while it is walk or flee move the animal
  along the way `coverFor` returns and set `arrived` at its end; while hidden draw nothing; on return join the schedule, out of sight.
- `schedule` answering `present: false` away from home means a storm or the tide: walk it to cover first (README).
- Frightened in the water, the beaver plays `slap` and is gone where it is.
- Nothing is saved.

## Places

Checked against the scenes and heights: every leg is clear, and every moment has three standing places on different sides and one close
one. These lean on things that do not stand yet:

| Where | What to set |
|---|---|
| Barren, St Peters | `foxDen` at (34,69.7) and a second at (75.5,69.5), mouths south; one `WildRose` at (23.2,51.2) |
| Fields, Nine Mile Creek | `foxDen` at (-240,66.5) and (-226,25), mouths south; one `WildRose` at (-257,59) |
| Main street | a root plate at (-179,259) as the raccoon's door; the pairs at (-189.9,238.6) and (-218,233.6) swapped for `binPairOpen` while it is up there |
| Fuel stop | the round bin at (-120.4,149.4) swapped for `binOpen` |
| Clam flats | one weed-covered rock at (90,-151.5) |
| River | `beaverLodge` at (-318.6,216.2), its foot in the pool; `stumpLarge` and two `stumpSmall` near (-311,216); `cutBranch` near (-309,217) |

- **From `treeIsoRig7.js`, which the game does not draw yet (it draws rig 6):** only `RootPlate`. Until then use any low cover there.
- The bins of the plaza do not stand yet and are not used. The bin at (-151.7,132.6) is shut in by walls. The shore lane's bins have a
  roof: the raccoon only noses round their foot.
- **The river is shallow.** The pool is 0.74 m at its deepest and the river about 0.35 m elsewhere. The beaver slips under rather than
  dives. We changed neither ground nor water.

## Props

`sheets/props/`, each with a `_snow` twin (the den also `_spring` and `_autumn`) and its pivot in `props.json`. The open bins are the shipped sprites repainted only where the
lid was, read at `e8646a78`: `Town/msProp_913a53.png` and `FuelStop/SetPiece_bin.png` (rig dir 4). The canvas is wider on the west side
for the lid, so use the new pivots. Their shut twins take snow from a mask; the open ones have it painted.

## Sound

None made. The howl (3 s, one loop of `howl`), the tail slap (frame 3 of `slap`) and the bin lid ask for one.

## Not checked

The game's own light and shadows on the sheets, sorting behind plants and bins, how the drawing reads while it moves in the game, and
the cost of drawing. The tint and shadows in `proofs/` are stand-ins.
