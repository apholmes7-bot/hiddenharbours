# Tavern life: clips and hand props for character rig 12

Fifty clips for an evening in the tavern: opening a door, drinking, the keeper at work behind the bar, a small band,
talk and laughter, a waltz (solo, side by side, and in closed hold), and a few extras. They come with the hand props they need (mugs, glasses, cloth, bottle,
jug, five instruments, cards). Thirty-eight of them are the **tavern add-on**. The twelve closed-hold clips are a second add-on
built on it, the **hold add-on** (`Art/characterIsoRig12.tavernHold.js`). Both are in the same form as the stow add-on (`rig12/stow`):

- rig 12's skeleton, proportions, skins, shading and existing clips are untouched (the `untouched` gate below compares every
  rig 12 clip export with and without the add-ons, byte for byte);
- the add-ons add clip names to rig 12's tables and poses to its pose library, and nothing else.

The game takes the tavern add-on (version 1.2.0 and its 38 clips) and has baked those clips into the rig 12 villagers' skins. It
does not take the hold add-on yet. The closed hold is in a file of its own so that what the game took stays exactly as it was
(see "What the game must add"). The save format is untouched.

**No game-engine build or test was run for this kit.** The checks below are the kit's own and run in Node
(`tools/check.cjs`). They pass on the ten core bodies (see "Checks").

## Files

| File | What it is |
|------|------------|
| `Art/characterIsoRig12.tavern.js` | The tavern add-on. Load order: `characterIsoRig12.js`, then this file, then `characterIsoRig12.poses.js`. Exports `CharacterIso12.TAVERN` (version 1.2.0, the 38 clips the game takes; `TAVERN.lib` is its posing helpers, for the hold add-on). Every number is in its `TUNABLES`. |
| `Art/characterIsoRig12.tavernHold.js` | The hold add-on: the twelve closed-hold clips. Load it after the tavern add-on and before `characterIsoRig12.poses.js`. Exports `CharacterIso12.TAVERN_HOLD` (version 1.0.0). Its numbers are in its own `TUNABLES`; the tempo and the waltz step are the tavern add-on's. |
| `Art/tavernProps.js` | The hand props (`globalThis.TavernProps`): 21 pieces in the held-prop contract (`held.variants`, `faces`, `mats`, `grip`, `keyline` false, `pose`, `lines`, `edge`), plus `anchors(v)` for the second hand and the contact points. Not needed to pose or bake a clip. |
| `gameplay/characterIsoRig12.tavern.clips.json` | The tavern add-on's index: every clip (frames, ms, seconds, loop or one-shot, base, props, ends, beats), the tempo and the clock rule, the room heights, the door, the bar, the seat lift, the exclusions, the props' sizes and anchors. |
| `gameplay/characterIsoRig12.tavernHold.clips.json` | The hold add-on's index: its 12 clips, the tempo, the children left out, and under `hold` the two spots, the facings, the joined hands and the timing. |
| `gameplay/characterIsoRig12.<body>.tavernHold.gameplay.json` | The hold's sidecar, one per core body, as the tavern's below: per frame, the contacts, the beat, the feet, the turn, the partner and the palms. A child's has no clips (the hold is not made for children). |
| `gameplay/characterIsoRig12.<body>.tavern.gameplay.json` | One per core body. For every clip made for that body, per frame: the props drawn (piece, hand, grip point, attitude), the hands' contacts, the door leaf, the beat, the bellows, the palms, and how far each targeted palm is from its target. |
| `previews/characterIsoRig12.tavern.<clip>.1x.png`, `.4x.png` | One proof sheet per clip: rows are the Fisher then Nan, each at NE, SE, SW and NW; one column per frame; props drawn in; mid-grey ground. A row is empty where a clip is not made for that body. |
| `previews/characterIsoRig12.tavern.pair.<hold>.<lead>-<follow>.<facing>.1x.png`, `.3x.png`, `.gif` | The closed hold as the game draws it: the two dancers as two sprites on their own spots, the follow's whole pixels from the lead's, the southern one over the other. Rows: the step-in, the loop, the step-out. The GIF plays the step-in, the loop twice and the step-out at the waltz's frame time, 3x. One for each couple the game dances (the core bodies under them): `danceHold.fisher-cutter.SW` (Lionel leads Bernadette) and `danceHoldMirrored.nan-packer.SE` (Eileen leads Marguerite). |
| `previews/characterIsoRig12.tavern.<group>.gif` | One animated preview per group (door, drink, bar, band, talk, dance, extras): the group's clips side by side, the Fisher at SE, 2x, each clip at its own frame time (a one-shot plays once and holds). |
| `tools/check.cjs` | The gates, the sidecars and the sheets (`--write` rewrites them; `--quick` is the Fisher alone). |
| `SHA256SUMS.txt` | The kit's files. |

