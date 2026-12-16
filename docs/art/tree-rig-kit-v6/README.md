# Acadian tree rig, pass 6: stepped light, a year of states, the game's own shadow

Beside the live pass. Pass 4 (`treeIsoRig4.js`) is what the island's woods are drawn from and is untouched; pass 5
(`treeIsoRig5.js`) is the earlier three-species proposal and is untouched. **Pass 6 is used in St Peters:** the game
bakes its mature sheets (`TreePass6Baker`, into `Assets/_Project/Art/Foliage/Trees6`) and draws them with the stepped
shader and the season driver (docs/art/tree-pass-6-intake.md). One pass-6 tree stands in the game: the old dooryard
apple (`AppleTree`, variant 1) on the meadow of the St Peters tavern street, in blossom, leaf, fruit and autumn at
their dates. The other ten species are baked and planted nowhere yet.

    ../rigs/treeIsoRig6.js                       the rig → globalThis.TreeRig6 (plain JS, no imports)
    ../rigs/_treeBake6.js                        the bake harness → globalThis.TREE_BAKE6
    ../rigs/gameplay/trees/treeIsoRig6.*.json    one sidecar per species (cell, pivot, canopy, year, ramps)
    checks/run.js                                the checks, the sidecar writer, the checksum writer, a Node bake
    checks/render.js                             the proof sheets and the pass 4 audit sheets
    checks/out/                                  what the checks printed
    proofs/                                      proof sheets at 1x, and 4x nearest-neighbour where the sheet is
                                                 at most 2400 px a side (the ten-species sheets, and the stages
                                                 and variants sheets drawn per state, are 1x only)
    audit/                                       the live pass 4, drawn by its own code, for the audit
    SHA256SUMS.txt                               every file above

