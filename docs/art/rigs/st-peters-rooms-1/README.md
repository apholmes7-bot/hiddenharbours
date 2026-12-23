# Rooms for St Peters, pass 1

The insides of the village: eleven homes, the hall, the school, two shops' upper floors and five sheds. The room pictures are bare; furniture,
lamps and what hangs on the walls are pieces (`../home-furniture-1/`), set out in one plan file a building.

![The homes](review/rooms-2-homes.png)
![Before and after](review/gate-2-before-and-after.png)

Today's rooms, one by one: `AUDIT.md`. What the game side needs: `docs/art/rooms-1-intake.md`.

## Run it (Node 18 or newer, no packages)

```
git lfs pull --include="Assets/_Project/Art/Sprites/**"          # only the before-and-after sheets and the checks on today's rooms need it
node docs/art/rigs/st-peters-rooms-1/tools/read-shells.cjs       # data/shells.json: footprints, doors, windows and heights, read from the house rig
node docs/art/rigs/st-peters-rooms-1/bake.cjs [--all]            # sheets/, plan/, manifest.json; --all adds the seven other facings
node docs/art/rigs/st-peters-rooms-1/checks/check.cjs            # every check, about 20 seconds
node docs/art/rigs/st-peters-rooms-1/checks/broken.cjs           # breaks a good room 16 ways and sees that each is noticed
node docs/art/rigs/st-peters-rooms-1/review/sheets.cjs           # review/*.png (also gate.cjs, audit.cjs)
node docs/art/rigs/st-peters-rooms-1/tools/tables.cjs            # the tables in the documents
```

## How a room is drawn

`roomPlanRig.js` draws the plan it is given: walls, floors, partitions, doorways, stairs, landings. It reads its palettes from the room rig
(`interiorIsoRig.js`) and keeps that rig's camera, scale and storey heights. **The room rig itself is loaded unmodified and not copied**; it can draw
one plan only, which is why this stands beside it. Unlike it: partitions go anywhere, the roof's underside is not drawn over an upstairs, no
fire or light is painted, no furniture is painted in.

Partitions are cut at 0.9 m with a pale cap, so the room behind is seen over them. Buildings are authored in `plans/*.cjs`.

## Whose is it

<!-- homes -->
| building | who | only here |
|---|---|---|
| the teacher’s cape | Eileen Doiron, who teaches | the globe she brings home; exercise books on every flat thing; a wall of books on the landing |
| the nurse’s ell | the district nurse: surgery in front, home behind | the couch, the scales and the eye chart; a sick room with two made beds; a glass-fronted cabinet of bottles |
| the island hall | everybody | trestles and stacked chairs; the organ and the lectern; a counter with the urn on it |
| the school | Eileen Doiron and four pupils | the blackboard between two windows; double desks in two rows; globe, map and rolled maps |
| the white gable | Paul and Monique Landry, Lucie and Sam, and the dog | a dog’s bed by the door; toys out of their box; the children’s drawings on the kitchen wall |
| the red saltbox | Rose, who keeps the post office and grows flowers | three shelves of flowers under the back window; a wall of preserves; the organ she plays for the hall |
| the cream saltbox | Angus and Theresa Gillis, of the drying flakes | a couch in the kitchen for the nap after dinner; boxes of salt fish and a barrel in the pantry; the standing clock and the barometer |
| the harbour gable | Dougie MacNeil and René Chiasson, cannery hands | a card table with a hand laid out; the dart board between the windows; René’s fiddle on its nail |
| the sage cottage | Junior, who fishes traps | his own painted buoys on the wall; a trap half built on the floor; a bunk like the one aboard |
| Basil’s gambrel | Basil Samson, net man and boat builder | a skiff on the stocks indoors; the net frame by the window; a full tool board over a bench |
| the white farmhouse | Raymond and Gisèle Poirier, Danielle and Marc | a kitchen table for eight; bins of their own potatoes and cabbages; a hall with a runner and a clock at the end |
| aunt Ginny’s cottage | Aunt Ginny, and the player upstairs | a pair of oars nobody uses; the clock and the barometer side by side; plants on the kitchen floor |
| over the general store | Marguerite LeBlanc and Fernand Comeau | the stock for the shelves below; the account books on the desk; the best view of the green |
| over the post office | Rose, at her work | parcels waiting for the packet; a table for one |
<!-- /homes -->

## The five open points of `ROOMS-NEXT.md`, settled

1. **The head of each stair.** The flight keeps Ginny's length, moves to an outside wall and comes up into a corridor along the north wall. In the
   cape the low 0.6 m of that corridor holds books, and one walks where there is headroom.
2. **The surgery's ceiling.** The wing's walls are cut at 0.9 m, or they would stand across the parlour behind them. The height no longer shows.
3. **Windows.** Every window is read from the house rig. Nothing tall stands on one; stairs do pass in front of some side and back windows.
4. **A door of her own for the nurse.** Not needed: she goes through the surgery and along one clear metre. It is still worth asking for.
5. **The cape's cell.** Rooms are drawn as the house stands, door south, so there is nothing to turn.

The cape's stair was drawn in the middle there; the director's rule moved it to the west wall.

## What still reads wrong

- **Tall pieces against a side wall are blank boxes**: a wardrobe or dresser seen from its end. The side walls are seen edge on, so nothing hangs there.
- **A sofa or bed with its back to the camera** shows only its back (Dougie and René's sofa, Ginny's settee and beds, which had to stay).
- **Every kitchen has the same sink, stove and cupboard**, because the appliance kit has one of each. Floors, curtains and tables tell them apart.
- **Stoves do not stand under the chimneys** seen outside, except in the hall.
- **Behind a 0.9 m partition about a metre of floor is hidden.** Stove fronts and low chairs there lose their feet.
- The nurse's cabinet hides part of her parlour. The post office's book press is seen from its end.
- The runner on a stair seen head on reads as stripes before it reads as steps.
- The sheds are small and plain; the ice house most of all.
