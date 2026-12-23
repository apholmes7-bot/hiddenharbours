# Working deck barge | fleet reference

Read against intake 86bd921db50 and bake b630f947457, including the later lamp fittings on 5bd701df67. Both use one independent boat rig with the same renderer and registry protocol.

| Contract | Harbour tug | Rescue lifeboat |
|---|---|---|
| Rig in docs/art/rigs, global, hull key | harbourTugIsoRig.js, HarbourTugIso, harbour_tug | lifeboatIsoRig.js, LifeboatIso, coast_guard_lifeboat |
| LOA × beam, metres | 22 × 8 | 14.6 × 4.3 |
| 32 px/m, 40° overhead, plan × sin 40°, vertical × cos 40° | 864 × 720 pivot 432,440 | 592 × 496 pivot 296,290 |
| Eight preview headings advertised N NE E SE S SW W NW | Actual rig CCW from north. Mesh rotates continuously | Same. Mesh Visual has no sprite facings |
| Paint | Harbour Red oxide, cream, buff, black boot, taupe non-skid, steel, rope, rubber | Rescue Red, contrasting house and band, same working materials |
| Shade and perimeter | OKLCH paint ramps, normal dot normalized (-.42,.72,.52) × 3 + 2.7 + face bias, flat tones | Same. Both disable the #140f0c perimeter by default, outline true for comparison only |
| Floating geometry in metres from keel, DWL / deck / sealed half width / wake aft | 1.6 / 2.5 / 4.51 / 10.6 | 1.4 / 2.35 / 2.43 / 7 |
| Navigation draught in BoatHullDef | 4.2 m | 3.7 m |
| Water and reflection | RestingDraftMeters sets mesh immersion. The facet water pass handles the reflection and tide rides the picture | Same. No reflection sprite or plan displacement |
| Walk | towing_deck, side decks, raised forecastle, house, bridge and below | recovery well, side decks, cabin, bridge and upper station |
| Working points | anchors.tow winch, hook, bow, sternLead, streamEnd, bowLead, pudding. Six paired bollard positions plus capstan | anchors.tow post and reel. Bow samson post and six cleats |
| Lamps | wheelhouse sides, stern rail, mast, towing gear. Mesh Lamps and shared BoatLampFittings | wheelhouse sides, stern, mast and searchlight. Shared flush house mounts |
| Import | HullMeshFleet key harbourTug, stem HarbourTugIso | coastGuardLifeboat, CoastGuardLifeboatIso |
| Selectable data under Assets/_Project/Data/Boats | HarbourTug.asset boat.harbour_tug | CoastGuardLifeboat.asset boat.coast_guard_lifeboat |

Both use byId(hull).faceList({}), tagged metric faces, matsFor, geometry and walk. Mesh assets use NativeFormatImporter, 32 px/m and continuous azimuth. Sprite settings where applicable are Point, no compression or mips. RigMeshAssetBaker writes HullMeshes/<stem>HullMesh.asset and imports Decks/<stem>.asset and optional Interiors. Visuals/<stem>.asset (Variant Mesh, sort 1) links them to the hull Def. HullPaintSchemeBaker registers PaintSchemes. Powered hulls also have FuelSpeed and Voyages data. Def ids and GUIDs enter the identity ledger. Fleet registration alone does not sell a hull.

Generate gameplay/<rig stem>.<key>.walk.json with tools/rig-recipes/hull-walk.mjs. Schema hidden-harbours/hull-walk@1 carries LF SHA256, cell pixels, dimensions in metres, +x starboard, +y forward, +z up from keel amidships. Tags identify levels and roles. Walk areas are CCW centre polygons inset for 0.23 m radius, holes, z or ramps, step tolerance 0.34 m, spawn and cut. House, anchors, interact, cleats, washboards, exclusions, rock (degrees, pixels, seconds) and qa complete the contract.

Choose 18 × 6 m with 0.8 m drawn draft and 2.10 m navigation draught at the fleet ratio. NineMileCreekMainland packs the wall by hull length and adds 0.5 m per end. Reserve at least 19 m plus end fittings, longer than the 12.9 m player reserve. The short hull leaves room to turn in the 60 m basin. Use the berth trench at low water because the surrounding -1.6 m bed can dry.
