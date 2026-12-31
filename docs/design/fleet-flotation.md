# Fleet flotation — resting drafts and watertight clamps for the rig-pack hulls

**What this is.** The hand-authored gameplay half of **twenty-three** incoming hulls:
`RestingDraftMeters`, `WatertightDeckHeightMeters` and `WatertightHalfBeamMeters` for the 18
lobster-boat variants, the two coast-guard RHIB builds, the reshaped sport skiff and the two sport
fishers. The baker never writes these three fields — that is what lets them survive a re-bake
(`RigMeshAssetBaker`, and the `HullMeshDef` field docs) — so they have to be derived and written by
hand, once, against a method somebody can check.

**Status (2026-08-16). ~~Not yet on any asset~~ — SHIPPED.** This section used to say the numbers were
"not yet on any asset, because no `HullMeshDef` exists for these hulls yet". That went stale the day
#541 and #543 landed: all 23 hulls have a committed `HullMeshDef` carrying these drafts, none of the four
rigs is in `HullMeshFleet.NotHulls` any more, and the coverage test in that fixture is no longer inert.
**The assets are the source of truth; this document is the derivation behind them.**

The gameplay half landed next, on the owner's 2026-08-15 ruling that the new boats go dev-picker
sailable: all 23 now carry a `BoatHullDef` too. That def has its own draft field, and it is **not** this
one — see §9.

**⚠️ Nothing here is provisional any more.** This document was written when the zodiac and sport-skiff-v2
rigs were pack-only and could not be checked against a committed source. All three rigs were imported on
2026-08-14 and **every number in §4 and §5 was re-verified against them** — see those sections. The
provisional flag is now derived from disk (`TheProvisionalFlag_IsExactlyWhetherHerRigIsOnDisk`), so it
cannot go stale again.

**⚠️ Two hulls were missing from this document entirely.** The sport fisher (§6) is a genuinely
different model from the sport skiff — 16.2 m and 27.4 m battlewagons, not a 7.0 m skiff — and the two
arriving in one art drop caused them to be conflated in the bake handoff. She was ruled IN by the owner
on 2026-08-14 and derived by this document's own method. The count went 21 → 23.

---

## 1. What the field actually controls

`HullMeshDef.RestingDraftMeters` is a **design waterline drawn exactly** — how far up a hull's planking
the sea stands at rest, in metres above the rig origin. Every boat rig's pivot is the keel bottom
("amidships, keel bottom, centreline"), so it doubles as her resting draft. `HullSettleMath`
pre-divides by the iso projection gain, so the number typed here is the number the sea draws.

**It is not a hydrostatic result, and the shipped fleet proves it.** Solving a crude block displacement
for each committed hull and comparing against her authored draft:

| hull | LOA | mass kg | authored draft | hydrostatic T\* | ratio |
| --- | --: | --: | --: | --: | --: |
| dory | 4.5 | 400 | 0.11 | 0.14 | 0.80 |
| punt | 5.2 | 700 | 0.19 | 0.18 | 1.06 |
| sport skiff | 7.0 | 950 | 0.19 | 0.13 | 1.41 |
| console skiff | 7.0 | 1200 | 0.21 | 0.17 | 1.24 |
| lobster boat | 12.0 | 6800 | 0.50 | 0.33 | 1.53 |
| cape islander | 12.9 | 6000 | 0.53 | 0.25 | 2.12 |
| side dragger | 25 | 90000 | 1.10 | 1.00 | 1.10 |
| stern trawler | 38 | 316000 | 1.60 | 1.52 | 1.05 |
| trawler Mk2 | 38 | 330000 | 1.63 | 1.59 | 1.03 |
| coastal packet | 60 | 1244000 | 1.90 | 2.40 | 0.79 |
| tanker | 110 | 7668000 | 2.47 | 4.40 | 0.56 |

The ratio swings 0.56 → 2.12. There is no physics being honoured here and there should not be: these
are look numbers, tuned so a hull reads right on screen. **Do not "correct" the fleet toward
hydrostatics.**

What *is* consistent is the ladder. Across the 12–38 m band — four different hull types — draft/LOA
sits in **0.041–0.044**. That band is the calibration target for anything landing in it, and every
hull in this document does.

## 2. The invariant that decides the hard cases