Species in this pass: **all ten of pass 4's, and the apple**, all four stages, four variants. RedSpruce, RedMaple and Tamarack were
built and reviewed first (`proofs/compare.png`); BlackSpruce, BalsamFir, WhitePine, WhiteCedar, WhiteBirch, RedOak and
TremblingAspen follow the same model (`proofs/compare-7.png`). Rules a species has of its own, beyond colours, year
and bark grain: the twig form of its bare crown (the five broadleaves, `TWIG_FORM`), the conifer silhouettes (fir and
black spruce, `SILHOUETTE`; red spruce's looser tiers, `BEND`), three peak colours (maple, birch, oak, aspen) and the
young oak's winter leaves. An unknown key throws.

**The eleventh species, AppleTree (old dooryard apple, `Malus domestica`), is pass 6's own**: it is not in pass 4 and
pass 4 is not edited. Its form is drawn by pass 4's own broadleaf builder from a `form4` entry on the pass 6 species,
lent to `TreeRig4.byKey` in memory only (`lend4`; never to `TreeRig4.SPECIES`, so pass 4's species list, its sheets
and the game's bake are unchanged). Then `OLD_FORM` makes it old: the crown leans off the short trunk (a whole number
of px, to alternate sides by variant) and the outer limbs and their leaf masses droop by the square of their reach. Its
bare crown has its own `TWIG_FORM`: crooked, kinked spurs rising up and out along the limbs (a shoot every 4 px), the
crown's outline rounded like its summer crown, on darker bark (`APPLE_BARK_BARE`, bare and fallen). 7.2 m true, 9.2 m
crown, the trunk to the fork 0.28 of its height so a person stands under the outer boughs (which droop no lower than
0.30 of it): about 2.9 people tall and wider than tall, still the smallest broadleaf. Its crown is 14 to 16 round
leaf masses in three depths (orm4: 
P 6, one secondary per primary, two hanging, a heart), so each mass is lit on
top, mid at the side and dark underneath with a dark gap to the next, as the maple's are; its leaves are the birch's
small grain (2 x 2 clusters and up, in mixed directions), which at its size match the maple's and birch's.
Its bare twigs are fewer and spread wider (four primaries a mass, three deep), so they do not bunch. It bears: a seventh material, `fruit` (see The year). The other ten species' sheets are byte for byte what they
were before it was added.

Pass 6 reads pass 4's trees, so `weatherSky.js`, `treeIsoRig4.js` and `treeMaps4.js` are loaded before
`treeIsoRig6.js` (the checks, the proof script and the bake harness do this). None of the three is edited.

## Run it (Node 18+, no packages, no Unity)

    node docs/art/tree-rig-kit-v6/checks/run.js             # every check; exit 1 on a failure
    node docs/art/tree-rig-kit-v6/checks/render.js          # proofs/*.png
    node docs/art/tree-rig-kit-v6/checks/render.js audit    # audit/*.png (pass 4)
    node docs/art/tree-rig-kit-v6/checks/render.js bark     # proofs/bark-before-after.png alone (needs git history)
    node docs/art/tree-rig-kit-v6/checks/run.js bake <dir>  # every sheet + Trees6.json, rest layout (add `sway` for 4 x 4)
    node docs/art/tree-rig-kit-v6/checks/run.js sidecars    # after any rig edit
    node docs/art/tree-rig-kit-v6/checks/run.js sums        # after everything else, last

After a rig edit: `sidecars`, `render.js`, `run.js` (all checks), then `sums`. The sidecars carry the rig's hash.

The `bakes` check runs the whole bake in memory (rest layout, every species, stage and shape; it writes nothing) and
holds it against the sidecars: 510 PNGs, each buffer its sheet's size, none over 2048 px, `Trees6.json` parses, and
cell, pivot, trunk anchor, rest sheet size, shapes, every sheet's size, ramp rows and tones, peak colours and ramp
table size agree with the sidecar, species by species and stage by stage. It was added after the bake threw at its
first sheet: the species loop's ramp rows had taken the name of the sheet's row count. On that version the check
fails (500 of 510 sheets the wrong size).

## The sheets (final for hand-over)

    proofs/stages-<state>.png      every stage (sapling, young, pole, mature; variant 1), a row a species that has the
    proofs/variants-<state>.png    state; and the four variants at mature. <state>: bare, leafout, summer, peak, fall,
                                   snow (a deciduous tree bare and an evergreen in summer, under 0.8 cover, on snow)
    proofs/sway.png                four sway frames (wind 0.8) in summer | bare | snowed, a row a species
    proofs/seasons.png             a tree through its year, the turn half way, the extra peak colours, snow
    proofs/light.png               dawn, noon, sunset, storm, night, night with a lamp (and bare under the lamp)
    proofs/hillside-*.png          the five hillsides and the turn day by day
    proofs/shadow.png              the game's sheared shadow and the root-flare seat, three suns
    proofs/bark-before-after.png   each trunk at 3x, before and after the quiet grain, noon and sunset
    proofs/channels.png            the baked sheets of one tree
    proofs/compare.png, compare-7.png   pass 4 | pass 6 colour sheet | pass 6 lit, one sky

The sway sheet shows what the wind shares do (crown top, sway range between frames at wind 0.8, mature variant 0):
the maple 9.9 px in summer, 5.1 bare, 2.5 bare under full snow; the oak 8.0, 3.2, 2.3; the birch 14.6, 5.5, 3.2;
the red spruce 11.5 in summer, 5.7 under full snow; the white pine 18.2 and 8.9. A laden evergreen keeps half its
sway (`SNOW_WIND` 0.5); a laden bare tree a quarter or less. (Measured with a scratch script, not a check.)

## What is kept from pass 4 (the contract)

PPU 32; bake scale 0.6 of true height; one view, three-quarter from the south at 40 degrees; the pivot on the
trunk-foot column (never the cell's bottom row); binary alpha, no AA, no keyline; species keys; stage keys and
factors; true heights, crowns and trunk diameters; four variants; the mask order R key light, G back rim, B depth,
A coverage; view-space normals R x, G y-up, B toward the camera; the snow byte (cover x 254 at which a pixel turns);
the rest sheet of four variants in one row. `checks/out/contract.txt` compares each against `TreeRig4`.

Cells and pivots are new numbers under the same rule, as they were in every earlier pass, so `_TrunkAnchor` moves
(it comes out of the bake: `trunkAnchor` in `Trees6.json`, `trunk_anchor` in the sidecar).

## What is added (every addition; old readers still work)

| Addition | Where | What it is |
|---|---|---|
| `_form` sheet | per shape | R: the leaf mass's centre, east offset from the trunk, 128 = on the trunk, one step = 1/8 true metre. G: the mass centre's height above the ground, same step. B: material index in bits 4-7, tone step in bits 2-3 (0 none, 1 one down, 2 two down, 3 one up), self-shadow step (0, 1, 2) in bits 0-1. A: the turn order, 1 first to 254 last; 0 on wood. Wood writes its own pixel's east and height in half-metre steps. |
| ramp table `<Key>_ramps.png` | per species | 24 px wide, a row per state, then a row per extra peak colour of each state it changes (`peak/2`, `fall/2`, `peak/3`, `fall/3`; `TreeRig6.rampRows`): four tones (shade, half, lit, key) for each of six materials (none, folA, folB, bark, twig, snow). |
| `rampRows`, `peakVariants`, `peakPick` | `Trees6.json` contract | the ramp table's row names; how many peak colours a species has (1 or 3); the rule that picks one from the tree's number |
| shapes in place of seasons | sheet names | `<Key>_<stage>_<shape>` with shape `full`, `thin`, `fall`, `bare`. An evergreen has `full` only. |
| states, year table, turn and stagger days | sidecar `STATES`, `YEAR`; `Trees6.json` | see The year below |
| wind share per state, and under snow | sidecar `WIND`, `STATES.*.wind_share` | bare 0.45, leaf-out 0.8, fall 0.75, full 1; a fully laden tree keeps half of that |
| `CANOPY` keyed by shape | sidecar | pass 4 keyed it by season group |
| `frame.chain`, `frame.hung`, `frame.cutWood`, `light().band`, `light().base`, `light().lamp` | rig JS only (not baked, nothing reads them in the game) | the limb chain of each wood pixel (segments of one limb share it); the leaf and wood pixels the hang step took off (nothing floats, below); each pixel's final light band, its band before the tone step (-1 off the tree), and the lamp steps it took (0, 1, 2), for the checks |
| `frame.parts[].chain`; the bark kind `seam`; the tunables `LAMP_LOW`, `LAMP_UNDER`, `BARK_SUN`, `BARK_SUN_DIM`, `BARK_SUN_UP`, `FEED_MIN`, `FEED_BEND2`, `FEED_KINK`, `FEED_FORK`, `SNOW_MAIN`, `SNOW_MAIN_UP`, `SNOW_MAIN_GAP`, `SNOW_MAIN_DEEP`, `FORK_WEDGE` | rig JS only (the fifth note; nothing new is baked, no channel or sidecar field changes) | a wood part's limb chain (the snow finds the three thickest limbs by it); the white pine's thin bark seams; the high-crown lamp, the bark's sun side, the bent and forked feeder twigs and the main-limb snow, each described below |

Changed meaning, same channel, same reader: mask R is the light BAND under the afternoon key (0, 85, 170, 255), not a
ramp; mask B is flat per leaf mass; the normal has one value per leaf (and one per mass for the dark between its
leaves); the snow byte takes three values (64, 128, 200) plus 255 never; the albedo holds local colour only. Not produced: pass 4's packed wind word (leaf class, gap and
stamp ids in wind B, A and phase A). `TreeRig6.channel(fr, 'wind' | 'phase')` gives pass 4's lean, sway, wave, play
and depth, flat per clump, on request; pass 6 does not need the sheets, since the same numbers come out of form R, G,
A and mask B.

## The light, in plain words

**Form.** Pass 6 does not grow its own trees. It asks the live rig (`treeIsoRig4.js`, never edited) for the summer
tree of the same species, variant and size and takes its limbs as they are, and asks `treeMaps4.js` for that tree's
rest frame and takes its leaf masses and its leaves as they are. So silhouette, fork, visible limbs, sky gaps, root
flare and true height are pass 4's: mature variant 0 measures 308 x 120 px for the spruce, 263 x 176 for the maple
and 242 x 75 for the tamarack in both passes, to the pixel. The bare, thin and fall shapes are the same skeleton
(fall keeps whole masses; thin keeps whole leaves in patches, see The year).

**Bare crowns.** Pass 4's limbs run straight from the trunk to each leaf mass; in leaf they are hidden, bare they read
as sticks. So on a broadleaf each limb takes a gentle bow (its ends stay where pass 4 put them), and each leaf mass
grows its own TWIG CROWN from where pass 4's limb ends: a few primaries outward, each forking again and again into
shorter, curving twigs, clipped to the summer crown's volume (a little past it), with a short side shoot every 9 px of
limb. The bare silhouette is the summer crown's, in fine wood. Each species forks its own way (`TWIG_FORM`): the oak
wide, with fewer, longer, crooked twigs (each drawn as three pieces turned a little from each other, one fork running
on and one branching off at mixed angles, a side shoot only every 20 px, and a twig that meets the crown's edge ends
there instead of forking back in), the maple curving up into a rounded vase, the birch thin and drooping, the aspen short and upright,
the tamarack drooping with upturned tips. Twigs are one step darker than the bark and never take its lit brown. Pass
4's oak side limbs leave the fork at 30 to 40 degrees and steepen toward their masses, so bare they swept out low and
turned up, a U. Each chain of segments from the stem to its mass is now laid on one curve (`RISE`): it leaves the stem
at 45 degrees or steeper (56 at the shallowest) and spreads toward the mass, its root moving down the trunk where the
mass is too far out for that (not below 18 % of the height); a branch off it keeps its place along it. Pass 4's oak
also has two to four side limbs per tree that run back in across the crown to a mass by the stem; each rises from the
nearest wood below its mass, at 45 degrees or steeper. No other species is changed by either rule.
Twig crowns show in the thin, fall and bare shapes (under full leaf they are inside the masses).

**Nothing floats.** A tree is one piece from its foot, in every shape and sway pose. Three rules keep it so:
- **Joined limbs** (`joinLimbs`). Every limb starts on wood that leads back to the stem. Pass 4 hangs a few limbs a
  little off their parent (the oak's upper scaffolds, a leader stub at a conifer's top), and the oak's rising limbs
  carried one parent up to 17 px away from a branch on it. Nearest first, a limb starting more than 1.5 px off the
  joined wood moves its start onto that wood (its control point half as far; its end stays).
- **Feeder twigs.** A twig crown grows from its leaf mass's centre, and pass 4 hangs most masses 2 to 40 px off the end
  of their limb, the leaves hiding the gap. Bare, those crowns were tufts in the air (124 pieces, 13,484 px, over the
  400 rest frames before this fix). Where no limb reaches the centre, a feeder twig runs to it from the nearest wood,
  wood below the centre preferred; it is a twig like the rest (shown in the thin, fall and bare shapes), 0.9 px thick
  at the crown and up to 0.8 of its parent's thickness at the start. It is never a straight spoke: past 6 px it runs
  in two pieces with a bend between them (three pieces past 24 px, the second bend the other way), each bend set off
  square to its run by 0.14 of its length (0.7 to 1.3 times that), and at its last bend it forks, a second thinner
  twig running into the mass a little to the side of its centre (`FEED_MIN`, `FEED_BEND2`, `FEED_KINK`, `FEED_FORK`).
- **Hang** (in the clean-up, before it and again after it). A patch of leaves that touches nothing joined to the
  trunk falls, the wood behind it coming back, and a speck of wood cut off from the tree goes. Leaves lost against
  the last round: leaf-out maple 3.1 %, oak 3.6 %, aspen 2.9 %, birch 1.7 %, tamarack under 0.1 %; fall at most 0.5 %;
  the young oak's winter leaves 7.7 %; full crowns under 0.1 %.

The `joined` check: 1,600 frames (every species, stage, variant and shape, four sway poses), 0 pieces of the tree
apart from the piece at its foot; 0 limbs starting more than 1.5 px off the wood before them.

**Conifer silhouettes.** Pass 4's three spruce-like trees are pushed apart, each the way pass 4 already leans: the
balsam fir is a smooth, dense cone (the notches between tiers and the holes in the crown filled with the dark between
leaves) with a narrow filled spire on top; the black spruce is narrow with a club top (its top 22 % filled and two
pixels fuller each side); the red spruce keeps pass 4's looser tiers, each tier's own facing leading its light.

**Leaves.** Every leaf of pass 4 is a leaf of pass 6, at the same place, moved with its mass by the wind. A leaf is
flat: one normal and one self-shadow step for the whole leaf. Pass 4's leaf detail comes across as tone steps in
`_form` blue bits 2-3, applied by the lighter, never painted: a leaf's bottom row over another leaf is one step down
(its seam); a contour where a nearer floret overlaps is one step down (two on a conifer, across masses); pass 4's
tone break, leaf by leaf, is one step down or, less often, one step up; the dark between the leaves is its mass's
normal two steps down (as pass 4 draws its gaps). Then the tidy: every leaf piece holds a 2 x 2 block of itself, or it folds into its neighbour;
nothing the engine can tell apart is a single pixel (normal, material, step, self-shadow, turn order). Lines are
allowed, dots never. The `shapes` check counts both and fails on either; both are 0 on every frame.

**Leaf edges and tips.** Pass 4 shades each leaf against the sun: the edge away from the sun a step down, the pixel
nearest the sun pale. Pass 6 does the same in the lighter, from the sun the game gives, reading only the normal sheet
(a leaf is one normal, so a change of normal is a leaf's edge):

- the side away from the sun, where another leaf lies beyond it, is one step down (lit and key bands only);
- the top and the side toward the sun of a leaf in the key band is the TIP: the key tone pulled 0.28 toward the
  sun's colour (no new palette tone; warm at sunset, pale at noon);
- each only where the leaf runs on at least 2 px behind that edge, only as a line (an edge pixel needs another along
  the edge), and an edge that would leave any pixel a dot of its own tone is taken back. Not under snow.

The `steps` check lights every shape under five skies and fails on any foliage pixel that ends a single pixel of its
own tone: 0 of 289,855. With the tip, foliage shows at most five tones under one sky (wood four).

**One lit side, one shaded side.** A leaf's normal is BENT: its own facing blended with its mass's (a sphere fitted
to the mass) and the crown's. Each species has its own blend (conifers lean harder on the mass, so each tier of a
spruce and each tuft of a tamarack reads as a shelf, lit on top and shaded under). Under any sun the tree has one lit side and one shaded
side, each mass is lit on the side the sun is on, and leaves turned away from the sun still pass a little light
through (foliage only, never wood).

**Self-shadow.** Pass 4 traces a sun shadow through its own crown. Pass 6 takes that trace for five suns across a
summer day (east, south-east, south, south-west, west), weights each by how much the leaf faces it, and mixes it
with pass 4's sky visibility. Cut twice, that is the self-shadow step, 0, 1 or 2, in `_form` blue bits 0-1. It is
the same under every sun, so it carries what a sun from above always does: the shade under each tier and in the
heart of the crown. Which side is lit comes from the normals, not from this.

**Wood.** Limbs and the trunk are drawn from the skeleton. Across a limb the normal steps in fifths of its radius,
2 px at a time, with the limb's axis snapped to 16 directions, so a limb is lit on one side and shaded on the other
in flat strips along its length. The trunk tapers and flares at the foot (pass 4's flare). Wood takes its self-shadow from the same
trace where pass 4 drew wood, is two steps down where pass 4 drew leaves in front of it or where crown closes over
it within 6 px, and takes the shade of the crown above it everywhere else. Snow: see Snow below.

**Bark, one band at a time.** A trunk reads first as one lit side and one shaded side; the grain is a quiet second
read. Two rules in `light()` hold that (`checks/out/bark.txt` counts both, four skies, every species and variant):

- *Light.* Where two neighbouring bark pixels of one limb would sit two bands or more apart (a light strip skipping
  the narrow lit band, or a self-shadow edge), the brighter steps down to one above the darker. A limb is one chain of
  segments (`frame.chain`), so a trunk's segment joins are no edge. A bark pixel left alone in its band, with every
  neighbour one band to the same side, takes their band. Twigs (a pixel wide) keep pass 4's step.
- *Grain.* Grain only ever darkens bark by one step of its own ramp: never up, never two. A grain pixel beside a
  brighter part of its limb keeps that part's band, and a grain pixel left with no neighbour of its tone is dropped,
  so no stripe sits two tones under its neighbour, the lightest bark tone never touches the darkest, and grain is
  never a dot.

The grain itself is a few streaks laid along each limb's own axis (pixels counted along and across the limb, keyed to
the rest pose, so it rides the bark when the tree sways and runs along every limb, never across it). Each streak sits
in a lane across the limb and a cell along it, at a random length and place in its cell, and only some cells have one,
so there is no even rhythm (`GRAIN` in the rig):

| Bark | Species | Lane across | Streak length | Cell along | Cells with a streak | Share of bark darkened |
|---|---|---|---|---|---|---|
| plate seams | maple, tamarack | 3 px | 5-12 px | 24 px | 40 % | 7.8, 12.3 % |
| thin seams | white pine | 2 px | 7-14 px | 28 px | 30 % | 14.8 % |
| scale edges | red spruce, black spruce | 2 px | 2-4 px | 9 px | 30 % | 6.0, 6.0 % |
| long furrows | oak | 2 px | 8-20 px | 30 px | 36 % | 17.1 % |
| long strips | cedar | 2 px | 10-22 px | 32 px | 36 % | 9.8 % |
| rare knots | fir, aspen | 2 px | 2-3 px | 20 px | 15 % | 0.0, 0.8 % |
| short flat marks | birch | 3-5 px wide, 2 px tall | | 9 px | 50 % | 4.4 % |

The birch keeps its dark marks as a few short flat dashes, placed unevenly along the trunk and limbs (its twigs stay
brown). The fir shows only a short stub of trunk under its skirt (about 100 px of bark a tree), where none of its rare
knots happen to fall: its trunk is plain.

Tones each bark uses (all in the 25-tone set, none added), shade to lit; grain moves a pixel one tone to the left:

| Bark | Species | Tones |
|---|---|---|
| brown bark | red spruce, black spruce, fir, white pine, cedar, maple, tamarack, oak | `t0` `tar` `bk2` `bk3` |
| birch | white birch | `bk2` `pg1` `pa2` `pb3` |
| aspen | trembling aspen | `bk2` `pg1` `pa2` `pa3` |
| twigs | every species | `t0` `tar` `bk2` `bk2` |

**The bark's sun side.** With the sun high (its height over the view's up at least 0.5, `BARK_SUN_UP`: noon and the
afternoon, not sunset or a low dawn) and not dimmed, the sun side of each trunk and limb takes the mid and light bark
tones, one step apart, so a trunk reads round and lit at 1x and never as one dark brown with a 1 px edge: across the
limb (-1 at one edge, +1 at the other), the light tone covers a strip 0.7 wide (about a third of the width) centred
where the sun meets the bark, inside a lit strip 1.3 wide (`BARK_SUN`). The noon sun stands a little behind the
trees, so where it meets the bark from behind, the strip lies on the screen side it comes from. Self-shadow still
holds the strip down (a pixel in the half shade goes no higher than lit; in full shade, none). The quiet grain is
laid on top as before; the `bark` check still finds 0 pairs two tones apart. Share of trunk bark in the light / mid
tone at noon (before / after): red spruce 1/37 → 20/31 %, maple 1/60 → 27/43, tamarack 22/51 → 41/44, black spruce
20/35 → 44/23, fir 3/31 → 12/58, white pine 1/45 → 28/35, cedar 0/0 → 0/31, birch 50/34 → 59/26, oak 6/52 → 32/41,
aspen 25/55 → 53/33. Sunset is unchanged.

