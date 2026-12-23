# Ground pass 10: the ground says where you are and what time of year it is

Grass, lawn, marsh and the tidal flats drawn again, three new kinds of ground, a year for all of them, and paving for the
village. Built on the pass 9 kit (`../terrain/pass9`), which it loads and never edits. Everything here is source, drawn and
checked in Node. **The game has not been run**: nothing in this folder is wired in. `../../ground-10-intake.md` says how it
would be.

## The audit: today's ground at 1x

Every type of pass 9, and the lawn, laid as a field at 32 px to the metre and looked at before anything was drawn.

| Type | What it does at 1x |
|---|---|
| Grass | One green. The three steps average within 1.5 of each other (straight RGB distance), so sparse, plain and full are the same field. A red scar comes round every 8 m in the lowest step and its ghost in the middle one. 14 to 24 % of its texels match no neighbour: the field crawls. White, yellow and red dots on top. |
| Lawn | Older than the kit and drawn another way: 305 to 2,888 colours, about 80 % single texels, no light maps. The crisp lawn averages 4.8 from the middle grass, so a kept yard reads as a darker smudge, not as a yard. |
| Marsh | Combed in level rows. Pale salt pans sit in the same places every 8 m. |
| Ripple, Foreshore | Ruled lines right across the beach, one under the other, each the same as its neighbour 8 m on. |
| Dirt, Path, Sand, Silt | Quiet and right. Dirt repeats a few ringed pebbles. Left alone, as asked. |
| Mud | Good ground, but every teal pool is painted in, and the same ones come round every 8 m. |
| Sedge | Two teal ponds per tile. Over a whole bog they read as a pattern of ponds. |
| Marram, Eelgrass | Tufts with room between them. Fine at 1x. |
| Shingle | The best of the set. |
| Shelf, Ledge, Talus | Crazy paving: flat plates with ruled hatching. Two plates in each are bright enough to find again every 8 m. |
| Rockweed, Irish moss, mussel, oyster | One big cut-out a tile, so a long bed shows the same coastline over and over. |

Mud, Sedge, the rocks and the beds are outside this pass. They are written down because they are the next things a player will
see repeating once the grass has stopped.

## What is here

| File | What it does |
|---|---|
| `groundRig10.js` | The rig, `GroundRig10`: eight kinds of ground in three steps, and four seasons of colour. |
| `bakeGround10.js` | `node bakeGround10.js <outDir>`: every tile's four maps, `TerrainRelight.json` and `GroundSeasons.json`. The maps are not committed; this makes them again in seconds. |
| `checkGround10.js` | The checks on the tiles. Each runs on ours, on today's tiles where they ought to fail, and on a spoilt copy. |
| `villagePaths10.js` | `VillagePaths10`: beach cobble and flagstone, laid through road kit v4. |
| `checkPaths10.js` | The checks on the paving, and the same two measures on the road kit's five. |
| `sheets10.js` | `node sheets10.js [outDir] [--only grass,village]`: the review sheets. |
| `bake/` | The two JSON files, as the driver writes them. |
| `review/` | The sheets, 32 px to the metre. Start with `village-summer-autumn.png` and `paths-village.png`. |
| `lib/` | Loading the pass 9 kit, reading and writing PNG, laying a review scene. |

Everything loads pass 9 from `../terrain/pass9`, and paths load `../road-path-kit-v4`. Neither is edited.

## The ground

| Kind | Sparse | Middle | Full |
|---|---|---|---|
| Grass, three tiles a step | thin turf, soil showing evenly | sward, calm and full | rank meadow, laid over in a few patches |
| Lawn | neglected, moss coming in | kept, a little clover | crisp, fine and even |
| Woodsfloor | a few needles in thin grass | needle and leaf litter | deep litter, moss, twigs, cones |
| Heath | lichen and grit | a low brown-green mat | dark peat, wet moss |
| Tilled | clods and stubble | raked red soil | fresh dark turned earth |
| Marsh | pioneer clumps on creek mud | cordgrass with gaps | closed sod, thatch and wrack |
| Ripple | nearly planed off | short crests, calm sand between | crowded, fine gravel in the hollows |
| Foreshore | planed and quiet | low broken crests | long low crests, a little gravel |

**How a tile is built.** Marks, not pixels: a clump, a stroke, a flat lobed patch, each one flat tone. A texel belongs to whichever
mark lies furthest forward, so the order of painting never shows. Broad drifts of tone are taken out, because a drift is what the
eye finds again 8 m on. Heights are rounded off before they are written, so a low sun shades a clump and not each blade.

**Three tiles that fit any way round.** The three grass tiles are one tile at their edges and differ inside: the outer 4 texels are
the same in all three, and the first difference in any of them is further in than that.

**The year.** Colour changes, the picture does not. Spring is fresh and a little yellow with last year's straw in it. Summer is the
bake. In autumn the meadow goes tan and keeps some green in its darker clumps, the lawn stays a tired green, the marsh turns gold,
the heath wine-red in places, and yellow leaves lie in the woods. Winter is flat dull straw, the lawn paler and smoother than the field. The clover heads in the kept lawn fade into the grass in spring and winter by colour alone. No season needed a
picture of its own.

## The paving, judged

Measured with no light on it, on `review/paths-kinds.png`. Brightness is out of 255; summer's middle grass is 86. The two limits
are 25 from the grass, which is this pass's own reading of "near", and the brief's 7 % for speckle.

| Kind | Brightness | Lone texels | For the village? |
|---|---|---|---|
| Beach cobble (new) | 106 | 6.8 % | **Ready.** The street, wharf approaches. |
| Flagstone (new) | 107 | 4.4 % | **Ready.** Front walks, doorsteps, gates. |
| Stepping stones | 113 | 9.7 % | **Nearly.** The right idea for a yard. Some stones are almost white and some almost black, and the lichen on them is single dots. |
| Setts | 91 | 4.4 % | **Well drawn, wrong place.** Cut blue-grey stone in straight courses is a town. Keep it for the bigger harbour. |
| Gravel | 134 | 19.3 % | **Not yet.** The colour suits, but it is made of single dots and crawls. |
| Slab | 145 | 3.9 % | **No.** Pale poured concrete with dark cracks: far too bright beside the grass, and too modern. |
| Shell | 163 | 17.2 % | **Not yet.** The right material for a fishing village, drawn nearly white and as dots. Worth redrawing first. |

**How a path arrives** (`review/paths-arrive.png`). At a doorstep the walk widens to an apron. At a gate a row of long stones lies
across it. Where cobble meets earth it comes apart in patches over about three metres. Where people cut the corner the grass is
worn to earth, and that way stays earth. A stone is laid whole or left out, so no edge cuts one.

## What still reads wrong

- Grass at night: the three steps are nearly one colour. Today's are too. `GroundSeasons.json` carries an optional set of night rows that
  holds them further apart; the game does not have to use it.
- Winter without snow: the lawn is told from the field by a paler, smoother tone alone. It is pale enough to look a little like bare
  ground from far off.
- Heath, tilled, woods, marsh and flats have one tile a step. In a field wider than about 16 m a careful eye finds the ripple and
  marsh patterns again. Much weaker than today, not gone.
- The middle and full marsh are close to each other, most of all in autumn.
- The crowded step of the flats, under a low sun, is a little like combed hair.
- Cobble over a whole wide street is busy. It wants the worn earth beside it.

## Checks

    node checkGround10.js       43 of 43 hold
    node checkPaths10.js         8 of 8 hold

They read bytes. They do not say that it looks right, and they do not run the game.
