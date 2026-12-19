# Road fleet in use

Add-on data for 53 powered vehicles, 40 trailers and two campers on the working coast. Original geometry and material keys are unchanged. Use the stock eligibility and travel limits below. A drawing of a proposed change does not unlock a seat or a door.

* [Fleet survey and proofs](fleet.md) · [Dark parked fleet, eleven pages](parked.md)
* [Every seat by body and head size](fit.md) · [Regular drivers and illustrated changes](drivers.md)
* [Nine closed doors and 215 classified sweeps](revisions.md) · [Shared state data](policy.json)

## Decisions recorded

1. Show the player and villagers on an active round. Parked vehicles are dark and empty. Parked takes precedence over all switches and active flags.
2. One world clock drives every turn signal. Use world milliseconds modulo periodMs, on below periodMs × onFraction. The proposed timing is 800 ms with a 0.5 duty fraction. No per-vehicle offset.
3. Work beacons flash without rotation. Advance one strength entry every stepMs on the same clock. The proposed 125 ms steps are 1, 0.5, 0, 1, 0.5, 0, 0, 0, then repeat. Both timings are adjustable in policy.json.
4. Restrict occupants by size now. Only a failed regular driver gets a proposed cushion change. No cab has been altered. Driver sizes are working estimates by vehicle role because the sidecars do not specify a regular driver roster.

## Results of the kit checks

The ordinary audit completed with the following findings. **The strict audit exits with unresolved source geometry.** It rejects the 188 held sweeps, 15 regular-driver change proposals and nine fixed or compound openings. These are separate from the steering contact checks.

Area | Measurements | Import treatment
---|---|---
Seats | 158 × 40 headroom decisions. 73 seats clear all profiles, 73 clear some, 12 clear none | Use the exact yes/no entry. Leave the 12 seats empty.
Regular drivers | 38 of 53 clear on stock cushions. The other 15 need 23–207 mm more room | Keep those drivers restricted. The linked lowering studies show the minimum whole-millimetre vertical change, subject to floor, cushion and pedal review.
Steering and levers | 39 hand-only contacts, 9 without contact, 5 non-hand conflicts | The five corrected leg poses remove the sampled non-hand intersections. Check reach in motion.
Moving parts | 245 controls, 30 clear and 215 with original intersections. 2 hinge-only contacts and 213 faults | Cap 25 at the shorter checked travel, hold 188 at zero and retain full travel on the two hinge-only controls.
Fixed or compound | Nine across seven builds | Zero travel. Resident or driver behind glass in the study. The roof or a pillar can hide the head.
Lighting and plates | 1,664 lights with 421 substitutes. 360 images including 20 pairs of fit studies. Widest parked page 998 px native and 3,992 px at 4× | No new materials. Sixteen builds already exceed 14 raw material names.

## Family van glass

Same occupant, angle and lighting switch. The upper row shows the former full incandescent colour. The lower row uses 54% of each source channel. Instrument-only glass uses 42% of the fluorescent channels. These are single flat steps from the existing tokens. [Enlarge 4×](proof/family_van_glass.4x.png)

![Family van glass before and after](proof/family_van_glass.1x.png)

## Reading the plates

Columns run N, NE, E, SE, S, SW, W, NW, clockwise from nose away. The camera stays south, elevation 40°, at 32 pixels per metre. Each plate uses four rows.

1. Day. Orange cross at the driver's hip, white at passengers. Ground traces follow each moving group's mean point. A spoke marks the hinge. Orange traces indicate sampled penetration. White includes joint-only contact. Orange marks the original fault path, even if shorter travel is allowed. The conservative floor reservation is in the sidecar.
2. Running at night, low beams, ignition on in powered vehicles.
3. Same, braking. Red expands in a hard step. The rear is hidden at some headings.
4. Occupied study. Open an eligible entry only to its checked limit. Hold the whole vehicle shut on the seven builds with revision-dependent openings. On the two campers the seated figure uses the lounge or dinette during use. It is never a road passenger. Other towed bodies have no driver. Where an adult preview fits, the proof uses that size. Where none is selected, this row can show the proposed regular-driver adjustment for comparison only. Glass shows only the portion visible from the south. A visible torso does not imply a visible head.