`proofs/bark-before-after.png` is each species' trunk at 3x, mature variant 0 (evergreens in summer, broadleaves bare),
before and after at noon, then before and after at sunset. "Before" is the rig at commit `0cf19795`, read with
`git show`, so `node checks/render.js bark` needs the git history (a shallow clone without that commit cannot draw it).

**The sum.** Per pixel the engine has the normal (`_normal`), the self-shadow step and tone step and material index
(`_form` B), the mass centre (`_form` R, G and `_mask` B, flat across the mass, so a lamp changes whole masses), the
turn order (`_form` A) and the snow byte (`_snow`). Then

    exposure = sky x (0.56 + 0.30 x up) x skyShade[shadow]
             + sun x max(0, normal . sun) x sunShade[shadow] x 0.8
             + (foliage turned away from the sun) sun x 0.40 x (-normal . sun)^0.7 x sunShade[shadow]

with skyShade 1, 0.80, 0.60 and sunShade 1, 0.70, 0.40, cut at 0.28, 0.64 and 0.80 into **four bands**: shade, half,
lit, key. The key band needs the sun itself: a face with under 0.30 of direct sun goes no higher than lit (no key
under a grey or a night sky). The tone step moves the band: a step down always; a step up never lifts a leaf into the key band (the key
is only for leaves the sun itself reaches, so no pale leaf sits alone in the shade) and is not applied under snow. The tone is
`ramp[state][material][band]`, times the sky's colour for that band (the shade colour in the low bands, the sun's
colour in the high ones: on foliage the top two bands take the sun's colour, as pass 4's sunlit leaves do; on wood
the top one). Then the leaf edges and tips above. That is the only quantisation and there is no gradient anywhere.

