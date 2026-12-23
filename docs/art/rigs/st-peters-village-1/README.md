# St Peters, the village: buildings, square and yards (pass 1)

A plan for the middle of St Peters and the pieces it needs, drawn as rig source: the island hall, a house of its own for the
one-man lot, what was built on to the old houses over the years, and the furniture of a square. Nothing here is imported yet;
`docs/art/st-peters-village-1-intake.md` says what the game side needs.

![Today and the plan, from the same camera](review/scene-1-square.png)

## Run it

Node 18 or newer, no packages. The scenes read the game's own pictures, so pull them first:

```
git lfs pull --include="Assets/_Project/Art/Sprites/**,Assets/_Project/Art/Foliage/Trees/**,Assets/_Project/Art/Terrain/**,Assets/_Project/Art/Resources/**"
node docs/art/rigs/st-peters-village-1/tools/extract-today.cjs   # data/today.json, read from the scene
node docs/art/rigs/st-peters-village-1/tools/build-plan.cjs      # plan/st-peters-village-1.plan.json
node docs/art/rigs/st-peters-village-1/scenes.cjs [sheet ...]    # review/*.png
```

`SPV1_CACHE=<folder>` keeps rendered sprites between runs while you work. A picture's key holds the hash of every script it could
have been drawn by, so an edit is never served stale.

## Today: an honest audit

`review/audit-1-houses-today.png` (every standing house at 1x, by day, by night and as a black shape) and
`review/audit-2-map-today.png` (the village drawn from the scene).

- **Told apart as black shapes: two of eight.** The harbour gable is itself, and the white farmhouse is the same shape, larger.
  The school, the sage cottage, the cream saltbox, the white gable, the one-man house and the red saltbox are one shape: a tall
  box with a peak and a porch. By day colour saves them; at night it does not. The one-man house is the white gable's picture.
- **The middle is bare.** In the square's view 82 % of the picture is plain grass or dirt.
- **Three buildings never moved, not two.** The brief names the white farmhouse (21, 26) and the red saltbox (25, 8). The **post
  office** also still stands at its old place, (15, 43), behind the row, while its path runs to an empty lot at (18.2, 33).
- **The white farmhouse stands on the street.** Its footprint reaches y 29; Green Row runs y 27.0 to 29.6.
- **The old hearth is under the tavern's eave**, and the Garden Path runs through the ground kept for the tavern.

## Where the brief and the repository differ

- The island already has a **fuel shed with a hand pump**, at (180.5, 4.2) by the wharf head, and a **hen house and run** in Aunt
  Ginny's yard (`island-yard-kit`). This kit draws what those do not: see the intake document.
- The **ice house** is baked and has a prefab, and stands nowhere, as the brief says.
