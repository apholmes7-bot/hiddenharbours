# Road fleet in use

Review data for the working coast, based on d3e841d. Nothing here changes an existing mesh, material, gameplay record or scene. **Do not enable blocked records.** The silhouettes are studies. The source contains intersecting doors and cabins too low for some occupants.

* [Fleet survey, face names and individual plates](fleet.md)
* [Needs a rig revision](revisions.md)
* Parked fleet at [native size](proof/fleet.1x.png) and [four times](proof/fleet.4x.png). Read left to right in survey order. The sequence cycles through parked dark, occupied or cargo-lit where applicable, and running. Long trailers set the height of the strip.

## Reading the plates

Columns run N, NE, E, SE, S, SW, W, NW, clockwise from nose away. The camera stays south, elevation 40°, at 32 pixels per metre. Each plate uses four rows.

1. Day. Orange cross at the driver's hip, white at passengers. Ground traces follow each moving group's mean point. A spoke marks the hinge. Orange traces indicate sampled penetration. White means no hit in the sample. The conservative floor reservation is in the sidecar.
2. Running at night, low beams, ignition on in powered vehicles.
3. Same, braking. Red expands in a hard step. The rear is hidden at some headings.
4. Source entry pose, warm cabin and the character at the wheel. This deliberately shows even the blocked source poses for review. Open stations have no door or interior light. A towed body has no driver. Its first available door opens, or it stays parked. The camper uses its native linked entry cue. No simulated opening on a fixed face.

On the separate road plates the upper strip is low beam, the lower high. These are proposals for a flat combined footprint on level ground. Native pixels are replicated into 4 × 4 squares. The projection draws the source polygons from build(resolve(...)), with a depth buffer and discrete source ramp entries. It omits texture callbacks, outlines, weathering and dither. Proof light cores and glass are palette overrides. There are no extra materials. A lit pane is an occupancy cue. The figure is composited over visible panes and depth-tested elsewhere. Internal mullions and seat backs behind glass may need a second mask.

## Contracts found

* The [street post](../nmc-shore-kit/gameplay/NmcShore_lampPost.gameplay.json) and [saltbox](../nmc-shore-kit/gameplay/NmcShore_saltbox.gameplay.json) use light.lights with at, colour, intensity, reachM, when, castsShadows and lampType. The saltbox also records glowingWindows. SetPieceLightRule in SetPieceDef.cs stores Emitters and When. Its presence alone does not import these individual lights or panes.
* The [rescue boat](../gameplay/zodiacHurricaneIso.gameplay.json) names STATIONS with id, type seated and pos, using helm and crew numbers. The [smaller boat](../gameplay/zodiacFrcIso.gameplay.json) carries LAMPS with pos, colours, pattern and frames. The [landing craft](../gameplay/landingCraftIsoRig.island_landing_craft.walk.json) groups xyz mounts by function under lamps. There is no single common reach or switching schema across those records.
* Under Assets/_Project/Code/Art, BoatLamps selects HullLamp kinds from way, occupancy and the cabin switch. BoatLampPresets and BoatLampLook supply the look. BoatWindowGlow uses HullPane geometry, camera-facing rejection and SetLit, with spill lights. SceneLight has ReachMetres and LampPoolSystem manages pools. LampMounts supplies mounting context. LitSignSidecar parses lampType strings and LampPalette resolves type colours and defaults. The road state machine, pane bindings, paired throws and occupant visibility masks here need a new reader.
* Colours below are the shipped LampPalette kind colours rounded to eight-bit channels. No new token. Navigation uses the red default. Sodium stands in for amber. Fluorescent gives the instrument panel a muted green-white. An owner may prefer incandescent for older instruments.

Token | Flat colour | Use
---|---|---
led | #fafaff | low, reverse
metalHalide | #bddbff | high, work
navigation | #ff1f1a | tail, brake, rear clearance
sodium | #ff8529 | indicator, marker, beacon
incandescent | #ffbd6b | dome or cargo
fluorescent | #c2d1ba | dash

## Sidecar dictionary

All distances use metres in the resting source frame. Positive x points curbward, y forward, z up. Face indices start at zero. Use only the specified build, with the rig hash pinned by the source sidecar. Regenerate after any approved revision.