**Dim skies: night, overcast, storm.** When the sun's direct light is under 0.25 (`DIM_SUN`; blending into the day
rule up to 0.5), each face takes its band from what the sky itself gives it, so a tree keeps three steps: the moonlit
or sky-lit tops of each mass are the species' own mid tone (`sp2`, `mp2`, `tm2`, `wp2`, `cb2`), the sides `kelp`
and the undersides `t0`. The colour is the ramp tone itself, dimmed by 0.55 + 0.75 x the sky's brightness (night
x0.81, overcast x0.90, storm x0.87), with no hue from the sky: no grey, no teal, no navy. At night a tree is three
tones about a third each, brightness (largest channel) 29, 47 and 61 to 77, so 14 to 30 steps apart (it was two
tones, `#13231E` and `#1B2B23`, 8 apart, on 75 to 90 % of a tree). Overcast is each species' own greens a step down
from day (red spruce `#11201A` `#203429` `#244434`, where it was `#335142`, grey-teal). Snow keeps the sky's grade
(grey under the moon, as before).

**A lamp** lifts what it reaches one or two steps up the tree's own ramp and warms it a little (0.16, then 0.24 of
the way toward the lamp's colour, at the tone's own brightness); it never replaces a colour with its own, so a lit
spruce mass is the spruce's lit and key greens, not tan. Reach is by distance alone, mass by mass, from the lamp to
the near side of each mass (its centre less 1 true m): two steps within 0.14 of the lamp's range, one within 0.30,
none beyond, so the lit edge follows the masses, never a straight line, and there is no cut at the trunk. Nothing
whose bottom is more than 1 m above the lamp head is lit, and above the head one step at most, so the light thins
out upward. Wood is lit pixel by pixel on the face toward the lamp: two steps on a face turned to it, one on a face
side-on; a twig from any side, up its tree's bark tones (the twig ramp stops at the dark mid brown, which a lamp would
not show). Under a dim sky the lifted tone takes the same dimming as the rest of the tree, so a lit mass is its steps
up, not a pale block. Lamp-lit snow is the snow tone at 0.72, warmed: cream, not glare.

