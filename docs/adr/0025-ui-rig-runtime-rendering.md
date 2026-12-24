# ADR 0025 — How the diegetic UI rigs (watch, lever, sounders, compass, helm consoles) render in the game

- **Status: ACCEPTED (2026-08-03) — the recommendation as written.** See the addendum at the end of this
  file: the owner's 2026-08-03 boat-UI directive is the sign-off this ADR was waiting for, relayed by
  lead-architect, who authorizes the status change. Originally: records the options and a recommended
  direction for turning the art director's UI-rig `.js` drop (`docs/art/rigs/ui/`) into on-screen
  instruments. **The owner's steer (2026-07-24): these are "live rigs" — too many variables to pre-draw
  the whole screen** — which this ADR takes as the starting constraint and reconciles with the one hard
  line below. The analog-throttle model, the watch mapper, and the
  console/equipment data model that landed alongside this ADR are render-agnostic and do **not** depend on
  which option wins.
- **Date:** 2026-07-24 (accepted 2026-08-03)
- **Decision owner:** lead-architect owns the dependency/fencing and the Core render seam; **art-pipeline**
  owns the look + any editor bake; **ui-ux** owns the console window host; **gameplay-systems** owns the
  instrument→state binding. (`agents/coordination.md` §1.1; CLAUDE.md rule 4.)
- **Serves:** **P1 (The Sea Has Moods)** and the keystone diegetic rule — *information is an earned
  instrument* (`docs/design/diegetic-ui-and-inventory.md` §3): depth lives on the glass of a sounder you
  own, not a HUD number. **P2/P4** — a boat's dash is a visible capability you grow.
- **Related:** `0021-in-engine-js-rig-baking.md` (the editor-only V8 bake this extends — and whose licence
  fence it must not break), `0003-data-driven-content.md` (rule 2), `0005-pc-first-target.md` (rule 7 — the
  60 fps budget), `docs/art/rigs/ui/README.md` (the imported rigs + their hit-geometry),
  `docs/design/diegetic-instruments-and-consoles.md` (the design handoff this implements).

## Context

The art director's UI-rig drop (`docs/art/rigs/ui/`) is ten parametric renderers — the watch, the single
lever, the outboard tiller, the depth & fish sounders, the compass, and four helm consoles. They are the
same *kind* of software renderer as the iso boat rigs (ADR 0021), with **two differences that decide this
ADR**:

1. **They are Canvas2D _painters_.** `render(opts)` returns a **drawn** `HTMLCanvasElement`, not the raw
   `Uint8ClampedArray` the boat rigs return. ADR 0021's spike found the boat rigs needed **no host shim**
   precisely because they never touch a canvas; these rigs draw with `fillRect`/`fill`/`clip`, linear &
   radial gradients, `drawImage`, the transform stack, and `globalCompositeOperation='lighter'`. Anything
   that *runs* them (in editor or at runtime) must supply a real 2D rasteriser.
2. **Their state space is continuous, not finite.** The boat rigs have 8/32 facings × a few rock frames —
   a countable sheet. These show live continuous values: heading 0–359, depth, water temp, rpm, fuel, a
   **scrolling** sonar with fish marks placeable anywhere at any size, and the ticking clock. **You cannot
   pre-bake every screen** — which is exactly the owner's point.

### The one hard constraint (non-negotiable, inherited from ADR 0021)

> **No JavaScript may run in the shipped player build.** ADR 0021's editor-only V8 fence is load-bearing
> for (a) the **LGPL-2.1 licence basis** — which explicitly depends on the native binaries never reaching
> a player build — and (b) **rule 7** — a per-frame software rasteriser in the game would blow the 60 fps
> budget. So a rig's *pixels* may be produced by running its `.js` **in the editor**, but its *behaviour
> in the shipped game must be pure C#*. "Live rig" therefore means **live C# rendering**, never a JS
> interpreter in the build. This constraint is what the options below are ranked against.

## Options

### Option A — Live C# renderers (a faithful port; the owner's "live rig", done legally)

Re-implement each rig's `render(opts)` as C# that draws into a `Texture2D` (or a mesh) **every frame from
live state**. Behaves exactly like the art director's rig — arbitrary continuous values, no finite atlas —
with **zero JS in the build**.

- **For:** handles the genuinely continuous rigs (the **fish-finder** above all: a scrolling waterfall with
  marks anywhere) with no contortion; one uniform model ("the rig draws itself, live"); no new editor
  bake pipeline; matches the owner's mental model.
