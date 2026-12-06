# Boat wear, grime and upkeep: design note and import list

**Pillars:** P5 Cozy but with Teeth (the sea marks a boat that works it), P2 Dory to Dynasty (a fleet you
keep shows it), P4 Earn It Then Automate It (upkeep is a job you do by hand first, then hand to crew).
**Scope of this pass:** the lobster boat (`lobsterBoatIsoRig.js`) and the dory (`doryIsoRig.js`), end to
end, as rig SOURCE. No scene, prefab or C# is changed. Nothing here was run in Unity.

A boat looks the way it is used and kept, and the player can **clean**, **buff** and **repaint** it (and
**haul it out** to scrape the bottom). That is done with two tools only:

1. **Ramp variants.** A slot that already exists (hull paint, deck, glass and so on) keeps its faces and
   only changes its ramp. The ramp is re-derived from the scheme's own ramp by a fixed rule, then snapped
   to the palette.
2. **Wear marks as geometry.** A few new faces lie exactly on top of existing faces, each on a new
   material index of its own: scuffs, rust runs, gurry and soil. When the boat is clean, a mark's slot
   copies the slot underneath it, so it can't be seen. From its first step it takes its own stain.

There is no sheet per wear level, and no texture, overlay, dither or noise. Each step is a different flat
palette ramp, and some steps also show a few flat shapes.

---

## 1. Inventory (step 1)

Slots are counted from the committed `HullMeshes/*HullMesh.asset` (the shader allows 16). Schemes are
counted from each rig's `schemeIds`/`PAINTS`/`SCHEMES`. "Wear words" are what a grep of the rig source
found for stripe, boot, exhaust, rust, weed, stain and wear: they show where something already exists,
not that a face is drawn. Recreation craft were not grepped.

| hull mesh(es) | rig | slots /16 | free | schemes | wear words in the rig today | this pass |
|---|---|---:|---:|---:|---|---|
| `lobster_boat_iso` | lobsterBoatIsoRig.js | 11 | 5 | 12 | stripe, boot, exhaust, rust, stain | **done: 11 → 15** |
| `dory_iso` | doryIsoRig.js | 8 | 8 | 5 | wear (bare-wood scheme) | **done: 8 → 10** |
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

- **Four tracks, each one independent, each reset by one action:**

  | track | steps | reset by | what drives it (the game decides the rates) |
  |---|---|---|---|
  | `grime` | clean · used · dirty · filthy | **clean** | trips, catch handled, bait, exhaust |
  | `finish` | polished · dull · chalked | **buff** | days at sea, sun |
  | `paint` | fresh · worn · peeling | **repaint** | seasons, groundings, hard landings |
  | `growth` | clean · slime · weed | **haul_out** | days afloat |

  That gives 4 × 3 × 3 × 3 = **108 conditions** per scheme. Each one is drawn by rule, never by hand.
- **Each slot is owned by at most one track.** For each step of that track the slot's ramp comes from a
  rule. Slots no track owns (iron, black, rope, tin, the dark shadow slot) never change.
- **Each mark belongs to one track and has a first step.** Below that step it copies the slot it lies on
  (it can't be seen). From that step on it takes its own stain ramp.
- **Every derived tone comes from the pool.** The pool is the rig's palette plus every tone in every
  clean scheme. The rule moves a tone in OKLab, then snaps it to the nearest pool tone. A ramp stays
  dark → light: a step that would land darker than the one below repeats that one.
- **A ramp keeps its hue.** A ramp with any chroma (the mean of its targets is at least 0.008) may only
  snap to tones within 35° of that hue, or to true greys. Without this rule, low-chroma stains zigzagged
  between the palette's warm browns and its blue- and green-greys (worst on the dory chafe and the
  lobster soil).
- **Outline unchanged.** A mark lies on its parent face and never goes past it, so the alpha mask is the
  same at every condition (the check below proves it at all 8 headings).
- **Every mark is a shape, at least 3 × 3 px at game scale.** This is measured per connected piece, at
  all 8 headings, at the worst condition.

### What each step does, per surface kind

| owned as | step 1 | step 2 | step 3 |
|---|---|---|---|
| finish · paint/gelcoat | **dull**: L pulled 12 % toward 0.62, chroma × 0.80, top highlight step dropped | **chalked**: L 30 % toward 0.80, chroma × 0.65, then dull | – |
| finish · wood (oiled/bare) | dull | chalked toward silver-grey: L 42 % toward 0.62, chroma × 0.40 | – |
| finish · tar | dull | chalked to a dull dark grey-brown: L 30 % toward 0.40, chroma × 0.60 | – |
| finish · metal | dull | chalked toward dull grey: L 32 % toward 0.56, chroma × 0.45 | – |
| grime · dirt | L − 0.035, 10 % toward weathered-wood brown | L − 0.07, 20 % | L − 0.105, 30 % |
| grime · salt (glass) | L 16 % toward 0.74, chroma − 24 % | 32 %, − 48 % | 48 %, − 72 % |
| growth (the boot slot) | slime stain | weed stain | – |