**A high crown under a lamp.** A tree whose every mass starts more than 1 m above the lamp head (the broadleaves, and
the white pine once grown) lights instead the LOWER FACES of its lowest masses, those whose bottom is within 2 m above
the head (`LAMP_LOW`): the leaves turned toward the lamp by 0.2 or more (`LAMP_UNDER`), one step, by the same reach;
two steps only where a mass hangs within a metre. The crown's lowest mass is the lowest mass height in the form sheet
(G), one number a sprite. With the lamp of the proof sheets (2 m east, head 2.5 m up, range 7 m) the rule as written
lights a mature birch's lowest masses (113 px, one step) and a pole oak's (51 px), and still no leaves on a mature
maple, oak, aspen or white pine: their lowest masses start 3.9 to 6.2 m up (1.4 to 3.7 m over the head), and those
within 2 m of the head lie past 0.30 of the lamp's range. The smaller trees, whose crowns start within a metre of the
head, are lit as before (lamp-lit leaf px, two steps / one step: maple young 311/1447, birch young 202/1469 and pole
101/472, white pine young 294/2490, oak sapling 0/1240 and young 0/2711, aspen young 0/1293). Two knobs, for the team
to set in the engine, measured together (each alone changes nothing on a mature tree): `LAMP_LOW` 4 m with a reach of
0.45 of the range for high crowns lights a mature maple 612 px, birch 335 and aspen 220, the oak and the pine still 0;
with a reach of 0.6, maple 812, birch 474, aspen 287, white pine 114, oak 0. The
trunk's near side is lit on every tree as before. `lamp` check: every species, summer and bare, 0 lit leaf pixels
redder than green, 0 on masses above the cap (high crowns: 2 m), 0 masses split by the lit edge (low crowns), and the
trunk's near side lit wherever 50 px or more of it show within a metre of the head's height; every size of the five
high-crowned trees listed. The light sheet adds each deciduous tree bare under the lamp. On the
snow-night hillside the bare tamarack drawn over the lamp's pool stands about 8 m in front of it, out of reach, so it
stays dark there.

