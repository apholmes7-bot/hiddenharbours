# Painted ground

Run `python tools/ground-10/paint.py StPeters` from the project root. Substitute NineMileCreek, Cumberland or RicePoint for its own step. Python 3 with Pillow and NumPy reads the source grids and prints dominant-slot shares above mean sea level. Height means an unpainted cell classified by the shader. Add `--verify` to compare every byte without writing. A fresh derivation of the underlying plan should be followed by this step.

The resource is a base64-encoded gzip stream of one byte per half-metre cell, south row first. Zero keeps the source. Other cells have the slot in the upper six bits and a one-based index into 48, 128, 255 in the lower two. The terrain renderer loads this R8 layer and shares it with the desktop shallows floor through WriteLook. Shoreline derivation, terrain-plan checks and plant data still read the original grids. The loader uses the source SplatA asset name, so a scratch texture with a different name is independent.

## Consumers

| Reader | Input and effect |
|---|---|
| Footsteps and prints | GroundZoneSources queries StPetersPlantGround. The payload, shore fallback and earlier zone indices stay fixed. Future authored woodsfloor and heath map to grass and tilled to dirt. |
| Planting | StPetersPlantGround.Sample reads PlantFieldGroundData runs, including 255 exclusions, plus height. No new material bits are written. |
| Clams and holes | ClamDig uses TidalExposure over ITidalTerrain. LiveDugHoleGround reads tide and height. No exposed-cell or inventory gate changes. |
| Walking and NPC paths | TidalWalkability, still water, collision and authored navigation retain their inputs. No collider, height or route changes. |
| Map | No minimap reader of the renderer layer. No chart data changes. |
| Wetness | TSA_Wet still uses true elevation and live water level after lighting. |
| Snow | Foliage snow amount and threshold are unchanged. All three new kinds accept field snow. Seasonal ramps replace the second brown tint. Road floor coverage uses the existing road treatment. |

The two road runs use `node tools/nmc-roads/bake-chunks.cjs Assets/StreamingAssets/RoadFloor/StPeters --village`. Keep the capacity in StPetersSplatARoads.json equal to the number of chunks. The existing Nine Mile Creek road bake uses its ordinary command without the flag.