## The clips

Frames × ms. A one-shot starts on its first base pose and ends on its second, so it cuts in and out with no pop. The bar
loops are entered and left through their pick-ups and put-downs. Any other loop of its own pops on entry.

| Clip | Group | Base | Kind | Length | In → out | Props | Bodies |
|------|-------|------|------|--------|----------|-------|--------|
| `doorOpenPush` | door | standing | one-shot | 16 x 90 ms = 1.44 s | idle f0 → walk f0 | none | all ten |
| `doorOpenPull` | door | standing | one-shot | 18 x 90 ms = 1.62 s | idle f0 → walk f0 | none | all ten |
| `drinkSeated` | drink | seated | one-shot | 24 x 110 ms = 2.64 s | sitIdle f0 → sitIdle f0 | mug_pewter | all ten |
| `drinkStanding` | drink | standing | one-shot | 24 x 110 ms = 2.64 s | idle f0 → idle f0 | mug_stoneware | not children |
| `toast` | drink | seated | one-shot | 26 x 100 ms = 2.60 s | sitIdle f0 → sitIdle f0 | mug_pewter | all ten |
| `barWipe` | bar | standing | loop | 16 x 110 ms = 1.76 s | its own | cloth | not children |
| `barPour` | bar | standing | loop | 16 x 120 ms = 1.92 s | its own | jug, mug_stoneware | not children |
| `barPullPint` | bar | standing | loop | 16 x 120 ms = 1.92 s | its own | glass_pint_full | not children |
| `barPolishGlass` | bar | standing | loop | 12 x 140 ms = 1.68 s | its own | glass_pint, cloth | not children |
| `barServe` | bar | standing | one-shot | 16 x 100 ms = 1.60 s | idle f0 → idle f0 | mug_stoneware | not children |
| `barPickUpCloth` | bar | standing | one-shot | 10 x 100 ms = 1.00 s | idle f0 → barWipe f0 | cloth | not children |
| `barPutDownCloth` | bar | standing | one-shot | 10 x 100 ms = 1.00 s | barWipe f0 → idle f0 | cloth | not children |
| `barPickUpJug` | bar | standing | one-shot | 14 x 100 ms = 1.40 s | idle f0 → barPour f0 | jug, mug_stoneware | not children |
| `barPutDownJug` | bar | standing | one-shot | 14 x 100 ms = 1.40 s | barPour f0 → idle f0 | jug, mug_stoneware | not children |
| `barPickUpGlass` | bar | standing | one-shot | 12 x 100 ms = 1.20 s | idle f0 → barPullPint f0 | glass_pint_full | not children |
| `barPutDownGlass` | bar | standing | one-shot | 12 x 100 ms = 1.20 s | barPullPint f0 → idle f0 | glass_pint_full | not children |
| `barPickUpGlassAndCloth` | bar | standing | one-shot | 14 x 100 ms = 1.40 s | idle f0 → barPolishGlass f0 | glass_pint, cloth | not children |
| `barPutDownGlassAndCloth` | bar | standing | one-shot | 14 x 100 ms = 1.40 s | barPolishGlass f0 → idle f0 | glass_pint, cloth | not children |
| `playFiddle` | band | standing | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | fiddle, bow | not children |
| `playWhistle` | band | standing | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | whistle | all ten |
| `playAccordion` | band | seated | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | accordion_w05 … w21 | all ten |
| `playGuitar` | band | seated | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | guitar | all ten |
| `playBodhran` | band | seated | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | bodhran, tipper | all ten |
| `footTap` | band | seated | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | none | all ten |
| `laughSeated` | talk | seated | one-shot | 20 x 90 ms = 1.80 s | sitIdle f0 → sitIdle f0 | none | all ten |
| `laughStanding` | talk | standing | one-shot | 20 x 90 ms = 1.80 s | idle f0 → idle f0 | none | all ten |
| `talkSeated` | talk | seated | loop | 16 x 140 ms = 2.24 s | its own | none | all ten |
| `talkStanding` | talk | standing | loop | 16 x 140 ms = 2.24 s | its own | none | all ten |
| `listenNod` | talk | standing | loop | 16 x 140 ms = 2.24 s | its own | none | all ten |
| `listenNodSeated` | talk | seated | loop | 16 x 140 ms = 2.24 s | its own | none | all ten |
| `danceStep` | dance | standing | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | none | all ten |
| `danceLead` | dance | standing | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | none | all ten |
| `danceFollow` | dance | standing | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | none | all ten |
| `danceHoldLead`, `danceHoldFollow` | dance | standing | loop | 24 x 227 ms = 5.45 s (6 beats) | idle f0 by the step-in and step-out | none | not children |
| `danceHoldInLead`, `danceHoldInFollow` | dance | standing | one-shot | 12 x 227 ms = 2.72 s (one bar) | idle f0 → danceHold* f0 | none | not children |
| `danceHoldOutLead`, `danceHoldOutFollow` | dance | standing | one-shot | 12 x 227 ms = 2.72 s (one bar) | danceHold* f0 → idle f0 | none | not children |
| the same six with `Mirrored` on the end | dance | standing | as above | as above | as above | none | not children |
| `clapAlong` | extras | standing | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | none | all ten |
| `clapAlongSeated` | extras | seated | loop | 24 x 227 ms = 5.45 s (6 beats) | its own | none | all ten |
| `leanOnBar` | extras | standing | loop | 16 x 160 ms = 2.56 s | its own | mug_stoneware | not children |
| `warmHandsAtStove` | extras | standing | loop | 16 x 140 ms = 2.24 s | its own | none | all ten |
| `cardsSeated` | extras | seated | loop | 16 x 150 ms = 2.40 s | its own | cards_hand | all ten |

