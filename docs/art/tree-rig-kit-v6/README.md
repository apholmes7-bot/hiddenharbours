# Acadian tree rig, pass 6: stepped light, a year of states, the game's own shadow

A proposal beside the live pass. **Nothing in the game reads these files.** Pass 4 (`treeIsoRig4.js`) is what the
game bakes from and is untouched; pass 5 (`treeIsoRig5.js`) is the earlier three-species proposal and is untouched.

    ../rigs/treeIsoRig6.js                       the rig → globalThis.TreeRig6 (plain JS, no imports)
    ../rigs/_treeBake6.js                        the bake harness → globalThis.TREE_BAKE6
    ../rigs/gameplay/trees/treeIsoRig6.*.json    one sidecar per species (cell, pivot, canopy, year, ramps)
    checks/run.js                                the checks, the sidecar writer, the checksum writer, a Node bake
    checks/render.js                             the proof sheets and the pass 4 audit sheets
    checks/out/                                  what the checks printed
    proofs/                                      proof sheets at 1x, and 4x nearest-neighbour where the sheet is
                                                 at most 2400 px a side (the ten-species sheets are 1x only)
    audit/                                       the live pass 4, drawn by its own code, for the audit
    SHA256SUMS.txt                               every file above

Species in this pass: **all ten of pass 4's**, all four stages, four variants. RedSpruce, RedMaple and Tamarack were
built and reviewed first (`proofs/compare.png`); BlackSpruce, BalsamFir, WhitePine, WhiteCedar, WhiteBirch, RedOak and
TremblingAspen follow the same model with no rule of their own beyond colours, year and bark grain
(`proofs/compare-7.png`). An unknown key throws.

Pass 6 reads pass 4's trees, so `weatherSky.js`, `treeIsoRig4.js` and `treeMaps4.js` are loaded before
`treeIsoRig6.js` (the checks, the proof script and the bake harness do this). None of the three is edited.

## Run it (Node 18+, no packages, no Unity)

    node docs/art/tree-rig-kit-v6/checks/run.js             # every check; exit 1 on a failure
    node docs/art/tree-rig-kit-v6/checks/render.js          # proofs/*.png
    node docs/art/tree-rig-kit-v6/checks/render.js audit    # audit/*.png (pass 4)
    node docs/art/tree-rig-kit-v6/checks/run.js bake <dir>  # every sheet + Trees6.json, rest layout (add `sway` for 4 x 4)
    node docs/art/tree-rig-kit-v6/checks/run.js sidecars    # after any rig edit
    node docs/art/tree-rig-kit-v6/checks/run.js sums        # after everything else, last

After a rig edit: `sidecars`, `render.js`, `run.js` (all checks), then `sums`. The sidecars carry the rig's hash.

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
| ramp table `<Key>_ramps.png` | per species | 24 px wide, a row per state: four tones (shade, half, lit, key) for each of six materials (none, folA, folB, bark, twig, snow). |
| shapes in place of seasons | sheet names | `<Key>_<stage>_<shape>` with shape `full`, `thin`, `fall`, `bare`. An evergreen has `full` only. |
| states, year table, turn and stagger days | sidecar `STATES`, `YEAR`; `Trees6.json` | see The year below |
| wind share per state, and under snow | sidecar `WIND`, `STATES.*.wind_share` | bare 0.45, leaf-out 0.8, fall 0.75, full 1; a fully laden tree keeps half of that |
| `CANOPY` keyed by shape | sidecar | pass 4 keyed it by season group |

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
and 242 x 75 for the tamarack in both passes, to the pixel. The bare, thin and fall shapes are the same skeleton with
a twig to each leaf mass (fall keeps whole masses, thin keeps whole leaves).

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
in flat strips along its length. The trunk tapers and flares at the foot (pass 4's flare). Bark grain is pass 4's own
rule and noise on pass 4's own pixel grid, one step down or up (two down for knots and birch bands): plates on
maple, tamarack and white pine; scales on the spruces; long furrows on the oak; strips on the cedar; rare dark knots
on the smooth fir and aspen; dark bands across the birch's white bark (its trunk and limbs; its twigs stay brown);
keyed to the rest pose so the grain rides the bark when the tree sways. Wood takes its self-shadow from the same
trace where pass 4 drew wood, is two steps down where pass 4 drew leaves in front of it or where crown closes over
it within 6 px, and takes the shade of the crown above it everywhere else. Snow lies on limb tops only, never on the
side of an upright bole.

**The sum.** Per pixel the engine has the normal (`_normal`), the self-shadow step and tone step and material index
(`_form` B), the mass centre (`_form` R, G and `_mask` B, flat across the mass, so a lamp changes whole masses), the
turn order (`_form` A) and the snow byte (`_snow`). Then

    exposure = sky x (0.56 + 0.30 x up) x skyShade[shadow]
             + sun x max(0, normal . sun) x sunShade[shadow] x 0.8
             + (foliage turned away from the sun) sun x 0.40 x (-normal . sun)^0.7 x sunShade[shadow]

with skyShade 1, 0.80, 0.60 and sunShade 1, 0.70, 0.40, cut at 0.28, 0.64 and 0.80 into **four bands**: shade, half,
lit, key. The tone step moves the band: a step down always; a step up never lifts a leaf into the key band (the key
is only for leaves the sun itself reaches, so no pale leaf sits alone in the shade) and is not applied under snow. The tone is
`ramp[state][material][band]`, times the sky's colour for that band (the shade colour in the low bands, the sun's
colour in the high ones: on foliage the top two bands take the sun's colour, as pass 4's sunlit leaves do; on wood
the top one). Then the leaf edges and tips above. That is the only quantisation and there is no gradient anywhere. A lamp lifts a
mass one or two bands and pulls its colour toward the lamp's own (a flat share per band, so lamp-lit foliage reads
warm, not green), by the mass's distance and facing, never past 1.1 of the tone (so lamp-lit snow does not glare);
a mass more than half a metre beyond the trunk, seen from the lamp, takes none. `TreeRig6.light()` is the reference: it
reads only those values. It is for proof sheets, not for the game.