**Sky colour.** A sky colour (the ambient, the wash, the sun's) pulls a tone to its own brightness and keeps the
tone's hue. A warm or neutral sky colour brings its hue too; a blue one brings none (`SKY_TINT` 0), and the band
multipliers of a blue ambient are neutral. So shade, dawn, overcast and night stay in each tree's own greens and
browns, darker, never navy or teal. A pale ambient lifts a tone by at most 1.15 (`SKY_LIFT`). The `hue` check fails on
any tree pixel (snow itself aside) whose blue is at least its green and above its red: eleven species, summer, bare and
peak, bare and under 0.8 snow, six skies: 0 of 2,964,306. (With a blue sky colour still bringing 0.2 of its hue, this
round's first try, the night alone gave 151,666 of 494,051: the deep tone went teal.)

`TreeRig6.light()` is the reference: it reads only those values. It is for proof sheets, not for the game.

**Single pixels on the lit result.** The `lit` check lights every state of every species (mature, variant 0), each
extra peak colour, three snow covers and the young oak's winter leaves under the afternoon sky, and counts pixels
that are a single pixel of their own final colour: foliage and snow must be 0 and are; wood is counted, not gated (a
twig's diagonal stroke is allowed): 108 of 867,891 tree px, 104 of them on bare limbs under snow (a cap's end
against bark), the rest a single
in-between tone where a hard light edge meets a limb's corner. Per species and state:
`checks/out/lit.txt`.

## The year

States: `bare`, `bud` (red maple only: flower clusters), `leafout`, `blossom` and `fruit` (the apple only), `summer`, `flush` (spruces, fir and pine: pale
new growth; the pine's candles), `peak`, `fall`. The cedar has one state (its flush does not read at 1x). Shapes: `bare` → bare; `bud`, `leafout` → thin; `summer`, `flush`, `blossom`, `fruit`, `peak` → full; `fall` → fall.
The apple's `blossom` is pale apple blossom over every mass: the shade step stays leaf green and the lit bands are a
light cool pink and the master `foam` white (folA with a thin cool rose half step, folB with a green one), so leaf shows
between the clusters and nothing reads as confetti. Its `fruit` state is the summer greens
with the `fruit` column red: a few apples (two or three a folA mass, one more on the near half of the crown; 12 to 16 a
mature tree, held there by the `fruit` check) are drawn into every full sheet as material 6, each a flat 3 x 3 or 2 x 2 cluster in the lower part of its
mass, at least 5 px apart, and wear their mass's
leaf ramp in every other state, so they show only when ripe and come and go clump by clump like any colour. No apples
on the ground: the rig has no clean ground layer for them. Peak runs yellow-green to dull gold over every mass in
uneven steps; the apple's `fall` shape keeps `fallThin` (0.30) of every mass's leaves (pass 6 only: the other species
still drop whole masses), so what is left is scattered over the whole crown. Old readers: the six-column ramp table and materials 0 to 5
are unchanged; the apple's ramp table has a seventh column (28 px wide) and its sidecar and the contract list
`materials`. The `fruit` check guards it.
One skeleton serves every shape of a tree, in one cell with one pivot, so nothing moves when the state does.

`TreeRig6.seasonAt(key, day, u)` is the function: `day` is the day of the game's 112-day year (0 = the first day of
EarlySpring), `u` is the per-tree number, 0 to 1, fixed for the tree's life. It needs nothing else. A tree runs its
species table shifted by `(u - 0.5) x stagger` days. A change of colour inside one shape runs clump by clump over the
`turn` days before the next state: a clump whose order byte is at or under `turn x 255` already wears the next ramp.
A change of shape is a sheet swap on the day. Snow is not a state: it is weather, the existing cover number against
the snow byte, on any shape.

| Species | Table (first day of each state) | turn | stagger |
|---|---|---|---|
| Red Maple | bare 0 · bud 6 · leafout 14 · summer 21 · peak 64 · fall 72 · bare 78 | 8 days | 5 days |
| Tamarack | bare 0 · leafout 14 · summer 23 · peak 72 · fall 79 · bare 84 | 6 days | 4 days |
| Red Spruce | summer 0 · flush 24 · summer 40 | 4 days | 3 days |
| White Birch | bare 0 · leafout 12 · summer 20 · peak 64 · fall 72 · bare 80 | 6 days | 4 days |
| Red Oak | bare 0 · leafout 18 · summer 26 · peak 70 · fall 80 · bare 96 (late to leaf, holds its brown leaves into winter) | 8 days | 5 days |
| Trembling Aspen | bare 0 · leafout 13 · summer 21 · peak 66 · fall 74 · bare 80 | 5 days | 4 days |
| Apple (old dooryard) | bare 0 · leafout 12 · blossom 18 · summer 26 · fruit 50 · peak 66 · fall 74 · bare 82 | 6 days | 4 days |
| Black Spruce | summer 0 · flush 26 · summer 42 | 4 days | 3 days |
| Balsam Fir | summer 0 · flush 22 · summer 38 | 4 days | 3 days |
| White Pine | summer 0 · flush 20 · summer 36 | 4 days | 3 days |
| White Cedar | summer all year | | 3 days |

**Peak colour per tree.** Maple, birch, oak and aspen have three fixed peak ramps (and the matching fall ramps),
picked by the tree's own number, `variant = floor(frac(u x 4.618) x 3)`, so a hillside is not one colour. Maple: red;
orange-red; orange with yellow. Birch: yellow; deeper gold; a late one still half green. Oak, browns only so it never
reads as a maple: russet (`tar` `bk2` `or1` `or2`); red-brown, russet with no orange high (`tar` `bk2` `or1` `or1`);
dull brown (`tar` `bk2` `wood` `drift`). No red (`e5`) on the oak. Aspen: yellow; pale yellow; gold touched with orange. The ramp table holds them as extra rows after the states
(`peak/2`, `fall/2`, `peak/3`, `fall/3`; `TreeRig6.rampRows`), and the contract adds `rampRows`, `peakVariants` and
`peakPick`.

**Leaf-out in patches.** The thin shape keeps whole leaves in whole screen cells of 9 x 7 px, so leaf-out reads as a
few flat clusters along the twigs, not as dots.

**The young oak's winter leaves.** Young and pole red oaks keep 14 % of their crown, in the same patches, as flat
brown clusters on the bare shape all winter (bare ramp `bk2` `wood` `or1` `or2`).

## Snow

Snow is weather, not a state: the cover number against the snow byte, three steps (64, 128, 200; 255 never), on any
shape.

- **Foliage, conifers above all:** a flat SHELF along the top of each leaf mass. A pixel takes snow within 2, 3 or 5 px
  (one step each) below its mass's upper outline (sky, or a mass behind), whatever its leaf; under a nearer mass's
  overhang it takes none. A shelf is level, so it is lit facing up and takes no tone step: one leaf's snow is one
  tone. What a shelf leaves of a leaf is never one pixel (it joins the shelf).
- **Bare trees, no icing:** snow lies only on the top two rows (three on a limb 6 px thick) of a limb at least 3 px
  thick that leans well out of the upright, where its top faces up, broken by a noise into short caps; and as a
  wedge in each fork (the wood where two limbs part, open above): 7 px wide at its top row, narrowing a pixel a side
  each row down, from the first cover step. The tree's **three thickest limbs** (`SNOW_MAIN`, by the limb chain's
  thickest radius) hold more: a cap from 2 px thick, on an edge facing up by 0.2 or more, in 6 px pieces of which 0.3
  are left bare, one cover step sooner, and 0.4 of the limb's thickness deep (2 or 3 px) measured ACROSS the limb, so
  on a steep limb it is a solid shape, not a 1 px line. Still never a white limb: snowed wood at full cover is 6.5 to
  10 % of a mature maple's wood, 7 to 8 % of a mature oak's (it was 3 to 5 %), 2 to 5 % of a birch's or aspen's. Each column of a cap takes its top pixel's facing
  and shade, so a cap is one flat shape two or three rows deep; snow on wood is lit facing up and takes no tone step.
  A cap's lower edge, where it sits on bare wood of its limb, is one snow tone darker (`haze` under `foam`, the snow's
  own shade), so the cap reads on snow-covered ground too; only where that edge runs on along the limb (never a dot,
  never a rim), and what it leaves of a cap is never a dot either. The engine finds it from the snow byte of the texel
  below.
  Twigs never take snow: they stay bark (the `shapes` check counts 0 snowed twig px).