Every number is in `WEAR_RULE` / `WEAR_STAINS`, in the shared block (§4). The block is the same text in
both rigs, and the check refuses it if the copies differ.

## 3. The two boats

### Lobster boat: 11 → 15 of 16 (one spare)

Slots in order. The first 11 are unchanged, in their old order; the 4 marks are appended:

`hull boot cream deck grip glas blue steel iron blk dark` + `scuff rust gurry soil`

| slot | owned by | |
|---|---|---|
| hull, cream, blue | finish · paint | topsides, house and liner, trim |
| boot | growth | the boot top **is** the waterline band: it turns slime then weed. No mark is needed, because a mark there was only 2 px tall |
| steel | finish · metal | rails, hauler, mast |
| deck, grip | grime · dirt | the sole and the non-skid |
| glas | grime · salt | a salt film on the windows |
| iron, blk, dark | – | never change |

| mark | track | from | over | faces | where |
|---|---|---|---|---:|---|
| `scuff` | paint | worn | hull | 18 | wedge scuffs under the cove line where pots come aboard, at the bow, and where she lies to the wharf; worn = the paint a step off its value and greyed, peeling = primer under dark paint, laminate under light gelcoat |
| `rust` | paint | peeling | hull | 4 | runs under the hauler, the port hardtop post foot and the stern cleats |
| `gurry` | grime | dirty | grip | 5 | gurry, scale and bait on the sole: at the hauler, by the hold hatches, at the bait station aft; darker red-brown at filthy |
| `soil` | grime | dirty | cream | 4 | exhaust soot on the house's starboard aft corner, and splash on the liner by the hauler |

### Dory: 8 → 10 of 16

`paint trim inner wood boards iron rope tin` + `chafe gurry`

| slot | owned by | |
|---|---|---|
| paint, trim | finish · paint (finish · wood on the bare pine-tar scheme) | |
| inner | finish · tar where she is tarred inside, else finish · paint | |
| boards | grime · dirt | the floorboards |
| wood, iron, rope, tin | – | never change |

| mark | track | from | over | faces | where |
|---|---|---|---|---:|---|
| `chafe` | paint | worn | inner | 30 | across the inside lap line where oars, gear and knees rub; peeling shows the wood under paint or tar |
| `gurry` | grime | dirty | boards | 6 | whole floorboard pieces stained |

**The dory has no growth slot, and no marks on her outside.** From the camera's height her flared sides
face down, so only her inside can be seen. A mark on the outside never reaches the screen. The growth
track is still carried in data (so one save shape fits every boat), but on her it draws nothing.

## 4. Where it lives in the rig

- `// ==== BOAT WEAR — shared block, v1` … `// ==== END BOAT WEAR`: identical in both rigs. It holds the
  tracks, the palette pool, the snap, the rules, the stains, `wMark` (mark geometry) and `wearTable`.
- **Opt-in and additive.** Without `opts.wear`, `render()`, `faces()`/`faceList()`, every anchor,
  every table and every number are byte-identical to main. This was checked over 96 lobster and 80 dory
  renders: 0 px differ.
- `render(dir, { paint|scheme: id, wear: { grime, finish, paint, growth } })`. A step may be given as an
  index or a name, and a missing track means clean. `wear: true` (or `{}`) draws the clean marks, which
  is pixel-identical to no wear apart from the near-ties in §6.
- Exports: `WEAR` (the model: tracks, order, slots before/after, owner per slot, marks, palette, bias,
  rule), `wearFaces()` (the mark faces), `wearMats(id, cond)` (the table for one scheme at one condition).
- Painter options for proofs: `opts.flat` (no dither threshold), `opts.outline:false`, `opts.zbuf` (an
  out-buffer for the depth test). None of them changes the default.

## 5. Assembling a table (what the game needs)

The game does **not** need 108 tables per scheme. A table is put together slot by slot:

1. A base slot no track owns keeps the scheme's ramp.
2. A base slot owned by track *t* takes the ramp *t*'s rule gives at the boat's step of *t*.
3. A mark slot whose track is below its `from` step copies slot 2's result for the slot it lies `over`.
   Otherwise it takes its own stain at that step. The stain reads the scheme's **own** clean table, never
   the derived one, so a mark's colour depends on its own track only.

So per scheme the data is, for each slot, one ramp per step of the track that owns it (at most 4), plus
each mark's stain per step. For the lobster that is at most 15 × 4 ramps per scheme. `wearMats(id, cond)`
is the reference: any table the game builds must match it.

**Boat condition is saved state.** It is four small integers per boat. Unlike tide and weather it is not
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

1. **Mesh bake.** Append `wearFaces()` to the baked hull faces, keeping each face's `mat` (it maps to
   the slot index in `WEAR.slots`: lobster 11–14, dory 8–9) and its `db` (a depth bias of
   `WEAR.bias` = 0.0005 m, applied in world z like the faces already using `db`). The extra faces are
   lobster 31 (on 684) and dory 36 (on 772). Each mark is written as a fan whose first corner sits where
   its outline crosses the parent's diagonal. That matches `RigMeshBuilder`'s fan-from-vertex-0 with
   one normal from the first three corners, which was read in the C# source, not run.
