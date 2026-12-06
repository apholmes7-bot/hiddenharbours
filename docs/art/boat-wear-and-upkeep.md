# Boat wear, grime and upkeep: design note and import list

**Pillars:** P5 Cozy but with Teeth (the sea marks a boat that works it), P2 Dory to Dynasty (a fleet you
keep shows it), P4 Earn It Then Automate It (upkeep is a job you do by hand first, then hand to crew).
**Scope of this pass:** the lobster boat (`lobsterBoatIsoRig.js`) and the dory (`doryIsoRig.js`), end to
end, as rig SOURCE. No scene, prefab or C# is changed. Nothing here was run in Unity.

A boat looks the way it is used and kept, and the player can **clean**, **buff** and **repaint** it. That
is done with two tools only:

1. **Ramp variants.** A slot that already exists (hull paint, deck, glass and so on) keeps its faces and
   only changes its ramp. The ramp is re-derived from the scheme's own ramp by a fixed rule, then snapped
   to the palette.
2. **Wear marks as geometry.** New faces lie on top of existing faces, each on a new material index of its
   own: scuffs, chafe, and the grime films (scum, dry salt, weed on the lobster; muck, dried gurry, bilge
   scum and salt runs on the dory). When the boat is clean, a mark's slot copies the slot underneath it,
   so it can't be seen. From its first step it takes its own stain.

There is no sheet per wear level, and no texture, overlay, dither or noise. Each step is a different flat
palette ramp, and the grime steps add flat shapes that grow in area.

**v2 (owner feedback, see §2a):** the waterline grime is no longer one band. It is ragged patches of two
or three flat tones, tinted from the surface under them, gathering aft and running down from fittings,
and it crosses the boot-top stripe at its worst.

---

## 1. Inventory (step 1)

Slots are counted from the committed `HullMeshes/*HullMesh.asset` (the shader allows 16). Schemes are
counted from each rig's `schemeIds`/`PAINTS`/`SCHEMES`. "Wear words" are what a grep of the rig source
found for stripe, boot, exhaust, rust, weed, stain and wear: they show where something already exists,
not that a face is drawn. Recreation craft were not grepped.

| hull mesh(es) | rig | slots /16 | free | schemes | wear words in the rig today | this pass |
|---|---|---:|---:|---:|---|---|
| `lobster_boat_iso` | lobsterBoatIsoRig.js | 11 | 5 | 12 | stripe, boot, exhaust, rust, stain | **done: 11 → 16** |
| `dory_iso` | doryIsoRig.js | 8 | 8 | 5 | wear (bare-wood scheme) | **done: 8 → 14** |
| 18 × `lobster_{inshore,standard,offshore}_{open,hardtop}_{fundy,newfoundland,northumberland}_iso` | lobsterBoatVariantsIsoRig.js | 11 | 5 | 12 | stripe, boot, exhaust, rust, stain, wear | not done |
| `cape_islander_iso` | capeIslanderIsoRig.js | 10 | 6 | 8 | boot, exhaust | not done |
| `punt_iso` | puntIsoRig.js | 11 | 5 | 6 | stripe, boot, rust | not done |
| `side_dragger_iso` | sideDraggerIsoRig.js | 14 | 2 | 4 | boot, exhaust ("rust-red" is a paint colour) | not done |
| `stern_trawler_iso` | sternTrawlerIsoRig.js | 14 | 2 | 5 | boot, exhaust, rust, weed, stain: a whole *wreck* scheme (rust and weed baked into a paint scheme) | not done |
| `stern_trawler_mk2_iso` | sternTrawlerMk2IsoRig.js | 14 | 2 | 4 | stripe, boot, exhaust | not done |
| `coastal_packet_iso` | coastalPacketIsoRig.js | 12 | 4 | – | boot, exhaust | not done |
| `tanker_iso` | tankerIsoRig.js | 13 | 3 | – | boot | not done |
| `console_iso` | consoleIsoRig.js | 13 | 3 | 9 | stripe, boot | not done |
| `sport_skiff_iso` | sportSkiffIsoRig.js | 8 | 8 | 5 | stripe, stain | not done |
| `sport_skiff_mk2_iso` | sportSkiffMk2IsoRig.js | 13 | 3 | 9 | stripe, boot, stain | not done |
| `bowrider_iso` | bowriderIsoRig.js | 12 | 4 | 8 | – | not done |
| `express_cruiser_iso` | cruiserIsoRig.js | 12 | 4 | 8 | – | not done |
| `go_fast_iso` | goFastIsoRig.js | 14 | 2 | 5 | – | not done |
| `jet_ski_iso` | jetSkiIsoRig.js | 11 | 5 | 4 | – | not done |
| `motor_yacht84_iso` | motorYacht84IsoRig.js | 12 | 4 | 3 | – | not done |
| `expedition_yacht120_iso` | expeditionYacht120IsoRig.js | 15 | 1 | 3 | – | not done |
| `sloop_iso`, `sloop88_iso` | sail-rig-kit sloop-30 / sloop-88 | 14 | 2 | 8 | – | not done |
| `sport_fisher_convertible_iso`, `_skybridge_iso` | sportFisherIsoRig2.js | 9 | 7 | 4 | – | not done |
| `yacht_tender_iso` | yachtTenderIsoRig.js | 7 | 9 | 3 | – | not done |
| `zodiac_frc_iso`, `zodiac_hurricane_iso` | zodiacIsoRig.js | 14 | 2 | – | – | not done |