## The year

States: `bare`, `bud` (red maple only: flower clusters), `leafout`, `summer`, `flush` (spruces, fir and pine: pale
new growth; the pine's candles), `peak`, `fall`. The cedar has one state (its flush does not read at 1x). Shapes: `bare` → bare; `bud`, `leafout` → thin; `summer`, `flush`, `peak` → full; `fall` → fall.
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
| Black Spruce | summer 0 · flush 26 · summer 42 | 4 days | 3 days |
| Balsam Fir | summer 0 · flush 22 · summer 38 | 4 days | 3 days |
| White Pine | summer 0 · flush 20 · summer 36 | 4 days | 3 days |
| White Cedar | summer all year | | 3 days |

## The shadow

The game draws a sprite's shadow one way: `SpriteShadow` shears the sprite's own alpha from the pivot, one flat tone.
Pass 6 bakes no shadow sheet. The shape in use is the caster, so a bare maple casts branches and a full one a mass,
and the shared cell and pivot keep the shadow on the trunk. `TreeRig6.castShadow(frame, sky)` does the same operation
for the proof sheets.

## Palette

`TreeRig6.PALETTE`: the master ramp tones the trees use plus a **tree set** (`PALETTE_EXTENSION`), for trees only.
One shared deep tone `t0` `#13241D`; greens are pass 4's own (under the preview sky they grade to exactly the
greens pass 4 shows), shade, mid and high per species:

| Species | shade | mid | high | autumn |
|---|---|---|---|---|
| Red Spruce | `sp1` `#19322C` | `sp2` `#284C3A` | `sp3` `#506E4F` | |
| Black Spruce | `sp1` | `bs2` `#234237` | `bs3` `#4B634C` | |
| Balsam Fir | `sp1` | `bf2` `#265033` | `bf3` `#4E7348` | |
| White Pine | `wp1` `#213B2F` | `wp2` `#375F40` | `wp3` `#608356` | |
| White Cedar, White Birch | `cb1` `#223824` | `cb2` `#3A5A29` | `cb3` `#647E3D` | birch: yellow, gold |
| Red Maple | `mp1` `#1D3622` | `mp2` `#305725` | `mp3` `#587939` | dark red, red, orange |
| Red Oak | `mp1` | `ro2` `#2C4A23` | `ro3` `#556C37` | russet `or1` `#6D4321`, `or2` `#9B6434` |
| Tamarack, Trembling Aspen | `tm1` `#2C4025` | `tm2` `#43602A` | `tm3` `#789040` | yellow, gold |

Where pass 4's own greens for two species differ by under about 10 a channel (cedar and birch; tamarack and aspen;
the shade tone of the spruces and fir; maple and oak), they share one tone, so ten species take 21 greens, not 30.
Bark: one brown ramp for eight species, pass 4's shade grey, mid and lit browns (`#212525` `#382D24` `#6F5942`);
birch `navy` `stormG` `#7D7D77` `#C0BCAE` and aspen `navy` `stormG` `#6C7168` `#A9AB99`, pass 4's warm white and
grey-green (both darker and warmer than snow, which is blue-white). Leaf colours: dark red `#7E2A20`, red `#A8432A`,
orange `#C8752E`, yellow `#C1A040`, gold `#917A2C`. No ramp uses the master buoy red,
orange or oilskin yellow, nor mint or lime tones. The master palette is not widened. All ten species are now drawn,
so that decision is due: the tree set is 36 tones (the deep tone, 21 greens, 7 bark, 2 oak russet, 5 leaf colours);
the pale barks also use the master `navy` and `stormG`. The checker refuses any ramp tone or albedo pixel off that list.

Changed in this round: tamarack mid `#4D6C2C` → `#43602A` (summer tamarack is not lime; under the sun it grades to
pass 4's own mid green). Spruce and maple high are back on pass 4's tones (a lighter try read as pale blotches); bark is its own ramp `bk1` `bk2` `bk3` (pass 4's bark tones; it was the master tar, wood and drift); summer's second foliage ramp is now the same as the first on
every species (the lighter one read as a pale patch against the ground).