- **Against (recorded honestly, it is ADR 0021's own objection to porting, `0021:337`):** it **forks the
  art director's source** — every future rig tweak must be re-translated by hand, and a translation bug
  reads as an art bug. Mitigations that make this tolerable *here* where it wasn't for boats: (i) the rigs
  expose their geometry/anchors as data we bake once and re-read (no hand-duplication of numbers), (ii) a
  **golden-master pixel diff** in the editor (render the C# port and the rig's own PNG export, assert they
  match) turns "translation bug" into a failing test, and (iii) UI rigs tweak far less often than hulls,
  and there are ten of them, not a growing fleet.
- **Cost:** the C# 2D drawing layer (paths + clip, linear/radial gradients, nearest-neighbor `drawImage`,
  the transform stack, `'lighter'`) is real work, but it is *our* code, tested, shipped — no native binary.

### Option B — Bake the reusable parts in-editor, composite live in C#

Keep ADR 0021's editor-only V8 bake, but extended with a Canvas2D shim so it can run these painters, and
bake only the **finite parts alphabet** (the 7-seg glyphs, the 3×5 font, the lever's own 9-frame strip,
the compass card, needle-at-N-angles, the static console chrome). The game blits pre-baked sprites and
paints the **one** continuous element (the sonar column) procedurally in C#.

- **For:** the runtime is pure sprite-blitting (cheapest against rule 7); the `.js` stays the untouched
  source of truth (the bake runs *his file*, ADR 0021's thesis extended from finite facings to finite
  parts); zero forking.
- **Against:** this is the option the owner pushed back on — the parts alphabet is only clean for the
  *discrete* instruments (watch, lever, compass, gauges). The fish-finder's continuous column still needs
  a live C# painter, so B never fully escapes A for that rig; and slicing every helm into bakeable parts +
  a hit-geometry sidecar is its own fiddly pipeline. It also still needs the **editor** Canvas2D shim
  (the main new cost), the same one A avoids by drawing in C# directly.

### Option C — Run the JS rigs live at runtime — **REJECTED**

Ship V8 (or any JS engine) in the player build and call `render()` live. **Forbidden:** it breaks the hard
constraint above on both counts — the LGPL-2.1 fence and rule 7 — and ADR 0021 already rejected it for the
boats. Recorded only so it is visibly off the table.

## Recommendation (proposed, for owner sign-off)