(– in the schemes column: the rig did not load on its own in a bare VM, so its schemes were not counted.)

## 2. The design in one page

- **Three tracks, each one independent, each reset by one action:**

  | track | steps | reset by | what drives it (the game decides the rates) |
  |---|---|---|---|
  | `grime` | clean · used · dirty · filthy | **clean** | trips, catch handled, bait, days afloat |
  | `finish` | polished · dull · chalked | **buff** | days at sea, sun |
  | `paint` | fresh · worn · peeling | **repaint** | seasons, groundings, hard landings |

  That gives 4 × 3 × 3 = **36 conditions** per scheme, each drawn by rule. (v1 had a fourth track,
  `growth`, that swapped the lobster's boot ramp to slime and weed. It is gone: a whole-band swap was the
  painted-stripe look the owner rejected. Weed is now a grime mark that grows in patches.)
- **Each slot is owned by at most one track.** For each step of that track the slot's ramp comes from a
  rule. Slots no track owns never change.
- **Each mark belongs to one track and has a first step.** Below that step it copies the slot it lies on
  (it can't be seen). From that step on it takes its own stain ramp.
- **Every derived tone comes from the pool.** The pool is the rig's palette plus every tone in every
  clean scheme. The rule moves a tone in OKLab, then snaps it to the nearest pool tone. A ramp stays
  dark → light: a step that would land darker than the one below repeats that one.
- **A ramp keeps its hue.** A ramp with any chroma (the mean of its targets is at least 0.008) may only
  snap to tones within 35° of that hue, or to true greys.
- **Outline unchanged.** A mark lies on its parent face and never goes past it, so the alpha mask is the
  same at every condition (checked at all 8 headings).
- **Every mark is a shape, at least 3 × 3 px at game scale.** This is measured per connected piece, at all
  8 headings, at the worst condition. A piece passes if it holds a 3 × 3 block, upright or following a
  slope (each column of the block may step one pixel from the last). A hull side runs across the screen at
  a slant, and an upright block could not fit inside an 8 px band on a slope.

### What each step does, per surface kind

| owned as | step 1 | step 2 | step 3 |
|---|---|---|---|
| finish · paint/gelcoat | **dull**: L pulled 12 % toward 0.62, chroma × 0.80, top highlight step dropped | **chalked**: L 30 % toward 0.80, chroma × 0.65, then dull | – |
| finish · wood (oiled/bare) | dull | chalked toward silver-grey: L 42 % toward 0.62, chroma × 0.40 | – |
| finish · tar | dull | chalked to a dull dark grey-brown: L 30 % toward 0.40, chroma × 0.60 | – |
| finish · metal | dull | chalked toward dull grey: L 32 % toward 0.56, chroma × 0.45 | – |
| grime · dirt (lobster deck, non-skid) | L − 0.035, 10 % toward weathered-wood brown | L − 0.07, 20 % | L − 0.105, 30 % |
| grime · salt (glass) | L 16 % toward 0.74, chroma − 24 % | 32 %, − 48 % | 48 %, − 72 % |

### The grime films (marks), tinted from what is under them

A film's stain is the ramp of the surface it lies on, each tone moved a share `f` of the way toward the
film's tone in OKLab, then snapped to the pool. So scum over white gelcoat, over harbour blue, over the red
stripe or over pine boards each steps from that surface's own colours. On a dark surface (its middle tone
below L 0.45) the film turns toward a lighter `…Dark` tone instead, because dried scum and salt show pale
on tar black and spruce.

