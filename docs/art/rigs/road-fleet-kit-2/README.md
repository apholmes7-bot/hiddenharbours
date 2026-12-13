# Working coast road fleet

## Owner decisions

* Start island freight with the [short barn-door body](freight/short.gameplay.json), pick `short`. Its box is 4.96 m long and its outer front tyre centre traces a 21.81 m circle. The separate `barn` pick has a 6.16 m box.
* For dense cargo, multiply litres by the actual commodity density in kg/L. Enforce both the volume limit and the remaining payload, including the mass of any containers and dunnage.
* Keep the pickup fifth wheel display-only until a compatible raised-neck trailer has been measured. Retain the plate geometry and anchor for measurement. The rear receiver is separate.

## Approved company names and shared livery keys

The four standard paints are `white`, `blue`, `greyShingle` and `red`. Use the conventional box rig's BODY ramps. For matching trailers, these are the five job paints. Panel lettering stays blank. Each LETTERING entry identifies one outward-facing quad by zero-based face index and side, with the company name supplied separately for later data-driven lettering.

Key | Company | Base | Panel | Work
---|---|---|---|---
fish | East Point Landings | white | teal | Fish buyer
chandler | Creek Chandlery | blue | gold | Chandlery
fuel | Ironbound Oils | red | cream | Fuel and oil
supply | Banks Island Supply | sage | cream | Island supply
movers | Cove & Strait Removals | cream | red | House moves

## Shared dimensions

Use metres in the vehicle frame, +x curb side, +y forward, +z up from the road. The GMA pallet is 1.219 long along y, 1.016 wide and 0.140 high. Fork pockets enter at either end (y ±0.6095), x ±0.2445, width 0.451 and z 0.016–0.105. PalletGma.asset agrees with the bare pallet sidecar from #1734 at 6f05499b on overall size, pocket heights and two-way entry. Pocket centres come from the sidecar. Main carries only the review image in pallet-loads-kit.

Receiver ball centre height is 0.55 for trucks and 0.52 for vans. Fifth-wheel seat height is 1.18. Consult TOW in the chosen build for exact coordinates and limits.

## Review the fleet

[Day lineup at 1×](fleet1.png) · [4×](fleet4.png) · [Loaded at 1×](loaded1.png) · [4×](loaded4.png) · [Dimensions, masses and turning circles](dimensions.md) · [Material counts](loads.md) · [Existing fleet](existing.md) · [Trailer matches and load ceilings](towing.md)

![Twelve builds at 32 pixels per metre](fleet1.png)

Each row below links the interactive harness and native proofs. The adjacent day4 and night4 sheets enlarge each pixel to a 4 × 4 block. The default day sheet starts with eight shut and eight open poses. The next rows show each build from the front and rear, open, and weathered. The last three rows pair front and rear views of five paints, then compare the white build with its older neighbour from the same heading. The comparator uses the old rig's faces and ramps under the same flat lighting, omitting texture callbacks and dither. Contract frame lists give exact poses, crop cells and pivots. Night sheets show eight headings with active lenses and no ground pools.

Harness | Day | Night | Builds in sheet order
---|---|---|---
[Stake](stake/harness.html) | [1×](stake/day.png) | [1×](stake/night.png) | Stake sides or bare 4.50 m deck, headboard retained
[Fish](fish/harness.html) | [1×](fish/day.png) | [1×](fish/night.png) | Coastal or overnight twin module, insulated shell, rear barn and curb slider
[Oil](oil/harness.html) | [1×](oil/day.png) | [1×](oil/night.png) | 6000 L single or two 2850 L compartments, hose locker
[Panel](panel/harness.html) | [1×](panel/day.png) | [1×](panel/night.png) | Blind or glazed rear doors, short low roof, curb slider
[Cube](cube/harness.html) | [1×](cube/day.png) | [1×](cube/night.png) | Moving or parcel, attic, optional curb door
[Tipper](tipper/harness.html) | [1×](tipper/day.png) | [1×](tipper/night.png) | Gravel or high sides, tipping bed with top-hung gate
[Service](service/harness.html) | [1×](service/day.png) | [1×](service/night.png) | Ladder rack or rack and capped pipe carrier, six opening cabinet leaves
[Crane](crane/harness.html) | [1×](crane/day.png) | [1×](crane/night.png) | Bare deck or bolsters, slew and lift, pinned hook
[Freight](freight/harness.html) | [1×](freight/day.png) | [1×](freight/night.png) | Dock, short, barn, long, curtain. Boxes 6.16, 4.96, 6.16, 7.18, 6.16 m
[Pickup](pickup/harness.html) | [1×](pickup/day.png) | [1×](pickup/night.png) | Crew long and short, regular short and long, extended short and long, topper, deck, plate
[High roof](highroof/harness.html) | [1×](highroof/day.png) | [1×](highroof/night.png) | Windowed crew, ladder rack, refrigerated
[Tractor](tractor/harness.html) | [1×](tractor/day.png) | [1×](tractor/night.png) | Sleeper and day cab on the same tandem frame

These are discrete build recipes. The 6.16 m boxes, long crew pickup and same-size conversions, high-roof crew and sleeper repeat the declared length, width over fenders, height, wheelbase and tyre count of ConvBoxIso, ModernTruck350, VanIso and ClassicSemiIso respectively. Other lengths and roof equipment have their own envelopes. Dimensions are proposals for review. Width over mirrors is separate. Allow clearance for extended steps, trim, open panels and working equipment.

## Author and inspect

Use Node 22.15+ or 24 in this directory. No package installation is needed. Edit `body.js` in the appropriate folder, `chassis.js` for shared construction, and `freight.js`, `van.js` or `coupler.js` for shared equipment. Each published *IsoRig.js inlines just the required sources and runs alone. Keep its bytes and the contract and gameplay hashes together.

