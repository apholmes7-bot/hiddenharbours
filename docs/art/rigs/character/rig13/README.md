# Character rig 13

Rig 13 extends rig 12 (12.4). It is the same skeleton, the same camera, the same twenty saved build fields and the same clips, with new hair, faces,
bodies, clothes and footwear, a new walk, and new things for people to do. This folder stands beside rig 12 and rig 10.3. The game has worn it since 2026-12-23
(pull request 1938), and **has to bake everyone again after any change to the rig script** (`character-rig-13-intake.md`, section 0).

> Status: finished, and revised on 2026-12-23 and 24: rounder hats, a softer kerchief, fewer hands on hips, a change of clothes for two people, two warmer skins, and winter sleeves that close at the elbow.
> The revision is not in the game until everyone is baked again.
> Every item of the brief has art and a check. What still reads wrong is said plainly below. This kit was drawn and measured with its own tools only.

| Look at | For |
|---|---|
| `renders/gate/` | three people, rig 12 above rig 13, at 1x and 4x, and `walk.4x.gif` side by side |
| `renders/look/` | the ten bodies, the hair, the hats, the backs, the faces on nine skins, the steppers, the footwear |
| `renders/people/` | the whole cast by place, and the four pupils in school, winter and rain clothes |
| `renders/clips/` | every new clip as a strip (1x and 3x), and moving pictures on marked ground |
| `CLIPS.md` | every clip rig 12 has not: frames, time, loop, what the hands hold and where, contact frames, bodies, speed |
| `../../../character-rig-13-intake.md` | what the game side has to do to take it in |

## What was wrong with rig 12 (a short audit)

Rendered with rig 12's own files, the ten core bodies, eight headings, idle and walk, at 1x and 4x.

