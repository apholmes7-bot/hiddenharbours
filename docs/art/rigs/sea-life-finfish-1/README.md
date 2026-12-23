# Sea life: finfish 1

Ten finfish with a body, a tail and a fin list of their own: Atlantic cod, winter flounder, haddock, mackerel,
pollock, striped bass, Atlantic herring, rainbow smelt, Atlantic tomcod and cunner. In the water, on the deck, in the
hand, as an icon and as a field guide plate. True size: 32 pixels = 1 metre. Flat stepped tones, no outline, no dots.

What the game has to do with it, the facts and the data proposals: `docs/art/sea-life-finfish-1-intake.md`.

## Look first

| Sheet in `review/` | Shows |
|---|---|
| `gate-cod-flounder.png` | cod and flounder, today's above the new ones, on the six sea colours, caught, as icon, as plate |
| `page-<sp>.png` | the same page for each of the ten |
| `outlines.png` | the ten as black shapes, light, middle, heavy and at the large plate's size |
| `icons.png` | all ten icons at 64, 56, 40 and 18 px, nearest pixel |
| `alike.png` | cod, haddock, pollock and tomcod side by side; herring beside smelt |
| `school.png` | herring and smelt as schools |
| `strips-<sp>.png` | every clip frame by frame, rows E and S: swim, dart, thrash, shadow, roll, jump, deck, gill, tail, cradle, turn, feed |

Every sheet holds the picture at 1x and, below it, every pixel four times.

## What is here

| Path | What |
|---|---|
| `Art/finfishRig1.js` | the rig. Loads after `fishIsoRig2.js` and `coastSpeciesRig.js` and edits neither |
| `sheets/` | `Fish_<sp>[_sm or _lg]_<state>.png`: today's 300 names, and 60 new ones for `turn` and `feed` |
| `icon-cells/`, `plates/` | one 64 x 80 cell a fish; two 160 x 96 plates a fish |
| `held/<sp>.json` | the fish by its tail, as faces |
| `FinfishAnchors.json` | mouth points, in the form of `FishIsoAnchors.json` |
| `tools/` | bake, checks, review sheets. Plain Node, nothing to install |

    node tools/bake.cjs              # every file, about 40 s; --only=cod,bass for some
    node tools/checks.cjs            # last line RESULT: PASS or FAIL
    node tools/checks.cjs --today --only=cod,flounder,haddock,mackerel,pollock,bass,herring,smelt,tomcod,cunner
    node tools/checks.cjs --prove    # breaks each check's input once
    node tools/review.cjs gate       # or fish, outlines, icons, alike, school, strips

## How the rig works

`FishIso2.render`, `.renderPlate` and `.mouth` are wrapped for the ten. Everything else goes to the rigs before it, and
`render(dir, {look:'world'})` still draws the old fish. `turn` and `feed` are asked for as any other anim. The old lists
(`ANIMS`, `AORDER`, `sheetOrder`) read as before; the new states are in `Finfish1.STATES`.

A fish is an entry in `Finfish1.FISH`: its outline above and below the axis, tail edge, fins, two pairs, marks, dry
colours and wet colours, all as fractions of its length. To change a fish, change its entry and bake it.

- **Tones** follow the fish rig's law: `step = round(light x 3.0 + 2.7 + tone) + off`, on a ramp of five.
- **Pixels.** One is covered when 6 of its 16 samples are, and takes the commonest tone among them. Then lone and
  crossed pixels are tidied. No picture is ever scaled.
- **Under water** each fish has its own colours, one strength (alpha 204) and no tint by depth. The old rig mixed
  everything toward one dark blue-green, which is why fish vanished.
- **The flounder** is built like the others and rolled a quarter turn, right side up. Its back edge is at the bottom of
  the picture when its head is to the left.
- **Very small fish** (under 14 px) are at least two rows deep, a dark back over a pale side, and light runs along them as they
  swim. Herring and smelt also flash a pair of pixels.

## Held faces

`Finfish1.heldFaces(species)`, the same as `held/<sp>.json`: scale 1, metres, grip at 0,0,0; x to the fish's right at heading
north, y ahead, z up.

| Field | Meaning |
|---|---|
| `faces[].v` | four points; a triangle repeats its last |
| `faces[].mat`, `tone`, `edge` | material; steps added to the light; how far the face is pulled toward the eye, in metres |
| `faces[].twoSided` | a thin face, to be seen from both sides |
| `faces[].weight` | its vote when a pixel holds two materials |
| `materials` | five tones, dark to light, and `off` |
| `eyes`, `eyesFromPx` | points, with the way they look; drawn on a fish of 9 px or longer |
| `edge` (top) | 1 m: no inner edge line is ever wanted |

The tail, every fin and every mark have a material of their own. 104 to 193 faces a fish.
`Fish_<sp>_tail.png` is drawn from these same faces.
