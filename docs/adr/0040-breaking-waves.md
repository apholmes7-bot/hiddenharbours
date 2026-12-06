# ADR 0040 — Waves that BREAK: lip, barrel, pocket and whitewater, computed from the wave field × the painted depth × the tide

- **Status:** **Accepted** *(status flipped 2026-09-01 by the lead-architect review: PR 1 #675, PR 2 #680, PR 3 #682 all merged 2026-08-28 and the two owner rulings inside the revisions are the sign-off — original line follows)* — **Proposed — awaiting owner sign-off.** This PR ships the ADR **and** the Core maths
  (`BreakerMath`), pinned headless; it draws nothing and pushes nothing yet. Merging it = the go-ahead
  for the two consumer PRs below, each gated on the owner's own eye.
- **Date:** 2026-08-27
- **Decision owner:** `lead-architect` (a new Core contract read by three lanes — `agents/coordination.md`
  §1.1, CLAUDE.md rule 4). `gameplay-systems` owns the maths and the forces; `art-pipeline` owns the look
  (what a lip is drawn as, how a barrel shades, the foam language).
- **Serves:** **P1 "The Sea Has Moods"** — the surf line walks in and out with the tide, so the sea's state
  and the hour of the day are readable from the water itself; and **P5 "Cozy but with Teeth"** — a bar that
  boils on the ebb is a warning you can learn to read, and later a force you can be caught by.
- **Flagged from:** the owner, 2026-08-27, on the arrival tour: *"our waves are missing something. i want
  them to be even more physics based"* — then a glossary as the quality bar. **Lip** (the top edge thrown
  forward), **Barrel/Tube** (the hollow cylinder of a full curl), **Pocket** (the powerful peeling zone
  beside the curl), **Whitewater** (the foam left after the break). Those four words are the acceptance
  criteria of this ADR, and §"What the owner asked for" maps each one to the mechanism that produces it.
- **Related:** `0018-shared-wave-field.md` (the field this reads — **extended, never reworked**),
  `0014-painted-seabed-height-authoring.md` (the depth it reads — one height map, three consumers),
  `0009-tidal-exposure-and-region-display-name-seams.md` (the tide that moves it; the walkability
  waterline is untouched), `0027-water-realness-pass.md` (`WaveFetch`, the spatial-envelope precedent
  this follows line for line), `0023-displaced-water-surface.md`, `0015-water-palette-guard-rail.md`
  (the water grade the drawn surf must live inside), `0010-water-rendering.md`,
  `design/water-rendering.md`.

---

## Context

The wave field (ADR 0018) is a good deep-water sea and stops there. A train crosses onto a two-metre bar
at exactly the amplitude, wavelength and speed it had a hundred metres out; it runs up a beach and
vanishes into the shore fade. Nothing in the shipped water knows the bottom is there.

That is the "something missing". Everything a breaking wave needs is **already owned and already
deterministic from `(worldSeed, gameTime)`**:

| input | where it already lives | what it gives breaking |
|---|---|---|
| the wave field | `WaveMath` / `SharedWaveField` (ADR 0018) | wavelength, amplitude, direction, celerity, phase |
| the painted seabed | `ITidalTerrain` / `PaintedHeightMap` (ADR 0014) | the bed elevation, and its **slope** |
| the tide | `IEnvironmentService.WaterLevelAt` (ADR 0009) | the water level, hour by hour |

`depth = waterLevel − seabed` is the same single number walkability and boat-cross already compare
against. Breaking is not new content and needs no new authored data: it is what those three **already
imply**, read out. There is no RNG and nothing is saved — like tide and wind, it is recomputed (rule 5).

**Why it is worth building at all, in one line:** it makes the bathymetry and the hour of the day
*visible*. A bar that boils at half-ebb and sleeps at high water is P1 you can see from the helm and P5
you can be caught by, and it costs no authoring — the owner already painted it.

## Decision

Add **`BreakerMath`** to `Core/Environment`, beside `WaveMath` and `WaveFetch`: a pure, deterministic,
allocation-free model of shoaling, breaking, breaker type and whitewater, plus a serialized
`BreakerSettings` on `GameConfig`. Ship it in three sequential PRs, each stopping at PR-open, the middle
one gated twice on the owner's eye.

### 1. Shoaling — the wave feels the bottom

A train's **period is conserved** as it crosses onto a shoal. Everything follows from that:

- **Wavelength** shortens: `L = L₀ · tanh((k₀d)^¾)^⅔` (Fenton & McKee 1990). The exact relation
  `ω² = g·k·tanh(kd)` has no closed form for `k`, and a Newton iteration is precisely what an HLSL twin
  must not carry. This explicit form is within ~1.7% everywhere, monotone, and **exact in both limits
  that matter** — `L → L₀` offshore, `c → √(g·d)` in the shallows.
