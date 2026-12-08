# Acadian tree rig, pass 6: stepped light, a year of states, the game's own shadow

A proposal beside the live pass. **Nothing in the game reads these files.** Pass 4 (`treeIsoRig4.js`) is what the
game bakes from and is untouched; pass 5 (`treeIsoRig5.js`) is the earlier three-species proposal and is untouched.

    ../rigs/treeIsoRig6.js                       the rig → globalThis.TreeRig6 (plain JS, no imports)
    ../rigs/_treeBake6.js                        the bake harness → globalThis.TREE_BAKE6
    ../rigs/gameplay/trees/treeIsoRig6.*.json    one sidecar per species (cell, pivot, canopy, year, ramps)
    checks/run.js                                the checks, the sidecar writer, the checksum writer, a Node bake
    checks/render.js                             the proof sheets and the pass 4 audit sheets
    checks/out/                                  what the checks printed
    proofs/                                      proof sheets at 1x and 4x nearest-neighbour
    audit/                                       the live pass 4, drawn by its own code, for the audit
    SHA256SUMS.txt                               every file above

Species in this pass: **RedSpruce, RedMaple, Tamarack**, all four stages, four variants. The other seven are not
built; an unknown key throws.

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
| `_form` sheet | per shape | R: the clump centre's east offset from the trunk, 128 = on the trunk, one step = 1/8 true metre. G: the clump centre's height above the ground, same step. B: material index in the high four bits, self-shadow step (0, 1, 2) in the low four. A: the clump's turn order, 1 first to 254 last; 0 on wood. Wood writes its own pixel's east and height in half-metre steps. |
| ramp table `<Key>_ramps.png` | per species | 24 px wide, a row per state: four tones (shade, half, lit, key) for each of six materials (none, folA, folB, bark, twig, snow). |
| shapes in place of seasons | sheet names | `<Key>_<stage>_<shape>` with shape `full`, `thin`, `fall`, `bare`. An evergreen has `full` only. |
| states, year table, turn and stagger days | sidecar `STATES`, `YEAR`; `Trees6.json` | see The year below |
| wind share per state, and under snow | sidecar `WIND`, `STATES.*.wind_share` | bare 0.45, leaf-out 0.8, fall 0.75, full 1; a fully laden tree keeps half of that |
| `CANOPY` keyed by shape | sidecar | pass 4 keyed it by season group |

Changed meaning, same channel, same reader: mask R is the light BAND under the afternoon key (0, 85, 170, 255), not a
ramp; mask B is flat per clump; the normal has one value per clump face; the snow byte takes three values (64, 128,
200) plus 255 never; the albedo holds local colour only. Not produced: pass 4's packed wind word (leaf class, gap and
stamp ids in wind B, A and phase A). `TreeRig6.channel(fr, 'wind' | 'phase')` gives pass 4's lean, sway, wave, play
and depth, flat per clump, on request; pass 6 does not need the sheets, since the same numbers come out of form R, G,
A and mask B.

## The light, in plain words

**Form.** Pass 6 does not grow its own trees. It asks the live rig (`treeIsoRig4.js`, loaded first, never edited) for
the summer tree of the same species, variant and size and takes its limbs and leaf masses as they are; each pass 4
leaf mass is one pass 6 clump. So silhouette, fork, visible limbs, sky gaps, root flare and true height are pass 4's:
measured over ten height slices they agree to a pixel or two (mature maple 262 px against 263; spruce 308 against
308; tamarack 242 against 242). The bare, thin and fall shapes are the same skeleton with a twig to each leaf mass.

**Leaves.** Each clump is laid with pass 4's leaf stencils on a jittered lattice that rides the clump. A leaf is
flat: it takes the one face and self-shadow step under its centre, and may be one step darker (never lighter),
stored in `_form` blue bits 2-3. Then the no-single-pixel rule: every foliage pixel must sit in a 2 x 2 block of its
own value or it takes a neighbour's, and an overhanging leaf pixel outside any 2 x 2 block of tree is removed. The
`shapes` check fails on any single pixel of its own value; about 0.004% of foliage pixels remain as a one-pixel tab
where four clusters meet at a point. Snow on foliage follows the same 2 x 2 rule.

**Light, by side.** A clump's face directions lean hard toward where the clump sits on the crown, so a tree has one
lit side and one shaded side that follow the sun, and under-faces and clumps beneath others are a step darker.

Nothing is lit in the colour sheet. A crown is a modest number of clumps; each clump has five flat faces (top, left,
front, right, under); every pixel of a face carries that face's single normal, tilted by where the clump sits on the
crown, so the sun side of the tree is lighter as a whole. Per pixel the engine has:

- the face normal (`_normal`);
- a self-shadow step, 0, 1 or 2: how many clumps stand over that point (`_form` B, low bits). Flat shapes cast by the
  clumps above. It stays under cloud;
- the material index (`_form` B, high bits) into the ramp table;
- the clump's centre: east offset and height (`_form` R, G) and depth (`_mask` B). They are the same across the whole
  clump, so any light that depends on position (a lamp) changes in whole clumps;
- the clump's turn order (`_form` A), and the snow byte (`_snow`).

The sum: `exposure = sky x (how much the face sees the sky) x skyShade[step] + sun x max(0, normal . sun) x
sunShade[step]`, cut at three thresholds into **four bands**: shade, half, lit, key. The tone is
`ramp[state][material][band]`, times the sky's colour for that band (the shade colour in the low bands, the sun's
colour in the high ones). That is the only quantisation and there is no gradient anywhere. A lamp lifts a face one or two
bands and pulls its colour toward the lamp's own (a flat share per band, so lamp-lit foliage reads warm, not
green) by the clump's distance and facing; a clump more than half a metre beyond the trunk, seen
from the lamp, takes none. `TreeRig6.light()` is the reference: it reads only those values. It is for proof sheets,
not for the game.

## The year

States: `bare`, `bud` (red maple only: flower clusters), `leafout`, `summer`, `flush` (spruce only: pale new growth),
`peak`, `fall`. Shapes: `bare` → bare; `bud`, `leafout` → thin; `summer`, `flush`, `peak` → full; `fall` → fall.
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

## The shadow

The game draws a sprite's shadow one way: `SpriteShadow` shears the sprite's own alpha from the pivot, one flat tone.
Pass 6 bakes no shadow sheet. The shape in use is the caster, so a bare maple casts branches and a full one a mass,
and the shared cell and pivot keep the shadow on the trunk. `TreeRig6.castShadow(frame, sky)` does the same operation
for the proof sheets.

## Palette

`TreeRig6.PALETTE`: the master ramp tones the trees use plus a **tree set**, for trees only. Its greens are pass 4's
own ramp tones: one shared deep tone `t0` `#13241D`, then shade, mid and high per species (spruce `#19322C` `#284C3A`
`#506E4F`; maple `#1D3622` `#305725` `#587939`; tamarack `#2C4025` `#4D6C2C` `#789040`). Leaf colours: dark red
`#7E2A20`, red `#A8432A`, orange `#C8752E`, yellow `#C1A040`, gold `#917A2C`. No ramp uses the master buoy red,
orange or oilskin yellow, nor the old mint and lime tones. The master palette is not widened; that is decided once
all ten species are drawn. The checker refuses any ramp tone or albedo pixel off that list.