```sh
node generate.cjs
node overview.cjs
node check.cjs
git fetch origin refs/pull/1809/head
node check-loaded.cjs --write
git fetch origin refs/pull/1811/head
node check-tow.cjs --write
```

Both generate and check accept folder names for targeted work. Regenerate all after shared changes. The loaded check reads the pinned cargo draft from Git objects without changing checkouts. Use CARGO_REF to compare a newer fetched commit. It uses that revision's structural validator and load geometry, plus the existing carry-container dimensions. It fills the pallet and container alternatives independently and checks the union of materials for all allowed mixed loads. The composed copy reuses host wood and enamel for tan and light surfaces, folds green and teal into cargo blue and reserves cargo red. No load faces are part of a dry vehicle. For mobile cargo positions apply the host transform exactly once.

The tow comparison reads the trailer revision recorded in towing.md. Use TRAILER_REF for a newer commit. Compare by anchor plane and equipment. For a shared proof, trailer heading (8 − truck heading) modulo 8 aligns both noses. Use the trailer's dually tongue at 0.55, high-top tongue at 0.52 or classic plate at 1.18. The whole-trailer rating is TOW.max_kg. The 5,650 kg proposal for the plate pickup applies to the rear ball comparison only. Confirm hardware-specific limits and vertical ratings locally. With the closed curtain body, use enclosed cargo and the inside cutaway convention.

## Import contract

* Register the selected standalone script and its global, the individual gameplay path, vehicle id and a new mesh id. Use `road_vehicle` for all driven bodies. Keep each pick on the rest pose and every probe. Use the rig's `build(resolve({variant:pick}))` with resolve qualified by the global. Default `F` is the first recipe only. Use `chassis(pick)` for nondefault dimensions and steering. Do not point all picks at the default G.
* The mesh reader asks for W, H, pivot.x, pivot.y, defaultElev, PX, KEY, GAIN, BIAS, LN and MATS. It takes F or the registered face expression. Each face carries v, mat, b and db. No textures enter the mesh. BAYER is optional and exported in the canonical 4 × 4 form. All dither weights are zero. Each rig also exposes anchors, BODY, makeMats, resolve and build. The fixed renderer looks from south at 40° elevation. Positive rig steps rotate +y towards −x. Retain the old road order strings but derive orientation from wheelFL to wheelFR and hitch to hoodLatch. The tractor hitch anchor aliases fifthWheel.
* Read G.axF, G.axR, G.frontWX × 2, G.wheelR, steer.maxInnerDeg, steer.maxOuterDeg, travel.F and travel.R. Wheelbase is axF minus axR. The steering centre is at wheelbase divided by tan(inner lock), plus half the front track. The outer tyre centre sweeps the hypotenuse using wheelbase and that radius plus half track. Full positive steer turns left. Roll uses revolutions. Probe wFL, wFR, wRL, wRR. Tandems also offer independent suffixes 1 and 2. A dual pair rolls on one axis. The chassis pitches about its rear station while tyres stay grounded.
* ARTICULATION faces are inclusive zero-based ranges for the specified pick. Parent ranges include their children. Compose child pose first, then parent. Axes use right-handed degrees or metre deltas. Slide pop is the fraction spent moving out before the run. The seventeen roll-up leaves share one control, with path samples at 0, .25, .60 and 1 giving y and z offsets and x rotation in degrees. For the stock importer use discrete roll-up poses. The curtain gathers forward in twelve rigid sliders. Swing the platform out before lowering it. Unload the tipper before tipping. Treat a moving gate on a raised bed and combined crane motions as dependent poses. Confirm support for these states locally.
* Copy mass, collider, driver and drive reach, tyre dimensions, travel, steering, towing, storage and lamp fields from the selected sidecar. Each job paint is a BODY key with a contrasting trim ramp. The four other keys use shared road palette ramps. Assign each mesh its own compatible paint records and wheel fittings. Weather at .5 or above replaces the lower door strip with worn steel. Bake that choice as a build pose. Keep lamps on their own lens groups. The night palette is proof data for local lighting work.
* The freight liftgate transfers at 1.088 m and lowers to .093 m. The pickup plate is at 1.18 m inside 1.466 m rails. Leave the plate disabled for towing. Tractor pin seat [0, −2.30, 1.18] admits the original four trailer noses at rest. Recheck dynamic articulation and underside clearance locally.

## Cargo and coordination

Gameplay files embed `fleet-cargo/1` under lowercase cargo, alongside the physical CARGO measurements. Use the three existing carried ids as footprints. The lobster crate is 0.90 × 0.60, fish tray 0.80 × 0.50 and clam tote 0.56 × 0.38 m. The deck container Defs have no footprint enum. Keep the existing hand carrier id unchanged and display **Bucket**. The shared research bucket is a separate catalogue entry. Loose litres reserve 80% of the clear rectangular volume. Loose kg use the full body rating so dense freight, including gravel, can reach it. Check actual mass and volume independently. Use actual loaded masses, respect symmetric exclusions and do not add loose capacity to occupied slots. A rear approach keeps the fork heel at least 110 mm behind the bumper or deployed gate. Tine tops withdraw 80 mm above the target deck. Use a supported bridge and an internal mover for the relay. The tip may stop short of the sill on a long gate. Roles shell, roof and cargo are source metadata on faces, requiring a local presentation mapping. Liquid compartments, tilting bed, boom, attic, chiller and platform details use cargo.extra. No pallet slots on the tanker or tractor, and no bed capacity on the pickup plate.

The harnesses and sheets demonstrate source geometry. There is no fleet registration, imported asset, runtime cargo logic or editor verification in this kit.