- **Celerity** falls with it: `c = c₀·(L/L₀)`. `c₀` is taken from `WaveTrain.PhaseSpeed`, which already
  *is* the dispersion relation (the owner's canon ruling) — it is never re-derived here, so the relation
  cannot fork.
- **Height** grows: `Ks = √(cg₀/cg)`, energy flux conserved — **Green's law**. Exactly 1 in deep water, so
  **the open sea is untouched and the shipped field's tuning stays valid**; growing as `d^(−¼)` in the
  shallows, which is the swell that is knee-high offshore standing head-high on the bar.

`Ks` dips to ~0.913 in intermediate depth before Green's law takes over. That is textbook and deliberate,
and it is pinned as a test so nobody later "fixes" real physics away.

### 2. Breaking — and the tide that moves it

A wave breaks where its height reaches **γ·d**, γ ≈ 0.78 (the solitary-wave breaker index, tunable).
After it breaks its height is **held at γ·d**, which is why surf gets smaller as it runs up a beach and
why a big day and a small day look alike in the last few metres.

**The criterion moves with the tide for free**, because `d` is `waterLevel − seabed` and nothing else. No
animation, no schedule, no authored contour: the same bar under the same swell breaks on one tide and
not on the other.

The gate is a **smoothstep, not a cutoff**, and that is a physics decision rather than a polish one: a
hard `H ≥ γ·d` test would step the entire surf line on and off as the tide crossed a bar — a
discontinuity in the water the hull rides, arriving on the tide's schedule. Same reasoning that made
`WaveFetch`'s shore gate smooth.

### 3. Breaker TYPE — the bathymetry decides, nobody paints a barrel in

The **Iribarren number** (surf similarity) `ξ₀ = tanβ / √(H₀/L₀)`, with `tanβ` read as the painted bed's
slope **along the wave's travel**, classifies the break (Battjes 1974):

| ξ₀ | class | what the player sees | where |
|---|---|---|---|
| < 0.5 | **spilling** | the crest crumbles down its own face into whitewater | every sandy shoal |
| 0.5 – 3.3 | **plunging** | the **lip** thrown forward, the **barrel**, the **pocket** peeling beside it | a shingle bank, a reef edge |
| 3.3 – 5.0 | collapsing | the face gives way low down, short and foam-poor | a steep bank |
| > 5.0 | surging | it surges up and back with barely a break | a quay wall |

This is the load-bearing decision of the whole ADR: **barrels appear only where the seabed earns them.**
The owner painted that seabed; the model only reads it. It also means a place has a *season* rather than
a fixed type — the same bed reads plunging under a long swell and spilling under short chop, because ξ₀
carries the wavelength.

### 4. Whitewater — and the one way this could have gone wrong

Post-break energy advecting shoreward and decaying: `E = exp(−t/τ)`, with the age
`t = metersSinceBreak / √(g·d)` — distance past the break line over the bore speed.

**The age is derived from geometry and never accumulated.** This is the one place this lane could have
repeated the living-wake defect, twice over, and the ADR states the rule rather than trusting the author
to remember it:

- **#665:** a wake texel's age was derived from its coverage, after that coverage had been through
  `saturate` → `smoothstep` → 3-level posterize. The proxy could take three values, **72–81 % of the
  visible band drew at age exactly 0**, and the owner saw it in one playthrough — *"the big foam band
  stays white, never disperses."* Saturation destroys ordering; thresholding destroys range; quantization
  destroys resolution.
- **the round-2 repeat:** the replacement freshness mark was then *scaled by the hull's vigour*, so a
  dory's brand-new churn was **born half-aged**. A clock scaled by intensity conflates *how hard* with
  *how long ago*.

So, here: `MetersSinceBreak` marches upwave in `MarchSteps` (16) fixed steps and accumulates a **running
product of the break gate** — the `WaveFetch` land-shadow idiom, so once the march steps out of breaking
water nothing beyond it counts, and the shorebreak never inherits an outer bar's dead foam across a
lagoon. The result is **linear in position with no clamp, threshold or posterize before the exponential
consumes it**, and the exponential has no plateau. `Breaking01` is a **GATE** — 1 where the sea is
breaking, 0 elsewhere — and is **never** used as a scale on the age.

And the ADR does not ask to be believed about any of that. `BreakerWhitewaterAgeMeasurementTests`
**measures the shipped chain end to end** and holds the numbers, so a retune re-runs the measurement
instead of quietly measuring a world that no longer exists:

| measured 2026-08-27, default tuning | value |
|---|---|
| samples across the surf zone | 128 |
| **distinct ages** | **128** (not 16 — the smooth gate supplies the sub-step fraction) |
| energy range | 0.000 – 0.995 |
| share of the band at the most common energy | **2 %** (the #665 defect read 72–81 %) |
| with the gate narrowed toward a hard cutoff (sabotage arm) | distinct ages collapse to **29** |

The sabotage arm is the part that matters: it proves *what the smooth gate buys*, so a later
"simplification" to a hard test fails loudly instead of quietly flattening the foam.

### 5. What this does NOT touch

- **`WaveMath` and `WaveFieldAnimator` are unchanged.** Breaking is a **read layered over** the field,
  exactly as `WaveFetch` is: it consumes trains and never rewrites them. The living wake (#669) reads
  their published phase and their contracts stay frozen. No lead-architect sign-off is needed because
  nothing of theirs moves.
- **Any phase used past the break is the field's PUBLISHED phase**, read forward via
  `WaveMath.TrainPhaseDegrees` off a train taken from `SharedWaveField`. Nothing reconstructs a phase
  from a sampled surface: `atan2(height, slope·d/k)` is exact for one pure sine and is not a phase at all
  when fed the real four-train sharpened field — measured, it reverses on 1.7 % of frames. And a stateful
  smoother can only be relied on to agree with **itself**, so consumers read the published instance
  rather than ticking a lookalike.
- **The walkability waterline is untouched.** Surf rides *on* the tide level; `TidalExposure` never sees
  it, exactly as waves never move it (ADR 0018).
- **Glass calm stays sacred.** A zero-amplitude field breaks nowhere, on any seabed, at any tide.
- **No scene edits.** Breakers derive from shipped data. If a consumer PR believes it needs a scene
  change, that is a signal to stop and report, not to edit.

### 6. Where the tunables live (rule 6)

`GameConfig.Breakers` — γ, the gate band, the three Iribarren thresholds, the slope-probe span, the
whitewater decay and march step. They ship at **the textbook physics** (γ = 0.78, Battjes' 0.5 / 3.3 /
5.0), because these are constants of the sea rather than art direction: *where* and *what kind* is the
bathymetry's answer, and the owner's dials for how the surf **reads** belong in the consumer PRs.

⚠️ A `GameConfig` asset serialized before today deserializes these as zero, and **zero is inert, not
wrong**: γ = 0 breaks nothing anywhere. Same safe-stale property `WaveFetchSettings` ships under.

⚠️ The one dial to be careful with is `PlungingLimit`. Widening it puts barrels on shoals that have not
earned them, which is precisely the claim this ADR is making.

## What the owner asked for, and what produces it

| his word | the mechanism |
|---|---|
| **Lip** — the top edge thrown forward | only where ξ₀ says **plunging**; the throw scales with the depth-limited height `γ·d` and the phase past the break. PR 2. |
| **Barrel / Tube** — the hollow curl | the same plunging band; the hollow is the face between the thrown lip and the water it lands on. PR 2. |
| **Pocket** — the peeling zone beside the curl | high `Breaking01` **and** small `MetersSinceBreak` **and** plunging: young, violent water next to a face that has not broken yet. Falls out of the primitives; PR 2 reads it, it is not a fifth model. |
| **Whitewater** — the foam after the break | `WhitewaterEnergy01`, advecting shoreward and decaying on a real clock, feeding the existing foam language inside the ADR 0015 water grade. PR 2. |
| *"even more physics based"* | every number above is a textbook relation over data the game already owns; nothing is painted in, nothing is faked, nothing is saved. |

## Staging — three PRs, and the gates on each

1. **PR 1 (this one): the ADR + `BreakerMath`.** Core, pure, no pixels and no forces. Pinned by
   `BreakerMathTests` (determinism, shoaling, the tide sweep, the classification table, the guards) and
   `BreakerWhitewaterAgeMeasurementTests` (the measurement above). *Accepted when the maths is pinned and
   the ADR merges.*
2. **PR 2: the look.** Breaker bands along the moving contours. **Two drops, each with a screenshot
   check-in — his eye is the gate, not a test.** (a) spilling + whitewater, the common case on every
   gentle shoal; (b) plunging — the lip, the barrel's hollow shadow, the pocket peeling beside it, only
   where slope earns it. HLSL twin of anything per-pixel with **this side as the pinned reference**;
   parity by visual epsilon and ULP, never bit equality. World-pixelized coordinates; no `frac()` on a
   varying in a vertex shader; `multi_compile` on any runtime-made material. Sorting stays in the water
   layers **under** hulls. Glass calm and the dead-calm mirror survive untouched. Contour work on the
   slow tick or in the shader — no per-frame CPU sweeps of the height field, no per-frame allocations
   (rule 7). *Accepted when he nods at both check-ins.*
3. **PR 3: the teeth.** Whitewater shove and pocket broach torque **through the existing B3 seakeeping
   channel** — no second force path — scaled by `SeaState01 × exposure`, `GameConfig` toggle default ON,
   calm and sheltered water unchanged, gentle-to-medium never-capsize (the M1 law). Mind the ~20 s hull
   time constant: the sea pushes, it does not teleport. *Accepted when a hull held in whitewater
   measurably drifts shoreward, the same seed and time reproduce the drift, two hulls of different mass
   order correctly, and calm water is untouched.*

**Out of scope, deliberately:** surfing as a mechanic (the anatomy is the sea's, not a sport);
grounding / keel-over (its own vision); capsize; nervous water over fish (M2); buoy physics; and **any
retune of the #669 wake dials** — the owner's verdict on those is still pending and a mid-lane change
would stale his judgment.

## Revision (2026-08-28) — PR 2 landed, and two owner rulings it needed

**PR 2 ships both drops.** Spilling + whitewater, then the plunging lip/barrel/pocket. Two things
changed shape against the plan above, both because a measurement said so.

### The criterion is INVERTED for the renderer (`BreakerContour`)

The forward criterion costs a `tanh`, two `pow`s, a `sinh` and a `sqrt`, and the whitewater march needs
it 16× per pixel — not a rule-7 budget. But `ratio(d)` is strictly decreasing in depth, so it inverts:
solve for the break DEPTH once on the sim tick and the per-pixel question is one `smoothstep`. The march
becomes 16 height taps and 16 smoothsteps — the `WaveFetch` cost shape exactly.

The contour carries **three** depths because the fetch envelope moves the break line (a lee shore's
smaller wave carries further in; at the shipped tuning a deep lee roughly halves the break depth). Solved
at envelope 1 / mid / lee floor, interpolated piecewise. **That interpolation is measured, not asserted:
worst 2.77 %** of the break depth across wavelengths 6–40 m × amplitudes 0.05–3.0 m. A two-point lerp
measured 5.28 %; the closed form `dBreak(e) = dBreak(1)·e^0.8` — which follows from the shallow-water
limit and reads entirely plausible — measured **38 %**, because big waves break in *intermediate* depth,
not the shallow limit. That last one is why all three were measured instead of reasoned about. C# and
HLSL run the same interpolation, so the twin stays exact and the 2.77 % is distance-from-exact, not a
gap between the sides.

### Ruling 1 (owner, 2026-08-28): **surf supersedes the shore fringe**

The shore-foam fringe is a band drawn at a fixed width off the waterline — it was always the *geometric
stand-in* for whitewater, drawn that way because nothing knew where waves really break. Now something
does, so where the computed whitewater is alive it takes the fringe's place; everywhere it is not, the
fringe is untouched. `_SurfSupersedeFringe = 0` restores today's look exactly.

⚠️ It yields to the whitewater's **energy**, not to the break gate. The gate is 1 all the way up the
beach, so yielding on that would delete the foam at the water's edge — where a spent bore becomes swash
and there really is white. The white is *relocated* to where physics puts it, not removed.

### Ruling 2 (owner, 2026-08-28): **the surf's width is not a knob**

It is the depth band divided by the local slope, so a gentle shoal gets wide surf and a steep edge a thin
line — and that difference is information the player can read off the water. Widening it uniformly would
be painting surf on, which is the thing this ADR exists not to do.

### The feather that moved a threshold — caught by its own test

`PlungingWeight01` softens `ClassFor` so the anatomy fades instead of popping along a contour (the seabed
is an 8-bit texture; its gradient is quantized). The first version feathered **upward** from each limit,
putting the half-weight crossing at ξ 0.641 against Battjes' published 0.5 — a **28 % shift of the
spilling/plunging boundary**, suppressing barrels on slopes that had earned them, silently. The docstring
already said *"allowed to blur the boundary, NOT to move it"*; only the measurement noticed the code did
not. The feather now straddles, and the crossing is pinned to ±0.02 on both sides of the twin.

### What the wind does, measured from the shipped wave settings

| wind | breaks in | ξ on 1:25 sand | ξ on a 1:8 bank |
|---|---|---|---|
| 2 m/s | 0.12 m | 0.45 · spills | 1.40 · plunges |
| 8 m/s | 0.83 m | 0.21 · spills | 0.67 · plunges |
| 14 m/s | 1.51 m | 0.19 · spills | 0.60 · plunges |
| 22 m/s | 2.06 m | 0.20 · spills | 0.62 · plunges |

A blow marches the break line offshore **seventeen-fold**. But ξ *falls* as it blows up, because a rising
sea steepens faster than it lengthens: **a gale gives more spilling, not more barrelling.** The bed
decides the type; the wind decides where. Two notes for the owner's eye: in the very lightest air, sand
reads ξ = 0.45 — one nudge under the threshold, so a near-calm day is close to putting small barrels on a
beach (real physics, small steep wavelets do plunge); and at a 2 m break depth in a gale the surf zone
reaches into water the **whitecaps** also cover, so the two will draw on the same pixels exactly when the
sea is most dramatic. Whitecaps are a genuinely separate phenomenon (open water, wind-gated, no depth
term) and are left alone in this PR.

### The whitecap thinning that was asked for, built, measured and then removed

The owner asked (2026-08-28) for the obvious follow-on: a wave that has already broken has no crest left
to cap, so whitecaps should thin inside the surf zone rather than stack a second white on the whitewater.
It was built — a gate on `surfBreaking`, a dial, the lot — and then **measured, and it can never fire.**

| measured, storm sea, break depth 1.89 m, shore fringe silenced so cap foam is the only white |  |
|---|---|
| cap foam INSIDE the surf zone, thinning off → on | **0.00 % → 0.00 %** |
| cap foam OUTSIDE it, thinning off → on | 6.91 % → 6.88 % |
| …and again with the caps' own shore fade dialled off (`_CapSalienceStrength` 0) | still **0.00 %** |

Whitecaps do not reach the surf zone at all, under any tuning reachable from the material. The premise
that prompted the request — *"in a gale the break line marches out to 2 m and the two layers start
meeting"* — was an inference, and it is **false**: something upstream of the cap composite already keeps
them out of water that shallow. The change was therefore **reverted rather than shipped**, because an
inert dial is a property, a uniform, a multiply and a knob in the owner's inspector that can never
change anything, and the codebase's own discipline is against silent no-ops.

Three earlier measurements of the same question were wrong and are recorded so nobody repeats them: "some
white is present inside the band" passed on 23 % that was shore fringe and bright dry ground; "white
within 12 px of the surf" sampled mostly the DEEP side of the break line, where the gate is 0 by design;
and differencing against a CALM shot does not isolate caps at all, because `_Roughness` also drives the
fringe's field, band gate and density — that control returned a cap contribution of **minus 3.20 %**.

## Revision (2026-08-28) — PR 3: the teeth, and a charter clause formally amended

**Broken water shoves a hull shoreward and the pocket slews her**, through the EXISTING B3 channel: one
`SeakeepingForce`, one `AddForce`, one `AddTorque`. There is no second force path.

The shove points along the shoreward bed gradient (broken water is a mass moving, not a slope) and scales
with what the bore is carrying — `StandingHeightMeters` (γ·d, since a bore is only as tall as the water it
runs over) × `Whitewater01` (what is left of its energy) × the hull's response. The broach keys on the
BEAM component of that shove and is boosted where the break is plunging.

### ⚠️⚠️ The charter's "SeaState01 × exposure" is amended for the surf, and here is why

`SeakeepingForcesMath.Exposure01` is a DEPTH RAMP: 0 in shallow water, 1 offshore, because the open sea's
swell is what it models and a hull in the shallows is genuinely sheltered *from swell*. Surf is the
opposite phenomenon — it exists **only** in shallow water.

**At the shipped tuning the shelter depth is 1 m and the break depth is 0.92 m, so exposure at the break
line is EXACTLY 0.** Routing the surf shove through it would have multiplied the whole feature away
precisely where it acts, silently, with every unit test of the shove still green.

*Those two numbers are here so the next person to "fix" the missing exposure factor trips over them.*

The surf's place-gate is `Breaking01` instead, which is the **stricter** form of the same guarantee: zero
in all calm water, zero in all water too deep to break, and zero in every sheltered corner where the waves
never reach the criterion. Glass comes free — a glass sea has no contour at all. The invariants the
charter actually wanted are all kept, and the M1 never-capsize law holds by construction: this adds
planar force and yaw only, with no roll channel, no swamping and no sinking.
**Ruled and approved by the coordinator, 2026-08-28.**

### A fleet-wide behaviour change on spawned hulls, carried in this PR

`BoatController._config` is a per-**component** serialized reference. A boat placed by a builder gets one;
a boat created at **runtime** — spawned fleet, dev rigs, tests — got nothing and silently ran the CODE
defaults, **ignoring `GameConfig.asset` entirely**. This is the `loadorcreate` / config-behind-the-code
family. Since ADR 0040's surf toggle is a `GameConfig` field, a spawned hull could not be switched off by
the very dial meant to switch it off — so the fix belongs with the feature that exposed it rather than in
a five-line PR this one would have to wait behind.

The controller now falls back to `GameServices.Config`. **Pinned as a FIX, not as today's neutrality**: the
test sets the config to values no code default would produce and asserts a runtime-spawned hull reads
them, because the owner tuning the asset away from the defaults is the system working, and spawned hulls
following that tuning is the point.

### Measured on the live physics loop

| | |
|---|---|
| a 400 kg hull in the boil, 6 s | **3.71 m** carried shoreward |
| the same hull, surf dial OFF | **0.000 m** |
| in 19 m of water | −0.02 m |
| light (400 kg) vs heavy (3200 kg) | 3.71 m vs 0.62 m |
| **two identical hulls, same sea, same moment** | **2.8926 m and 2.8926 m** — bit-identical |
| shoved, not teleported | 0.18 m in the first second, 0.65 m by the second |

The shove profile is physically right end to end: it peaks at 229 design-units in 1.25 m of water — right
at the break line, where the gate has just reached 1 and the bore is freshest — and falls to exactly 0 at
the waterline, as both the standing height and the whitewater's energy run out together.

## Consequences

**Good.** The painted seabed becomes legible from the helm, and the tide becomes legible in the water
rather than only in the HUD. It is authored content the owner already made, shown for the first time.
Nothing new is saved, nothing new is authored, and the open sea is byte-untouched offshore where `Ks = 1`.

**Costs.** `SampleAt` is three terrain samples; the whitewater march is sixteen more, which is why it is
a separate call a consumer opts into. Both are the `WaveFetch` cost shape, and both are subject to rule
7 at the consumer: slow tick or shader, never a per-frame CPU sweep of the height field.

**Risks, named.**
- *The march reach is a cap* — 32 m at the default tuning. A surf zone wider than that reads as uniformly
  old at its inshore end. The energy is below 1 % long before then, so it is not reachable in a visible
  quantity, but it is a cap and it is stated (and tested) rather than left silent.
- *Fenton & McKee is an approximation* (~1.7 %). Chosen over an exact iterative solve precisely so the
  HLSL twin can exist at all.
- *Plunging is the showpiece and the most abusable dial.* The physical thresholds ship unchanged for that
  reason.
- *A twin is a twin.* Two transcriptions of one formula cannot be made bit-identical; parity is held at a
  visual epsilon, and `MarchSteps` is the fixed `[unroll]` bound both sides move together.

## Revision 3 (2026-09-01) — the BORE: one crest at a time (water-fidelity charter, PR 1)

**The owner, 2026-09-01:** *"continue work on crashing washes using the new water physics."* The surf that
shipped in revisions 1–2 is **steady-state**: the surf zone is a place, its whitewater an age in metres, the
sheet a boil that drifts with the flow. Nothing in it knows that crests arrive one at a time — no train
phase enters the surf block, so nothing arrives, nothing runs up, nothing drains, nothing crashes. This
revision adds the missing per-crest event to the Core maths; the look (PR 2) and the feel (PR 3) consume it.

### The bore is a READ, not a state

Every term below is computed from data the game already owns — the field's published phase, the painted
depth, the tide — and nothing is accumulated, saved or randomised (rule 5). Three pieces:

1. **The travel time rides the SAME march.** `MetersSinceBreakAlong` marched 16 fixed taps upwave
   accumulating a running product of the break gate. It now delegates to `MarchSinceBreakAlong`, which
   integrates **both** `Σ contiguous·Δs` (metres, bit-identical to before — pinned) and
   `Σ contiguous·Δs/√(g·dᵢ)` (seconds, the bore speed at each tap's own depth) in the one loop. A second
   march is refused (rule 7); the partial gate at the surf-zone boundary supplies the sub-step fraction to
   both integrals because they are the same integral — measured, not argued (below).
2. **The phase is the field's PUBLISHED phase, read forward at a negative time.** The break line this bore
   was born on is the marched distance back along the travel direction (`BreakLinePoint`); the bore's phase
   here is `WaveMath.TrainPhaseDegrees(dominant, breakLinePoint, −travelSeconds)` — the phase the crest that
   is now here had when it broke. Sampling the published trains at `−τ` is legal, pure and deterministic:
   the animator bakes accumulated travel into `PhaseOffset` and the trains are sampled at t = 0, so
   `t = −τ` is the same field τ seconds ago. Nothing reconstructs a phase from a surface (`atan2` of a
   sampled height is not a phase — revision 1's law stands).
3. **The pulse is SMOOTH.** `BorePulse01 = ((1 + sin θ)/2)^sharpness`, 1 at the crest (90° — the field's
   profile peaks at `sin θ = 1`), a quiet at the trough. No cutoff, because a hard front is a step in the
   travel time and a step sits on the march grid — the sabotage arm of the age measurement proves what the
   smooth gate buys, and the same law binds the clock. `sharpness ≤ 0` returns exactly 1 everywhere:
   the steady state.

**Birth energy — the sets, for free.** `BoreBirthEnergy01` is the field's crest factor at the break line at
the moment **the crest that owns this bore** passed it (`−(τ + SecondsSinceTheCrest)`, so every point on one
bore's back reads the same birth, and the read is of the crest rather than of the surface between crests).
A single train reads exactly 1 at every crest; the eight-train JONSWAP field with groups swings it over a
set — the set's big one breaks near 1, the small ones between sets lower. The contour is still solved for
the dominant train (one break line), so a set's big wave is a **brighter** bore rather than a further-out
one; PR 2 may revisit if the eye wants the line itself to breathe.

**Run-up — Hunt (1959).** `RunUpMeters = min(cap, coefficient·ξ·H)·whitewater01·bore01`: the vertical reach
of the wash above still water for a bore of standing height `H = γ·d` on a bed of surf similarity ξ (clamped
at the law's measured range, 2.3), scaled by what is left of the bore and pulsing with it, and **capped at
0.35 m of level** — the drawn-edge ceiling the swash already honours (SEE≠FEEL, ratified 2026-08-01; the
gameplay waterline never reads it). Metres of LEVEL: the renderer divides by the local slope for a contour
excursion, exactly as the swash does.

### What `SurfState` gains, and what it does not lose

`Bore01`, `BorePhaseDegrees`, `TravelSeconds`, `BirthEnergy01`, `RunUpMeters`. The overload of `SurfAt`
without a field returns the **steady state** — `Bore01 = 1`, `RunUpMeters = 0` — and its other terms are
bit-identical to before (pinned), so nothing that consumed the surf in revision 2 changes until PR 3 chooses
to. The field-taking overload composes the bore from the same march. `Bore01` is readable by any lane; audio
in particular may read it (its own role — noted, not built).

### Tunables (rule 6) and the stale asset

`GameConfig.Breakers` gains `BorePulseSharpness` (2.6 = the **shipped asset's** `CrestSharpening` — on
`GameConfig.asset` since #372; the code's `WaveFieldSettings.Default` still says 2.2, and the asset is the
authority — so a bore is as pinched as the crest that made it), `BoreSetStrength` (1), `RunUpCoefficient` (1.0 — Hunt's published slope),
`RunUpCapMeters` (0.35 — the swash's ceiling, shared). The YAML is hand-added in the same PR
(`GameConfigAssetCoverageTests` would redden otherwise). ⚠️ A `GameConfig` serialized before today
deserializes all four as **0**, and zero is **the steady state, not wrong**: no pulse (every phase reads 1),
no run-up — the surf exactly as revision 2 shipped it.

### Measured (2026-09-01, default tuning, the 1:25 shoal of the age measurement)

| | |
|---|---|
| distinct travel times across the surf zone (3 decimals) | ≥ 100 of ~128 samples — the clock is not on the grid |
| sabotage arm: gate band 0.15 → 0.01 | ⚠ a distinct-value count **cannot see it** for a clock — 129 shipped, 113 hard-gated: each tap's `1/√(g·dᵢ)` slides down the slope with the sample, so a hard-gated clock stays continuous within each plateau of tap count and then **jumps a whole tap** (~0.5 s) every 2 m. The metric that sees it is CONTINUITY: the largest neighbour increment against the smooth `Δs/√(g·d)` — **shipped 1.04×, hard-gated 4.22×** (`ANearHardBreakGate_MakesTheClockJUMP…`; 129 vs 113 distinct of 129 samples). A front that teleports half a second every two metres is what the smooth gate prevents. |
| the pulse at a point inshore peaks after the pulse at its break line by | exactly `TravelSeconds` (mod T), to 0.02 s |
| 8 m further inshore on ~1 m of water costs | ~2.6 s at √(g·d) — not the 1.5 s the deep-water celerity would give |
| `MetersSinceBreakAlong` through the combined march | bit-identical to the revision-2 loop |

### The one-language foam decision

PR 2 deposits the bore front into the advected foam buffer (ADR 0027 #6) as a surf injection source beside
the hull segments — freshness is a **gate**, never a scale — so whitewater churns white, walks
`WakeFoamAgeing`'s blues, distorts with the surface and dissolves into the ambient sea. **One foam language
for wake, surf and fringe.** The buffer is camera-windowed; surf outside the window keeps the shader sheet.
Decided here so PR 2 builds it rather than debates it.

### Twin cost, stated for PR 2 (rule 7)

The seconds ride the existing 16 taps (free). The phase read is one `TrainPhaseDegrees` per pixel (a dot,
a multiply, a wrap). The birth energy is one **more `WaveFieldSample` call site** at `(breakLinePoint, −τ)`
— 9 → 10 fragment call sites, ≈ +11 % of the field's transcendental budget — and `BoreSetStrength = 0`
skips it. `WaveFieldCostReport.RunHeadless` before and after is PR 2's evidence, both numbers in its body.

### What this does NOT touch

`WaveMath` and `WaveFieldAnimator` (read, never rewritten — `TheWaveField_IsNotTouched…` stays green);
the contour and its solve; the whitewater's own energy clock (`WhitewaterEnergy01` keeps its local-depth
bore speed — the marched seconds are the bore's clock, and PR 2 decides whether the two unify, since that
moves the look); the walkability waterline; the shove (PR 3 pulses it); every pixel.

## Revision 3, PR 2 (2026-09-01) — the LOOK of the bore: beats, the run-up, the event, the deposit

PR 1 put the bore in Core and the shader read it; nothing on screen moved. This PR is what the eye gets,
behind three look dials on the water material that **all ship at 0 = today's look** (the plate sweep at
default dials is structurally identical to the pre-PR pair — 144 plates, every structural manifest column the
same, the wet fraction unchanged on every plate; `AtDialZero_TheBoreIsAPassthrough…` moves 0.02 % of the four-band
sheet over half a period of published time, against 58 % with the beat at 1):

| dial | what it does at 1 | passthrough form |
|---|---|---|
| `_SurfBeatStrength` | the SHEET is born at the front and ages behind it; the anatomy is an EVENT at the front | `beat = lerp(1, sheet, dial)`, `event = lerp(1, pulse, dial)` |
| `_SurfRunUpStrength` | the drawn wet edge rides the bore's run-up up the beach and drains between crests | `edge = lerp(edge, runUp, breaking·dial)`; the beach band's gate is `depth > −dial·cap` |
| `_SurfFrontSlope` | the bore front's own face enters the sun shade and #691's lamp relief | `waveSlope + surfFrontSlope`, the latter 0 at 0 |

### Four things the physics needed once a beat could be seen

**The birth is normalized by the dominant's own amplitude.** Revision 3's "crest factor at the crest's
passage" normalizes by the field's TOTAL amplitude, and in the shipped eight-train sea one crest reaches only
its share of that — measured, every bore was born at ~0.1 and the beat was too faint to draw. Against the
dominant's own amplitude the average bore is born full, a set's constructive crest saturates and a
destructive one is born weak: the swing that IS the set, kept (`BirthEnergy_IsOneForEveryCrest…` and its
eight-train arm still hold). C# and HLSL twins changed together.

**The sheet ages on the whitewater's seconds; the anatomy pulses.** A symmetric pulse `((1+sin θ)/2)^p` is the
right shape for a FORCE and the wrong one for a SHEET: whitewater is made at the crest and persists behind it.
`BoreSheet01 = exp(−SecondsSinceTheCrest / WhitewaterDecaySeconds)` — one decay constant for "how far"
(`WhitewaterEnergy01`, metres) and "how long ago" (this). The lip, barrel and pocket keep the pulse (the
EVENT), and with the beat up they are measured from the FRONT (`SignedSecondsFromCrest × √(g·d)`, ahead
positive) instead of from the break line, so the lip is thrown ahead of the arriving crest and travels with
it, the barrel hollows under it, the pocket peels at the curl, and all of it leaves with the bore.

**The run-up rides a travel-time whitewater.** The shipped `WhitewaterEnergy01` divides the marched metres by
the LOCAL bore speed, which at the wet edge is `√(g·0.02)`, so it pronounces every wash dead before the sand
whatever the bore does — the very thing PR 1's break-height run-up was meant to cure. The march already
integrates the true seconds, so `WhitewaterByTravel01 = exp(−TravelSeconds/τ)`: equal at the break line,
alive longer everywhere the bed shoals (pinned on the 1:25 shoal: ≥ 1.5× the local law in the shallows, never
below it). The run-up rides it in C# and HLSL; the drawn sheet blends toward it only as the run-up dial comes
up, so revision 2's sheet is untouched at 0. The shove's `Whitewater01` is unchanged (PR 3's business).

**The beach band.** A pixel above the still-water line cannot march from dry ground, so with the run-up dial
up the surf block evaluates such a pixel at its own WATERLINE point — projected down the floored shore slope,
the swash's metres-of-contour idiom — inheriting that bore's age, phase and reach; the coarse pre-clip keeps
the band alive for it; the exact clip then decides whether the wash has reached it. The C# probe keeps its
dry-ground refusal: it answers for hulls. Measured: the dial adds 2342 px of drawn water up the beach at the
sand shoal and removes 0 — the wash only ever extends the edge.

The front's face is gated by the break gate and weighted by the whitewater (a dead bore has no face; seaward
of the break line there is no front to shade): 95 %+ of the pixels the dial changes lie under a live bore.

### The deposit (ADR 0027 #6 gains a source)

`_SurfDepositStrength` (0 = none; draws only through `_WakeFoamStrength`) is mirrored to the foam registry
beside the look dial, and the advect pass gains **4. THE BORE'S DEPOSIT**: under every bore front,
`Breaking01 × Whitewater01 × Bore01 × strength × rate × dt` of coverage, and the freshness clock MAXed to
fully fresh where the front passes now — a GATE, as a hull's churn is. The residue then ages, drifts and
dies on the buffer's own clocks: what the sea leaves BEHIND a wash, in the wake's blues. The pass cannot
include the water shader, so the surf physics it needs (the fetch march, the breaker contour, the surf march
and the bore) is COPIED into it verbatim between `TWIN A/B` markers and `BreakerDepositTests` fails on the
first differing byte — a copy that cannot drift is not a second bore. What the twinned text reads as a
material property of the water (`_WaterLevel`, `_ShoreSampleStep`, the height map) it reads as published
globals through macros; the seabed is published by `WaterSurface` (`SeabedGlobals`, the waterline global's
sibling) at the moment it feeds its own `_HeightTex`. Parity on a synthetic beach: ≥ 97 % of surf texels
within 0.02 of `SurfAt`'s own product, the gate agreeing on ≥ 97 %.

### Spray at the lip

`SurfSprayEmitter` (the `SprayEmitter` pattern: a self-installing host, a fixed pool, hashed salts) probes
`SurfAt` on a 12×12 lattice over the camera frame at 10 Hz — the PUBLISHED field unpacked from the bridge
(the animator's travel is in it) at the DRAWN scale — and throws shoreward puffs at √(g·d)×1.3 only where the
bed PLUNGES, the crest is ARRIVING and the whitewater is live (`SurfSprayMath.Emission01`; a beach throws
nothing, a ledge between bores throws nothing). ⚠ It ships ON: a burst exists only live and no plate can
judge it; the owner's dial is **`GameConfig.SurfSprayIntensity`** (PR 3 moved it out of the code — see
that revision).

### Cost (rule 7), measured with `WaveFieldCostReport.RunHeadless`

Before: 9 fragment call sites, 72 train evaluations / 288 transcendentals per pixel; compiled fragment
183 934 + 184 070 = 368 004 B. After: 10 call sites (the birth read), 80 / 320; compiled fragment
186 162 + 186 298 = 372 460 B (+1.2 %). The march is still one loop of 16 taps; the deposit pass pays its own
copy only on texels no deeper than the outer contour and only while the dial is up.

### What this revision does NOT touch

`WaveMath`, `WaveFieldAnimator`, the contour's solve, `PlungingLimit`, the shove (PR 3), the glass mirror and
the dead calm (amplitude 0 → zero surf pixels), the eight presets' moods (the `_Surf*` keys are serialized on
all nine materials at today's values, so `Apply water preset` can no longer stamp a 0), `_OceanSwellScale`
(the ride ≠ drawn question stays the owner's call). Audio may read `SurfState.Bore01` as before.

## Revision 3, PR 3 (2026-09-02) — the FEEL of the bore: the shove beats, and the wash picks her up

PR 1 gave the bore a clock, PR 2 gave it a face. This is what the hull does about it. Two dials on
`GameConfig.Seakeeping`, both shipping ON — because unlike a look dial, **neither can be judged from a
plate**: a shove and a lift exist only at the helm. Their 0 is the pre-PR feel exactly.

| dial | at 1 | at 0 |
|---|---|---|
| `SurfBorePulse01` | the whole shove rides `SurfState.Bore01` — a front arrives, peaks, passes; between crests the water lets go, and the drift up the beach arrives in STEPS one wave period apart | the steady lean PR 3 (2026-08-28) shipped, to the bit |
| `SurfLiftScale` | the hull rises by the bore's run-up LEVEL as the front passes under her | no lift — the ride exactly as ADR 0023 left it |

### The shove: one multiplication, and two exact passthroughs

`SurfShove`'s magnitude gains `beat = lerp(1, Bore01, SurfBorePulse01)`. Lerped rather than multiplied,
which buys both passthroughs from one line: the dial at 0 is `×1f`, the float identity; and a `SurfState`
built by the pre-revision-3 constructor reads `Bore01 = 1`, which is the same 1. The broach inherits the
beat for free, because it is keyed on the beam component of the shove it already scales.

The place-gate stays `Breaking01` — **not** `Exposure01`, for the reason the 2026-08-28 revision sets out
at length (shelter depth 1 m against break depth 0.92 m makes exposure exactly 0 where the surf lives), and
the term stays ABOVE the swell's early-out for the same reason.

**The hull now reads the bore-aware `SurfAt`.** `BoatController` was calling the overload without a field,
which reports `Bore01 = 1` at every phase — the steady boil. It now passes the SIM trains it already
sampled (the ADR 0018 addendum boundary: gameplay-consequential reads stay on the pure, `gameTime`-
deterministic path, never the eased presentation animator — a stateful smoother agrees only with itself)
at the `DisplacedSea` seam's `FreqScale`. That scale matters here for the same reason it mattered to the
ride: the bore's phase is a read at a POSITION on the wave, so a hull consulting the field at 1 while the
surface draws it at 2.8 would be shoved by a crest that is not the one on her.

⚠️ **A pulse redistributes the shove; it does not add to it.** `((1+sin θ)/2)^2.6` averages well under 1
over a period, so at the same `SurfShoveStrength` the beat hits harder at each front and carries her less
far in total. Those are the owner's dials and are NOT moved here: the measured table is in the PR body and
the retune is his call.

### ⭐⭐ The clock the field is read on — the bug this PR found in revision 3's own seam

Wiring the hull to the bore-aware read produced **no beat at all**, and the reason is worth recording
because it would have shipped looking like a working feature.

Revision 3 was built against the PUBLISHED field, whose trains carry the accumulated travel inside their
own `PhaseOffset` — so for the renderer and the spray emitter "now" *is* time 0, and `BorePhaseDegrees`
took no clock. The PURE SIM field a hull's forces run on (`WaveMath.TrainsFrom`) carries no time whatever:
its phase offset is a hash of `(index, seed)`. Read at 0, the bore's phase is a function of POSITION only —
a pulse that varies across the beach and never arrives. The steady state, in a new costume.

`BorePhaseDegrees`, `BoreBirthEnergy01` and the bore-aware `SurfAt` now take `double timeSeconds = 0`. The
default keeps every published-field caller byte-identical (pinned:
`TheClocksDefaultOfZero_IsExactlyTodaysPublishedFieldReading`); the hull passes game time. The two are the
same read — a published train has `φ_now = φ₀ − k·c·now` baked in, so reading it at 0 is reading the static
train at `now` — and that identity is measured rather than asserted
(`APublishedFieldAtZero_AndAStaticFieldAtNOW_NameTheSameCrest`), because the day they part is the day one
path is shoving a hull with a crest the other cannot see.

The acceptance for the fix stands still and lets time run: at one place in the surf, over one period,
`Bore01` must come and go — and with the clock left at 0 the same sweep must be a flat line
(`WithTheClock_TheWholeSurfStatePULSES_AtOnePlace`).

### The lift: the run-up, and deliberately nothing else

`SeakeepingForcesMath.SurfLiftMeters` returns `SurfState.RunUpMeters × SurfLiftScale`. That number is
already *the level the wash reaches above still water here* — Hunt's run-up on the height the bore was born
with, carried by the whitewater's TRAVEL-time energy so it survives to where a hull actually floats, pulsing
with the same `Bore01` the shove rides, and capped at `RunUpCapMeters` (0.35 m, the ratified drawn-edge
ceiling). A floating hull rises by the level the water rose, so re-deriving a bore height here would be a
second computation of one quantity. It is also the very number the renderer turns into the drawn wet edge's
excursion — so the water's statement about how far it rose and the hull's are the same statement.

**It is presentation, not force.** There is no vertical axis in a 2D sim to push along, and the charter is
explicit that the surf gets no second channel — so the lift is added to the displaced sea's EXISTING ride in
`BoatWaveMotion`, upstream of `SetDisplacedHeaveMeters` / `SetDrawnRideMeters`, which means her passengers
ride it without knowing it exists. It sits AFTER the B2.5 heave-weight filter (that filter is a spring chase
of the swell; the bore is already a smooth periodic pulse on a physical clock, and a stateful smoother would
hand it a second one) and behind `rideActive`, so the displaced-OFF side of the A/B stays byte-identical.

**It can only ever DRY her.** The watertight z-heave clamp (§24 of `water-rendering.md`) exists to stop
the sea drawing on deck, and it is computed from the WATER's lift, which this does not touch. Adding to
the hull's ride raises her relative to that water, so the drawn waterline sits lower on her planking —
the safe direction, by construction, with no new demand on the clamp.

**One computation, two consumers.** `BoatController` caches the `SurfState` it solved for the shove and
publishes it as `SurfUnderHull`; `BoatWaveMotion` reads it. Solving again in the presentation tick would
mean a second contour inversion and a second 16-tap march per hull per FRAME — and, worse, a lift that could
disagree with the shove it is the other half of. A visual reader sees at most one fixed step of lag; what it
cannot see is a different surf.

### The lip spray's master leaves the code (asked at #699's review)

`SurfSprayEmitter` installs its own host at runtime, so anything serialized on it is a code default the owner
can never reach — the complaint rule 6 exists to answer. `SurfSprayConfig.Intensity` is gone; the dial is
`GameConfig.SurfSprayIntensityOffset`, resolved as `GameConfig.SurfSprayIntensity = clamp(1 + offset, 0, 2)`.

⚠️ **Stored as an OFFSET on purpose.** A YAML key the shipped asset does not carry deserializes to ZERO
(`GameConfigAssetCoverageTests` exists because of it), and for a plain intensity that zero would have
silently switched the emitter OFF in every asset older than this PR — against the ruling that it ships ON.
As an offset, zero *is* the shipped burst, and −1 / +1 still reach silence and double.

### What this revision does NOT touch

`SurfShoveStrength 260` / `SurfBroachTorque 1.2` (the owner's; proposed, never moved silently), the never-
capsize law (planar force + yaw only), the walkability waterline, the clip contour, the save, `WaveMath`,
`WaveFieldAnimator`, the contour's solve, any pixel of the shader, and the four `_Surf*` LOOK dials — which
still ship at 0 pending the owner's nod on PR 2's two check-ins. Until he turns them up the hull beats and
lifts to a bore the water does not yet draw; both halves are one nod apart, and the register says so.
Audio may still read `SurfState.Bore01` — the surf's clock is public and unchanged.


## B1 — the shore fringe follows the existing bore (2026-10-05)

Main b5825e1f's capture showed a travelling bore and sheet underneath a broader bright
shore fringe. B1 serves P1 and P5 by making that arrival readable. The owner approved
this implementation after the capture and design review; a new GPU slot and look ruling
are still required. This section does not claim visual acceptance.

### The handoff and its passthrough

`_SurfFringeSequenceStrength` hands the fringe's displacement to the existing run-up and
weights its remaining cover by the existing born pulse, travel life and local break gate.
The handoff uses `boreEdgeBlend`, the reference-depth shore domain, multiplied by the new
dial and `_SurfBeatStrength`. A gate weighted only by local breaking would leave the
metres-wide offshore fringe outside the active break band untouched.

| Dial | At 1 with the existing surf controls on | At 0 |
|---|---|---|
| `_SurfFringeSequenceStrength` | Foam-only displacement blends to `surfRunUpM`; after existing supersede, remaining coverage is multiplied by `saturate(surfBreaking * surfAlive * surfBore)` within the full shore domain. The existing sheet carries the trail. | Both new adjustments are bypassed; the previous displacement, coverage and colour/alpha composition remain. |

The shader default and all nine serialized material values are **0**. Existing material
values are unchanged. This dial is an owner sequence policy, not weather easing, so it
is absent from `MoodFloatNames`. Beat off, run-up off and no breaking sea preserve the
previous fringe. Partial handoff deliberately retains some legacy swash. The exact
edge/clip, sheet, anatomy, history buffer, twins, Core and gameplay remain unchanged.
The only production edit is in the water shader, outside both twins.

### Older foam and acceptance

The owner delegated the older-foam decision. **Older deposited foam may remain as
background residue while the next arrival stays visibly distinct.** No history lifetime,
hull wake, boat foam or gameplay tuning is part of this change. The original diagnostic
remains cover below 5% continuously for 0.1T inside [0.35T, 0.65T] after local arrival.
Its main sand and ledge failures remain failures; the new fringe test does not rename them.

The following separate criteria were declared in the revised design before its plate
re-check. They are measurement conventions, not new production dials:

1. At full handoff, isolated fringe contribution above 0.1 covers less than 5% of the
   fixed wet ROI for at least 0.1T inside the same quiet window.
2. In the dressed image with retained history, at least 75% of active 1m contour bins
   show a mean display-luminance increase of at least 0.08: the peak in the +/-0.1T
   arrival window minus the following quiet-window median. Sample a 0.5m shoreward
   ribbon. An active bin reaches a public `Breaking01 * Whitewater01 * Bore01` of 0.1.
   Weak/absent bins are reported, never credited as passes. Judge both arrivals separately.
3. The independently observed leading bright ridge remains within 0.5m of its public
   phase-90 front for at least 75% of samples over the first 0.25T. Preserve crest identity;
   missing/ambiguous ridges are unverified and do not pass.
4. Keep the original residue diagnostic beside those measures. No absolute residue-area
   cap is substituted. No new along-crest law: retain the existing <15 degrees across
   >=20m with >=75% coincident visible onset diagnostic for a uniform pulse.

The corner remains a weak/collapsing control, not an invented plunge. Insufficient
active observations prevent acceptance. General pause, rate and seek coherence are
outside B1 under the owner's ruling.

### Tests, evidence and cost status

`SurfSequenceTests` adds 18 EditMode cases: six headless and twelve that explicitly skip
on a Null graphics device. The headless cases exercise public bore/SurfAt functions,
check the actual advect expression and water-shader consumers (including broken-source
negative controls), pin the approved protected source, and verify all nine zero keys.
They do not execute a C# copy of the new HLSL rule.

GPU cases use the existing NMC fixture at sand (128,-71), ledge (109,157.5) and corner
(50,-22). They warm production history for 8T, then record 3T at 128 steps/T to contain
two complete arrival/quiet windows for bins with different phases. Their test-only
in-memory shader variants redirect time/history bindings and the fringe/event RGB
targets, leaving geometry, coverage, alpha and physics intact. The baseline shader is
reconstructed and checked against b5825e1f's normalized source SHA256 before compilation;
it is not a second candidate arm. No baseline or fixture depends on uncommitted files.

The fixed ridge estimator uses a shoreward falling luminance edge corroborated by
colour-isolated event contribution, follows the previous observed ridge, and rejects
competing peaks. It never selects the ridge nearest the predicted front. Samples with
no identifiable ridge remain in the denominator. CSVs, diagnostic images and the original
residue verdict are written under `Evidence~/b1-sequence-tests/` only when granted a GPU
run. This flat-fixture acceptance still needs the planned displaced-surface, wide-edge,
tide, mood, zoom and laptop controls and owner plate review. No GPU ran in Phase B.

Estimated added work is 12–18 scalar ALU per affected water fragment, at most two
branches, **zero texture taps, train evaluations, transcendental calls or new loops**.
The one 16-step surf march stays unchanged. No new render pass, target or production CPU
allocation. The historical compiled size above (368004 to 372460 bytes) is not this
candidate's size: compilation and matched synced-render timing remain pending.

CI forecast on the supplied main names: EditMode **14158/13893/265/0** and unchanged
PlayMode **1054/945/109/0** (total/passed/skipped/failed). These are forecasts, not results.
At draft opening, stop without waiting; the owner relays CI completion. Phase C needs
its own slot grant, and zero-dial pixel passthrough, sequence quality and cost remain
unproved until those controls run.

## B2 — the bounded curling sheet (2026-10-27)

B2 serves P1 and P5: where the existing bore plunges, its lip can be seen to curl over
and land instead of only brightening a flat band. A ruling on 2026-10-26 set one
conditional pilot: one site at Nine Mile Creek low water, the master shipped at **0**, and
a readable bar of 8 px tall and 4 px thrown for 12 frames at 60 Hz at 96 px/m. This
section does not claim visual acceptance; no GPU ran in Phase B.

### The site, the dial and the bar are data

`CurlingBreakerSiteDef` (Core) is one asset per picked stretch: a stable
`breaker_site.<snake_case>` id, a region id, a centre, and a length of at most 6 m that
holds both end tapers. The only site is `breaker_site.nine_mile_creek_low_south` at
(254.15050, -205.87558), 6 m long with 1 m tapers, in
`Data/Regions/NineMileCreek/BreakerSites/`. Content validation fails a region with more
enabled sites than the pool holds.

`GameConfig.CurlingBreakers` (`CurlingBreakerSettings`, Core) carries every tunable: the
master (0 shipped), the pool size (`PilotCapacity`, 1), the section's height fraction and
end taper, the mesh's columns and rows, the five stage keys, the eligibility floors, the
handoff mask's scale and the readable bar. `BreakerSettings` is unchanged.

### The curl is a read of the bore, not a new state

A site earns a curl only while the existing bore is working and plunging (its plunging
weight at or above the floor, from the surf-similarity read `BreakerMath` already makes),
with enough birth energy and whitewater at its centre and at both ends. Each column also
needs its front and its landing point wet and breaking, so a dry spit shortens the sheet
instead of being bridged. The phase is the published bore clock: the signed fraction of a
period from the crest. The front stands ahead of the centre by the time to the crest times
the shallow-water celerity sqrt(g d) at the centre's depth. The section throws the lip
ahead by T s^2 (3 - 2 s) and lifts it by 4 P s (1 - s); the keys steepen, throw, crest,
land and clear it. The sheet is a pure function of the seed, the game time and the
position. Gameplay reads nothing from it: `BreakerMath.SurfAt` and every published train
are unchanged, and `LeavesTheGameplaySurfUntouched` pins that bit for bit.

### Drawing it

One pooled slot (`CurlingBreakerPool`, capacity fixed at 1) holds the pose and two meshes.
Their vertices and uvs are rewritten in place each frame, and their topology only when
the column or row count changes, so a live frame allocates nothing (rule 7).
`CurlingBreakerSceneWiring` adds the host when a region's scene is built or played; no
scene file changes.

While a curl is live, `IsoFacetHullFeature` records two passes. The first draws the
handoff band into a half-scale R8 mask; the water reads it to fade its flat lip and barrel
under the curl (13 lines in the water shader: four declarations and one guarded block
before the surf is composited, outside both twins). The second draws the sheet into the
water's own colour and depth, so a hull and the curl hide each other by depth, and never
inside a hull (the interior guard). The sheet's alpha becomes coverage through a 4x4
ordered dither, so a tapered end thins out in whole pixels. Its colours are the sea
material's surf colours, copied each frame.

At the shipped master 0 no pass is recorded, no target is created, the handoff flag stays
0 and the water's new branch is not taken: its cost is one uniform compare per water
fragment.

### What this does NOT touch

`BreakerMath`, `WaveMath`, `WaveFetch`, `SwellMath`, `WaveFieldBridge`, `GameServices`,
the foam advect shader, `BreakerSettings`, boats, the save, bathymetry, the height map,
the seabed, existing region assets and every scene file.

### Tests, evidence and cost status

`CurlingBreakerTests` adds 12 EditMode cases: `OnlyPlungingStateEmits`,
`PhaseAndBoundsMatchBore`, `EndTapersStayInsidePickedStretch`,
`UsesThePublishedBoreClock`, `IsAPureFunctionOfSeedTimeAndPosition`,
`LeavesTheGameplaySurfUntouched`, `CalmReleasesPool`, `NoSiteDrawsNothing`,
`ZeroDialRecordsNoPass`, `HandoffLeavesNoDoubleLip`, `SceneUnloadClearsPoolAndMask` and
`PoolAndMeshUpdatesAllocateNothing`. `ContentValidationTests` adds
`CurlingBreakerSites_HaveStableIdsAndResolvedRegions`.

`CurlingBreakerSilhouettePlayTests` adds four GPU cases, each ignored on a Null graphics
device. `SilhouetteSequences` walks one period at 60 Hz at low, mean and high water:
nothing changes outside the CPU pose's bounds, a readable pose draws, and low water clears
the bar. `BoatOcclusion` puts a dory in front of the curl at its peak: every overlap pixel
is the dory's or the curl's, and the dory hides the curl somewhere. `ZeroDialPixelIdentity`
renders master 0 bit for bit as no curl at all, with no trace after a live frame.
`WorstViewBudget` fills a 1080p view with the curl at 192 px/m and holds its median CPU
frame to 0.25 ms, its median render delta to 0.5 ms, and its frame to no allocation.

The live cost is one half-scale R8 target, two draws (at most 17 x 25 sheet vertices and
34 mask vertices), one guard read per sheet fragment and one texture tap per water
fragment inside the branch. Measured (E1, 2026-10-27) at the worst view, `WorstViewBudget`
at f198 (1920x1080 at 192 px/m, a desktop GPU), the CPU tick's median is 0.0887 ms (p95
0.092 ms) against the 0.25 ms budget; the render delta, curl on minus off, is 0.1233 ms
(medians 6.0429 ms on, 5.9196 ms off) against 0.5 ms; and a live frame allocates nothing.
The readable bar reads 23 of the low-water event's 63 live frames, against the 12 it asks.
The dory's occlusion at f198 is 2570 px, all of them the dory's. Master 0 renders bit for
bit as no curl.

**One bore per event (E1, 2026-10-27).** A curl event reads one bore from `SteepenStart`
to `Gone`: the bore that crests at the event's crest. The shipped birth read
(`BoreBirthEnergy01` on `SecondsSinceTheCrest`) dates a birth from the last crest, so
before its crest an event read the previous bore's birth and switched to its own at q = 0.
That seam ended the Nine Mile Creek pose at the crest (31 of its 63 frames drawn, 8 of them
readable, where the gate counted 23), and wherever both bores were eligible the full throw
jumped at the crest from one bore's to the next (the throw pop). The sampler now reads the
event's birth once a frame at the site centre through a new Core helper,
`BreakerMath.NearestBoreBirthEnergy01`, the same read on the signed clock: the birth time
`t - travel - q T` holds still while the event runs, so the floors at the centre and both
ends, the full throw and `IsReadable` read one value through the crest, and the gate's
`ReadableFrames` now counts the frames the pose draws. Each event draws whole or not at all:
in the silhouette plate's low-water read of 11 events, 9 draw all 63 of their frames and the
2 whose own bore is born under `MinBore` draw none. The helper is added beside the
shipped read: every existing `BreakerMath` helper, `SurfAtCore`, the shader twin and every
other reader of the shipped birth are unchanged, and no tunable was added; the site, the
master (0) and the bar (8 / 4 / 12) are unchanged. `CurlingBreakerTests` adds five cases
for it: `OneEventReadsOneBirthThroughItsCrest`, `TheEventsBirthIsTheBoreThatCrests`,
`NoStepAtTheCrest`, `PoseLivesFromSteepenStartToGone` and `EventBirthIsAPureFunction`.

## Amendment (2026-12-05): B1 criteria 2 and 3 reset to the shipped swept sheet

By owner decision on 2026-12-05 the water stays exactly as shipped (the swept, building sheet of the
11-28 and 11-29 looks; no shader, material, dial or pin change) and the two B1 sequence checks that
the swept sheet could not meet are reset so they guard that look. Nothing else in B1 or in any other
gate is changed; criteria 1 and 4 and the text above stand as written.

Why: the old bars assumed a sheet drawn at once. The shipped sheet reaches the surf's seaward edge
1.4 to 1.9 s after its crest (`BreakerMath.SheetSweepDelaySeconds`), crosses to the waterline in
about 0.5 s, and adds 0.01 to 0.03 luminance behind its front over a residue near 0.80. The quiet
window [0.35T, 0.65T] after its arrival lands on the next crest's flash, and the strongest
luminance edge in the frame is the waterline or the still seaward edge, not the moving front.

| | Old bar | New bar (shipped measured, weakest) |
|---|---|---|
| 2. Arrival | Peak in +/-0.1T minus the following quiet median >= 0.08 in >= 75% of active bins, 0.5 m shoreward ribbon | Per 1 m bin, a strip 1 m along the contour and 0.5 m shoreward from the surf's seaward edge (the twin's break gate half open), timed by the twin's sweep: peak from 0.1T before the sheet reaches the strip to 0.1T after it has built, minus the median of the residue over 0.3T to 0.1T before it. Rise >= 0.012 in >= 45% of active strips, both arrivals, all three sites (weakest shipped: median 0.018, share 0.595 at the corner's first arrival; sand and ledge 1.00) |
| 3. Front | Strongest falling luminance edge within 0.5 m of the phase-90 front for >= 75% of the first 0.25T | Across the crossing (the twin's leading point from the half-open gate to 0.5 m short of the waterline), the observed front of the colour-isolated sheet contribution (the shoreward end of the covered run that starts at the seaward edge; the prediction never chooses it) within 0.375 m of the span from the twin's built point to its leading point on >= 50% of samples, and travelling >= 60% of the twin's travel (weakest shipped: share 0.647, travel 0.81) |

The checks carry broken-arm cases on the test's own material that they must reject: sheet off
fails the arrival check (no strip rises 0.012 at any site), a sheet drawn all at once and a sheet
half a period late fail the front check (share at most 0.235 and 0, travel at most 0.38 m). A
half-opacity sheet is reported, not judged. Inside the full EditMode suite the arrival numbers move a
little (state left by earlier tests): the corner's shares read 0.541 and 0.676 there; the bars hold.
