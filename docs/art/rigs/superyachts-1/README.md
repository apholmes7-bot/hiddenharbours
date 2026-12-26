# Superyachts 1

Three yachts, the boats they carry, three helicopters and the landing places ashore. Art only. **No game test has been run on any of this**; every check here is plain Node.

Metres throughout; +x starboard, +y bow, +z up, origin amidships at the keel’s bottom (aircraft: on the ground under the mast). 32 pixels a metre. `node checks/pages.mjs --write` writes this page and the intake.

![The three](review/01-three-yachts.png)

| Yacht | Length x beam | Draws | Height over the sea | Rooms | Beds for | Triangles outside / rooms | About |
|---|---|---|---|---|---|---|---|
| Superyacht, 58 m | 58 x 10.2 | 3 | 17.37 | 46 rooms | 15 | 11286 / 15465 | 2.47 MB |
| Superyacht, 78 m | 78 x 13 | 3.8 | 22.75 | 61 rooms | 19 | 18645 / 30003 | 4.47 MB |
| Great yacht, 104 m | 104 x 15.2 | 4.4 | 29.3 | 89 rooms | 27 | 24110 / 30738 | 5.07 MB |

| Small craft | Length x beam x height | Draws | Seats | Triangles | Carried by |
|---|---|---|---|---|---|
| Twin-hulled fast boat, 7.0 m | 7 x 2.7 x 2.8 | 0.42 | 11 | 2093 | Superyacht, 58 m |
| Covered launch, 8.9 m | 8.8 x 2.76 x 2.99 | 0.5 | 12 | 2755 | Superyacht, 78 m |
| Landing launch, 11 m | 11 x 3.2 x 3.21 | 0.55 | 16 | 4530 | Great yacht, 104 m |
| Saloon launch, 9.6 m | 9.6 x 2.8 x 2.09 | 0.5 | 13 | 5063 | Great yacht, 104 m |
| Sailing dinghy, 4.2 m | 4.2 x 1.6 x 4.67 | 0.18 | 2 | 2365 | Great yacht, 104 m |

| Helicopter | Rotor radius | Length, blades and all | Seats | Triangles | Stands on |
|---|---|---|---|---|---|
| Helicopter, pilot and two, 7.0 m | 3.9 | 8.6 | 3 | 1518 | Superyacht, 58 m |
| Helicopter, pilot and four, 9.5 m | 5 | 11.2 | 5 | 6193 | Superyacht, 78 m |
| Helicopter, two engines, pilot and six, 11 m | 5.6 | 12.6 | 7 | 9058 | Great yacht, 104 m |

## What is in the folder

- `rigs/`: one file for each yacht, boat and aircraft. Each stands alone with one global. They are built from `src/`; edit there, then `node checks/build.mjs`.
- `gameplay/`: the walk of each, written by `checks/hull-walk.mjs`, never by hand.
- `landing/`: the landing places ashore: their own rig, their cut pictures, a list and a check.
- `scenes/`: the stage and the pictures made with it. `proofs/`: pictures at true size. `review/`: the numbered sheets, for a phone: 1 the three at one scale, 2 to 4 each yacht and her floors with the rooms named, 5 the coats, 6 the boats, 7 the garages, 8 the helicopters, 9 the landing places, 10 to 12 moments by day, moments later and the night.
- `checks/`: the tools. `intake-notes.md` in it is the half of the intake that is written by hand.

## Checks

| Tool | What it answers |
|---|---|
| `build.mjs --check` | Are the rigs what `src/` says? |
| `hull-layout-check.mjs` | Does each follow `docs/art/hull-layout-spec.md`? |
| `yacht-checks.mjs` | Can a walking figure reach every room and every point of use; does any floor or stair hang outside the hull; has every light a drawn fitting; is the pad clear; same picture twice? |
| `tender-check.mjs` | Does each boat go through her door, touch nothing on the way and float off? |
| `pad-check.mjs` | Which helicopter may stand on which yacht, and which way round? |
| `night-check.mjs` | How many pools of light does a player’s window need, in all eight headings, from outside and on every deck? |
| `landing/check.mjs` | Are the landing places clear, lit, level and the same twice? |
| `pages.mjs` | Are this page and the intake what the rigs say? |
| `look.mjs` | A picture of any rig, any way round, any deck laid open: for looking, it judges nothing. |

`--break` on `yacht-checks`, `tender-check`, `pad-check`, `night-check` and `landing/check` spoils every check once on purpose; it must then fail.