On the separate road plates the upper strip is low beam, the lower high. These are proposals for a flat combined footprint on level ground. Native pixels are replicated into 4 × 4 squares. The projection draws the source polygons from build(resolve(...)), with a depth buffer and discrete source ramp entries. It omits texture callbacks, outlines, weathering and dither. Proof light cores and glass are palette overrides. There are no extra materials. A lit pane is an occupancy cue. The figure is composited over visible panes and depth-tested elsewhere. Internal mullions and seat backs behind glass may need a second mask.

## Contracts found

* The [street post](../nmc-shore-kit/gameplay/NmcShore_lampPost.gameplay.json) and [saltbox](../nmc-shore-kit/gameplay/NmcShore_saltbox.gameplay.json) use light.lights with at, colour, intensity, reachM, when, castsShadows and lampType. The saltbox also records glowingWindows. SetPieceLightRule in SetPieceDef.cs stores Emitters and When. Its presence alone does not import these individual lights or panes.
* The [rescue boat](../gameplay/zodiacHurricaneIso.gameplay.json) names STATIONS with id, type seated and pos, using helm and crew numbers. The [smaller boat](../gameplay/zodiacFrcIso.gameplay.json) carries LAMPS with pos, colours, pattern and frames. The [landing craft](../gameplay/landingCraftIsoRig.island_landing_craft.walk.json) groups xyz mounts by function under lamps. There is no single common reach or switching schema across those records.
* Under Assets/_Project/Code/Art, BoatLamps selects HullLamp kinds from way, occupancy and the cabin switch. BoatLampPresets and BoatLampLook supply the look. BoatWindowGlow uses HullPane geometry, camera-facing rejection and SetLit, with spill lights. SceneLight has ReachMetres and LampPoolSystem manages pools. LampMounts supplies mounting context. LitSignSidecar parses lampType strings and LampPalette resolves type colours and defaults. The road state machine, pane bindings, paired throws and occupant visibility masks here need a new reader.
* Colours below are the shipped LampPalette kind colours rounded to eight-bit channels. No new token. Navigation uses the red default. Sodium stands in for amber. Fluorescent gives the instrument panel a muted green-white.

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
* **when** extends night with running (active night drive), low and high (mutually exclusive night beams), braking, reversing, signal_l and signal_r, ignition, working and door_open. Brake wins over tail, signal over marker. Apply running, stop, turn and reverse at the coupled rear. Open stations omit dome lights. Unpowered bodies omit headlights, instruments and seats. A worker's rear flood and beacon use working. Trailer markers follow the towing circuit.
* New **pools** gives one planar trapezoid per when. offset is the xy centre of the near edge. Start 1.8 wide, extend length along +y to width at the far edge. tones gives the outer and inner project ramp colours. The inner occupies the first 62% of length and middle 76% of each cross-section.
* New **windows** groups glass face indices by material and side, excluding small trim and head restraints. Keys are generated names because these meshes lack durable per-pane names. New tones maps dome and dash to a flat palette type across those faces. Dome wins. Without either, retain the rig glass. Air gaps stay open.
* **STATIONS** follows the boat format. id is locally qualified as seat.helm or seat.crew_N. type is seated, role driver or passenger, pos the original cushion reference or an allocated bench point, faces the local forward axis. present_when marks optional rows. height_above_floor_m measures the original surface. seat_ref preserves the original cushion. New hip places the pelvis, door selects the rig control or null for step-over, stand is the proposed ground approach, visible gives eight booleans in plate order. New volume supplies x, y, z fit intervals from floor polygons, cab dimensions or open station bounds. Null ceiling means open sky.
* **policy** points to policy.json relative to the record. occupants and parked define display priority. indicator and beacon store the clock and timing above. paneStrength scales the two window tokens. fit.marginM is the clearance allowance. requireListedFit and proposeChangesOnlyForRegularDriver record the restrictions.
* **fit.allowed** is ordered by policy.fit.bodies, then heads within each body. An unlisted combination stays restricted. maxHeight is the greatest measured idle skull height among eligible profiles, null if none. Proportions vary, so never use standing height alone as a threshold. preview names the illustrated reference for the mask, null if none. visible requires four projected skull pixels ahead of the surface or over exposed glass at a closed heading. An absent preview has eight false flags.
* **regularDriver** names key and head, standing height and proposed drop in metres. blocked keeps the size unavailable until the original seat clears. fittings lists the measured control faces. original and remaining map body part to first intersected fitting face before and after the proposed adjustment. spread is the outward knee pole component. When present on a station, set left/right knee directions to [±spread,1,0] with negative x on the left and shift foot targets outward by 0.055 × spread metres. The pelvis and palm targets stay fixed.
* **steering_wheel** carries centre, radius, new tiltDeg (back from vertical about x) and hands ordered left then right for the drive pose. Rim basis is [1,0,0] and [0,−sin tilt,cos tilt]. wheel_hub records the existing art separately. A mismatch needs a reach adjustment or a revised wheel. grips replaces a wheel for bars. The amphibian's centred bar and split front bench still need a driving-side choice.
* **doors** contains measured rigid motion candidates, including blocked ones. param is the native scalar control from 0 to 1. faces lists every moved face. axis and pivot define a right-handed hinge line. closed and degrees give start and signed end angles. delta is translation in place of a hinge. New timing on sliders gives the fraction at full outward travel and the fraction when aft travel starts. New sweep gives x and y extrema of the ground projection, arc a diagnostic trace. New lamp points to the relevant local door circuit, or null on an open body. New contact identifies moving face, stationary face and first detected control fraction. review.kind records clear, joint or fault. review.hit records the first outside-joint intersection. Clamp native travel to [0, review.limit]. blocked means do not move. Apply each independently at rest. Keep linked motion disabled when any required step is blocked.
* New **revisions** gives param, reason, axis, pivot and faces as indices or a construction description when indices change. Each limit is zero. A compound pivot marks the proposed split or track only.

