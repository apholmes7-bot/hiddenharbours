# Finnigan’s Landing · exterior studies

![South-east waterfront in daylight](proofs/waterfront-day.png)

[Region design, berth dimensions and piece budget](../../../design/main-port-city.md)

| Plate | Native | Nearest-neighbour enlargement |
|---|---|---|
| Harbour chart | [1 metre per map pixel](proofs/region.png) | [4×](proofs/region-4x.png) |
| South-east waterfront, 14.00 | [1×](proofs/waterfront-day.png) | [4×](proofs/waterfront-day-4x.png) |
| Same placements, 22.30 | [1×](proofs/waterfront-night.png) | [4×](proofs/waterfront-night-4x.png) |
| Spindle Row in daylight and at dusk, with two Nine Mile Creek shops | [1×](proofs/shopping-block.png) | [4×](proofs/shopping-block-4x.png) |
| Hotel, Exchange and chapel with figures | [1×](proofs/landmarks.png) | [4×](proofs/landmarks-4x.png) |
| All nine new exterior studies, with footprint labels | [1×](proofs/kit.png) | [4×](proofs/kit-4x.png) |

The south camera sits at 40°. A metre across the picture is 32 native pixels. A metre away from the camera is foreshortened by sin(40°). The diagram above the port uses unsquashed plan metres. Its roofs indicate land use. The placement counts and walk lengths in the design note are proposals.

## What is drawn

In the supplied chandlery view, the roof spans about 304 screen pixels and the figure at its door is about 43 px tall. The baked comparison roof spans 304 opaque columns. The 44 px Ginny pose stands at the corresponding door in both exposures. The inn close-up supplies the roof reference: the light changes across whole shingles, and the dark lines continue in courses from chimney to eave. The brick corner and bookshop boards supply the city references for segmental and round arches, projecting sills, striped canvas and pools of warm light over the brick walk. The chandlery and post-office colour bakes and the main-street review boards opened as PNG images in this checkout.

The principal door leaves are 1.24 × 2.33 m, matching the chandlery. At this camera that is about 40 px wide and 57 px high. The separate transom fills the space up to the main-street shop head. The two comparison shops retain their original day cells. The shops and figures stay in exactly the same places across both exposures.

| Building | Storeys and street detail |
|---|---|
| Kettle Stores | 4.20 m shop, 2.70 m upper rooms. Three capped sash windows, a green striped awning and a dormer under a cross-ridge shingle roof. |
| Bolt House | 4.20 m shop, 2.85 m upper rooms. Blue clapboard, a pair of hooded sash windows, two chimneys and a green standing-seam roof. |
| Latch & Keg | 4.25 m public room, 3.05 m upper rooms. Four arched upper windows, right-hand door, bottle display, green public-house awning and a cream-lettered fascia below a hipped slate roof. |
| Soundings House | Two 3.45 m floors in the sandstone base, a 3.90 m brick setback and a 3.20 m top floor. Setbacks expose the terraces in the front-on view. |
| Tide Exchange | Two 3.90 m floors below the hipped roof. The clock centre is 13.40 m above the ground. |
| Beacon Chapel | One open nave, 9.50 m to the eaves. Side lancets and buttresses run the length of the close. The two spires reach 31.05 m including finials. |

The chandlery gives the roof calibration. Its 7.00 m building depth, 0.35 m eave and 2.40 m rise give a 3.85 m run and a 2.64 m drop from ridge to eave. At 40° and 32 px/m, that near slope projects to **144 px**, against **118 px** for the 4.80 m wall, a ratio of **1.22** before eave occlusion. In the bake the roof and fascia together occupy roughly 160 rows. Every shop uses the same camera and world units. Kettle’s roof turns its ridge along the street, Bolt’s standing seams follow the pitch away from its central ridge, and the public house has four roof planes. The short rear pitches use continuous laps where staggered shingle joints would collapse to isolated pixels.

The five villagers come from the original idle sheets for Ginny, Nan, the packer, the skipper and the deck boss. They retain their native poses and heights. Ginny’s three-quarter pose measures 44 opaque pixels from hat to soles. A 1.80 m standing reference projects to 44.1 px vertically at this camera angle (57.6 px before projection). Ginny stands beside the chandlery on Spindle Row and beside the chapel on the landmark plate.

