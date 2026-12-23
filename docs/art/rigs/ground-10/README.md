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