2. **Ramps.** Bake per scheme the per-slot, per-step ramps of §5 (or call `wearMats` for each condition
   and store them). Pass the table for the boat's condition as its paint table. With `FlatTones = 1` the
   ramps are already flat steps.
3. **⚠ Scheme grouping.** `HullWalkRigExtractor.SchemeStableGroups` merges materials whose ramps match in
   every scheme. Clean, a mark's ramp equals its parent's, so grouping on clean tables only would fold
   `scuff` into `hull`. Group on clean **and** worst tables, or never merge a name in `WEAR.marks`.
4. **Actions.** clean → `grime` 0; buff → `finish` 0; repaint → `paint` 0; haul out → `growth` 0. How fast
   each track climbs is game tuning and belongs in `GameConfig`/Def data; nothing here sets it.
5. **Cache key.** The rigs cache tables on `scheme|wearKey`, where `wearKey` is one digit per track in
   the order grime, finish, paint, growth. The game can key the same way.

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
- any table out of slot order, wrong length, not dark → light, or off the pool (every scheme × 108
  conditions);
- any piece of any mark without a full 3 × 3 core at any heading;
- the alpha mask changing between clean and worst;
- a step that doesn't read at SE in any scheme (at least 24 px move with mean OKLab ΔE of 0.02 or more).

**Near-ties.** On the dory, 150 px of 80 clean renders move when the wear faces are added. Every one is a
pixel where the plain render's winning face already sits within 0.45 mm of the mark's parent (an outer
lap shadow seen through the lining at the same depth). The check reads the depth buffer and allows
exactly those. On the lobster none move.

Sheets in `docs/art/proofs/boat-wear/` (each also as `-4x`):
- `lobster-grid-gelcoat`, `lobster-grid-harbour`, `dory-grid-pine-tar`, `dory-grid-dory-buff`: one track
  per row at the three-quarter bow heading (SE), the other tracks clean;
- `lobster-headings`, `dory-headings`: cleanest and worst at all 8 headings;
- `harbour-lineup`: six lobster boats side by side (gelcoat new off the yard; harbour kept; spruce worked
  hard; ochre scrubbed but paint worn; buff left on the mooring; tarblack neglected).

## 8. What reads wrong, open questions, what was not verified

**Reads wrong or weak at 1x**
- Lobster **worn** scuffs are subtle: the paint only moves a step and greys. **Peeling** reads clearly.
- On the harbour blue, the lobster's **peeling** flecks are pale. They might read as glints rather than
  bare primer.
- Lobster **rust** draws 0 px at N and S (the hull side is edge-on), and **soil** draws 0 px at SE and S
  (the house's starboard aft corner and the liner are hidden from there). Both show at the other headings.
- **Oxblood chalked** falls to 3 tones: the pool has few reds near that hue.
- On the **buff** dory, **worn → peeling** moves only 38 px at SE: worn chafe and bare wood are both tan
  on a tan inside.
- The dory's gurry is small at 1x. It is better since the gurry was darkened, but it is still the
  quietest mark.

**For the owner to decide**
- Should repaint also make the finish polished (new paint is glossy)? The tracks are independent today,
  and the game can reset both.
- Is growth reset only by a haul-out, or should a scrub alongside the wharf take it from weed back to
  slime?
- The dory has no growth. Is that right for a boat that may lie on a mooring? (From above you would never
  see her bottom anyway.)
- Gurry is now a dark bait-red-brown. Earlier tries read as red paint, then as cardboard.
- Should the tarred inside of a dory chalk at all? Today it goes a dull dark grey-brown.

**Not verified**
- **Nothing was run in Unity.** There is no Unity, no GPU and no C# toolchain in this session. No
  EditMode or PlayMode test was run, and none is claimed to pass.
- The 0.5 mm mark bias is believed to sit about 80 steps clear in the game's 32-bit private depth buffer
  (`IsoFacetHullFeature`, Depth32). That comes from reading the shader and the feature, not from a frame.
- The rig-sha guard in the editor was not run against the new pins. They were computed with the same
  conventions the existing notes describe (CRLF working tree for the lobster, LF for the dory).

## 9. The rest of the fleet (step 4, not done)

Step 4 was not started. Steps 2 and 3 held, but it was left out to keep this PR to two boats that are fully
checked and documented. The table in §1 shows the headroom. The block extends to any rig by adding the shared
block, a `spec.own` and a list of marks:
- **Room for every mark** (6 or more free): Cape Islander, sport skiff, yacht tender, sport fishers.
- **Room for two marks**, which is enough for scuff plus one grime mark: side dragger, both stern
  trawlers, go-fast, sloops, zodiacs. On a zodiac, growth would be a ramp swap with no marks.
- **The 18 lobster variants** come from one rig. They can take the lobster's spec almost as it stands,
  once their slot names are checked against it.
- **The stern trawler's wreck scheme** already bakes rust and weed into a scheme. With wear in place it
  could become "any scheme at worst", but that is a content decision.
