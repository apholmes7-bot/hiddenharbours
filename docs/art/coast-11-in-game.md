# Coast 11 in the game

## Region coverage

Only St Peters wears the drawn coast: its cliff faces, shore floors, shore rocks and banks. Every other region keeps what it had, under its own names in `Assets/_Project/Art/Terrain/ShoreV1/`:

- `Faces/` and `Coursed/`: the cliff faces of Nine Mile Creek's 26 walls, with `CliffSkin_BoardBeddedV1` and `CliffStyle_BoardCoursedV1`.
- `Rocks/`: the three rock sheets the creek uses.
- the nine shore floors (Shelf, Ledge, Rockweed, Eelgrass, Irishmoss, Shingle, Talus, Musselbed, Oysterreef) with their light maps, and two recipes that pack them. A tile that is not there comes from `Art/Terrain` (the recipe's `rest`).

`TerrainArrayAssets.DetailRecipeFor` and `RelightRecipeFor` say which set a region wears.

The two kinds of face are not drawn alike. The old ones hold each texel twice, so Nine Mile Creek's mix shows every second one (`BaseFaceTexelScale` 2). The drawn ones hold one texel a pixel and must be shown whole, at scale 1: at 2 every second row and column of the drawing would be left out. `CliffFaceMixTests` holds every mix to that. To give a region the drawn coast, point its scene at `Art/Terrain`'s recipes, faces and rocks, its mix at `CliffSkin_BoardBedded`, and set the scale to 1.

Cumberland, Rice Point and East Water have no cliff walls. New walls there need authored profiles and placement.

## One file for each region

The shore tools hold no region's numbers themselves. `docs/art/rigs/coast-11/regions/<name>.js` holds them: the size and corner of its maps, the range of its heights, its scene, its files, and the hand-made list of banks, edges, walls and ground. `--region <name>` picks one, and St Peters is the one used when none is named. A region without a terrain plan sets `plan: null`.

## The drawn shore of St Peters

One list places everything: `docs/art/rigs/coast-11/places11.js` measures the banks, turf edges and wall lines on the island and writes `StPetersBanks.json`. Two commands turn the list into the game's files:

- `node game11.js` writes the bank pictures (`Assets/_Project/Art/Terrain/ShoreBanks/`) and their places, turf edges, walls and blocked runs (`Assets/_Project/Data/Terrain/StPetersRocks/ShoreBanks.json`).
- `node game11.js --ground <dir>` writes the ground under and beside them (`Assets/_Project/Data/Terrain/StPetersShorePaint.json`). `<dir>` holds the six splat maps as the terrain plan paints them without this layer. `StPetersShorePaint` lays the cells over the plan's paint, so after a change write the maps again (Hidden Harbours, World, Terrain Plan, Write maps).

`node checks11.js` checks the drawings, the list and the paths over them.

In the scene the banks are one object, laid by the ShoreBanks step of the layer refresh (`StPetersLayerRefresh.RunShoreBanks`). The walls of the light's head are the wall Defs 079 to 146, laid by the CliffWalls step. The finds at the foot of the head move with the KeyScenes step. Each step gives the same scene text when it runs twice.

A wall that meets a drawn bank ends there without a taper: its end point is in `WallStops` of the mix. Rock banks that stand in or at the sea show in calm water. Soil banks, steps and turf edges are ground to the water and do not.

## St Peters mix

CliffFaceMixPlatesPlayTests.CoastEffects rebuilds the wall after each group at (106, -71), noon at low tide. The camera and clock are fixed. Water and weather animation can still differ. CoastSurvey repeats the camera stations, including winter. Set HH_CLIFF_MIX_PLATES to the destination directory.

| Setting | Previous | Selected | Fixed camera observation |
| --- | --- | --- | --- |
| LedgeTierCount | 3 | 0 | Removes extra long horizontal strokes across the painted beds. |
| LedgeTierShadeRows / LedgeTierShadeTiers | 4 / 2 | 2 / 1 | Dormant at zero tiers. No independent visible difference. |
| TideMarkTexels / TideZoneShare | 2 / 0.35 | 1 / 0.2 | Biggest improvement at low tide. Fewer rungs across the dark foot, still visibly wet. |
| ButtressPitchTexels | 112 | 0 | Removes regular shaded columns. The faces supply the vertical breaks. |
| FaultCrackShare | 0.35 | 0 | Fewer dark chips on the blocks. |
| FaultThrowTexels / FaultSlideTexels | 1 / 2 | 0 / 0 | Subtle. The bed edges align better. |
| LedgeSaturationKeep / LedgeContrastKeep | 0.8 / 0.85 | 1 / 1 | Little difference on the wet east ledges. The shelf by the pier remains grey. |
| BlendMetres | 6 | 0 | A hard red to tan change. |

Keep JointSpacingTexels at zero and FaceRampFootShare / FaceRampDeepShare at 0.35 / 0.25. The rough brow and toe, sun, shadow, weed and water remain in place. The winter pass samples the upward normal and the next row only under snow cover. It affects cliff faces. The separate sprites still use the tidal material.