| # | At 1x in the game | Why |
|---|---|---|
| 1 | Hair reads as a wool cap | one smooth dome for every style, one highlight across the crown, no parting, hairline at the eyes |
| 2 | Faces barely read | eyes are one or two pixels side by side under the fringe; on the darker skins they vanish; brows and mouth share the skin's tone |
| 3 | Everyone wears the same boots | one near-black boot on every body, the old woman in a skirt included |
| 4 | Bodies are tubes | legs one width from hip to ankle; the four ages differ in size and hardly in shape |
| 5 | Skirts are stiff cones | the skirt is bolted to the hips; the leading thigh comes through the front in the walk (the pale patch on Nan's skirt) |
| 6 | Backs say nothing | a plain slab; hoods read as caps; two yellow oilskins from behind are the same person |
| 7 | Loose pixels | broken bits of boot cuff behind the knee, worst on the skipper |
| 8 | The walk marches | the foot is lifted straight up in the middle of the swing (thigh to 44 degrees); the shoulders turn 3 degrees |
| 9 | Nobody can turn | they swap picture |

## What rig 13 does about it

- **Hair**: every style is its own shape, with its own outline from the front, the side and behind, a hairline that shows the forehead, and tones that
  are set as shapes (parting, fringe, lit crown, dark nape). Hair shows under every hat.
- **Hats** close in at the top, so a crown reads as round and not as a tin: the top row of every hat is at most five sixths of its widest row from the
  front and behind. The captain's cap and the bucket hat sit about a pixel lower, and the flat cap a pixel or two lower from behind; from straight ahead
  most of the others stand as high as before. The kerchief lies over the head and falls to a point at the nape. The beret has its stalk. Hair and skull are
  drawn in under the crown, so neither shows through it when somebody stands, walks or runs.
- **Faces**: from ahead and at the two front diagonals both eyes show, one size, on one row, one pixel wide and two tall, a column each side of the nose.
  In profile one shows, with face in front of it. They read on all nine skins with no outline. Brows and mouth sit in the skin's own darker tones. Three
  steppers (eye height, eye spacing, mouth height), three places each, sit beside the saved build. **What this size cannot show:** each stepper moves a mark
  by one pixel and no more; `close` differs from `mid` by the shade of the bridge between the eyes, and spacing does not show at the diagonals.
- **Bodies**: thighs, knees, calves and ankles have their own widths; a woman, a man, an elder and a child differ in shoulder, waist and hip in the
  mesh only. The bones, the sockets, the seat heights and the feet on the ground are rig 12's.
- **Winter coats** close at the elbow. The padded sleeves used to end where the thin ones did, so ground showed through both elbows of the widest men from behind; standing and walking, nobody's coat does that now.
- **Footwear**: rubber boots, work boots, shoes, sneakers and two coloured rubber boots for children, chosen by the clothes unless a person says otherwise.
- **Skirts** hang from the hips and go with the legs: no leg pixel in front of a skirt in any walk frame.
- **Backs**: hoods have a point, a seam and a rim; oilskins a yoke and a split; overalls, aprons, coats, vests and jumpers a marker each.
- **The walk** keeps rig 12's frames, period, speed and stride, so nothing else has to change. The heel peels up, the foot swings low, the hips and
  shoulders answer each other, the arms swing late from the shoulder. Elders and children have their own.
- **A quarter turn** on the spot to either side, with two real steps and the heading stated on every frame.

## Load order

`tools/load.cjs` has it: rig, castPalette, keyed, stow, tavern, tavernHold, closing, life, helm, dance, work, then **poses last**, then weather and people.
The game loads one file more, `characterIsoRig13.kitchen.js` (Hubert's `stirPot` and `tasteSpoon`, added with pull request 1970), after the tavern file. This kit's loader and checks do not, so nothing here speaks for those two clips.

The three open character drafts are folded in under their own names: the black hair and dark skin ramps (ebony has since been made warmer, below; the lighter ones stay as
`deep_light` and `ebony_light`, which no one wears), the closed waltz hold (twelve `danceHold*` clips) and the stall-keeper's display carry (five `display*` clips).

## Who wears what

`data/people.v13.json` has 43 rows: the whole named cast and the four pupils. For the St Peters and Nine Mile Creek people, skin, hair colour and clothes are the ones the game dresses them in; for Odile Marchand, Claudette Boudreau and Marie Gallant
it keeps the core body's age, height, weight and build. **The eight at Heron View are proposals:** the game draws them on a core body in that body's clothes and takes only the head, haircut, beard, eye shape and person fields from here, so there they
will not look like `renders/people/heron-view`, and the likeness check says nothing about them. `was` says what
the row changes from rig 12's, which is only ever the head, the cut of the hair, the beard or the eye shape (35 people). Basil keeps the cream jumper and the navy peaked cap.
Two pairs could not be told apart by head and hair alone, so two people change clothes, agreed on 2026-12-23 (`agreed` in the table, with the old colour beside the new):

- **Dougie MacNeil wears a white cannery apron.** He and Monique Landry were both in orange under a teal cap (0.75 against the 0.62 gate).
- **Lionel Cormier wears a white cap.** He and Wendell Arsenault were both in dark blue-grey under a rust cap (0.73).

The game's own table of clothes still has the old colours: `character-rig-13-intake.md`, section 3, says where they stand.

Four people stand with hands on hips, where eleven did: Theresa Gillis, Gisèle Poirier, Wendell Arsenault and Mara Fenwick. Raymond Poirier no longer folds his arms: with the new hats
he and René Chiasson read alike (0.63).

**Two skins are warmer, agreed on 2026-12-24.** `olive` read green on the ground and `ebony` read purple. Olive is as light as it was, step for step; ebony is 1 to 3 parts in 100 darker. Olive is Rose MacIsaac,
Monique Landry, Bernadette Pitre, Yvette Doiron, Elsi Brindle and the Cutter body; ebony is Lucie Landry and the Girl body. The other seven skins are rig 10.3's, colour for colour.

The warmer olive brought Yvette Doiron over the gate with Alma Boudreau (0.634), so **Yvette wears yellow rubber boots** in place of green ones (0.530). That was chosen here and not asked first; another boot or a looser haircut would do too.

New haircuts: `pigtails`, `braids`, `perm`, `chignon`, `mullet`, `curly`. New footwear (`person.footwear`): `rubber`, `work`, `shoes`, `sneakers`, `redboots`, `yellowboots`, and `auto`, which goes by the clothes.

## The clips: what was there, what was wrong, what is new

Rig 12 has 139 clips and 1,852 frames. Rig 13 has all of them, with the same frames, times and loop flags, and 84 more: 223 clips and 2,877 frames.

| Asked for | Before | Now |
|---|---|---|
| A1 walk | present but wrong: it marched | `walk`, `walkStooped`, `walkCarry` and `twoHandWalk` redrawn in place; elder and child have their own |
| A1 slow walk | missing | `walkSlow` (0.657 m/s on the fisher) |
| A2 quarter turn | missing | `turnRight`, `turnLeft`, heading stated on every frame |
| A3 `idle` breathing | present but wrong: it hardly showed, the head moved 6 mm, a fifth of a pixel | breath and a slow shift of weight, 24 mm at the head; frame 0 is unchanged |
| A3 lean, sit, look to sea, warm the hands, nudge a stone | `leanOnBar`, `sitIdle` and `warmHandsAtStove` present and right for the tavern; the rest missing | `leanWallIn`/`leanWall`/`leanWallOut`, `sitWait`, `lookSea`, `warmHands`, `nudgeStone` |
| A4 talker, listener | present and right: `talkStanding`, `listenNod` (and the seated two) | not remade |
| A4 wave, nod in passing, pointing the way | missing | `wave`, `walkNod`, `pointWay` |
| B hungry and tired | missing | `peckish`, `yawn`; `hungryIdle`, `hungryWalk`, `wornIdle`, `wornWalk` (both walks 10 percent slower, 1.077 m/s on the fisher) |
| C five calibrated states | missing on rig 12, right on rig 10 | carried over under their names; 37 numbers held to rig 10's two contract files |
| C outboard dory | missing | `tiller_helm_dory`, `tiller_helm_dory_back`, `tiller_swing_dory` |
| D the waltz | `danceLead`/`danceFollow` present, side by side; the draft's hold turns on one spot | `waltzLead`, `waltzFollow`, start and end: closed hold, turning, travelling round the floor |
| D a second couple dance | missing | `twoHandTurn`, start and end |
| E1 crate up to the wharf | missing | `crateUpToWharf`, `crateTakeFromBoat` |
| E2 the line | `lineThrow` present and right; the rest missing | `lineCatch`, `lineMakeFast`, `lineLetGo` |
| E3 wipe a counter | present and right: `barWipe`, `wipeDown` | not remade |
| E3 sweep, turn the sign, stack a shelf | missing | `sweep`, `turnSign`, `stackShelf` |
| F two people, one thing | missing | `fishPass`/`fishTake`, `bucketPass`/`bucketTake`, `swapLoads`, `crewLift`/`crewCarryIdle`/`crewCarryWalk`/`crewCarryBack`/`crewSet` |
| G run | present and right | not remade |
| G skip, rock pool, throw a stone, chase, school bag, desk | missing | `skip`, `poolDown`/`poolLook`/`poolUp`, `throwStone`, `chaseRun`/`chaseFlee`/`chaseTag`/`chaseCaught`, `schoolWalk`, `deskRead`/`deskWrite`/`deskHandUp` |

### The cost

| Set | Frames | Who carries it |
|---|---|---|
| Common | 226 | everyone: turning 20, waiting 94, talking 40, hungry and tired 64, `walkSlow` 8 |
| Dance | 168 | the people who dance |
| Two people | 108 | the player and the few who hand things over |
| Children | 106 | four bodies |
| Wharf | 76 | whoever works a boat |
| Shop | 38 | shop and tavern keepers |
| Tiller | 20 | the player, and an outboard skipper |
| **New in all** | **742** | |
| From the drafts | 243 | 192 dance hold, 51 display carry |
| Carried over from rig 10 | 40 | the player, and drivers |

**Why 742 and not 700.** The travelling waltz costs 96 frames by itself. A quarter turn a bar comes back to where it began only after four bars, and a clip that travels can only loop there. If
frames must go: the draft's hold (192) does the same work as the new waltz and was kept only because it was asked for; leaving it out of the bake pays for the overrun four times. After that, the hungry and tired
clips (64) are needed on the player alone.

## Checks

`node tools/check.cjs` runs everything in about two and a half minutes on four cores; `--quick` leaves out the long suites (about 20 seconds); `--prove` runs this rig's own eighteen checks on a rig broken on purpose, and
every one must notice. Last run: 22 of 22, and 18 of 18 broken rigs caught.

| Check | Reading |
|---|---|
| hair, hat hair | 18 cuts differ by 24 pixels or more at S, SE and N; 156 pairs of cut and hat show hair (a hood hides nine, as a hood does) |
| crowns | 240 views of 12 hats on ten bodies: the top row is at most 0.82 of the widest |
| under hats | 5,680 pictures: 30 people in hats, every frame of standing, walking and running, and square heads on ten bodies: nothing shows through a crown |
| elbows | 4,368 pictures of 39 people in winter coats, standing and walking: no ground between the upper and the lower sleeve |
| skirts | 5,616 pictures of every walk, no leg pixel in front |
| feet, dance feet | 19 clips that travel: a standing foot moves at most 0.49 mm at the stated speed; 0.61 mm in the dances |
| eyes | 73 people, 365 pictures, both eyes one size on one row |
| skins | seven are rig 10.3's, colour for colour; olive and ebony are the two agreed warmer ones |
| nothing lost | 746 clips, presets, options, sockets and bones of rig 12 still there |
| likeness | nobody of one place at 0.62 or above; the nearest are Basil and Hubert (0.611), Lucie Landry and Marc Poirier (0.608) |
| budget | 503 to 874 faces, at most 26 tone slots, 28 bones |
| hands, partners | 6,240 poses: a palm is at most 27 mm from what it is on (a pixel is 31); two people never more than 27 mm into one another, which is cloth on cloth |
| joins, cell, helms | 622 joins of clip to clip within 5.8 mm; 9,360 pictures inside the cell; 37 helm numbers as in rig 10's contracts |
| golden | rig 12's twenty rows on all thirty presets |
| stow, tavern | 13 and 13 of rig 12's own gates, run on this rig's copies |
| files | the data files are what the rig makes now, and `SHA256SUMS.txt` is whole |

`node tools/check.cjs --write` makes the data files again. The ten skin exports (`builds/<preset>.v13.json`, 8 MB each) are not kept here: `--builds <folder>` writes them.

## Faults found in rig 12 (not touched there)

- Its own `tools/check.cjs --quick` fails today: `Art/WeatherOutfits.md`, `Art/characterIsoRig12.keyed.js` and `Art/characterIsoRig12.weather.js` were added after its `SHA256SUMS.txt` was written.
- Its keyed carry clips hang the feet off the floor on bodies the Fisher's size does not fit: 48 mm on the skipper, 84 on nan, 89 on the cutter, 370 on the children. Rig 13's copy stands them on it, to the
  millimetre.
- `carryBucketWalk` and `carryParcelWalk` state one length of stride for everyone (1.032 m a loop) while the feet go as far as each body's own walk: wrong by 2 percent on the fisher, 15 on nan. Rig 13 states the true speed of each body beside it.
- The same clips leave some palms short of the load (the bucket carry by 20 to 84 mm on grown-ups). Rig 13 **has not** mended that: the hand sockets are the game's.

## What still reads wrong

- **The darkest skin is still the weakest face.** On `ebony` the eyes are ink on near-ink. A light eye glowed and was turned down before, and the skin was made warmer, not lighter, so the face reads by the lit cheek and nose.
- **A mouth is two pixels.** A smile and a flat mouth can be told apart at 4x, not at 1x.
- **Some eyes sit tight under a low hat.** On Monique, Angus, René, Wendell, Ross, Dan and Sam Landry no row of skin shows between the hat and the eyes, as before. On Orrin, Fernand and Raymond the cap touches the heavy lid; for Raymond that is new. No eye lost a pixel.
- **From straight ahead a hat is still flat-topped** by a pixel or two: the crown is six to eight pixels wide there. The round shows best on the diagonals.
- **Running in a winter coat**, seen from behind, the ground still shows through one elbow for two frames of the six on about 30 people. The same happens in everyday clothes and is older than this kit.
- **The kerchief and the beret are close to a cap** from straight ahead; the point at the nape and the stalk tell them apart from the other sides.
- **In the big movements** (lying down, laughing, a heavy load) a pixel of hair can still show inside a hat: about one picture in two thousand over all the clips.
- **A crown's top is sometimes one pixel**, where its edge catches a row: Paul's flat cap from the north-east, Leo's cap from the east, Lionel's from the north-west. Raymond's and Leo's caps have a notch of one pixel in the top from the north-west.
- **The skirt's middle panel changes tone** as it swings, and a hat's crown flashes a step brighter when the head tips. Flat stepped tones do that; a slow eye will see it.
- **A dancing couple covers one another** when they stand in line with the camera: in about one frame in ten the farther dancer is more than half hidden, at the worst four fifths. They are apart on the floor
  (0.63 m, middle to middle) and never touch where they should not, but the picture is flat there.
- **Pointing the way is lost from one side.** Seen from the south-east heading the arm lies across the body in the same reds or blues and hardly shows; it is clear from the others.
- **The nudged stone is two or three pixels.** The foot tells the story, not the stone.
- **Thin hair** combed over looks a little like curls; **Danielle's braids** are small at 1x.
- **The skipper's collar and hat brim touch the wall** when he leans.
- **Walking with a crate still marches.** `carryCrateWalk` has rig 12's own short, high step; its feet were put on the floor and the rest was left.
- **The palms of the old bucket carry** still stop short of the bail on some bodies, as above.
