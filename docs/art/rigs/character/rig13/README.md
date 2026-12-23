# Character rig 13

Rig 13 extends rig 12 (12.4). It is the same skeleton, the same camera, the same twenty saved build fields and the same clips, with new hair, faces,
bodies, clothes and footwear, a new walk, and new things for people to do. This folder is a proposal beside rig 12 and rig 10.3: the game reads neither
it nor anything in it yet.

> Status: work in progress. The gate (three people, finished) is `renders/gate/`. What is done and what is left is at the end.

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
- **Faces**: each eye is one pixel wide and two tall with skin between and outside, so two eyes read on all nine skins with no outline. Three steppers
  (eye height, eye spacing, mouth height), three places each, sit beside the saved build.
- **Bodies**: thighs, knees, calves and ankles have their own widths; a woman, a man, an elder and a child differ in shoulder, waist and hip in the
  mesh only. The bones, the sockets, the seat heights and the feet on the ground are rig 12's.
- **Footwear**: rubber boots, work boots, shoes, sneakers and two coloured rubber boots for children, chosen by the clothes unless a person says otherwise.
- **Skirts** hang from the hips and go with the legs: no leg pixel in front of a skirt in any walk frame.
- **Backs**: hoods have a point, a seam and a rim; oilskins a yoke and a split; overalls, aprons, coats, vests and jumpers a marker each.
- **The walk** keeps rig 12's frames, period, speed and stride, so nothing else has to change. The heel peels up, the foot swings low, the hips and
  shoulders answer each other, the arms swing late from the shoulder. Elders and children have their own.
- **A quarter turn** on the spot to either side, with two real steps and the heading stated on every frame.

## Load order

`tools/load.cjs` has it: rig, castPalette, keyed, stow, tavern, tavernHold, closing, life, helm, dance, work, then **poses last**, then weather and people.

## Judged hard: the gate

At 1x, side by side, these are what tell rig 13 from rig 12: hair with an edge that is not a circle, a face with two eyes in it, footwear with a colour,
a walk with a low knee and a trailing toe, a skirt that moves. What still reads wrong at the gate:

- **The darkest skin is still the weakest face.** On `ebony` the eyes are ink on near-ink. A light eye glows and was turned down before, and the skin may not be
  lifted, so the face reads by the lit cheek and nose and not by the eyes. At 1x from the south it reads as "a face", not as an expression.
- **The kerchief is a little like a bucket** from the south and north; the knot at the nape saves it from behind.
- **A mouth is two pixels.** A smile and a flat mouth can be told apart at 4x, not at 1x.
- **The skirt's middle panel changes tone** as it swings. It reads as a fold, but a slow eye will see it flicker.