All façades face south, with the same fixed 40° camera. The town parcels run north–south and east–west on the chart. On the waterfront sheet all three shop thresholds share a street grade with the hotel entrance, with a native villager beside each. The hotel is four storeys and each shop is two.

The shopping sheet shows 14.00 and 20.45 in one view. Lit glass uses stepped amber and cream tones, with dark sash bars and unoccupied rooms. Selected blinds obscure only the upper part of the glass. The two sign lamps on each shop light nearby surfaces according to distance in metres. Street lamps brighten the pavers and the kerb in the proof composite, allowing joints and brick colours to show through. The base colour cells carry no lamp pools. Bright hotel rooms, half-drawn blinds and dark guest rooms group by floor. At the plant, the lobby and active work areas stay lit, idle clerestory bays are dark and one office blind is drawn. The Exchange clock remains the brightest fixed point on the night approach.

### Texture cost after the redraw

One uncompressed native RGBA32 colour cell uses four bytes per pixel. The table includes transparent padding as drawn. An equally sized RGBA overlay would double that column. Figure, plant and comparison-shop cells already belong to their source kits.

| Revised study | Native cell in pixels | Colour only, MiB |
|---|---:|---:|
| Kettle Stores | 318 × 401 | 0.49 |
| Bolt House | 298 × 427 | 0.49 |
| Latch & Keg | 350 × 415 | 0.55 |
| Soundings House | 787 × 674 | 2.02 |
| Tide Exchange | 662 × 669 | 1.69 |
| Beacon Chapel | 465 × 857 | 1.52 |
| Freight jib | 607 × 651 | 1.51 |
| Quay section | 392 × 222 | 0.33 |
| Terrace shade | 84 × 86 | 0.03 |
| **Nine colour cells** | | **8.63** |

For the three shops the colour cells plus full-sized overlays total about 3.05 MiB. The three landmarks with matching overlays total about 10.47 MiB. Both fit their existing allowances of 8 and 15 MiB respectively. The full kit’s **32 MiB** planning envelope includes the proposed pieces beyond these nine. Packing, sliced bays and actual residency need a local profile.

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

From the repository root, with Node, Python, Pillow, NumPy, DejaVu fonts and the repository’s LFS art available:

```sh
node docs/art/rigs/main-port-city-kit/render.cjs /tmp/landing-cells
python docs/art/rigs/main-port-city-kit/sheets.py /tmp/landing-cells
python docs/art/rigs/main-port-city-kit/chart.py
```

The street host builds the shop bays and roofs. The plant host builds the landmarks and pier pieces in memory. The scratch directory receives the cell pictures, projected pivot, window counts and sign/lamp anchor records. Only the review plates are written under proofs. Base art, night composites and annotation have separate jobs. Enlarge the finished plate once with nearest-neighbour sampling for 4×.

## Local import sequence

1. Start with the dated city plan and the chosen extent. Block out the coast, the point, the pocket bay and the three depth bands for leisure craft. Sweep the tanker and deep-keel sloop from the mouth to the berth at spring low, then check the service faces and shore steps separately.
2. Bake the approved south-view building bays, skyline pieces, jib and quay at 32 PPU. Preserve the centre-on-ground pivot, point filtering and model footprint. Use shared atlas cells for the long facades and quay. The large proof pictures are for review.
3. Place the street and shore pieces. Check that a worker can get from the quay to a shop without walking through a vehicle gate. Seat the gangway on its moving float, leave turning room at the breakwater head and keep the low bridge clear of the freight route.
4. Give occupied windows and fascia letters separate same-pivot overlays. Wire fixture anchors to the existing lamp kinds and schedules. Check the front-catch and back-rim channels and dynamic shadows with a moving lamp. Keep the pilotage lights distinct from the town lights.
5. For the walkable phase, fit doors, rooms, berths, vendors, guest rooms, crew stations and road connections. Profile the packed colour and lighting atlases on the target hardware.

The proofs establish layout and scale. Docking, walk times on the final streets, moving water, bridge clearance, signs in fog, texture residency and scene performance require the local editor. No Unity editor, GPU or C# toolchain was available here. The game and its tests were not run.