> **`RestingDraftMeters` ≤ `WatertightDeckHeightMeters`.**

The clamp bounds the drawn waterline so the sea can never climb past the lowest open interior surface.
If the design waterline is *above* that line, the boat is authored to float with her cockpit sole
underwater and the clamp spends its life fighting the draft. Nine of the eleven committed hulls satisfy
it; the dory and punt are the exceptions, and both are open flat-bottomed boats whose "deck" is a
floorboard essentially at the waterline. Every hull in this document satisfies it.

---

## 3. The 18 lobster variants

### The anchor is exact

`lobsterBoatIsoRig.js` — the shipped `hullmesh.lobster_boat_iso`, `RestingDraftMeters` 0.50 — carries
`L = 12.0`, `DECK = 0.50`, `RAKE = 0.50` and an offsets table **byte-identical** to the variants rig's
`northumberland` table. So `standard/*/northumberland` **is** her, and her three authored values pin the
whole family. Every derived number below reproduces hers exactly at that cell.

### Style is not a hull axis — measured, not assumed

All 18 sidecars report identical `loa`/`beam`/`depth`/`freeboard`/`sole`/sheer half-width within each
`(size, region)` pair. The style axis (`open` / `hardtop`) changes the roof cantilever and the arch, not
the planking. **9 distinct hull-metric sets, 18 hulls** — so `open` and `hardtop` of the same
size+region share one row.

### Draft scales with the rig's own depth scalar

The rig scales every vertical hull dimension by `dep` (`inshore` 0.88, `standard` 1.00, `offshore` 1.10)
and sets `DECK = 0.50 · dep`. Taking the draft down the same scalar makes all three sizes float at the
same proportional point on their own planking, and reproduces the anchor exactly:

```
draft = 0.50 · dep   →   inshore 0.44 · standard 0.50 · offshore 0.55
```

### ⚠️ Region deliberately gets NO draft delta — and here is the measurement

Region *is* a genuine hull-form axis: at 12 m the bottom half-width amidships runs Fundy 1.44,
Northumberland 1.50, Newfoundland 1.58, so a Fundy boat really would sit deeper than a Newfoundland one
at equal displacement. Solving displacement over each region's own station table, at a mass held
constant per size and an effective density calibrated on the anchor:

| size | Northumberland | Fundy | Newfoundland | spread |
| --- | --: | --: | --: | --: |
| inshore | 0.440 | 0.469 | 0.410 | 59 mm |
| standard | 0.500 | 0.533 | 0.466 | 67 mm |
| offshore | 0.550 | 0.586 | 0.513 | 73 mm |

Two facts kill it:

1. **It is one pixel.** The worst deviation from the size-scalar answer is 37 mm. At 32 px/m that is
   **1.2 px of drawn waterline** — below the threshold at which anyone could adjudicate it by eye.
2. **It breaks the §2 invariant.** Fundy at every size lands *above* her own cockpit sole (0.533 vs a
   0.50 sole at standard), so she would be authored to float with her working deck under water and the
   watertight clamp would fight her draft for the life of the boat.

So the region axis changes the picture of the hull and not the height she floats at. Recorded here
because it was asked and measured, not waved off.

### The table

`WatertightDeckHeightMeters` is the rig's own `DECK` constant (`0.50 · dep`), confirmed against each
sidecar's `hull.sole` and its cockpit `DECK` polygon z. `WatertightHalfBeamMeters` is the hull's true
maximum sheer half-width carried out by the margin the committed lobster boat already uses
(2.50 / 2.220 = 1.126) — generous is a touch drier, too small re-opens far-rail flooding.

| size / region | draft | deck | half-beam | true half-beam |
| --- | --: | --: | --: | --: |
| inshore / northumberland | 0.44 | 0.44 | 2.00 | 1.776 |
| inshore / fundy | 0.44 | 0.44 | 1.95 | 1.728 |
| inshore / newfoundland | 0.44 | 0.44 | 2.04 | 1.808 |
| **standard / northumberland** | **0.50** | **0.50** | **2.50** | 2.220 |
| standard / fundy | 0.50 | 0.50 | 2.43 | 2.160 |
| standard / newfoundland | 0.50 | 0.50 | 2.55 | 2.260 |
| offshore / northumberland | 0.55 | 0.55 | 2.85 | 2.531 |
| offshore / fundy | 0.55 | 0.55 | 2.77 | 2.462 |
| offshore / newfoundland | 0.55 | 0.55 | 2.90 | 2.576 |