**A hybrid that defaults to Option A (live C# renderers) — the owner's "live rig" instinct, done inside the
no-JS fence — and adopts Option B's editor-bake only where a rig is genuinely finite and the blit is a
measured win.** Concretely:

- **Continuous rigs → live C# renderers (Option A):** the **fish-finder** for certain, and the **console
  dashes** as live compositors (they already draw as compose-of-parts internally, so a C# port is a
  faithful mirror, not a reinvention).
- **Finite rigs → may be editor-baked (Option B) as an optimization:** the **watch** (ten digit glyphs),
  the **lever** (a 9-frame strip it already bakes itself), the **compass card**, the **gauges**. These can
  start as live C# too and only move to baked sprites if profiling asks for it — so we are never *blocked*
  on the editor bake pipeline to ship a first instrument.
- **Either way:** the rig `.js` under `docs/art/rigs/ui/` stays **immutable source** (ADR 0021's rule); the
  **hit-geometry and anchors come OUT of the rig as data** (baked once in the editor, or lifted by a
  one-time editor dump), never hand-duplicated into the C# port; and a **golden-master pixel diff** guards
  every ported rig against drift.

This keeps the first instruments un-blocked (pure C#, no new native tooling on the critical path), honors
the owner's read that the sounders/consoles are too variable to pre-draw, and preserves the licence + perf
fences that ADR 0021 depends on.

## Consequences

- **A new C# 2D drawing layer** (paths/clip, gradients, nearest-neighbor blit, transform stack, `'lighter'`)
  becomes shared UI-render infrastructure. It is *our* code — no native binary, no licence exposure.
- **The rig source stays the truth**, but a **live C# port per rig** is now a maintained artifact; the
  golden-master diff is what keeps the port honest when the art director re-drops a rig.
- **Performance is the item to watch (rule 7):** unlike the finite boat sheets, a console redraws often at
  sea (heading, sonar, tach, 7-seg all move). The render must be designed for it from the start — throttled
  slow-tick repaint, one reused `Color32` buffer, change-detection repainting only the changed glyph, sonar
  as a ring-buffer column — and **profiled on the largest console** before it ships. This is the biggest
  open unknown.
- **No save-format change and no determinism impact** (rule 5): rendering is presentation; the sim state it
  reads is unchanged. Held throttle and window layout are transient/preference, never sim state.
- **Editor-bake fencing (if Option B parts are adopted):** any bake reuses ADR 0021's double fence
  (`includePlatforms:[Editor]` + `overrideReferences`); no runtime assembly may reference the JsEngine
  asmdef, or the licence basis reopens.

## Open questions (resolve before or during the build)

- **How much of the console is one live renderer vs. composited baked parts?** Prototype the fish-finder
  live first (the hardest case); let its cost decide whether the watch/lever/compass also stay live or move
  to baked sprites.
- **Mesh vs. Texture2D for the live path.** ADR 0024 moved fishing characters to facet meshes to escape the
  bake→slice→wire chain; a similar "draw the rig as geometry" path may beat per-frame CPU texture fills for
  the moving needles/card. Measure both.
- **The Canvas2D shim** (only if Option B parts are pursued): a JS Canvas2D polyfill executed *in V8*
  (reuses ADR 0021's bulk `ReadBytes` readback, avoids a C#-vs-browser fill-rule mismatch) vs. a C#-side
  rasteriser. Prefer the in-V8 polyfill for fidelity.
- **Does the live C# renderer share code with the boat rig baker at all,** or is it a clean-room UI render
  layer? Likely the latter — different primitives, different lifetime (runtime vs editor).

## Addendum — ACCEPTED, 2026-08-03 (the owner's boat-UI directive)

The art director's thirteen-rig boat-UI drop (2026-08-03) arrived with an owner directive that is the
sign-off this ADR was waiting for. Relayed via lead-architect with the S1 dispatch (the coordinator
authorizes this status change):

> Lever controls answer BOTH mouse and keys; keyed throttle on motorized hulls **steps-and-holds per
> press** (a key can't hold an analog position, so each press bumps a detent and the drive stays
> there); depth sounders are purchasable and show REAL water depth; fish finders hunt REAL fish and
> sizes; radar reads REAL gameplay; the chartplotter uses REAL map data with routes and waypoints.

That is the "live rig" instinct this ADR reconciled with the no-JS fence — real continuous game state
on the instruments' glass, not pre-drawn screens — so the **recommendation stands as written**: live C#
renderers (Option A) inside the ADR 0021 licence fence, with Option B's editor bake available later as
a measured optimization for genuinely finite rigs, and Option C (a JS engine in the player build) still
REJECTED.

Notes recorded with the acceptance:

- **The drop supersedes the "ten rigs" count.** Three rigs postdate this ADR's context section:
  **RadarRig** (live PPI scope), **NavRig** (chartplotter), and **WheelRig** (the grabbable wheel, the
  one rig that also owns *physics* via a stateless `step(state, dt)`). A fourth file, **LeverRig2**, is
  an astern-pose variant study bundled in `lever-rig/` — helms still composite `LeverRig`. All land
  under `docs/art/rigs/ui/` in the drop's per-instrument folder layout (folder = README + interactive
  preview + `support.js` + `Art/*.js`), which replaces the previous flat files.
- **S1 of the build starts with the piloting controls** (lever + tiller + the stepped-hold keyed
  throttle over the existing `ThrottleDetentModel`); sounder/finder/radar/plotter/helms follow one
  slice at a time, each binding to REAL sim reads per the directive (rule 5 — recomputed, never saved).
- The golden-master pixel diff this ADR asks for needs the editor Canvas2D shim we are deliberately not
  building yet, so the first ports pin **numeric geometry goldens** (values read from the rig source),
  canvas dims + pivots, and an owner eyeball sheet; the pixel diff arrives with the bake pipeline if
  Option B parts are ever adopted.

### Measured: what a live fish-finder repaint actually costs (S3b, 2026-08-03)

This ADR ranked the options against rule 7 but could not price them, and the **fish finder is the rig it
names as the one that MUST be Option A** ("a scrolling waterfall with marks anywhere"). The port is now
built, so the number exists. `Hidden Harbours ▸ Dev ▸ Measure Fish Finder Repaint`, 200 iterations, on an
RTX 4060 desktop:

| surface | raster | upload | total per repaint |
|---|---|---|---|
| 480×660 — the shipped card AND focused state (one native surface, blitted) | 4.507 ms | 0.282 ms | **4.790 ms** |
| 240×330 | 1.003 ms | 0.125 ms | 1.128 ms |
| 300×120 — a console brow, what S6 would pay | 0.643 ms | 0.054 ms | 0.697 ms |

**The recommendation stands: Option A is affordable here** — but only because the repaint RATE is data,
not the frame rate. The rig's scan phase free-runs, so a naive port repaints every frame; the host
quantizes it to `FishFinderSettings.WaterfallHz` (shipped at 4 ⇒ ~19 ms/s, ~1.9% of a 60 fps budget) and
folds the bucket into its change key. Two things follow for the remaining slices:

- **Cost is ~linear in canvas AREA, not in the contour's width** (4× fewer pixels came out 4.2× cheaper).
  This rig is fill-bound — it paints the case, then paints over it — so any future rig at this canvas
  size will land near the same number.
- **If a smoother 8–12 Hz scroll is ever wanted and the frame budget is tight, the lever is caching the
  static chrome** (case + bezel + pushers + brand change only on night and mode), roughly a 2× win,
  *before* reaching for Option B's parts bake. Not done in S3b: it forks further from the rig source for
  a win nobody has asked for.

Also recorded from the same slice: **`fish-finder/README.md` and `fishRig.js` disagree about the keys**
(the README calls `buttons[0]` fish-ID; the rig draws MODE / RANGE▲ / RANGE▼), and the finder keeps the
sounder's shallow alarm, so three keys carry six jobs. Settled by the owner's **Ruling A** (2026-08-03),
implemented in `FishFinderControls` and cited there: MODE cycles what ▲/▼ adjust, and the three glass
regions carry fish-ID, night backlight and units. The rig `.js` is untouched, as ADR 0021's rule requires.

### Recorded: the radar's two divergences from the rig, and what a swept scope costs (S5, 2026-08-05)

`RadarRig` is the third rig this ADR names as one that must be Option A ("radar reads REAL gameplay"),
and the port raised two questions the earlier instruments did not.

**1. Where do the echoes come from?** The rig ships a hand-authored demo scene (`radarRig.js:136-146`)
and a target contract — `{brgTrue, rngNM, size, kind, crs, spd}` — but no source. The slice answers it
in two halves, deliberately not one:

- **Vessels and buoys** cross a new Core seam, `IRadarContacts`, shaped on the validated `IFishSchools`
  (caller-owned list, null object, never saved). Producers publish **world metres**, not bearings: a
  bearing is only meaningful relative to a particular own ship, so a producer that computed one would
  bake a second bearing convention beside `NavMath`/`BoatKinematics`. The instrument converts once, at
  paint time.
- **Land is NOT on that seam.** The coast is a function of the terrain height map every lane already
  reads, so `RadarLandEcho` samples it directly, as `NavChartSource` does for the chart. Routing it
  through the seam would mean a producer re-deriving the coastline and publishing thousands of point
  echoes per sweep.

**2. Where is the waterline?** `NavChartSource` bands **chart datum** and never breathes, and that ADR
note argues the case well. The radar takes the **opposite** answer — the water level of the moment — and
the opposition is the point: a chart is a survey you plan a passage against, a radar is a sensor
reporting now. A bar that dries at low water paints as solid coast and is simply gone on the flood,
because the sea really has covered it. The two instruments disagreeing in exactly this way is correct
for both, and reading one against the other is the tide skill P1 is about.

**What it costs.** The measured 480×660 figure above applies unchanged (the radar shares the finder's
canvas exactly, and both are fill-bound): **4.79 ms per repaint, 4.507 ms of it raster against 0.282 ms
upload — the fill dominates sixteen to one.** A turning sweep would otherwise repaint every frame, so
the host caps the RATE the way the finder's does, at `RadarSettings.SweepRepaintHz`, shipped at **8**
⇒ ~38 ms/s, ~3.8% of a 60 fps budget. In STANDBY nothing turns and the scope falls back to pure
change-detection at no cost. **The chrome cache this ADR names as the next lever is still not built**
and is now the right one to reach for: it is ~2× and 8 Hz is the low end of the band this note
anticipated. It is deferred for the ADR's own reason — it forks further from the rig source — and
nothing has measured 8 Hz as too slow to look at.

Also recorded: the rig's `RANGE_STEPS` (`[0.5,1,2,3,6,12,24]` NM) are an ocean chart's and are re-scaled
for a few-hundred-metre region exactly as the chartplotter's were; and the rig draws GAIN/SEA/RAIN dials
but authors no pusher for any of them, so **none is a player preference** — gain is factory tuning,
sea clutter is read live from the sea state (the instrument answering to the weather, P1), and rain is
drawn at zero because there is no precipitation model. Mapping the existing `Visibility` (fog) onto the
rain dial would invert the instrument's meaning: seeing through fog is what a radar is FOR, and the
Smother (canon M4) is the slice that gives it a real source.

### Recorded: the helm's band retires the focus and the windows (H2, 2026-10-17)

On every helm with a wheel the console is no longer a card that focuses and a window that drags. It is
**the band**: a full-width strip along the bottom edge of the screen, 144 native px tall at a whole scale
k = max(1, ⌊H / 1080⌋), with one tinted panel and the pieces its rig carries (`HelmBandGeometry`: the
skiffs' table and the pilothouses' table, picked by the helm Def's `Rig`, never by a hull; since
2026-12-08 those tables are data, a `HelmBandLayoutDef` per band that the helm Def names, with the rig's
shipped layout as the fallback, and only the chrome cuts and the wheel stay rig geometry). Option A
stands as written: every piece is cut from the same live C# renders (the four dashes, `WheelRigRender`,
`CompassRigRender` and the instruments' own glass), and each uploads only on its own change (rule 7).

**Amended 2026-12-08: imported instrument art.** A band slot (and the layout's wheel) may name a
`HelmPieceDef`: the helm-instrument art set's sheets, each moving part pre-drawn at every value as
frames. Where a slot names one the band copies its cells pixel for pixel into the piece's surface
(`HelmPieceBlit`, the art import list's path b: still one texture per piece, nothing rotated or scaled
at run time, an upload only when a frame or the panel lights change). The sheets import with Read/Write
on for that copy. Art that cannot be read keeps the rig-drawn piece, so a checkout with only LFS pointers draws
what it drew before. Shipped so far: the tach, the fuel gauge, the compass card (white on the open skiffs,
black in the wheelhouses), the wheel and the gear lamps. The lever, the switches, the caps and the
instrument screens stay rig-drawn until their own input geometry and hosts are done.

- **The instruments' two states become a plate and a raised card.** The flush face is now the
  instrument's plate in its housing in the band. A click raises the instrument's own native surface,
  the card the standalone instrument always drew, one at a time (`HelmInstrumentExpansion`); Esc, a
  click away or a second click lowers it. The owner's answer to Phase A's Q1 (B, 2026-10-17): a raised
  card takes the largest whole scale that fits between the band and the top HUD band, and where none
  does (720p, 800p) it keeps today's scale and reaches down over the band, centred, the wheel included;
  the keys still steer. The card is the same surface as before, so the repaint costs measured above
  still price it.
- **Retired:** the windows' drag, resize, collapse and close (`BoatUiWindowChrome`,
  `BoatUiWindowController`, `BoatUiWindowLayout` and `BoatUiWindowSettings`); the dash's focus; and the
  sounder's and the finder's fallback card with its dials (`CardScale`, `MarginX`, `MarginY`: the seat's
  call on Q3). Twenty-two `GameConfig` fields go with them.
- **What stays of the windowing:** M hides the helm's UI and brings it back, now read through the
  bindings asset's `Hud` map (ADR 0043), and the watch face keeps its own ×. The tiller's and the lone
  lever's cards stay as they were, without the focus.
- The band says what it covers through ADR 0050's seam (`HelmFootprint.FullWidthBand`), and the camera
  lifts her by `CameraBandShare` of its height (half, as shipped).
- The panel is the greybox until H3 paints the band's art. The owner accepts the plates before the merge.

## Vehicle instruments at St Peters

The utility quad, trike and enduro name an optional dash on their vehicle definition.
The editor imports their occupied dry layers from the vehicle rig. Each housing, moving
part and indicator uses a point-filtered RawImage. Changing its UV rectangle selects a
cell without copying pixels or enabling Read/Write. The lever also follows the authored
position for each steering frame.

The driving seat supplies live values through Core. The needle reads speed in both
directions, and the green indicator follows a powered headlamp's night gate. Panel light
follows the same daylight profile as the helm. The bottom-centred card uses the helm's
whole-pixel scale and publishes its footprint so prompts and tasks can move clear.
The camera stays put. M hides the card. Leaving the seat or region releases it.