## Measurements and reproduction

Use Node 24 from this directory. Run `node generate.cjs`, then `node sheets.cjs` to populate the masks and images, then `node survey.cjs` to rebuild the tables and `node check.cjs`. The optional strict run `node check.cjs --strict` also rejects known blocked records. The ordinary audit checks that the failures are explicitly marked. No editor work was done.

The loader exposes closure-local constructors in memory. All inputs remain unchanged. For each control the measurement solves the hinge from corresponding vertex chords or detects translation. The audit compares every moved and stationary vertex at five fractions, including the endpoint. Contact uses edge against triangle interiors on the static mesh, including wheels, at steps no larger than four degrees or one sixteenth of travel for translations. It can catch trim and hinge seams. Coplanar touches, between-sample strikes, simultaneous openings and dynamics need further review. Floor traces sample 65 angles. These are sampled checks, not a continuous clearance guarantee.

The earlier 215 intersections measured moving parts against the stationary mesh. They did not include people. The joint allowance is a visual judgement of one native pixel (31.25 mm) around the hinge line. Every sampled crossing must stay inside it to count as harmless. Other crossings count as faults, including trim. For early strikes, linked controls or less than 40% usable travel the control stays closed. Otherwise reserve at least one sample before the first fault, round down and resample the reduced path. The dashboard audit separately searches compact fitting surfaces within 226 mm of the recorded hub or 90 mm of a bar grip, plus the forklift lever region. It checks the seated body against those surfaces. This proximity filter can include trim or miss long control parts. Hand-only overlap is treated as grip contact. Knee direction is tried in tenths, taking the first pose with no non-hand hit.

Character rig 12 drive frame zero places the pelvis 0.10 above and 0.02 behind a 0.40 cushion, wheel 0.315 forward at 0.655, radius 0.17 and tilt 28°. The two actual palm sockets are about ±0.1393, 0.2692, 0.7411. sitIdle uses a 0.44 cushion and a scale-dependent pelvis offset. Saddle rigs use astride with their own grips and foot supports. The highest bare skull among the ten core builds with huge heads across drive and sitIdle frame zero needs 1.07542 above the cushion. Hats, other frames, non-core builds and hand reach on existing hubs need review. Bench splits are proposals where a rig supplies only a continuous cushion.

The validator checks identity against the source records and existing definitions, face-centred mounts within 1 cm, bilateral symmetry, visibility, hip intervals, profile masks, original headroom, proposed adjustments, control transforms and contacts, and exact pixel replication. It counts source material keys separately. Sixteen builds already exceed fourteen raw keys. No material or geometry is added. Local palette folding remains with the importer.