* **id, source, rig, body, options** identify the existing vehicle or towed body and the gameplay and rig paths relative to the rigs folder. body selects a shared rig key or default. The second road kit uses source.variant. New options pins geometry-changing choices. The van has passenger windows, the amphibian has its screen, campers have the awning in, and the bike is upright with its lamp installed. Use default trim, zero weather, resting suspension, straight wheels. Do not reuse face numbers across options. The small camper uses an existing campsite placement id because it lacks a separate vehicle definition. The large one uses its dwelling id.
* **light.lights** reuses the shore fields above. at is the source face centre. colour is the proof swatch, lampType the palette key, intensity a relative strength, reachM the throw, castsShadows false for these small fittings. New local id distinguishes circuits sharing a lens. New face binds the mount, facing is a local unit vector for aiming, fallback explains a substitute surface or shared lens. Transform with the parent face. A fallback is a proposed location, never evidence of an existing bulb.
* **when** extends night with running (night drive or parking lamps), low and high (mutually exclusive night beams), braking, reversing, signal_l and signal_r, ignition, working and door_open. Brake wins over tail, signal over marker. Apply running, stop, turn and reverse at the coupled rear. Open stations omit dome lights. Unpowered bodies omit headlights, instruments and seats. A worker's rear flood and beacon use working. Trailer markers follow the towing circuit.
* New **pools** gives one planar trapezoid per when. offset is the xy centre of the near edge. Start 1.8 wide, extend length along +y to width at the far edge. tones gives the outer and inner project ramp colours. The inner occupies the first 62% of length and middle 76% of each cross-section.
* New **windows** groups glass face indices by material and side, excluding small trim and head restraints. Keys are generated names because these meshes lack durable per-pane names. New tones maps dome and dash to a flat palette type across those faces. Dome wins. Without either, retain the rig glass. Air gaps stay open.
* **STATIONS** follows the boat format. id is locally qualified as seat.helm or seat.crew_N. type is seated, role driver or passenger, pos the original cushion reference or an allocated bench point, faces the local forward axis. present_when marks optional rows. height_above_floor_m measures the original surface. seat_ref is the proposed pose origin. New hip places the pelvis, door selects the rig control or null for step-over, stand is the proposed ground approach, visible gives eight booleans in plate order. New volume supplies x, y, z fit intervals from floor polygons, cab dimensions or open station bounds. Null ceiling means open sky.
* New **lowerBy** records a shortfall including a 15 mm margin. blocked means the numerical pose would sink through a fixed cushion or a door has contact. A lowered point is a diagnostic target only. Some fall below the floor. Preserve pos and revise the seat or restrict eligible bodies before import. The masks use four or more projected skull pixels ahead of the opaque surface or over exposed glass, with the doors closed. They describe the reference person, not a guarantee for every build.
* **steering_wheel** carries centre, radius, new tiltDeg (back from vertical about x) and hands ordered left then right for the drive pose. Rim basis is [1,0,0] and [0,−sin tilt,cos tilt]. wheel_hub records the existing art separately. A mismatch needs a reach adjustment or a revised wheel. grips replaces a wheel for bars. The amphibian's centred bar and split front bench still need a driving-side choice.
* **doors** contains measured rigid motion candidates, including blocked ones. param is the native scalar control from 0 to 1. faces lists every moved face. axis and pivot define a right-handed hinge line. closed and degrees give start and signed end angles. delta is translation in place of a hinge. New timing on sliders gives the fraction at full outward travel and the fraction when aft travel starts. New sweep gives x and y extrema of the ground projection, arc a diagnostic trace. New lamp points to the relevant local door circuit, or null on an open body. New contact identifies moving face, stationary face and first detected control fraction. Apply each independently at rest. Use the linked gate then lower sequence for the freight lift.
* New **revisions** gives param, reason, axis, pivot and faces as indices or a construction description when indices change. Pivot on a compound assembly marks the proposed split or track, not permission to rotate the whole assembly.

## Measurements and reproduction

Use Node 24 from this directory. Run `node generate.cjs`, then `node sheets.cjs` to populate the masks and images, then `node survey.cjs` to rebuild the tables and `node check.cjs`. The optional strict run `node check.cjs --strict` also rejects known blocked records. The ordinary audit checks that the failures are explicitly marked. No editor work was done.

The loader exposes closure-local constructors in memory. All inputs remain unchanged. For each control the measurement solves the hinge from corresponding vertex chords or detects translation. The audit compares every moved and stationary vertex at five fractions, including the endpoint. Contact uses edge against triangle interiors on the static mesh, including wheels, at steps no larger than four degrees or one sixteenth of travel for translations. It can catch trim and hinge seams. Coplanar touches, between-sample strikes, simultaneous openings and dynamics need further review. Floor traces sample 65 angles. These are sampled checks, not a continuous clearance guarantee.

Character rig 12 drive frame zero places the pelvis 0.10 above and 0.02 behind a 0.40 cushion, wheel 0.315 forward at 0.655, radius 0.17 and tilt 28°. The two actual palm sockets are about ±0.1393, 0.2692, 0.7411. sitIdle uses a 0.44 cushion and a scale-dependent pelvis offset. Saddle rigs use astride with their own grips and foot supports. The highest bare skull among the ten core builds with huge heads across drive and sitIdle frame zero needs 1.07542 above the cushion. Hats, other frames, non-core builds and hand reach on existing hubs need review. Bench splits are proposals where a rig supplies only a continuous cushion.

The validator checks identity against the source records and existing definitions, face-centred mounts within 1 cm, bilateral symmetry, visibility, hip intervals, proposed headroom, original shortfalls, control transforms and contacts, and exact pixel replication. It counts source material keys separately. Sixteen builds already exceed fourteen raw keys. No material or geometry is added. Local palette folding remains with the importer.