The bold row is the anchor: it must equal the committed `LobsterBoatIsoHullMesh.asset` field for field,
and `FleetFlotationTableTests` asserts exactly that against the shipped asset.

Every half-beam clears its own cell: the variants bake at 480 px / 32 px per m, so the fixture's
`halfBeam < cellW/2` bound is 7.5 m against a worst case of 2.90.

---

## 4. Coast-guard zodiac — two builds

Her sidecar carries `derivedFromRigSha256` and it **matches her own rig exactly**, so her geometry is
trustworthy as supplied.

**✅ Re-verified 2026-08-14 against the now-committed `zodiacIsoRig.js`** (LF sha256 `66e5a977…`, which
is the SHA her sidecar pins). Her sidecar reports `beam_over_tubes_m` 2.96 / 2.80 — exactly the 1.480 /
1.400 true half-beams tabulated below — and cockpit `z` 0.420 / 0.403, exactly the soles. Both authored
drafts reproduce the console skiff's 0.750 draft/sole to the centimetre. **Nothing moved.**

She is a chined deep-V with an inflated collar swept along the sheer. Landmarks, from the rig's own
loft (`hullHalf()`), in metres above the keel:

| build | LOA over tubes | sole | chine (amid) | sheer (amid) | collar underside |
| --- | --: | --: | --: | --: | --: |
| hurricane | 7.28 | 0.420 | 0.600 | 0.810 | 0.540 |
| frc | 6.66 | 0.403 | 0.576 | 0.778 | 0.508 |

**Rest state, and what `plane(t)` does to it.** She carries a planing pose in her rig
(`hump_pitch 11.5°`, `cruise_pitch 6.6°`, `lift_px 9` — 0.28 m of lift at 32 px/m). That is a **pose the
presenter applies on top of the datum**, not a second draft: `RestingDraftMeters` is documented as where
the sea stands "when she is floating **at rest**", and the field has no throttle input. So her draft is
her at-rest draft and planing lifts her out of it, which is the correct RHIB behaviour and needs no new
field.

Drafts are set at the console skiff's draft/sole ratio (0.750) — the nearest small-planing-boat
precedent in the committed fleet — and cross-check cleanly on both other axes:

| build | draft | deck | half-beam | implied mass | draft/LOA |
| --- | --: | --: | --: | --: | --: |
| hurricane | 0.32 | 0.42 | 1.61 | 1035 kg | 0.0440 |
| frc | 0.30 | 0.40 | 1.52 | 804 kg | 0.0450 |

