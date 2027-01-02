# Carried things 1

What the own lot and the dory still had no picture of. 32 px to the metre, the lot kit's frame and the lot kit's manifest, no Unity run yet.

- `node bake.cjs` writes `sheets/`, `sheets/manifest.json` and `pieces.json` (squares, free squares, solid, grips).
- `node sheets.cjs <folder> [name]` writes the review pictures: loads, tools, tub-scythe-buck, locker, ice-box-aboard, ice-box-place, ice-box-in-hand.
- `lib/things.cjs` the pieces, `lib/small.cjs` what lies in the loads, `lib/icebox.cjs` the ice box's lid, `lib/held.cjs` shovel and hatchet in the hand.

## Loads
Set down or carried it is one picture; its origin is the middle of its under side. Carried, the middle is 0.37 m ahead of the feet and the grips are at the height of the palms.
`CropCrate` empty, potatoes, carrots, cabbage, radishes. `EggBox` empty, few, full. `FirewoodArm`, `SaltedFishArm`, `DriedFishArm`, `HatchetLaid`.

## Taking the lot kit's places
`OldScythe` and `SawBuck` have the lot kit's cell and pivot and take its sheets' places. The scythe's two grips are 0.27 m lower. The saw hangs on the buck in `empty`, `stem` and `sawn`; `_nosaw` is for while somebody has it (sawStart from frame 7, until sawStop frame 19).
`FishTub` takes the place of `storeSalt` in the row FishTub, with the same four states.
`held(name, tool)` in `lib/held.cjs` takes the place of `held` in the lot kit's `bake-work.cjs`, same call.

## The ice box
It is catch-storage-1's deck tray: `DeckTray_Lid` shut, the other `DeckTray_*` sheets open. New is only the lid when it is off: `DeckTray_LidLeans` against the tray, `DeckTray_LidOff` in two hands or lying down.
The tray is alike from both sides, so the leaning lid serves both: bow side cell k, stern side cell (k + 4) % 8. `over` in the manifest says whether it goes over the tray's picture. Opened on the side away from the eye it never hides what is in the box.
In the dory it stands across, between the thwarts, its middle at (0, -0.14).

## Gear locker
0.60 x 0.60 m on the floor, 1.80 m high: `shut`, `open`, `openFull`.