| tone | L, C, hue | on dark surfaces | `f` at used / dirty / filthy | used by |
|---|---|---|---|---|
| `scum` | 0.42, 0.050, 105° | `scumDark` 0.56, 0.045, 100° | 0.40 / 0.54 / 0.68 | lobster `grime`, dory `ibilge` |
| `salt` | 0.74, 0.030, 85° | – | 0.60 | lobster `crust`, dory `bdry`, `irun` |
| `weed` | 0.32, 0.050, 125° | `weedDark` 0.46, 0.060, 130° | 0.75, one flat tone | lobster `weed`, `weedx` |
| `muck` | 0.36, 0.040, 70° | – | 0.36 / 0.50 / 0.64 | dory `bmuck` |
| `deep` | 0.24, 0.030, 65° | – | 0.70 | dory `bdeep` |

Weed is the exception: it is ONE flat tone (from the hull ramp's middle step), the same over the hull and
over the boot-top stripe, so a weed run crosses the stripe without a seam. Thick growth hides what is
under it.

Every number is in `WEAR_RULE` / `WEAR_STAINS`, in the shared block (§4). The block is the same text in
both rigs, and the check refuses it if the copies differ.

## 2a. The v2 rework: owner feedback, point by point

| owner's point | what was done | what still reads like paint |
|---|---|---|
| 1. break the edge | the lobster's scum is laid as separate patches with ragged tops: tongues up to the rail, drops to nothing, real gaps of clean paint down to the stripe; heavier at the quarters, amidships and aft | the patches' BOTTOM edge is the top of the boot-top stripe, so it is straight where a patch sits on it |
| 2. two or three tones | scum (used), a pale dry salt crust in tongues and dry patches (dirty), flat dark weed at the wet edge and in runs (filthy), placed as patches, not stacked stripes | the salt is tongues and dry patches, not a thin line over the scum: a 1-2 px line fails 3 × 3 at the stern-quarter headings, where the topsides are 8 px tall |
| 3. gather and run | runs from the stern cleats, the hauler and the rail; a heavier build-up on the quarters and transom; different port and starboard, bow and stern | the exhaust exits inboard on this rig, so there is no exhaust run on the hull; the bow is kept clean forward of amidships, where the topsides are 3-6 px tall at some headings |
| 4. tint by what is under it | every film steps from its parent's own ramp (table above); a darker tone set for dark hulls | weed is one flat tone everywhere, by design |
| 5. grow in area | used = scum patches; dirty adds the salt crust and dry patches beside them; filthy adds weed runs to the rail and weed at the wet edge, crossing the stripe | – |
| 6. cross the boot-top | at filthy, weed runs cross the stripe down to the boot on both sides and the transom | at used and dirty the scum SITS ON the stripe and does not cross it: there is no slot left (16 of 16), and a crossing on the 1-2 px stripe alone would be a sliver under 3 × 3 |

On the dory the same rules give a different answer, because from above she shows her inside (§3).

## 3. The two boats

### Lobster boat: 11 → 16 of 16

Slots in order. The first 11 are unchanged, in their old order; the 5 marks are appended:

`hull boot cream deck grip glas blue steel iron blk dark` + `scuff grime crust weed weedx`

| slot | owned by | |
|---|---|---|
| hull, cream, blue | finish · paint | topsides, house and liner, trim and the boot-top stripe |
| steel | finish · metal | rails, hauler, mast |
| deck, grip | grime · dirt | the sole and the non-skid |
| glas | grime · salt | a salt film on the windows |
| boot, iron, blk, dark | – | never change (the boot is no longer swapped: weed is now a mark) |

| mark | track | from | over | faces | where |
|---|---|---:|---|---:|---|
| `scuff` | paint | worn | hull | 12 | scuffs under the cove line where pots come aboard and where she lies to the wharf, each over a gap the grime leaves clean |
| `grime` | grime | used | hull | 79 | the scum: ragged patches from the stripe up, heavier at the quarters and amidships, with tongues to the rail, drips under the stern cleat and the hauler, and a patch on the transom |
| `crust` | grime | dirty | hull | 42 | dry salt: tongues above the scum and dry patches beside it, both sides and the transom |
| `weed` | grime | filthy | hull | 21 | runs from the rail to the water and weed at the wet edge (group `weed`: one flat tone) |
| `weedx` | grime | filthy | blue | 13 | the same weed where a run crosses the boot-top stripe (group `weed`) |

The patches are laid per hull segment by `stack()`/`piece()` in the rig's `buildWear`, from a list of
(y, top) points per side; every piece is at least 3 px tall at the thinnest heading that sees it (the
stern-quarter headings, NE and NW, where the topsides measure 8-10 px aft and 3-6 px forward).

### Dory: 8 → 14 of 16

`paint trim inner wood boards iron rope tin` + `chafe bmuck bdry bdeep ibilge irun`

| slot | owned by | |
|---|---|---|
| paint, trim | finish · paint (finish · wood on the bare pine-tar scheme) | |
| inner | finish · tar where she is tarred inside, else finish · paint | |
| wood, boards, iron, rope, tin | – | never change (the boards are no longer darkened whole: their dirt is now marks) |

| mark | track | from | over | faces | where |
|---|---|---:|---|---:|---|
| `chafe` | paint | worn | inner | 30 | the broad and sheer strakes inside, by both rowing stations, by the tub, under the bow thwart |
| `bmuck` | grime | used | boards | 10 | wet muck on the middle boards where the tub stands, and a smear abaft the after thwart |
| `bdry` | grime | dirty | boards | 6 | a pale dried crust beside it: abaft the tub to starboard, forward of it to port |
| `bdeep` | grime | filthy | boards | 8 | black bilge muck beside those, the other side about |
| `ibilge` | grime | dirty | inner | 39 | bilge-water scum up the inside planking: the quarters (climbing to the rail on starboard), abaft the after thwart, between the thwarts to port |
| `irun` | grime | filthy | inner | 28 | salt runs from the rail: right aft, over the port quarter's scum, under the forward tholes, forward to port |

**From above a dory shows her inside, and that sets every shape.** Her flared sides face down: her outside
is a 1-4 px rim at every heading, so her waterline grime can't be drawn as a shape at all. Inside, each
strake is 3-5 px and each lap 1-2 px; the far side's outer laps show through the lining as light seams at
the lap heights (in the plain render, not added here); frames stand across the lining every eighth of
her length; the thole pins stand in front of it side-on; and the thwarts, knees and (motor build) stern
bench hide parts of it. So a patch inside takes whole strakes (the garboard and broad strake, or all three
to the rail) in a bay between those. On the boards a lane is 3 px across side-on and the lanes' gaps show,
so a patch takes two lanes; abaft the after thwart the thole pins and the stern bench, and forward the
painter, cut the boards into slivers at some heading, so the boards' dirt gathers between the thwarts.
Every patch was chosen from a search that rendered each candidate at all 8 headings in both builds.

## 4. Where it lives in the rig

- `// ==== BOAT WEAR — shared block, v2` … `// ==== END BOAT WEAR`: identical in both rigs. It holds the
  tracks, the palette pool, the snap, the rules, the film tones, the stains, `wMark` (mark geometry) and
  `wearTable`.
- **Opt-in and additive.** Without `opts.wear`, `render()`, `faces()`/`faceList()`, every anchor,
  every table and every number are byte-identical to main (checked over 96 lobster and 80 dory renders:
  0 px differ).
- `render(dir, { paint|scheme: id, wear: { grime, finish, paint } })`. A step may be given as an index or a
  name, and a missing track means clean. `wear: true` (or `{}`) draws the clean marks, which is
  pixel-identical to no wear apart from the near-ties in §7.
- **Mark geometry (`wMark`).** A mark is written in its parent's (s,t) square and mapped piecewise onto the
  parent's two triangles, its corner list starting where its outline crosses the diagonal, so every fan
  triangle lies on the parent and the first three corners give the parent's normal (same shade). A piece
  wholly inside a twisted parent's second triangle is written as a fan from a HINGE, a corner a hair
  (`WEAR_HINGE`, 0.2 % of the face) inside its outline, stepped along the first triangle's plane, so the
  first three corners still give the parent's normal. Then:
  - **lift** (the lobster): the mark stands `WEAR_LIFT` = 0.3 mm off its parent along the parent's normal,
    toward the side it is seen from, with the parent's own `b` and `db`. From inside the hull the parent
    hides it.
  - **bias** (the dory: face-up boards and a two-skinned hull): no lift, the parent's outline to the
    pixel, and the standoff as depth bias, `db` = parent `db` + 0.3 mm. (A lift moves the outline on
    screen by up to 0.3 mm; where the parent holds a `db` over its neighbour, a lap shadow or a board, that
    tipped a pixel at the edge over to the mark.)
- Exports: `WEAR` (the model: tracks, order, clean and worst conditions, slots before/after, owner per slot,
  marks with their `group`, palette, `lift`, rule), `wearFaces()` (the mark faces), `wearMats(id, cond)`
  (the table for one scheme at one condition).
- Painter options for proofs: `opts.flat` (no dither threshold), `opts.outline:false`, `opts.zbuf` (an
  out-buffer for the depth test). None of them changes the default.

## 5. Assembling a table (what the game needs)

The game does **not** need 36 tables per scheme. A table is put together slot by slot:

1. A base slot no track owns keeps the scheme's ramp.
2. A base slot owned by track *t* takes the ramp *t*'s rule gives at the boat's step of *t*.
3. A mark slot whose track is below its `from` step copies slot 2's result for the slot it lies `over`.
   Otherwise it takes its own stain at that step. The stain reads the scheme's **own** clean table, never
   the derived one, so a mark's colour depends on its own track only.

So per scheme the data is, for each slot, one ramp per step of the track that owns it (at most 4), plus
each mark's stain per step. `wearMats(id, cond)` is the reference: any table the game builds must match it.

**Boat condition is saved state.** It is three small integers per boat. Unlike tide and weather it is not
recomputed from seed and time, because it is the player's history.

## 6. Import list (for the local team)

**Changed in this PR (rig source and pins; no scene/prefab/C#):**

| file | change | rebake needed? |
|---|---|---|
| `docs/art/rigs/lobsterBoatIsoRig.js` | wear block, lobster spec and marks, painter opts | **no**: default output byte-identical to main |
| `docs/art/rigs/doryIsoRig.js` | same block, dory spec and marks, painter opts, `matsFor({scheme, wear})` | **no**: same |
| `docs/art/rigs/gameplay/lobsterBoatIsoRig.gameplay.json` | `derivedFromRigSha256` re-pinned (CRLF working-tree convention), one `_notes` line | – |
| `Assets/_Project/Data/Boats/Decks/LobsterBoatIso.asset` | `DerivedFromRigSha256` line only (same CRLF value) | – |
| `docs/art/rigs/gameplay/doryIsoRig.dory_iso.walk.json` | regenerated by `hull-walk.mjs --write`: only the sha changed | – |
| `Assets/_Project/Data/Boats/Decks/DoryIso.asset` | `DerivedFromRigSha256` line only | – |
| `docs/art/rigs/gameplay/boatLadderRig.ladders.json` | regenerated by `boat-ladders.mjs`: lobster rig sha. It also moved two tanker pilot ladders from `proposed` to `matches_def`, because `TankerIso.asset` already holds those points on main | – |
| `tools/rig-recipes/boat-wear.mjs` | new check plus proof-sheet writer | – |
| `docs/art/proofs/boat-wear/*.png` | 14 proof sheets (7 at 1x and 7 at 4x), LFS | review only, not game assets |

**To turn wear on in game (C# work, not in this PR):**

1. **Mesh bake.** Append `wearFaces()` to the baked hull faces, keeping each face's `mat` (it maps to the
   slot index in `WEAR.slots`: lobster 11–15, dory 8–13), its `b` and its `db`. Lobster marks are real
   geometry 0.3 mm off their parents with the parents' `db`; dory marks lie on their parents with `db`
   0.3 mm above the parents'. The extra faces are lobster 167 (on 684) and dory 121 (on 772). Each mark is a
   fan whose first three corners give its parent's normal, which matches `RigMeshBuilder`'s
   fan-from-vertex-0 with one normal from the first three corners (read in the C# source, not run). A
   hinged mark's first triangle is tiny (0.2 % of its parent); a builder that drops degenerate triangles
   must keep it, or take the normal from the parent.
2. **Ramps.** Bake per scheme the per-slot, per-step ramps of §5 (or call `wearMats` for each condition
   and store them). Pass the table for the boat's condition as its paint table. With `FlatTones = 1` the
   ramps are already flat steps.
3. **⚠ Scheme grouping.** `HullWalkRigExtractor.SchemeStableGroups` merges materials whose ramps match in
   every scheme. Clean, a mark's ramp equals its parent's, so grouping on clean tables only would fold the
   marks into their parents. Group on clean **and** worst tables, or never merge a name in `WEAR.marks`.
4. **Actions.** clean → `grime` 0; buff → `finish` 0; repaint → `paint` 0. How fast each track climbs is
   game tuning and belongs in `GameConfig`/Def data; nothing here sets it.
5. **Cache key.** The rigs cache tables on `scheme|wearKey`, where `wearKey` is one digit per track in the
   order grime, finish, paint. The game can key the same way.

## 7. Checks and proof sheets

```bash
node tools/rig-recipes/boat-wear.mjs --base origin/main                # every check, against main
node tools/rig-recipes/boat-wear.mjs --boat dory                       # one boat
node tools/rig-recipes/boat-wear.mjs --sheets docs/art/proofs/boat-wear # also write the proof sheets
```

It refuses (exits non-zero) on any of these:
- the shared block differing between the rigs;
- any default render, face list, table or geometry differing from `--base`;
- a clean-wear pixel moving that isn't a near-tie (below);
- any table out of slot order, wrong length, not dark → light, or off the pool (every scheme × 36
  conditions), or a mark `group` that is not one flat tone;
- any piece of any mark without a 3 × 3 core (upright or slope-following) at any heading, in every build;
- the alpha mask changing between clean and worst;
- a step that doesn't read at SE in any scheme (at least 24 px move with mean OKLab ΔE of 0.02 or more).

**Near-ties.** On the lobster no pixel moves when the clean marks are added. On the dory 300 px of 80
clean renders move, each where the plain render's winning face already sits within 0.29 mm of the mark
along the view ray (mostly the far side's outer lap shadows seen through the lining at the same depth).
The check reads the depth buffer and allows a pixel only within the mark's standoff along the ray: 0.3 mm
along the normal is 0.3 mm / cos a along a ray meeting the face at a, and the bound is taken at a = 60°
(0.6 mm).

Sheets in `docs/art/proofs/boat-wear/` (each also as `-4x`):
- `lobster-grid-gelcoat`, `lobster-grid-harbour`, `dory-grid-pine-tar`, `dory-grid-dory-buff`: one track
  per row at the three-quarter bow heading (SE), the other tracks clean. Gelcoat and harbour both carry a
  boot-top stripe (blue on gelcoat, red on harbour);
- `lobster-headings`, `dory-headings`: cleanest and worst at all 8 headings;
- `harbour-lineup`: six lobster boats side by side (gelcoat new off the yard; harbour kept; spruce worked
  hard; ochre scrubbed but paint worn; buff left on the mooring; tarblack neglected).

## 8. What reads wrong, open questions, what was not verified

**Reads wrong or weak at 1x**
- Lobster **used/dirty**: the scum sits on the boot-top stripe without crossing it, and the patches'
  bottom edge is the stripe's top edge, so along the stripe the dirt has a straight lower edge. Only the
  filthy weed crosses the stripe (§2a, point 6).
- Lobster **weed** is one flat tone, so a run reads as a flat dark shape, a little like a decal.
- The lobster's grime patches reach a quarter to half of the topsides: a real scum line is lower, but a
  lower patch would be under 3 px at the stern-quarter headings.
- At SE (the grid heading) the lobster shows her port side, where the grime is mostly aft; the bow is
  clean. Her heaviest side-on grime is seen at E and W.
- On the **harbour** blue the used scum is quiet (a grey step on a mid blue); it reads from dirty on.
- **Dory**: her dirt is inside and blocky. Inside patches take whole strakes and their tops step from
  strake to rail; board patches are two lanes wide with the lanes' gaps showing, so they read as
  rectangles of stained board. The waterline itself is never seen from above.
- Lobster **worn** scuffs are subtle (the paint moves a step and greys); **peeling** reads clearly.
- **Oxblood chalked** falls to 3 tones: the pool has few reds near that hue.
- On the **buff** dory, **worn → peeling** moves little at SE: worn chafe and bare wood are both tan on a
  tan inside.

**For the owner to decide**
- Should repaint also make the finish polished (new paint is glossy)? The tracks are independent today,
  and the game can reset both.
- Dropped for slots: the house's exhaust soot, gurry on the lobster's sole, and rust runs (v1 had them).
  The lobster is at 16 of 16; one of them could come back in place of `crust` or `weedx`.
- v1's `growth` track (haul out to scrape the bottom) is gone; weed is now the worst grime step, reset by
  clean. If haul-out should stay a separate job, it needs a slot.
- Should the tarred inside of a dory chalk at all? Today it goes a dull dark grey-brown.

**Not verified**
- **Nothing was run in Unity.** There is no Unity, no GPU and no C# toolchain in this session. No
  EditMode or PlayMode test was run, and none is claimed to pass.
- The 0.3 mm standoff is believed to sit clear in the game's 32-bit private depth buffer
  (`IsoFacetHullFeature`, Depth32), from reading the shader and the feature, not from a frame.
- The rig-sha guard in the editor was not run against the new pins. They were computed with the same
  conventions the existing notes describe (CRLF working tree for the lobster, LF for the dory).

## 9. The rest of the fleet (step 4, not done)

Step 4 was not started. Steps 2 and 3 held, but it was left out to keep this PR to two boats that are fully
checked and documented. The table in §1 shows the headroom. The block extends to any rig by adding the shared
block, a `spec.own` and a list of marks:
- **Room for every mark** (6 or more free): Cape Islander, sport skiff, yacht tender, sport fishers.
- **Room for two marks**, which is enough for scuff plus one grime film: side dragger, both stern
  trawlers, go-fast, sloops, zodiacs.
- **The 18 lobster variants** come from one rig. They can take the lobster's spec almost as it stands,
  once their slot names are checked against it.
- **The stern trawler's wreck scheme** already bakes rust and weed into a scheme. With wear in place it
  could become "any scheme at worst", but that is a content decision.