- **Birch and aspen** bark and twigs go one band darker when snow lies (down to the warm dark brown, never the
  green-black deep), so they read against snow.
- **No dots** at any step: a snowed pixel needs a snowed 4-neighbour (foliage: of its own leaf; wood: wood).

## The shadow

The game draws a sprite's shadow one way: `SpriteShadow` shears the sprite's own alpha from the pivot, one flat tone.
Pass 6 bakes no shadow sheet. The shape in use is the caster, so a bare maple casts branches and a full one a mass,
and the shared cell and pivot keep the shadow on the trunk. `TreeRig6.castShadow(frame, sky)` does the same operation
for the proof sheets.

There is **no contact disc** at the foot. The cast shadow starts at the foot rows (they land where they are) and meets
the trunk. Any seat is the ROOT-FLARE SHADE: the trunk's own bottom 3 rows shifted one and two px toward the shadow
side (straight down and a little east when there is no sun to shear), clipped to 1.5 trunk widths and lopsided toward
that side, in the shadow's one flat tone. It follows the flare's own outline, so it is small, irregular and never an
oval. The `shadow` check fails on a disc, on a shade wider than 1.5 trunk widths, and on a shadow that does not meet
the trunk. The sidecars' `SHADOW.contact` says the same, and that the game's soft ground-contact pool
(`SpriteShadow.CastsGroundContact`) is expected off for trees: left on, it would put the disc back. `proofs/shadow.png`: all eleven species (broadleaves full and bare) under noon, afternoon and a low sun.