Both land in the fleet's 0.041–0.044 band, both leave the collar 0.21–0.22 m clear of the water at rest
(right for a RHIB: the tube kisses the sea when she rolls, it does not carry her), and both satisfy §2
with ~0.10 m to spare. Half-beam is measured over the **tubes** (the sidecar's `beam_over_tubes_m`),
carried out by the small-boat margin 1.25/1.15.

---

## 5. Sport skiff v2 — she does not inherit

**⚠️ Her pack sidecar is stale and would have told you she does.** `sportSkiffIsoRig.gameplay.json`
pins `derivedFromRigSha256 = 03c6755a…`, which is the LF hash of the **committed** 366-line rig, not of
the 1025-line v2 beside it. It reports a 0.28 sole; the v2 rig says `DECK = 0.46`. Deriving her from
that sidecar produces the committed skiff's numbers and looks perfectly reasonable.

Read off the v2 rig itself, she is a different hull at the same 7.0 m:

| | committed | v2 |
| --- | --: | --: |
| max beam | 2.30 | 2.54 |
| sheer (amid) | 0.62 | 1.10 |
| sole (`DECK`) | 0.28 | 0.46 |
| section | soft-chine trapezoid | chined deep-V, 0.04 keel-pad half-width |

Her draft is the equal-mass hydrostatic answer against her own predecessor: calibrate an effective
density on the committed skiff (950 kg at her authored 0.19 m), then float the v2's section at the same
mass and the same density. She comes out at **0.363 m, +173 mm** — which is what a deep-V with almost no
waterplane down at the keel does. She is heavier than 950 kg in reality, so this is if anything shallow.

| | draft | deck | half-beam | draft/sole | draft/LOA |
| --- | --: | --: | --: | --: | --: |
| sport skiff v2 | 0.36 | 0.46 | 1.38 | 0.789 | 0.0519 |

`draft/sole` sits between the console skiff (0.750) and the stern trawler (0.914). `draft/LOA` runs
above the 12–38 m band, which is expected: the band is a displacement-hull ladder and she is a deep-V
at the small end. **The reshape justifies the delta; she is a second hull under a new id and the
committed skiff keeps her own numbers untouched.**

**✅ Confirmed 2026-08-14 by an independent source.** This section was derived off the v2 rig *because*
the sidecar available at the time was stale. Art then reissued that sidecar against the v2 rig, and it
reports `beam` 2.54 (→ true half-beam **1.270**), `sole` **0.46** and `sheerAmid` **1.10** — the exact
three figures this section read off the rig source. The stale-sidecar diagnosis and the numbers derived
around it both stand. The v2 rig is now committed as **`sportSkiffMk2IsoRig.js`**.

⚠️ **She is filed under a Mk2 filename, and that is not cosmetic.** Art ships her as
`sportSkiffIsoRig.js` — the same name *and the same installed global* (`SportSkiffIso`) as the committed
366-line rig that draws the shipped sport skiff. Overwriting that file would silently reshape a hull
already in the game. `docs/art/rigs/**` is read-only to us, so the collision is flagged upstream rather
than patched; it is latent because a bake loads one rig into a fresh host, but anything that ever loads
two rigs into one host gets the wrong boat with no error.

---

## 6. Sport fisher — two battlewagons, and the band decides her

⚠️ **She is not the sport skiff's v2.** The two arrived in one art drop and were conflated in the bake
handoff; they are different models by an order of magnitude in displacement. She was outside the
original 21-hull table entirely. **Owner ruled her IN on 2026-08-14**, so she is derived here by this
document's own method.

Her rig is committed as `sportFisherIsoRig2.js` (LF sha256 `152eb5f3…`, the SHA both her sidecars pin).
Measured in the standalone V8 harness against the rig's own loft — and every figure agrees with her two
sidecars exactly:

| build | LOA (`L`) | sole (`DECK`) | max sheer half-width | cell | px/m |
| --- | --: | --: | --: | --- | --: |
| convertible (53′) | 16.2 | 1.25 | 2.580 | 820 × 770 | 32 |
| skybridge (90′) | 27.4 | 2.05 | 3.660 | 1200 × 1170 | 32 |

### Why the band, and not the draft/sole precedent

**She is the first hull in this document whose LENGTH lands inside the 12–38 m band.** §1 says that band
— draft/LOA 0.041–0.044, holding across four different hull types — "is the calibration target for
anything landing in it". The zodiac and the sport skiff sit below the band by length, so for them the
draft/sole precedent was the only available anchor and band agreement was a bonus. For this hull the
rule applies directly.

⚠️ **The two methods cannot both be honoured here, and that is worth stating plainly.** A sportfisher's
cockpit sole stands far higher over her waterline than a workboat's, so:

| method | convertible | skybridge |
| --- | --: | --: |
| draft/LOA band (0.041–0.044) | 0.66 – 0.71 | 1.12 – 1.21 |
| draft/sole precedent (0.750–1.00) | 0.94 – 1.25 | 1.54 – 2.05 |

They do not overlap. The band wins on §1's own wording, and the resulting draft/sole (0.536 / 0.551)
is recorded as a deliberate departure rather than smoothed over — the same treatment §3 gives the
region axis. **If the owner judges her to ride too high by eye, the draft is the number to move and
this is the trade he is adjudicating.**

Draft is the band floor (0.041), rounded **up** to the centimetre so the rounded value stays in band.
Deck is the rig's own `DECK`. Half-beam is her true max sheer half-width carried out by the lobster
family's margin (2.50 / 2.220 = 1.126) — she is in that size class and up, so the small-boat margin
(1.087) would be the wrong precedent.

| build | draft | deck | half-beam | true half-beam | draft/LOA | draft/sole |
| --- | --: | --: | --: | --: | --: | --: |
| convertible | 0.67 | 1.25 | 2.91 | 2.580 | 0.0414 | 0.536 |
| skybridge | 1.13 | 2.05 | 4.12 | 3.660 | 0.0412 | 0.551 |

Both satisfy §2 with room to spare (0.58 m and 0.92 m of dry sole), both clear their own cell easily
(2.91 against 12.81 m, 4.12 against 18.75 m), and `TheSportFisher_SitsInTheFleetsDraftLoaBand` pins the
band claim.

**Not derived here:** her planing pose. Like the zodiac's, `plane(t)` is presenter-applied on top of
the datum, so these are at-rest drafts and no new field is needed.

---

## 7. Proposed ids

Ids follow `hullmesh.snake_case` with the fleet's `_iso` suffix and are **append-only once baked**:

- `hullmesh.lobster_{size}_{style}_{region}_iso` × 18
- `hullmesh.zodiac_hurricane_iso`, `hullmesh.zodiac_frc_iso`
- `hullmesh.sport_skiff_mk2_iso`
- `hullmesh.sport_fisher_convertible_iso`, `hullmesh.sport_fisher_skybridge_iso`

⚠️ **The ids are a proposal; the numbers are not.** The bake PR owns the ids. The table is keyed by
`(size, style, region)` / build, which is unambiguous, so if the bake picks different ids only the key
column moves — and `RigFileFor()` in the fixture, which maps a row to the rig it was cut from.

## 8. What drafts do not fix

Hulls visually sitting too low was diagnosed as **iso gain plus animator phase**, not draft. If a hull
looks wrong in the water at the number above, measure before touching it — the draft may be right and
the presentation at fault.

---

## 9. The OTHER draft — `BoatHullDef.DraughtMeters`, and the ratio between them

Everything above is `HullMeshDef.RestingDraftMeters`: **where the sea is drawn on her planking.** It is
not the field that decides where she runs aground. That one is `BoatHullDef.DraughtMeters`, it lives on
a different asset with a different owner, and the two have been mistaken for each other more than once —
the console skiff reads 0.21 on one and 0.55 on the other.

**They are not independent.** `water-rendering.md` records the side dragger's mesh draft being set by
"the same ≈0.38 visual-to-gameplay-draught ratio applied to her 2.9 m `DraughtMeters`" — and that ratio
turns out to reproduce the *entire* shipped fleet, not just her:

| hull | gameplay draught | drawn waterline | ratio |
| --- | --: | --: | --: |
| dory | 0.30 | 0.11 | 2.727 |
| punt (upgraded) | 0.55 | 0.19 | 2.895 |
| console skiff | 0.55 | 0.21 | 2.619 |
| sport skiff | 0.50 | 0.19 | 2.632 |
| sport skiff (twin) | 0.55 | 0.19 | 2.895 |
| cape islander | 1.40 | 0.53 | 2.642 |
| lobster boat | 1.30 | 0.50 | 2.600 |
| side dragger | 2.90 | 1.10 | 2.636 |
| stern trawler | 4.20 | 1.60 | 2.625 |
| trawler Mk2 | 4.30 | 1.63 | 2.638 |
| coastal packet | 5.00 | 1.90 | 2.632 |
| tanker | 6.50 | 2.47 | 2.632 |

Eleven hulls of four different types across a 25× range of length, and ten of them sit inside
2.60–2.65. The two outliers are both the same case — a hull given a heavier engine without her art being
re-lofted (the upgraded punt and the sport twin each inherit a sister's mesh draft), which is a reason,
not a counterexample. **So `DraughtMeters = RestingDraftMeters / 0.38`, rounded to the fleet's 0.05 m
granularity, is the rule.** Every gameplay draught in the 23-hull pack was derived that way rather than
eyeballed, and at the one cell where a committed answer already existed — `standard/*/northumberland`,
which §3 establishes IS the committed lobster boat — it reproduces her authored 1.30 m exactly.

`FleetHullDefLadderTests` pins both halves: the band fleet-wide, and exact agreement on the hulls
derived by it.

⚠️ **Do not read this as physics either.** It is the same kind of number as §1's: a drawn waterline is
a look, a gameplay draught is a grounding rule with a safety margin baked in, and 0.38 is the constant
this project has consistently chosen between them. It is a *consistency* rule, and its value is that a
hull re-lofted by art has one obvious right answer on the gameplay side.

---

## 10. New hulls intake, batch 1 (2026-12-08)

Rows in `FleetFlotationTableTests.Authored` for the new hulls whose rigs are now in `docs/art/rigs/`.
None is baked yet, so every row is inert until her `HullMeshDef` exists (the table's own handover).

**Method, one rule for all.** Draft is the walk's `DWL` (the rig's own waterline; `hull-layout-check.mjs`
B5 holds the row to it within 15 mm). Deck is the walk's `cockpitZ`. True half-beam is half the walk's
`beam_m`. The clamp half-beam is that carried out by the lobster margin (2.50 / 2.220 = 1.126) and rounded
**up** to the centimetre, which reproduces the express cruiser (1.525 -> 1.72), the go-fast (1.10 -> 1.24)
and the bowrider (1.145 -> 1.29) exactly.

| hull | mesh id | LOA | draft | deck | half-beam | true half-beam |
| --- | --- | --: | --: | --: | --: | --: |
| mussel boat | `hullmesh.mussel_boat_iso` | 10.5 | 0.45 | 0.80 | 2.54 | 2.25 |
| lease scow | `hullmesh.lease_scow_iso` | 8.0 | 0.30 | 0.55 | 1.69 | 1.50 |
| banks schooner | `hullmesh.banks_schooner_iso` | 40.0 | 4.50 | 5.95 | 4.51 | 4.00 |
| rescue lifeboat | `hullmesh.coast_guard_lifeboat_iso` | 14.6 | 1.40 | 2.35 | 2.43 | 2.15 |
| island landing craft | `hullmesh.island_landing_craft_iso` | 18.0 | 0.95 | 1.40 | 3.50 | 3.10 |
| lobster collector | `hullmesh.lobster_carrier_iso` | 14.0 | 0.80 | 1.25 | 2.82 | 2.50 |
| purse seiner | `hullmesh.purse_seiner_iso` | 27.0 | 1.15 | 2.45 | 4.51 | 4.00 |
| scallop dragger | `hullmesh.scallop_dragger_iso` | 22.0 | 0.95 | 2.10 | 3.95 | 3.50 |

The purse seiner and the scallop dragger were set on §1's band by their kit (27 x 0.0426 = 1.15,
22 x 0.0432 = 0.95); both land in it.

| hull | mesh id | LOA | draft | deck | half-beam | true half-beam |
| --- | --- | --: | --: | --: | --: | --: |
| harbour tug | `hullmesh.harbour_tug_iso` | 22.0 | 1.60 | 2.50 | 4.51 | 4.00 |

The harbour tug's 1.60 is a DRAWN draught (draft/LOA 0.073, a real tug draws nearer 3 m), kept shallow by
review so she sits with a fleet whose 25 m dragger draws 1.10. A service boat, not for sale to the player.

The schooner's draft/LOA is 0.1125, far off §1's 0.041–0.044 band. She is past its 12–38 m span (40 m) and a
deep, heavy-displacement banker loaded (her walk's `qa.flotation`: 358 t over a 32 m waterline), so the rig's
own loft is kept rather than the band; if she sits too deep by eye, this is the number to move.

The lifeboat's draft (1.40, draft/LOA 0.096) is also off the band although she is inside its span: it is the
brief's draught for a self-righting all-weather lifeboat, drawn, not measured. Same remedy if it reads deep.

The landing craft's 0.95 is her LOADED waterline (about 0.65 light, by her kit's estimate); there is one draft
field, so the loaded one stands. Both cargo hulls' numbers are their kit's estimates. They are floated here,
not sized or placed to today's wharves: cargo vessels are for the larger ports still to be built.

**Held back, and why.** These open boats float above their own floor: the open-boat exception §2 names for
the dory and punt, which carry it on their assets. The table refuses a row that breaks §2
(`EveryAuthoredHull_FloatsAtOrBelowHerOwnDeck`), so their numbers wait for the project lead: either they go on
each `HullMeshDef` at the bake as the dory's did, or the deck is ruled to be the waterline.

| hull | mesh id (proposed) | LOA | draft (DWL) | floor (cockpitZ) | half-beam | true half-beam |
| --- | --- | --: | --: | --: | --: | --: |
| oyster skiff | `hullmesh.oyster_skiff_iso` | 5.5 | 0.15 | 0.05 | 1.13 | 1.00 |
| sea kayak | `hullmesh.sea_kayak_iso` | 5.2 | 0.125 | 0.04 | 0.31 | 0.275 |
| canoe | `hullmesh.canoe_iso` | 4.9 | 0.13 | 0.03 | 0.51 | 0.45 |
| sailing dinghy | `hullmesh.sailing_dinghy_iso` | 4.2 | 0.14 | 0.11 | 0.79 | 0.70 |

**Bake 1 (2026-12-09): ruled the dory's way.** The sea kayak carries the numbers above on her
`HullMeshDef` (`RestingDraftMeters`, `WatertightDeckHeightMeters`, `WatertightHalfBeamMeters`), as the dory
does, and stays out of `Authored`; `EveryFleetHull_HasFlotation_FromItsAssetOrFromThisTable` accepts the
asset. The lease scow kept her table row and her def carries it exactly. Each def's
`WakeSternOffsetMeters` is half her rig's loft length, the dory's rule. Their gameplay `DraughtMeters`
(scow 0.80, kayak 0.33) sit on the fleet's 1/0.38 ratio to the drawn draft.

The oyster skiff and the canoe were baked the same way and then held back: `HullLiningSeaGuardTests`
found inside-lining faces under their waterline baked exterior (skiff 16 vertices, lowest 0.07 m; canoe 13,
lining 0.016 m over the keel), the dory's old fault, so the sea would draw inside them. The canoe's numbers
above stand for when her rig is fixed. The sailing dinghy was baked on 2026-12-29 with her row above
on her `HullMeshDef`, `WakeSternOffsetMeters` 2.1 and gameplay `DraughtMeters` 0.37.

**Bake 2 (2026-12-09): the oyster skiff.** Her rig now runs the bottom out to the chine, stops the inside
planking at the bow deck's bulkhead and stands its after edge 6 mm off the transom. Re-baked, the guard finds
no inside-lining vertex under her waterline with side code 0. She carries the numbers above on her
`HullMeshDef`, as the kayak does, with `WakeSternOffsetMeters` 2.75 (half her 5.5 m loft) and gameplay
`DraughtMeters` 0.40.

**Bake 2: the canoe.** A first lining fix (a 0.048 m foot, 0.02 m inboard, closed two segments short of each
stem) still left 3 inside-lining vertices under the waterline with side code 0, on the forward-most bottom face
on the starboard side. The second fix makes her planking's bottom the outer bottom drawn in and lifted 0.048 m,
cut on the same diagonals as the outer faces. Re-baked, the guard finds none. Her numbers above go on her
`HullMeshDef`, as the kayak's do, with `WakeSternOffsetMeters` 2.45 (half her 4.9 m loft) and gameplay
`DraughtMeters` 0.35. The kayak, re-baked from the same rig both times, came out with the same vertices,
indices and bounds; only her deck's rig stamp moved.
**Bake 3 (2026-12-11): the purse seiner, the rescue lifeboat, the scallop dragger and the harbour tug.** Each
is baked from her rig on main, which matches her kit's last fix blob for blob (the dragger's 1.9 m headroom
below, the tug's raised wheelhouse). All four keep their table rows above, and each `HullMeshDef` carries her
row exactly, with `WakeSternOffsetMeters` half her rig's loft length `L` (seiner 13.5, lifeboat 7.0, dragger
11.0, tug 10.6). Their gameplay `DraughtMeters` follow the 1/0.38 rule to the fleet's 0.05 m: seiner 3.05,
lifeboat 3.70, dragger 2.50, tug 4.20. The lifeboat's and the tug's are deep for their length because their
drawn drafts are (see above); move the drawn draft first if they read deep, and these follow.

**Mussel boat (2026-12-23).** Her 10.5 m loft puts the wake 5.25 m aft. The 0.45 m drawn draft
gives 1.20 m gameplay draught after dividing by 0.38 and rounding to the nearest 0.05 m.
The 0.80 m deck and 2.54 m clamp follow the table above. The actual half-beam is 2.25 m.
**Lobster carrier (2026-12-23).** The 14 m overall length includes fittings. The 13.7 m loft
puts the wake 6.85 m aft. The 0.80 m draft gives a 2.10 m game draught. The 1.25 m work
deck and 2.82 m clamp half-beam follow the flotation table above.
