# Finnigan’s Landing · exterior studies

![South-east waterfront in daylight](proofs/waterfront-day.png)

[Region design, berth dimensions and piece budget](../../../design/main-port-city.md)

| Plate | Native | Nearest-neighbour enlargement |
|---|---|---|
| Harbour chart | [1 metre per map pixel](proofs/region.png) | [4×](proofs/region-4x.png) |
| South-east waterfront, 14.00 | [1×](proofs/waterfront-day.png) | [4×](proofs/waterfront-day-4x.png) |
| Same placements, 22.30 | [1×](proofs/waterfront-night.png) | [4×](proofs/waterfront-night-4x.png) |
| Spindle Row and two Nine Mile Creek shops | [1×](proofs/shopping-block.png) | [4×](proofs/shopping-block-4x.png) |
| Hotel, Exchange and chapel with figures | [1×](proofs/landmarks.png) | [4×](proofs/landmarks-4x.png) |
| All nine new exterior studies, with footprint labels | [1×](proofs/kit.png) | [4×](proofs/kit-4x.png) |

The south camera sits at 40°. A metre across the picture is 32 native pixels. A metre away from the camera is foreshortened by sin(40°). The diagram above the port uses unsquashed plan metres. Its roofs indicate land use. The placement counts and walk lengths in the design note are proposals.

## What is drawn

Three shared-wall frontages use common sash, door, sign and cornice pieces. The pub has two floors above its door. Bolt House has a raised pediment and striped canopy. Kettle Stores has a cedar front with a low parapet. Soundings House stacks three sets of rooms above a portico. The Exchange carries a clock above a short slate ridge. Beacon Chapel has two narrow spires and a rose window. The freight jib, concrete quay section and terrace shade complete the study. The sectional quay repeats along the public and working waterfronts.

The base picture carries unlit lenses and dark glass. The night study uses the existing warm-glass function on window-face tags. The fascia’s letter mask has the same pivot as its day picture. The night plate adds the pavement cast from the boardwalk lamps. People, vegetation and vessels use a night grade for this sheet. Their moving shadows and navigation lights belong to the editor review.

## Sources examined

Inventory at main revision `bf8e8e2fa`. Where a kit has no numbered release, the named source at this revision is the pass reviewed. The kit folders below are siblings unless a different location is given.

| Family | Current source and evidence |
|---|---|
| City and neighbouring regions | Project operating rules, vision §5.3 row 9 and bay amendment, roadmap, both art charters, harbour geography, world map plan and scene sizing. The region Defs supply the built rectangles. The island berth and routine surveys, mainland building inventory, dealer lot and gym notes distinguish placed facilities from proposals. |
| Export, look and light | Rig README and asset manifest, art bible §§2–6, ADRs 0004, 0013, 0016, 0031, 0034 and 0042, sprite light-mask brief and lit-sign sidecar. The source for shadow direction and additive local light is in the lighting ADRs. The supplied material included street-level and elevated waterfront views, a downtown map and a wider regional map. They informed the layout; all coastlines and art here were authored separately. |
| Shops and homes | Main street redraw 1.0, plaza props 1.2, main street rooms 1.0. Rendered the post-office exterior from its scene variant and the chandlery through its shop bake. Compared the original shop-building contract v1 with the village-return shop copy and its flat treatment. Village-return extends through phase 5, including outbuildings. Rendered the shared lifecycle framing phase through a wharf building. |
| Waterfront | Wharf buildings pass 2, wharf modules pass 2, marina sources manifest v1 plus gangways, shipyard adapter 1.0. Rendered a working shed from the same family as the cold store, a yard shed, the recreational float and its gangway. Reviewed the older wharf building and tile kits under docs/art; rendered the original quay tile. The older small sheds supply scale and weathering references. |
| Larger town facilities | Fish plant and fit-out 1.1.0, community hall 1.0.0, trades 1.2.0, wholesale/homes 1.0.0, missing buildings 1.4. Rendered the plant, hall, fuel tank, boat-gear wholesaler and restaurant/bar. The cannery lofts, walk-up and terrace are existing city-scale options. |
| Streets, ground and key scenes | Set pieces 1.4.0, street-and-shore 1.0, shore 0.1; rendered their props, vehicle and shore building. Reviewed the Falls, town bridge, main street and plaza scene compositions. Road/path has an original tile kit and a later v4 route kit; rendered a tile and the v4 capital street-role plan. The shoreline overview points to the iso ground sources; rendered ShoreIso2 ground. |
| Store fronts and glass | Rendered the current store and tavern front components under docs/art/store-front. Used the current nmc-warm-glass pane treatment and plant sign lettering in the capital studies. Older default hull and turf examples contain ordered patterns. They are comparison material. |
| Fleet | The requested new-hulls-*-kit folders are absent at this revision. The actual sources are standalone hull rigs plus gameplay walk records. Compared cargo packet, rescue lifeboat, tug, side dragger, mussel boat, dory, express cruiser and expedition yacht from their renderers. The hull layout spec defines the metric contract; the boat Defs supply gameplay lengths and drafts. New design cells use the existing material ramps. |

The current key scenes supply three specific precedents. The bridge keeps the public boardwalk readable below a traffic crossing. The plaza puts deliveries behind the shops. The plant has a public door and a separate intake side. Those arrangements carry through to the far-bank bridge, Spindle Row and the terminal.

## Reproduce the plates

From the repository root, with Node, Python, Pillow, DejaVu fonts and the repository’s LFS art available:

```sh
node docs/art/rigs/main-port-city-kit/render.cjs /tmp/landing-cells
python docs/art/rigs/main-port-city-kit/sheets.py /tmp/landing-cells
python docs/art/rigs/main-port-city-kit/chart.py
```

The plant-kit host registers the new metric models in memory. The scratch directory receives the cell pictures, projected pivot, window counts and sign/lamp anchor records. Only the review plates are written under proofs. Base art, night composites and annotation have separate jobs. Enlarge the finished plate once with nearest-neighbour sampling for 4×.

## Local import sequence

1. Start with the dated city plan and the chosen extent. Block out the coast, the point, the pocket bay and the three depth bands for leisure craft. Sweep the tanker and deep-keel sloop from the mouth to the berth at spring low, then check the service faces and shore steps separately.
2. Bake the approved south-view building bays, skyline pieces, jib and quay at 32 PPU. Preserve the centre-on-ground pivot, point filtering and model footprint. Use shared atlas cells for the long facades and quay. The large proof pictures are for review.
3. Place the street and shore pieces. Check that a worker can get from the quay to a shop without walking through a vehicle gate. Seat the gangway on its moving float, leave turning room at the breakwater head and keep the low bridge clear of the freight route.
4. Give occupied windows and fascia letters separate same-pivot overlays. Wire fixture anchors to the existing lamp kinds and schedules. Check the front-catch and back-rim channels and dynamic shadows with a moving lamp. Keep the pilotage lights distinct from the town lights.
5. For the walkable phase, fit doors, rooms, berths, vendors, guest rooms, crew stations and road connections. Profile the packed colour and lighting atlases on the target hardware.

The proofs establish layout and scale. Docking, walk times on the final streets, moving water, bridge clearance, signs in fog, texture residency and scene performance require the local editor. No Unity editor, GPU or C# toolchain was available here. The game and its tests were not run.
