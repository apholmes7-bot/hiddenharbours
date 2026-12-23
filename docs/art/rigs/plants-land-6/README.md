# Land plants, rig 6

`landPlantRig6.js` (global `LandPlantRig6`) draws the shrubs, ferns, wildflowers and grasses of the land, and the pieces they
make when they grow together: thickets, mats, drifts, meadow and wet stands. It stands beside plant rig 5.1
(`docs/art/rigs/plants/`), which is not changed.

Nothing here has been run in the game. Every picture and number comes from Node.

## The audit: what rig 5.1 looks like today

`proofs/1-audit-<season>.png` shows all 36 land plants of rig 5.1 on the game's ground, beside a pass 6 birch and spruce and a
rig 12 villager (summer and winter also at 4x).

- **Shrubs.** The tall ones are bundles of dark poles with small leaf puffs at the top. At 1x the eye reads poles, not leaves.
  The trees beside them have a few large lit masses; the shrubs have none.
- **Tone.** In summer 24 to 71 % of a woody plant's pixels are darker than brightness 62. They sit in the grass as holes.
- **Six heaths, one sprig.** Sheep laurel, rhodora, huckleberry, leatherleaf, sweet gale and sweet fern cannot be told apart
  at 1x in summer. Only autumn colour separates two of them.
- **Flowers.** Two to four sticks with a dab. A lupin is three thin spikes, and nothing says "lupins along the lane".
- **Grass.** Thin lines from one point. Each tuft is a star on the ground, and no number of them makes a field.
- **Speckle.** Up to 35 % of pixels have no neighbour of their own colour (lupin 35, blueberry 33, goldenrod 31).
- **What works and is kept.** True sizes, the light, the seasons' order, the winter idea of bare stems with the dogwood red.

## The gate

`proofs/2-gate-*.png`: rig 5.1 above, rig 6 below, same light. `proofs/3-lane-old-summer-noon.png` and
`proofs/3-lane-new-summer-noon.png`: one lane edge about 20 m wide, same spots, first rig 5.1, then rig 6.