What each does:

- **Door.**
  - `doorOpenPush`: he reaches with the right hand to the latch (1.00 m up), and the leaf swings away from him with his hand
    riding it (sliding in toward the hinge as his arm runs out). He lets go at 30°, the leaf carries on to 90°, and he steps
    through.
  - `doorOpenPull`: the left hand pulls the leaf toward him to 52°, he leans back and to the right, lets go, and steps.
  - Both end exactly on walk f0, moved on by `travel_m` (root motion in the sidecar), so the walk takes over in the doorway.
- **Drink.**
  - `drinkSeated`: the pewter mug from the table to the mouth, a sip with the head back and the eyes half shut, and back down.
  - `drinkStanding`: the same with a stoneware mug on the bar, the left palm resting on the bar's edge.
  - `toast`: the mug is raised out toward a neighbour, clinks, comes back for a sip, and goes down. He smiles.
- **Bar** (the keeper behind the counter, the counter's near edge 0.24 m ahead of his pivot).
  - `barWipe`: the cloth goes side to side on the counter, the other palm on its edge.
  - `barPour`: the jug tips over a mug that his left hand steadies by the handle.
  - `barPullPint`: two pulls of the beer engine's handle a loop, with the pint tilted under the spout. The pint is drawn
    full (`glass_pint_full`: amber, with a pale head), so it reads as a pint the way the mug and jug do.
  - `barPolishGlass`: the cloth turns inside a glass held at chest height.
  - `barServe`: a mug is set on the counter and slid across, then the hand comes home.
  - **Into and out of the loops.** Each bar loop has a pick-up (from idle into the loop's frame 0) and a put-down (from the
    loop's frame 0 back to idle). Between the loops each piece stands on the counter at its own place (see "Heights and places
    assumed").
    - Pick-up: the hand reaches to the piece, grips it, and carries it to where the loop holds it, lifted clear of the counter and
      turned to the loop's angle. Meanwhile the other hand goes to its own place in the loop: the counter's edge for the wipe,
      the mug for the pour, the tap's handle for the pint. The body leans into the loop's stance.
    - Put-down: the same clip played backward, the pieces set down where they were taken from.
    - `barPickUpCloth`, `barPutDownCloth`: the cloth, for `barWipe`.
    - `barPickUpJug`, `barPutDownJug`: the jug, for `barPour`. The mug stays on the counter, and the left hand takes it on the
      way in and leaves it on the way out.
    - `barPickUpGlass`, `barPutDownGlass`: the pint (`glass_pint_full`), for `barPullPint`.
    - `barPickUpGlassAndCloth`, `barPutDownGlassAndCloth`: the glass in the left hand and the cloth in the right, for
      `barPolishGlass`.
- **Band.** A slow waltz. Each player keeps time with a sway once a bar and a dip or nod on the downbeat; the seated players
  tap the right foot on every beat.
  - `playFiddle`: under the chin. The bow is square to the strings and turns at the beat: down-bow on the even beats,
    up-bow on the odd.
  - `playWhistle`: both hands on the pipe; the foot of the whistle lifts with each bar.
  - `playAccordion`: the bellows draw open through bar 1 and press closed through bar 2. Each frame shows one of the five
    bellows states and the left hand is on that state's bass end.
  - `playGuitar`: boom (a short bass stroke) on beat 1, chuck (a full strum) on 2 and 3; the left hand stays on the neck.
  - `playBodhran`: the drum is upright on the left thigh with the left hand behind the skin; the tipper strikes on every beat.
  - `footTap`: a seated listener tapping along.
- **Talk.**
  - `laughSeated`: head back, the shoulders shaking three times, a slap on the thigh.
  - `laughStanding`: back, then doubled over, the left hand to the belly and the right slapping the thigh.
  - `talkSeated`, `talkStanding`: the right hand makes the point, the head turns, the mouth opens and shuts. These start on
    their base pose (only the mouth differs on frame 0).
  - `listenNod`, `listenNodSeated`: two nods a loop, a smile, one blink.
- **Dance.**
  - `danceStep`: a solo **waltz box step** on the spot: L forward, R side, L close, R back, L side, R close. He is back where
    he began after two bars. He goes down on each bar's first beat, with a small sway and the hands lightly out.
  - `danceLead` and `danceFollow`: a couple's **waltz balance, side by side, facing the same way, inside hands joined**. The
    lead is on the left and the follow 0.56 m to the lead's right, both on the same feet: forward and close, then back and
    close. The joined hands meet at 1.00 m between them on every frame.
  - `danceHoldLead` and `danceHoldFollow`: a couple's **waltz in closed hold, face to face**. See "The closed hold" below.
    With a step-in and a step-out each (`danceHoldIn*`, `danceHoldOut*`), and the whole hold mirrored (`*Mirrored`).
- **Extras.**
  - `clapAlong`, `clapAlongSeated`: the palms meet on every beat.
  - `leanOnBar`: a customer leans on the bar on the left forearm, the right hand round a mug on the counter, looking about.
  - `warmHandsAtStove`: the hands rub together, then hold out to the stove.
  - `cardsSeated`: a fan of cards in the left hand at the chest; the right thumbs a card along, then taps the table.

## The closed hold

`danceHoldLead` and `danceHoldFollow` are one dance in two sprites: each dancer is drawn on a fixed spot, and the two clips
are played together, frame for frame, from the music's clock.

- **The hold.** Face to face. His right palm is on her left shoulder blade, her left palm on his right upper arm. The joined
  hands (his left, her right) are held out to his left side at 1.40 m. She leans back a little; both look over the partner's
  right shoulder. The heights are metres off the floor and do not scale with the body, so a tall and a short partner meet.
- **The steps.** He steps the waltz box forward (L forward, R side, L close; R back, L side, R close) and she steps the same
  box backward, foot for foot: his left forward is her right back. The box is 0.22 m forward and 0.20 m to the side, the
  same for every body (both must travel alike), and centred on the spots: each dancer moves up to 0.11 m forward and back and
  0.10 m to either side of the spot, about 3 px, and is back on it by the loop's end.
- **The turn.** The pair turns clockwise (seen from above) by 11° as each of the first two steps lands, holds at 22° on the
  third, and turns back on the fourth and fifth. It turns about its own middle, half way between the two pelvises, so both
  dancers swing round it together. Each foot keeps the turn of the beat it landed on while it is down: no planted foot slides.
- **The mirrored hold** (`danceHold*Mirrored`) is all of it seen in a mirror: the joined hands out to his right, his left
  hand on her back, the follow to his left, the turn counterclockwise.

### Where to put the two spots

In the lead's own frame (x to his right, y ahead), the follow's spot is **0.11784 m to his right and 0.32411 m ahead**
(0.345 m apart), and she faces the other way; his spot is at the same offset in her frame. In the mirrored hold she is 0.11784 m
to his left. These five-place numbers make the screen offset whole pixels at the facings each hold is made for:

| Hold | Lead faces | Follow faces | Her spot from his, on screen | Added to his spot (`OffsetFromStation` units: x east, y north at the ground's depth scale) | On the floor | In front |
|------|-----------|--------------|------------------------------|--------------------------------------|--------------|----------|
| `danceHold*` | SW (225°) | NE (45°) | 10 px left, 3 px down | (-0.3125, -0.09375) | 0.3125 m west, 0.1459 m south | the follow, on every frame |
| `danceHold*Mirrored` | SE (135°) | NW (315°) | 10 px right, 3 px down | (0.3125, -0.09375) | 0.3125 m east, 0.1459 m south | the follow, on every frame |

The follow's spot is the southern one, so a plain sort by spot draws her over him, and that is the right order on every frame
(the `pair` gate). `CharacterIso12.TAVERN_HOLD.place(facing, mirrored)` gives the offset for any other facing, and the hold's
index file (`gameplay/characterIsoRig12.tavernHold.clips.json`) carries all of the above under `hold`.

**Why these facings.** Two whole sprites cannot be in front of each other at once: his hand on her back is behind her or in
front of her, depending on the side seen from. For each of the eight facings, the two sprites (the southern one over) were
compared with one picture of both in one depth buffer, and the pixels that show the wrong dancer were counted. Lead facing SW
(or SE, mirrored) shows both dancers, his face and her back, and has the fewest wrong pixels where both are seen: for the two
couples, 10.5 wrong pixels a frame on average for Fisher and Cutter (worst 15) and 7.2 for Nan and Packer (worst 14). The
wrong pixels are where his hand on her back is covered by her sprite, and where her forearm meets his hand. Facing NW (or NE
mirrored) has as few, but he hides most of her. The east-facing ones (lead facing E or SE in the hold, W or SW in the mirrored
hold) are up to three times worse.

### Timing

- `danceHoldIn*` is one bar: 12 frames at the waltz's frame time. Start it on loop frame 12 (the second bar's downbeat), both
  partners together. Its frame k plays on loop frame 12 + k, and the loop takes over on its frame 0 at the next downbeat (the
  step-in's last frame is the loop's frame 0). The hands come up into the hold, his right foot (her left) goes to its place,
  then his left steps forward (her right back) onto the downbeat.
- `danceHoldOut*` is the step-in played backward: start it on loop frame 0 in place of the loop. It ends on idle f0.

### What reads badly

- **The overlap.** About 10.5 pixels a frame (Fisher and Cutter) show the wrong dancer, because each sprite is drawn whole:
  his right hand vanishes under her back, and a pixel or two of the joined hands shows the wrong arm.
- **At 1x the hold is mostly two figures pressed together with one arm out.** The box step's travel (about 3 px) and the
  waltz's dip on each downbeat carry the dance; the turn (22° at most, within one facing) is small.
- **Partners of very different heights.** Lionel's body (the Fisher) is 34 cm taller than Bernadette's (the Cutter). The joined
  hands are at his shoulder and above hers, and her right arm is almost straight on some frames.
- **Eileen (the Nan) is short and stooped.** As the lead (in the mirrored hold), her upper arm is lower than the hold allows
  for: Marguerite's (the Packer's) palm is 5 to 7 cm (about 2 px) off it, and Eileen's palm is 3 to 5 cm off Marguerite's back. For the
  Fisher and the Cutter both are 1 to 3 cm, touching.
- **Not for children.** The hold is at grown-up heights (the hold add-on's `TUNABLES.notFor.hold`).

## Heights and places assumed

These were measured from the tavern kit and the furniture as placed.

| Thing | Value |
|-------|-------|
| Bar counter top | 0.90 m, 0.62 m deep |
| Customer standing at the bar | the counter's near edge 0.27 m ahead of the pivot |
| Keeper behind the bar | the counter's near edge 0.24 m ahead of the pivot |
| Back-bar worktop | 0.96 m |
| The keeper's pieces between the loops, on the counter (each piece's grip point, from his pivot) | cloth 0.26 m right, 0.30 m ahead; jug 0.30 m right, 0.32 m ahead; pint glass 0.20 m left, 0.31 m ahead. Each pick-up's sidecar lists them under `surface.bar.rests`. |
| Tables | 0.76 m |
| Seats | sitIdle's seat is 0.44 m. The tavern's stools, benches and chairs are 0.46–0.48 m, so the game lifts a seated figure by the difference: 1 px at 32 px/m. The index file lists the lift per seat. |
| Door | latch 1.00 m up, 0.06 m in from the free edge, leaf 0.80 m wide. Push: hinge on his left, 0.30 m ahead. Pull: hinge further left, 0.40 m ahead. For shorter arms the place is brought in by the arm's ratio, and each body's sidecar gives its own hinge and plane. |
| Stove | top 0.82 m; the hands are held about 0.36 m ahead of the chest |
| Couple | the follow 0.56 m to the lead's right, same facing; joined hands at 1.00 m |
| Couple in hold | the follow's spot 0.11784 m to the lead's right (mirrored: left) and 0.32411 m ahead, facing him; joined hands at 1.40 m, his palm on her back at 1.10 m, hers on his upper arm at 1.24 m |

## Tempo: a slow waltz

66 beats a minute in 3/4, two bars (six beats) a loop, four frames a beat: 24 frames. 66 bpm is 909.09 ms a beat, which is not
a whole number of ms a frame. ANIMS carries 227 ms (the nearest), a 5.448 s loop against the music's 5.4545 s. **Drive these
loops from the music's clock, not from ms:**

frame = floor((beatsSinceDownbeat mod 6) × 4)

`pins.tavern.beat` on each frame says which beat it is on and the phase in it. The bow turns, strums, tipper strikes, foot taps,
claps and dance steps land on the beat (frame 0 of each beat).

## What the game must add

None of this is in this pull request. Each item needs a game-side change by its owner.

1. **An add-on entry** (`CharacterClipAddOn`, as for the stow add-on): load `Art/characterIsoRig12.tavern.js` between the rig and
   the poses; take the 38 clip names. The game has this one.
   **For the closed hold, a second entry:** load `Art/characterIsoRig12.tavernHold.js` after the tavern add-on and before the
   poses (`CharacterIso12.TAVERN_HOLD`, version 1.0.0), take its 12 clip names (`TAVERN_HOLD.clips`), and re-bake the rig 12
   villagers' skins. Its index is `gameplay/characterIsoRig12.tavernHold.clips.json`. The tavern add-on's entry, its index and
   the skins baked from it are unchanged without it.
2. **A held-prop family for the tavern props** (`HeldPropFleet` / the held-prop bake, ADR 0053). Register the `TavernProps.held`
   pieces with ids under a new family, for example `heldprop.tavern_<piece>`. That is C#.
3. **Draw the props per frame** from the sidecar.
   - A held piece (`hand` L or R) goes on that hand's socket with its grip point at the palm and its attitude `R`.
   - A resting piece (the guitar and accordion on the lap, a mug or cloth on the counter) goes at `p` with `R` in the figure frame.
4. **The door leaf.** Rotate the leaf about its hinge by `door.angle_deg` each frame: 0 is shut; positive is open, away from
   him on a push and toward him on a pull. Place the figure at the body's hinge and plane from its sidecar. On the last frame
   move the figure on by `travel_m` and hand over to walk f0.
5. **Seat lift.** Lift a seated figure 1 px on the tavern's 0.46–0.48 m seats.
6. **Beat sync.** Drive the band, dance and clap loops from the music's clock (above).
7. **The couple.** Place `danceFollow` 0.56 m to the right of `danceLead`, same facing, and start both on the same downbeat.
   **The couple in hold:** put the two spots as in "Where to put the two spots" (the follow's spot (-0.3125, -0.09375) from the
   lead's, lead facing SW, follow NE; or the mirrored hold, (0.3125, -0.09375), lead SE, follow NW), sort the two by spot, play
   `danceHoldLead` and `danceHoldFollow` on the same frame, and use the step-in and step-out on the bars given under "Timing".
8. **Routines.** Hook the clips into the tavern's NPC routines and the player's door. This is world content.
9. **Bodies.** Do not play the bar clips, `drinkStanding`, `leanOnBar`, `playFiddle` or the hold clips on a child (`TAVERN.fits(clip, build)`, `TAVERN_HOLD.fits(clip, build)`).

## What reads weakly at 1x

- **The small props are 2 to 4 pixels.** This covers the mugs, glasses, whistle, tipper and cards. The drink reads by the arm
  and the tipped head more than by the mug, and a pewter mug is grey on a grey sheet.
- **The pints.**
  - The pulled pint (`barPullPint` and its pick-up and put-down) is amber with a pale head. At 1x it shows 4 to 9 pixels,
    both amber and head from every direction it can be seen from. From N, and from NE and NW on Deckboss, his body hides it.
  - The empty glass being polished is a step darker and cooler than a white or cream shirt, and its mouth is darker again,
    so it shows as a rim. It is still only 4 or 5 pixels, mostly under the hands. Against the white and cream shirts
    (Fisher, Packer, Nan), none of its edge pixels is now a near tone of the shirt, against 14% before.
- **The whistle** is one pixel wide at SE and S.
- **The bow** is square to the strings, so at SE and NW it rises past his head like an aerial on some frames. That is true to
  the instrument but odd at 1x.
- **The accordion's** five bellows states differ by 1 to 2 pixels a step.
- **`cardsSeated`** reads as hands at the chest and a tap on the table; the fan is 2 to 3 pixels.
- **`talk*` and `listenNod*`** are small movements (a head, a hand, a mouth). They will read better with a speech cue.
- **`danceLead` / `danceFollow`** only make sense with the partner placed beside.
- **Seated clips have no seat drawn** in the sheets (the figure sits on air), as in rig 12's own sheets.

## What could not be done, or was left out

- **A full turning waltz in hold** (the pair going round and round) was not made. The game keeps each dancer on a fixed spot
  and facing, so the closed hold turns 22° and back. Two whole sprites also cannot be partly in front of each other, so a few
  pixels a frame show the wrong dancer (see "The closed hold"). A pair drawn as one sprite would fix both; that is a bake change.
- **`drinkStanding` with the elbow on the bar** was not made. On a 0.90 m counter a standing adult's elbow only reaches the top
  with a lean of 25° or more, which reads as a slump at 1x. `leanOnBar` puts the forearm on the bar instead.
- **Children at the bar** (`drinkStanding`, the bar clips, `leanOnBar`): the counter top is at a child's chin. A child's arm
  (0.48 m) also cannot reach a full-size fiddle's neck (0.53 m from the chin), so `playFiddle` is left off children. Both
  reasons are in `TUNABLES.notFor`.
- **Children seated.** Rig 12's own `sitIdle` leaves a child's left foot 14 to 15 mm short of the floor; the seated clips
  inherit that, no worse than 2 mm beyond it.
- **No finger motion**: at this size the hands are mitts. The playing is carried by the bow, the bellows, the strum, the
  tipper and the body keeping time.
- **The pint does not fill as it is pulled.** `barPullPint` is a loop, and a fill would empty again each time it restarts.
  The pint is drawn full on the counter, in his hand and under the tap. A pint that fills would need a one-shot pull with
  fill states.
- **`barServe` starts with the mug already in his hand** at idle f0, so the mug appears there. The game should play it after
  something that leaves him a mug, or accept the mug appearing.

## Checks

`node docs/art/rigs/character/rig12-tavern-clips/tools/check.cjs` checks the ten core bodies (fisher, skipper, hand, deckboss,
cutter, packer, nan, ginny, boy, girl). Every gate passes:

| Gate | What it checks |
|------|----------------|
| `order` | Loaded after the poses, either add-on refuses to install. The hold add-on refuses without the tavern add-on. |
| `tables` | The 50 clips (38 tavern, 12 hold) are in the tables, mount `free`; rig 12's own entries are its frozen string. |
| `untouched` | Every rig 12 clip exports byte for byte the same with and without the add-ons, on every body; idle renders the same pixels. Every tavern clip exports, and writes the same pins on every frame, with and without the hold add-on (the game loads the tavern add-on alone). |
| `props` | The sizes the poses use agree with `tavernProps.js`. No prop has a keyline. Every piece drawn is one its clip names. |
| `bodies` | Every clip poses on every body it is made for. A clip is left off only by age, for the reasons given. |
| `loops` | **Loop first and last agree**: frame u = 1 is frame 0 (skinned vertices within rig 12's 1 µm gate, the face, every prop). The beat pins are right on every frame. |
| `ends` | A one-shot's first and last frames are its base poses (within the same gate): no pop. Where a pick-up or put-down meets a bar loop, the pieces on that frame are the loop's frame-0 pieces (same piece, hand, place and attitude), and at the idle end no piece is in hand. |
| `planted` | **No foot slide**: a planted foot moves at most 2 mm between frames, the door's root motion taken off. The worst is 1.4 mm, in the door's step. |
| `reach` | **Hands meet their targets within a pixel** (31 mm) on every frame: latch, leaf, grips, second-hand anchors, the counter, the table, the partner's hand. The worst is 13 mm (Cutter, the fiddle's neck); almost all are under 1 mm. No limb is shorter of its target than in its base pose by more than 2 mm. |
| `travel` | The largest single-frame move is within rig 12's travel gate on every body. |
| `cell` | The figure stays in the 80 x 104 cell at every direction on every frame (2 px smallest margin). |
| `materials` | **Material count with a prop in hand**: the body's slots plus the props one frame draws stay within the 32 tone slots. The highest is 26 (Hand and Packer: 23 + 3). |
| `rigChecks` | Rig 12's own checks pass with the add-ons loaded, with two exceptions. `timing` compares the clip table with its frozen list, so it sees the 50 new names. On the two children, `contacts` meets the seated tavern clips: their left foot is about 15 mm short of the floor, as in rig 12's own `sitIdle`, which rig 12 reports there rather than gates ("seat sized for the Fisher"). The checker applies that same rule to the seated tavern clips, and `reach` holds them to `sitIdle` within 2 mm. Rig 12's checks also pose the hold clips on the children, which they are not made for (the follow's leg is 6 to 9 mm short there); a clip left off a body by age does not count against that body. |
| `pair` | **The closed hold as two sprites.** The lead's and the follow's joined palms are one place, within a pixel, on every frame in hold, for every pair of grown-up bodies (worst 0.8 mm apart). The follow's spot is whole pixels from the lead's at the facing each hold is made for. For the two couples the game dances, the southern sprite over the other is the better order on every frame, against one picture of both in one depth buffer; the wrong pixels are reported. |
| `sidecar`, `sheet`, `sums` | The files are what the rig makes now. |

## Owner decisions

The owner took the pick (a) on all seven questions below. Question 1 is the one that needed new work: the eight pick-ups and
put-downs above. On question 5, a 6/8 jig set is a possible later addition, not part of this kit.

1. **The bar loops start with the piece in hand.** How should the keeper get into them?
   - **(a) Chosen, and done:** add a short pick-up and put-down one-shot for each (cloth, jug, glass). The glass has two pairs,
     one for each loop that holds it (`barPullPint`, and `barPolishGlass` with the cloth).
   - (b) Cut into them while the counter hides his hands.
   - (c) Accept the pop.
2. **The couple dance.**
   - **(a) Chosen:** keep the side-by-side balance.
   - (b) Make a two-figure "couple" sprite (one mesh) for a turning waltz in hold.
   - (c) Drop the couple and keep the solo box step.
   - Later, a closed hold was asked for as well: the `danceHold*` clips, still two sprites (see "The closed hold"). The
     side-by-side balance stays as it was.
3. **Children at the bar and the fiddle.**
   - **(a) Chosen:** leave them off.
   - (b) Make child clips (arms up at the counter) and a half-size fiddle piece.
4. **Seats are 0.46–0.48 m, sitIdle's seat is 0.44 m.**
   - **(a) Chosen:** the game lifts the seated figure 1 px.
   - (b) Make the seated clips again at 0.47 m.
5. **The tune.**
   - **(a) Chosen:** keep the 66 bpm 3/4 waltz, driven by the music's clock.
   - (b) Add a second set at a livelier 6/8 jig (about 110 bpm) for busy nights.
6. **The door leaf.**
   - **(a) Chosen:** the game turns a leaf mesh by `angle_deg` each frame.
   - (b) Bake the leaf as sprite states per facing (about 7 a door).
7. **Leaning drink at the bar.**
   - **(a) Chosen:** `leanOnBar` covers it (forearm on the bar).
   - (b) Raise the counter to 1.05 m (a common pub height) and make an elbow-on-bar drink.