## Memory

`checks/out/budget.txt`. Pass 6 per shape: albedo, mask, normal, form + snow = 17 B/px (13 once the engine colours
from the ramp table and drops the albedo sheet); pass 4 per season with its own maps 21 B/px.

| Eleven species (pass 4: its ten) | Pass 4 | Pass 6 | Pass 6 lean |
|---|---|---|---|
| mature only (what the game imports today) | 132.87 MB | 110.62 MB | 84.59 MB |
| all four stages (what the bake writes: 591 sheets and the ramp tables) | 236.87 MB | 192.27 MB | 147.03 MB |

## Palette

`TreeRig6.PALETTE`: the master ramp tones the trees use plus a **tree set** (`PALETTE_EXTENSION`), for trees only.
The master palette is not changed. The tree set is now **27 tones** (25, plus the apple's two blossom tones) (it was 36, plus the master `navy` and `stormG` on
the pale barks). Folding it into the master is for after the night and snow fixes, as decided.

| Tones | What |
|---|---|
| `t0` `#13241D` | the deep tone under all foliage and the bark's deepest (kept off `navy`: as navy it turned 30 to 62 % of a tree's pixels blue at night) |
| master `kelp` `#243A2E` | every species' shade step (foliage) |
| `sp2` `#284C3A` `sp3` `#506E4F` | red spruce, balsam fir; black spruce's mid |
| `bs3` `#4B634C` | black spruce high |
| `wp2` `#375F40` `wp3` `#608356` | white pine |
| `cb2` `#3A5A29` `cb3` `#647E3D` | white cedar, white birch |
| `mp2` `#305725` `mp3` `#587939` | red maple, red oak |
| `tm2` `#43602A` `tm3` `#789040` | tamarack, trembling aspen |
| master `tar` `#241A14`, `bk2` `#382D24` `bk3` `#6F5942` | bark shade, mid, lit (twigs: `t0` `tar` `bk2` `bk2`) |
| `pg1` `#57524A` `pa2` `#6C7168` | pale bark: warm shade grey, mid grey (birch and aspen; deep `bk2`) |
| `pb3` `#C0BCAE`, `pa3` `#A9AB99` | birch and aspen bark, lit |
| `or1` `#6D4321` `or2` `#9B6434` | oak russet |
| `e5` `#7E2A20` `e6` `#A8432A` `e7` `#C8752E` `e8` `#C1A040` `e9` `#917A2C` | leaf dark red, red, orange, yellow, gold; `e5` `e6` are also the ripe apples |
| `bl1` `#B98E98` `bl2` `#E0C9D0` (new, the apple) and master `foam` | apple blossom: a cool rose for the thin half step and a light cool pink, with `foam` for the white. No pink existed; both lie between `foam` and a muted rose, cooler than `e6` so they never read as brick or bark |
| apple: bark `t0` `tar` `pg1` `bk3` (bare and fallen `t0` `tar` `tar` `bk2`); summer `cb2` `cb3`; peak `tm2` `tm3` `e9` `e8`; fall `tm2` `e9` `e8` | no new tone: the rough grey-brown bark is `pg1` on the turn from `tar` to `bk3`; autumn is yellow-green to dull gold, never maple orange |

Every merge, and what it costs the look (max channel change; luminance change):

| Was | Now | Change | Cost |
|---|---|---|---|
| `sp1` `#19322C` (spruce, fir, black spruce shade) | `kelp` | 11; +8 | the shade side of the spruces is a touch lighter and less blue |
| `mp1` `#1D3622` (maple, oak shade) | `kelp` | 12; +6 | maple and oak shade a touch lighter, a little bluer |
| `tm1` `#2C4025` (tamarack, aspen shade) | `kelp` | 9; -5 | tamarack and aspen shade a little darker and cooler (less yellow) |
| `wp1` `#213B2F` (pine shade) | `kelp` | 3; 0 | none visible |
| `cb1` `#223824` (cedar, birch shade) | `kelp` | 10; +3 | cedar and birch shade a little bluer |
| `bk1` `#212525` (bark shade grey) | `tar` | 17; -8 | bark shade is warm dark brown, not grey: the trunk's dark side reads brown |
| `bs2` `#234237` (black spruce mid) | `sp2` | 10; +8 | black spruce's mid is red spruce's: the two tell apart by shape and high tone now |
| `bf2` `#265033` `bf3` `#4E7348` (fir) | `sp2` `sp3` | 7; -1, -2 | fir takes red spruce's colours exactly: it tells apart by silhouette (smooth cone, spire) |
| `ro2` `#2C4A23` `ro3` `#556C37` (oak) | `mp2` `mp3` | 13; +9 | summer oak is maple green, a little lighter than pass 4's oak; tells apart by form |
| `pb2` `#7D7D77` (birch bark mid) | `pa2` | 17; -14 | birch's mid bark is aspen's grey-green, darker: birch is white only on its lit side |
| `navy` (pale bark deep) | `bk2` | 34; +14 | the birch's and aspen's dark side is warm dark brown, not navy |
| `stormG` (pale bark shade) | `pg1` (new) | 29; +18 | shade on birch and aspen bark is warm grey, not blue-grey |

No ramp uses the master buoy red, orange or oilskin yellow, nor mint or lime tones. The checker refuses any ramp tone
or albedo pixel off this list (`palette` check).
