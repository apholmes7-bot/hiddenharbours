# Water Rendering — the layered URP water shader (recipe + the shipped first pass)

> **Status: FIRST PASS SHIPPED (greybox-real) + PAINTED-TEXTURE SLOTS.** The layered shader now exists
> as a **text URP 2D HLSL/ShaderLab shader** (NOT a Shader Graph — authored as text so it builds
> headless), wired to the deterministic sim. The §0 "Applying the shader" note below covers what shipped
> and how to use it; §2–§5 remain the layer-by-layer recipe (now describing the built layers). Colours /
> speeds / foam / thresholds are all Inspector tunables on the material — the owner art-directs the LOOK
> next; this is a solid first pass, not final polish. **The shader also accepts optional owner-painted
> TEXTURES (§10)** that blend with / override the matching procedural layer when assigned, and fall back
> to the procedural look when empty — so art-pipeline can hand-paint foam, caustics, ripple, sparkle, the
> depth-colour ramp, and whitecaps without touching the shader. Decision of record:
> [`../adr/0010-water-rendering.md`](../adr/0010-water-rendering.md).
>
> ---
>
> ## 0. Applying the shader (what shipped + how to use it in ANY scene)
>
> The first pass ships three reusable pieces:
>
> | Asset | Path | What it is |
> |---|---|---|
> | **Shader** | `Assets/_Project/Art/Shaders/HiddenHarboursWater.shader` | the custom URP 2D unlit `HiddenHarbours/Water` shader — all five layers, every colour/speed/threshold a material property |
> | **Material** | `Assets/_Project/Art/Materials/Water.mat` | the tunable instance the owner art-directs (the single place to change the look) |
> | **Runtime** | `Assets/_Project/Code/Art/WaterSurface.cs` (`HiddenHarbours.Art`) | the SIM→shader bridge MonoBehaviour |
>
> **To put live water in ANY scene (including the hand-painted cove):**
> 1. On the scene's **water plane** SpriteRenderer (or a quad), set its **Material** to `Water.mat`.
>    The shader ignores the sprite texture — it draws everything procedurally from world position — so
>    any sea sprite/quad works as the canvas.
> 2. Add the **`WaterSurface`** component to the same GameObject. Set **Height world center / size** to
>    the world rectangle the water covers, so the baked seabed depth map lines up with that region's
>    `TidalTerrain`. Leave the rest at defaults.
> 3. Press Play. `WaterSurface` reads `GameServices.Environment` + `GameServices.TidalTerrain` and feeds
>    the surface every throttled tick — water flows with the current, roughens in wind, and its
>    shoreline/foam track the tide. With no `TidalTerrain` wired the plane reads as uniform deep water
>    (no false shoreline) — safe in any region.
> 4. **Tune the look** on `Water.mat` in the Inspector: depth colours/bands, surface noise/flow, foam
>    width/softness, specular amount/sharpness/light-dir, caustic amount/scale/depth, the pixel grid
>    (`Pixels Per Unit`, default 32), the **anti-tiling** lever (`Untile Strength`, default 0.6 — raise
>    it if the painted surface grid reads at CALM) and the **always-on beach swash** (`Swash Amplitude`
>    0.3 m, `Swash Speed` 0.5, `Swash Wavelength` 1.2, `Swash Along-Shore Vary` 0.35 — the fast in/out
>    shoreline wash that now rolls **in** from the sea, §5.6). No graph
>    editing, no code.
> 5. **Art-direct beyond procedural (optional):** drop owner-painted textures into the **Painted
>    textures** slots to override or blend with the matching procedural layer — foam shape, caustics,
>    surface ripple, sparkle, a hand-painted depth-colour ramp, whitecaps. **Every slot is empty by
>    default, so the shipped look is 100% procedural until you assign one.** Full per-slot spec
>    (suggested dims, seamless, no-AA import, what each drives, the fallback): **§10** below.
>
> The St Peters builder applies this automatically to the `Sea` plane (the free demo touch). To see it
> move: **Hidden Harbours ▸ Build St Peters Scene**, open `StPeters.unity`, press Play, and tick the
> `DevFastTide` object (or use the Tide Scrubber) to sweep the tide and watch the shoreline + foam move.
>
> **Phase note.** This is the M1 **VS-24** first pass (the §3.6 water backbone), deepening into **M2/M3**
> advanced rendering. Greybox-real: a solid, tunable first pass the owner colours next; the per-pixel
> authored height-map texture (vs the current coarse bake) and the runtime-vs-bake fork remain §9 open
> questions for the deeper passes.
>
> **Ownership** ([`../../agents/coordination.md`](../../agents/coordination.md) §1.1 "Water/fog/lighting"):
> **lead-architect** owns the URP Shader Graph *plumbing* (layer/subgraph structure, height-map
> sampling, the pixelize pattern, the `WaterLevelAt` hookup); **art-pipeline** owns the *look* (palette,
> foam/caustic/specular textures, tuning). Tune together.
>
> **Reference target.** A Unity URP Shader Graph water tutorial the owner picked: a **main water
> shader** assembled from **caustic, specular, and sea-foam subgraphs** over a depth-driven base. We
> reproduce its *technique*, adapted to our **pixel-art** look and our **height-map / tide** truth.

---

## 1. North star (what this shader is for)

Water is a **first-class P1 system** ("The Sea Has Moods"), not a backdrop
([`art-and-audio-bible.md`](art-and-audio-bible.md) §3.5). This shader delivers the hero water look:
shallow→deep colour, living surface, foam that hugs the **moving** tide waterline, sun glint, and
caustic shimmer in the shallows — all while reading as **PPU=32 pixel art** (§3.1), and all driven by
the **same height-map + tide data the gameplay reads**, so what the player *sees* and what the physics
*does* are one truth (the P1 integrity rule, §2.2).

Two rules dominate every layer below:

1. **Pixelize world coords in every layer** (§3). The surface must read as pixel art, not smooth 3D.
2. **Depth comes from the shared height map** (§4): `depth = waterLevel − terrainHeight`, the same
   arithmetic as `Core.TidalExposure.WaterDepth` and the same `IEnvironmentService.WaterLevelAt` the
   walkability sim uses (ADR 0009 / #59).

---

## 2. The layer stack (foundation → polish)

Build in this order; each layer is a Shader Graph **subgraph** (mirroring the tutorial's structure),
composited into a **main water shader**. Earlier layers are the foundation later ones mask against.

| # | Layer / subgraph | Input | Produces | Pillar |
|---|---|---|---|---|
| 1 | **Depth gradient** (base) | height map → `depth` | shallow→deep base colour ramp | P1 (reads as water) |
| 2 | **Surface distortion** | scrolling perlin/value-noise × time | swell, living surface; UV warp for later layers | P1 (moods) |
| 3 | **Sea-foam fringe** | foam texture, masked by depth≈0 band | foam hugging the moving waterline | P1/P5 (tide tell, hazard edge) |
| 4 | **Specular** | sun/sky dir + surface | glint highlights on the surface | P1 (light/mood) |
| 5 | **Caustics** | perlin × time, depth-gated to shallows | rippling light over the visible seabed | P1/P5 (read the shallows) |

> Composite order is bottom-up: **depth gradient → (distort surface) → specular over surface → foam at
> the edge band → caustics gated to the shallow depth range.** The distortion subgraph's output UV/offset
> is reused to animate foam, specular and caustics so they all "swim" with the same surface.

---

## 3. Pixel-art fidelity (MANDATORY in every layer)

Every layer/subgraph **pixelizes world coordinates** before sampling noise/textures, so the result
snaps to the PPU=32 grid and reads as pixel art rather than smooth 3D water. The node pattern:

```
World Position  ──► Multiply (× PPU, e.g. 32)  ──► Floor  ──► Divide (÷ PPU)  ──► pixelized coord
```

- Apply this to the coords feeding **noise** (surface, caustics), **foam UV/mask**, and **specular** —
  not just the base colour. A layer that samples smooth coords will betray the pixel look.
- `PPU` is a shader property (default 32, matching §3.1), **not** a hard-coded literal (CLAUDE.md
  rule 6) — so art-pipeline can experiment without editing the graph, and a future zoom band can pass
  an effective PPU.
- The depth ramp itself can be **posterized** (quantized to N colour bands) to reinforce the pixel
  feel and read as the master palette's discrete water ramp (§4).

This rule is the difference between "URP water that happens to be in our game" and "our water." It is
non-negotiable and holds the LOCKED §2 (one perspective) / §3 (one scale, PPU) rules.

---

## 4. The height-map unification (the key architecture)

A single **height map** — per-region **terrain elevation in metres above chart datum** — is the shared
source of truth for **three** consumers, all reading the *same* number:

1. **This shader** — depth gradient (layer 1) and foam band (layer 3).
2. **Tide walkability** — `Core.TidalExposure.IsExposed(WaterLevelAt(t), terrainElevation)` and
   `IEnvironmentService.WaterLevelAt(t)` (ADR 0009 / #59); the on-foot walkability sim.
3. **Boat-cross** — "deep enough = passable": boat draught vs `WaterDepth` (boats doc owns the
   consequence).

The one equation, everywhere:

```
depth = waterLevel − terrainHeight        // metres; <= 0 means dry / exposed
        └─ WaterLevelAt(t) ─┘  └─ height map sample ─┘
```

- `waterLevel` = `IEnvironmentService.WaterLevelAt(gameTime)` — deterministic, recomputed from
  `(worldSeed, gameTime)`, **never saved** (CLAUDE.md rule 5; ADR 0009). The shader receives it as a
  **material float**, set on tide change / the slow tick — **not** recomputed per frame.
- `terrainHeight` = the authored height-map value at the position (read-only authored content).
- This generalizes the canon **seabed-elevation / bathymetry heightfield** — already named the *single
  source of truth* for "passable / walkable / hazard" in
  [`time-tides-weather.md`](time-tides-weather.md) §3.5 — to **all** terrain (land above datum
  included). It resolves the **rendering half** of that doc's **OQ1** (mapping tide→visual cues).

**The St Peters sandbar is just a low ridge in the height map.** As the deterministic tide falls, the
ridge's `depth` crosses zero; the shader's foam band (layer 3) sweeps across it *and* the same
zero-crossing makes it walkable (`IsExposed`). Render and sim cannot disagree — they read one map. The
Drownded Lands flats and Sunkers tide-pools work the same way.

> **Why this matters:** decoupling a "visual seabed" from a "physics seabed" is exactly the drift ADR
> 0009 exists to prevent. One height map, three consumers, one equation.

### 4.1 ⚠ The shader is the one consumer that PRE-COMPUTES — and that is where it broke

Two of the three consumers above **ask** for an elevation whenever they need one, so they cannot be
wrong about *when* they asked. The shader cannot: it needs the whole field as a texture, so
`WaterSurface` **bakes** `ITidalTerrain.ElevationAt` over the region rect **once, in `OnEnable`**. A
bake is a snapshot, and a snapshot taken at the wrong moment is wrong for the entire visit.

The wrong moment was easy to hit. A region's terrain registers itself into
`GameServices.TidalTerrain` in *its* `OnEnable`; under the persistent-core travel model (#512/#515) a
region's roots are switched on **one at a time, in hierarchy order**. So which of "terrain registers"
and "water bakes" happened first was decided by nothing more durable than where two objects sat in the
Hierarchy window. Bake first and the water sampled a terrain that was not there, silently fell back to
its distance-to-land estimate — and in a region that authors no land tilemap, collider mask or shore
fence (every analytic region), that estimate **saturates to a constant**:

```
no land seeds → every distance = ∞ → depth = maxDepth everywhere → a FLAT seabed
```

A flat seabed is not a subtle defect. There is no coast reveal, no depth gradient, no foam following
the shore, no wet/dry clip — the sea renders, and renders *nothing about this place*. It fails
silently and it reads as a rendering bug.

**Three separate builders restated "create the terrain BEFORE the sea" as load-bearing**, which is the
tell: a rule that has to be repeated in every builder is enforced in none of them. And it was already
being broken — the committed `StPeters.unity` carries its `Sea` at root 0 and its `TidalTerrain` at
root 12.

**The fix is at the mechanism, not in any one scene.** `GameServices.TidalTerrain` is now a property
that raises `GameServices.TidalTerrainChanged`, and `WaterSurface` subscribes for its whole enabled
lifetime: a terrain that registers *late* re-does the bake. Activation order stops mattering and
cannot regress by a drag in the Hierarchy.

Three things the re-bake deliberately does **not** do (rule 7 — a bake is a full grid of
`ElevationAt` calls):

- **a null registration is ignored.** Every region hop passes through null, because travel deactivates
  the region being left before activating the one arriving. Re-baking there would produce the fallback
  one frame before throwing it away. The surface's own `OnDisable` is what retires a bake.
- **the terrain already baked is ignored** — re-registering the same terrain costs nothing.
- **the painted and distance-to-land sources never re-bake** — neither reads the accessor.

Net cost in the ordering that was already correct: **zero extra bakes.**

Guards: `WaterSeabedBakeOrderTests` (EditMode, the component in isolation),
`RegionWaterBakePlayTests` (PlayMode, a real `RegionTravelCoordinator` toggling real scene roots with
the Sea root deliberately ordered *first*). `WaterSurface.BakedTerrain` reports which source the
current bake came from — null means the fallback — and `TryReadBakedElevation` reads back what the
shader will actually see.

---

## 5. Subgraph breakdown (the build recipe)

Each subgraph below lists *intent → inputs → method → pixelize point → tunables*. Tunables are
shader/material properties or Def values (rule 6), owned by art-pipeline.

### 5.1 Depth gradient (base) — layer 1

- **Intent:** the water reads shallow→deep; the base every other layer sits on.
- **Inputs:** height map sample (`terrainHeight`), `WaterLevelAt(t)` (material float) → `depth`.
- **Method:** `depth = waterLevel − terrainHeight`; remap `depth` over a shallow→deep **colour ramp**
  (the §4 master palette water ramp: pale shallow teal → deepwater navy `#16242E`). Optionally
  **posterize** to N bands for the pixel read. `depth <= 0` → fully transparent / hands off to terrain
  (the tile/Rule-Tile ground shows through; the shader does not draw land).
- **Pixelize:** posterize the ramp; pixelize the position used for any depth-edge softening.
- **Tunables:** ramp gradient + stops, band count, shallow/deep depth thresholds.

### 5.2 Surface distortion — layer 2

- **Intent:** a living surface — gentle swell, sea-state-driven amplitude (glassy → white-capped).
- **Inputs:** pixelized world coords, `time`, sea-state amplitude (from
  [`time-tides-weather.md`](time-tides-weather.md) weather/sea-state; a material float).
- **Method:** scrolling **perlin / value-noise** sampled at `(pixelizedCoord + time·scrollDir)`;
  output a small UV offset / normal-ish perturbation reused by foam, specular and caustics so they all
  swim together. Two octaves at different scroll speeds reads richer than one. **Shipped: now three
  syncopated octaves on distinct (direction, rate) — current swell along `_FlowDir`, a wind-driven chop
  along `_WindDir`, and a slow perpendicular cross-swell — so the surface follows the wind and stops
  reading as one marching grid (§5.7).**
- **Pixelize:** pixelize the noise sample coords (§3) so swell snaps to the grid.
- **Tunables:** noise scale, scroll direction + speed (**wind direction now wired — §5.7**), amplitude vs
  sea-state, octave mix (the per-octave syncopation weights, §5.7).

### 5.3 Sea-foam fringe — layer 3

- **Intent:** foam that **hugs the moving waterline**, the headline tide tell (P1) and hazard edge
  around rocks/hulls (P5) — not a fixed painted edge.
- **Inputs:** `depth` (from 5.1), a **foam texture**, the layer-2 distortion offset.
- **Method:** build an **edge mask** from a **blurred-edge / depth≈0 band** — `smoothstep` of `depth`
  across a thin band around zero (`0 → foamWidth` metres), so the band sits exactly where the tide
  meets the seabed *now*. Multiply the foam texture (scrolled by the layer-2 offset so it churns) by
  the mask. Because the mask is a function of `depth`, the foam **follows `WaterLevel`** every tide
  with zero re-authoring — the live waterline lives **here, in the shader**, not in tiles (ADR 0010
  decision (4)).
- **Pixelize:** pixelize the foam-texture UV and the band so the fringe reads as crisp pixel foam.
- **Tunables:** foam band width (metres of depth), edge softness, foam texture + tint, churn speed.

### 5.4 Specular — layer 4

- **Intent:** sun/sky glint on the surface; night water dark with sparse highlights; fog flattens it
  (art-bible §3.5 "Reflections & light").
- **Inputs:** an **implied light direction** (the §3.5.1 single baked light dir, consistent with boats
  and shadows — *do not* invent a second sun), the layer-2 surface perturbation, sky/sun colour from
  the day-night grade (§6 lighting).
- **Method:** a cheap highlight where the perturbed surface faces the implied light; modulate
  intensity/colour by time-of-day + weather (calm glassy = sharp glint; gale/fog = scattered/greyed).
- **Pixelize:** pixelize/posterize the highlight so glints read as pixel sparkles, not smooth specular.
- **Tunables:** highlight sharpness, intensity vs sea-state/weather, sparkle density.

### 5.5 Caustics — layer 5

- **Intent:** rippling light over the **visible seabed** in the shallows — the shimmer that says "you
  can see the bottom here" (pairs with the depth sounder; P1/P5 "read the shallows").
- **Inputs:** pixelized coords, `time`, `depth` (for the shallow gate).
- **Method:** **perlin × time** distortion forming caustic ripple, **depth-gated** so it only appears
  where `depth` is within a shallow range (fades out into deep water). Composited additively over the
  depth gradient where the bottom would be visible.
- **Pixelize:** pixelize the perlin coords (§3).
- **Tunables:** caustic scale + speed, shallow depth range (fade in/out), intensity.

### 5.6 Anti-tiling + always-on beach swash (shipped upgrades)

Two fixes the owner asked for after seeing the painted-texture first pass live. Both are in
`HiddenHarboursWater.shader`; both expose every value as a material property (rule 6); both are
**visual-only** (no sim, no save — rule 5).

**(A) Anti-tiling of the painted slots — `_UntileStrength` (0..1, default 0.6, ON).** At a CALM
sea-state the painted **surface** tile's repeat grid reads as an obvious small square (it's hidden at
"Light"+ only because chop/flow motion masks it). The `UntileSampleW` helper breaks the grid two ways,
both dialed by `_UntileStrength`:
- **Domain warp** — the sample world-coord is nudged by the low-freq surface `ValueNoise` so straight
  tile seams bend before they're sampled (cheap, smooth).
- **IQ-style hash-untile** — per repeat-cell, the lookup is offset by a per-cell hash (`Hash22`) and two
  neighbouring offset variants are cross-faded by a smooth weight, so adjacent cells differ yet never
  show a seam (the [Inigo-Quilez "untile"](https://iquilezles.org/articles/texturerepetition/) trick,
  adapted to our point-sampled pixel grid).

It is applied to the four **scrolling** painted slots — `_SurfaceTex` (the primary fix), `_FoamTex`,
`_CausticTex`, `_SparkleTex` — and stays **pixel-art faithful**: the per-tile offset is added to the
**world** coord *before* `PaintUV` pixelizes, so the untiled lookup still snaps to the PPU grid and
remains point-sampled. `0` = the raw repeating grid; `1` = fully broken up. Cost: one extra noise eval
plus two extra texture taps per untiled slot only when `_UntileStrength > 0` — within the rule-7 budget.

**(B) Always-on beach swash — `_SwashAmplitude` (m, default 0.3), `_SwashSpeed` (default 0.5),
`_SwashWavelength` (default 1.2), `_SwashAlongShoreVary` (0..1, default 0.35).** Before this, the
**only** in/out shoreline motion was the slow deterministic tide. The swash adds a **fast, continuous,
cosmetic** waterline wash — "waves crashing in and out" — driven off `_Time` in the shader
(`BeachSwash`): a two-beat sine produces a signed **depth offset** (`±_SwashAmplitude` m) that advances
(run-up) and recedes (backwash) the wet edge.

- **The crest rolls SHOREWARD, not around the island (the rotation fix).** The original phase advanced
  along a **fixed world diagonal** (`(worldX+worldY)·_SwashScale`). On the round island's ring-shaped
  foam band a crest travelling in one compass direction sweeps *around* the ring's circumference — the
  owner saw the foam **rotate** around the island. Real run-up rolls **shoreward**, perpendicular to the
  local coast, everywhere at once. So the phase is now driven by the **shoreward coordinate**: the local
  visual `depth` (which decreases toward shore). A crest sits at constant total phase
  `θ = t·speed·2π + depth·_SwashWavelength`; holding `θ` as `t` grows forces `depth` to **shrink**, so
  each crest marches to ever-shallower water — **in** toward the beach — the same radial run-up at every
  point on the ring. The shore-normal comes from `ShoreDir()` (the baked-seabed height gradient, §11), so
  no fixed compass direction is involved. `_SwashWavelength` sets the shoreward wave spacing (crests per
  metre of depth); larger = tighter-packed run-up lines.
- **Along-shore desync, not a travelling wave.** To keep the wash from pulsing as one flat ring, a
  **small** value-noise offset (`_SwashAlongShoreVary`) read at the **waterline**, straight up the
  shore from each place, breaks neighbouring stretches of coast slightly out of sync — organic, but it carries
  **no** single world direction, so it can never re-form a coherent wave circling the island. The
  dominant motion stays shoreward (in/out); this term is only a subtle desync. `0` = a perfectly
  in-phase ring; the default `0.35` reads natural.
- **Flat-seabed fallback.** Where `ShoreDir()` returns zero (open deep water / no height map) there is no
  shoreward axis, so the swash falls back to a **gentle time-only pulse** (no travelling term) — the wet
  edge still animates, and there is no fixed-direction sweep to circle anything.
- **Confined to the foam band (the P1 integrity rule).** The swash offset is multiplied by a band gate
  (`1 − smoothstep(0, foamWidth·2 + |amp|, depth)` — full at the wet edge, **zero** by the band reach)
  and applied **only** to a *local foam-only depth* (`foamDepth`). The real `depth` that drives
  `clip()`, the deep-water tint (`dt`), and the caustic gate is **never touched** — so deep water does
  not move and **the cosmetic wash cannot move the gameplay waterline** (it's foam *dressing* on top of
  the real depth read: saves nothing, drives no sim — rule 5). Set `_SwashAmplitude = 0` to disable.
- **SLOPE-TRUE since 2026-07-23 (the "swirly shoreline" fix).** The swash (and the ADR 0012 fringe
  wiggle `_ShoreNoise`) offsets a DEPTH, so its **visible** contour excursion used to be
  `amplitude ÷ the local beach slope` — the 0.3 m default painted a **±1.7 m swinging worm tongue** on
  the gently painted 0.18 m/m bar. Both offsets are now scaled by the LOCAL painted slope
  (`SeabedSlopeMag` — the same ±`_ShoreSampleStep` central difference `ShoreDir` reads — saturated at
  the 1 m/m authoring reference), so **the authored amplitudes read as CONTOUR metres on any coast**:
  `_SwashAmplitude`/`_ShoreNoise` now mean metres of visible wet-edge excursion; a steep (≥ 1 m/m)
  edge keeps its previous look; uniform-deep materials (no height map) have no shore and are
  untouched. Pinned in `WaterWhiteoutShoreSwirlAcceptanceTests.ShoreSwirl_CosmeticContourExcursion_IsSlopeTrue`.

The swash math has a pure-C# twin in `WaterSurface.cs` (`SwashOffset` + `SwashBandGate`) so the
oscillation, the amplitude bound, and **the band-confinement invariant** are unit-tested headless
(`Assets/Tests/EditMode/Art/ArtRenderingTests.cs`) without opening Unity — the twin feeds no sim and is
not pushed to the material; the shader owns the live wash.

> **The twin mirrors the shoreward phase term-for-term** — synced in #172 when the shader's rework
> landed. (This section used to flag the sync as an open gameplay-systems follow-up; that flag was
> stale and is retired.) `SwashOffset` carries the same base `θ = t·speed·2π + max(depth,0)·wavelength`,
> the same two beats (0.7 at full rate + 0.3 at half), the same `(sample − 0.5)·vary·2π` desync and the
> same flat-seabed fallback as `BeachSwash`; `SwashBandGate` matches the call site's
> `reach = max(foamWidth,1e-3)·2 + max(|amp|,1e-3)`. The only inputs it takes rather than computes are
> the two **GPU-only** ones — the value-noise sample at the waterline, and `haveShore` from
> `ShoreDir()` — so those are the only places it can drift. The headless tests pin the shoreward march's
> **direction and rate** (follow a crest's constant-phase characteristic and the same wash reappears at
> shallower depth; a sign flip rolling crests out to sea fails), the half-rate second beat (one beat does
> not repeat, two do), and the desync mapping (the mid sample shifts nothing; `vary = 0` is an in-phase
> ring). The bounded-oscillation contract is unchanged. **Not twinned:** the `shoreSlope` contour scaling
> the call site multiplies the offset by — that one is guarded only by the slope-true acceptance test
> named in the bullet above, which needs a GPU (it `Assert.Ignore`s on a Null device).

> **Retired dial:** `_SwashScale` (the old fixed-diagonal along-shore scale) is replaced by
> `_SwashWavelength` + `_SwashAlongShoreVary`. Any `_SwashScale` value serialized in `Water.mat` / the
> Water Presets is now **inert** (Unity ignores a serialized property the shader no longer declares); the
> new dials pick up their Properties-block defaults until the owner tunes them.

### 5.7 Wind direction + syncopation + FBM variance (shipped upgrade)

The owner saw the surface "stay organized in a pattern" and "march one direction." The cause was a
shader/sim split: the sim's wind **already varies direction over time** (`WeatherModel.SampleWind` —
prevailing-wander + gust veer), but the shader **discarded** wind direction — it scrolled *every*
animated layer along `_FlowDir` (the tidal **current**, a fixed axis) and used wind only as the scalar
`_Roughness`. So no matter the weather the whole sea slid down one diagonal. This upgrade makes the
surface follow the **wind** (intensity **and** direction), adds multi-rate/multi-direction wave octaves
(syncopation), and adds organic low-frequency variance (FBM) that also scatters the specular sparkles.
All of it is **visual-only** — like the beach swash, it touches only `col.rgb` / the foam dressing and
**never** `depth`, `clip()`, the deep-tint, the caustic gate, or `_WaterLevel`; it drives no sim and
saves nothing (P1 integrity, CLAUDE.md rule 5). Every constant is a material property (rule 6), and
every new octave/field is **pixelized** like the rest (pixel-art faithful, §3). The new layers default
**ON at a modest strength** so the change is visible immediately yet fully dial-able on `Water.mat`.

**(A) Wind direction is now pushed to the shader — `_WindDir`.** `WaterSurface.cs` adds
`IdWindDir = Shader.PropertyToID("_WindDir")` and, in `PushUniforms` (right after the `_FlowDir`
set-vector), pushes `WindDirection(EnvironmentSample.WindVector)` — a new pure static helper mirroring
`FlowDirection`: it normalizes the wind vector (strength is dropped here — it still drives `_Roughness`
separately) and falls back to `Vector2.up` on near-zero wind (`sqrMagnitude < 1e-6`, NaN-safe), matching
the shader's `_WindDir` default `(0,1,0,0)`. A headless EditMode test
(`WindDirection_FollowsTheWind_NormalizesAndFallsBackOnSlackWind`) covers the normalization,
strength-independence, and slack-wind fallback (alongside the existing `FlowDirection`/`SwashOffset`
tests). The runtime push is throttled like every other uniform — no per-frame cost.

**(B) Wind-driven chop octave — `WindChop`.** A new 1–2-octave value-noise field scrolled along
`normalize(_WindDir.xy)` at its **own** rate `_WindChopSpeed` and scale `_WindChopScale` — a **separate
scroll from `_FlowDir`**. This is the layer that *follows the wind*. Folded into the surface mix weighted
by `_WindChop` (0..1). Pixelized like `SurfaceNoise`.

**(C) Syncopation — `SurfaceNoise` is now 3 octaves with distinct (direction, rate).** The old two-octave
`SurfaceNoise` (both along `_FlowDir`) becomes:
- **A** = the **current swell** along `_FlowDir` @ `_Flow` (the original look — the foundation);
- **B** = the **wind chop** along `_WindDir` @ `_WindChopSpeed` (weighted `_WindChop`);
- **C** = a **slow cross-swell** along a derived **perpendicular** axis (the 90°-rotation of the average
  of flow & wind) @ `_CrossSwellSpeed` with a big `_CrossSwellScale` — or an explicit `_CrossSwellDir`
  when set (its default `(0,0)` means "auto-perpendicular").

B and C are mixed by single, clear per-octave weights (no double-counting): octave B's effective weight
is `_WindChop × _Octave2Weight` (the headline wind knob × an octave-2 fine-tune), octave C's is
`_Octave3Weight`. The blend is normalized so the result stays ~0..1 regardless of the weights. Different
directions + rates break the single-direction read at **~no extra cost** — still pure value-noise, no
textures.

**(D) FBM low-frequency variance — `Fbm` + a tint and a sparkle gate.** A new `Fbm(p, octaves)` helper
(4 octaves of `ValueNoise`, lacunarity 2, gain 0.5, each pixelized) is sampled once per pixel at a **big**
scale `_FbmScale`, slowly drifting at `_FbmDriftSpeed`, giving broad slow patches. Its 0..1 value does two
things, **both `col.rgb`-only**:
- **(i) Tint patchwork** — near the base-colour step it lerps `col.rgb` toward `_FbmTint` (strength
  `_FbmStrength`) plus a gentle brightness wobble, so the sea breaks into broad slow patches instead of an
  even sheet.
- **(ii) Specular scatter** — the specular glint is multiplied by `smoothstep(_FbmGateLo, _FbmGateHi, fbm)`
  **before** it's added, so sparkles **cluster** in organic patches instead of an even posterized lattice.
  The hard `floor(glint*4+0.5)/4` posterize is replaced by a tunable band count `_SpecBands`.

**(E) A second domain-warp octave in `UntileSampleW`.** The anti-tiling domain warp now sums a low-freq
bend **and** a finer ripple octave (still dialed by the existing `_UntileStrength`, no new knob) so the
untiled painted slots read more organic. `_UntileStrength = 0` is unchanged (raw grid).

> **Property summary (all additive — none of the owner's existing tuned values changed):**
> *wind chop* — `_WindDir` (vec, sim-driven; default `(0,1)`), `_WindChop` (0.4), `_WindChopScale` (0.7),
> `_WindChopSpeed` (0.09). *syncopation* — `_CrossSwellDir` (vec, `(0,0)`=auto-perp), `_CrossSwellSpeed`
> (0.025), `_CrossSwellScale` (0.16), `_Octave2Weight` (0.35), `_Octave3Weight` (0.3). *FBM* — `_FbmScale`
> (0.05), `_FbmDriftSpeed` (0.012), `_FbmStrength` (0.18), `_FbmTint` (pale teal), `_FbmGateLo` (0.35),
> `_FbmGateHi` (0.7), `_SpecBands` (4). To calm the look back toward the old single-direction surface, set
> `_WindChop` / `_Octave2Weight` / `_Octave3Weight` / `_FbmStrength` to 0.

### 5.8 Cohesion pass — rolling ocean swell + wind-streaked foam + flow-with-body (shipped upgrade)

The §5.7 upgrade gave the surface organic small-scale variance, but the owner noted it read as a **field
of separate specks**, not **one large body** of water — and that the foam/whitecap layers were scrolling
on a diagonal **opposite** to the surface (`float2(-t*_Flow, t*_Flow)`). This **cohesion pass** adds three
coupled layers, all **visual-only** (col.rgb / foam dressing — never `depth`, `clip()`, the deep-tint
`dt`, the caustic gate, or `_WaterLevel`; drives no sim, saves nothing — P1 integrity, CLAUDE.md rule 5),
every constant a material property (rule 6), every new field **pixelized** (decision (2)), modest defaults
**ON** so the cohesion is visible yet fully dial-able. **Everything keys off the LIVE, time-wandering sim
directions** (`_WindDir` from `WeatherModel`, `_FlowDir` from PR #95's drifting current bearing — both
already pushed by `WaterSurface.cs`), so the whole body visibly **reorients as the weather shifts** — no
hardcoded angle (the P1 "sea has moods" integrity).

**(A) Rolling ocean swell — the keystone (`SwellField`).** ONE big, **long-wavelength** swell field over
worldXY: a low-frequency directional wave (a sine **along** the swell axis, broken up by a slow value-noise
so the bands aren't ruler-straight), scrolling **slowly** along that axis. Its 0..1 crest factor modulates
the **base-colour brightness** (crests lighter, troughs darker) so broad light/dark **bands roll across the
WHOLE surface** — the §5.7 small variance rides on top, and the sea reads as **one connected body**. The
swell **direction defaults to the (wandering) wind** (`SwellDir()` — wind generates swell), with an optional
`_OceanSwellDir` override (`(0,0)` = auto-from-`_WindDir`), so the bands reorient as the wind veers. The
same field is **reused** below (crest-gate the whitecaps, bias the specular) so foam, glint and brightness
all ride the **same** swell.

**(B) Wind-streaked foam (wind rows).** The open-water whitecap speckle is now **anisotropic** — sampled on
a coordinate **compressed perpendicular to `_WindDir`** (a wind-aligned basis: along-wind axis kept,
cross-wind axis multiplied by `_FoamStreakStretch`) so a round noise cell **elongates into a long thin
streak ALONG the wind** instead of isotropic speckle. The existing wind/roughness gating (the `_Roughness`
threshold + the deep-water `dt` gate) is unchanged.

**(C) Couple everything to the swell + flow together.**
> - **Whitecaps ride the crests.** The cap mask is gated by the swell field's high values
>   (`_FoamCrestGate`: 0 = even, 1 = crest-only) so foam preferentially appears on swell **crests**.
> - **Specular leans to the lit swell faces.** The glint is multiplied by a swell-crest term
>   (`_SpecSwellBias`) before it's added, so sparkles ride the same bands the cohesion brightness does
>   (one body catching one sun — still the §3.5.1 single implied light).
> - **Foam now flows WITH the body (the opposite-motion fix).** The foam churn + whitecap scroll's old fixed
>   counter-diagonal `float2(-t*_Flow, t*_Flow)` is **replaced** by a drift along `FoamDriftDir()` — a
>   **blend of the wind (`_WindDir`) and the tidal current (`_FlowDir`)**, dialed by `_FoamDriftWindVsCurrent`
>   (0 = current-led, 1 = wind-led). Both axes are sim-driven and wander over time, so the foam flows with
>   the one connected surface and reorients with the weather, instead of scrolling against it.

The swell-direction and foam-drift **direction logic** has pure C# twins in `WaterSurface.cs`
(`SwellDirection`, `FoamDriftDirection`) — **not pushed** to the material (the shader derives the live
versions from the already-pushed `_WindDir`/`_FlowDir`; **no new uniform**), unit-tested headless
(`ArtRenderingTests.cs`) for the auto-from-wind default, the override-wins rule, the wind/current blend, and
the NaN-safe fallbacks — the determinism guard for the cohesion reorientation.

> **Property summary (all additive — none of the owner's existing tuned values changed):**
> *ocean swell* — `_OceanSwellDir` (vec, `(0,0)` = auto-from-`_WindDir`), `_OceanSwellScale` (0.025, SMALL =
> long wavelength), `_OceanSwellSpeed` (0.018), `_OceanSwellStrength` (0.16), `_OceanSwellSharpness` (2.2 —
> raised from 1.4 so the crest brightness reads as a defined ridge, matching the wave field's own sharpening).
> *foam streaks* — `_FoamStreakStretch` (3.5; 1 = round, higher = longer streaks). *coupling* —
> `_FoamCrestGate` (0.6), `_SpecSwellBias` (0.35), `_FoamDriftWindVsCurrent` (0.6). To dissolve the cohesion
> back toward the §5.7 look, set `_OceanSwellStrength` / `_FoamCrestGate` / `_SpecSwellBias` to 0 and
> `_FoamStreakStretch` to 1.

### 5.9 Living foam — an evolving field + a soft (metaball) threshold (shipped upgrade)

The owner saw the open-water whitecaps (and the foam-fringe churn) read as a **repeating pattern** whose
shapes **never change**: the foam was a **fixed-shape noise stamp that only TRANSLATED** across the surface
(one `ValueNoise` sample scrolled by `capDrift`/`foamDrift`), masked by a **hard `step()`**. A sliding stamp
+ a hard cut is a sliding repeat by construction. This pass makes the foam **EVOLVE, not just translate**:
patches **MERGE**, **SEPARATE**, and **CHANGE SHAPE** over time, and the residual painted-tile repeat is
killed. Like every prior addendum it is **visual-only** — it touches only `col.rgb` / `col.a` (the foam
blend) and **never** `depth`, `clip()`, the deep-tint, the caustic gate, or `_WaterLevel`; it drives no sim
and saves nothing (P1 integrity, CLAUDE.md rule 5). Every constant is a material property (rule 6) and every
new field is **pixelized** (decision (2)), defaults **ON at a modest strength**, fully dial-able on `Water.mat`.

**(A) The evolving FIELD (`EvolvingField`) — the field morphs in place.** A new pseudo-3D value-noise helper
replaces the single translating `ValueNoise` for both the whitecaps and the fringe churn. It is built by
**blending two time-offset `ValueNoise` samples of the SAME coord, where the mix itself animates** — as the
mix sweeps, a local maximum from one sample fades while a (differently-placed) maximum from the other rises,
so bright spots **appear, grow, drift, shrink and vanish**: the field MORPHS instead of sliding rigidly. Two
such "boil" pairs run half a step out of phase (a smoothed crossfade) so the morph is **continuous and
seamless** (no popping when a pair re-randomizes at a step boundary). The existing **wind+current drift**
(`FoamDriftDir()`, blended by `_FoamDriftWindVsCurrent`) is layered ON TOP — the foam still **travels with
the weather**; the in-place evolution is *added* to that drift, not a replacement. `_FoamEvolveSpeed` sets
the boil rate (0 = frozen shapes, just drift); `_FoamBlobScale` sets the blob size (smaller = bigger blobs).
Pure value-noise + pixelize, a few extra taps — within the rule-7 budget.

**(B) MERGE / SEPARATE via a SOFT THRESHOLD.** The foam mask is now
`smoothstep(_FoamThreshold − _FoamThresholdSoft, _FoamThreshold + _FoamThresholdSoft, field)` — **not** a hard
`step`. This soft band is the metaball mechanism: when two field maxima grow toward each other the **valley
between them rises** above `thr − soft` and the blobs **MERGE**; when the field **dips** below between them
they **SEPARATE**; and a maximum rising through / falling back across the band **fades a blob IN / OUT** — so
the foam reads as organic, connected, living patches rather than a binary speckle. The wind-roughness still
lowers the cap threshold (rougher ⇒ more sea above the threshold ⇒ more caps), the **swell-crest gate**
(`_FoamCrestGate`) still lifts caps onto crests, and the **wind-streak stretch** (`_FoamStreakStretch`) still
compresses the field coord perpendicular to the wind so the morphing blobs **elongate into streaks ALONG the
wind**. All three keep working *on top of* the evolving field + soft threshold.

**(C) Kill the residual REPEAT (painted whitecap tile).** The procedural `ValueNoise` is hash-based
(effectively non-tiling), so the procedural foam never tiled — but the painted **`_WhitecapTex`** slot
(`_UseWhitecapTex` ON) was sampled through a **plain `PaintUV`** (the only scrolling painted slot that
*skipped* the anti-tiling path), so its small seamless tile's **repeat grid** could read as the periodic
culprit. It is now routed through the existing **`UntileSampleW`** (IQ-style hash-untile + domain warp,
dialed by `_UntileStrength`), exactly like `_SurfaceTex`/`_FoamTex`/`_CausticTex`/`_SparkleTex` — kept
pixel-snapped. If a repeat still reads, raise `_UntileStrength` or lower `_WhitecapTexStrength`.

> **Why no C# uniform.** The evolving field and the soft threshold are derived **in-shader** off `_Time` and
> the already-pushed `_WindDir`/`_FlowDir` — **no new uniform**, `WaterSurface.cs` pushes nothing new. The
> GPU value-noise can't be unit-tested headless, but the **soft-threshold math** — the part that produces the
> merge/separate behaviour — has pure C# twins (`WaterSurface.FoamSoftThreshold` + a general `Smoothstep`),
> unit-tested in `ArtRenderingTests.cs` (the soft band is partial coverage not a 0/1 step; monotonic in the
> field; a risen valley between two maxima fills in = MERGE, a low valley reads bare = SEPARATE). The CI
> shader-compile guard (`WaterShaderCompileGuardTests.cs`) continues to force-compile the shipped `Water.mat`
> variant: no `+` in any `[Header]`/property string, no `[unroll]` over a runtime bound (the magenta class
> stays guarded).

> **Property summary (all additive — none of the owner's existing tuned values changed):**
> *living foam* — `_FoamEvolveSpeed` (0.25, boil/morph rate; 0 = frozen shapes), `_FoamBlobScale` (2.2, blob
> size; smaller = bigger blobs), `_FoamThreshold` (0.55, soft-threshold level; higher = less foam),
> `_FoamThresholdSoft` (0.18, the merge/separate softness band). The painted whitecap de-tile reuses the
> existing `_UntileStrength` (no new knob). To revert toward the old translating-stamp look, set
> `_FoamEvolveSpeed` to 0 (shapes stop morphing, foam only drifts) and `_FoamThresholdSoft` small (toward a
> hard edge).

### 5.10 Flow momentum — the water has MASS (shipped upgrade)

PR #95/#96 made the sim's **wind and tidal-current directions WANDER over time** (a deterministic drift,
P1 "sea has moods"). `WaterSurface.cs` pushes those live directions to the shader (`_FlowDir`/`_WindDir`,
§5.7), and the shader scrolls **every** wind/current-driven layer along them — so the moment the sim's
heading shifted, the surface motion **SNAPPED** to the new direction. The owner's note: *"when the water
changes direction of movement it shouldn't be instantaneous — it needs time to slow and change direction
from the newly applied force"* (water has mass).

This upgrade gives the pushed flow a **damped response** so the VISUAL surface motion **eases** toward the
live sim instead of snapping — decelerating through a heading change and accelerating out of it (momentum).
It lives **entirely in `WaterSurface.cs`** — **no shader change, no material property** (it's how the
uniforms are *fed*, not a new layer):

- **Smoothed vectors (the mechanism).** `WaterSurface` keeps persistent `Vector2` **smoothed twins** of the
  live `EnvironmentSample.CurrentVector` / `WindVector`. Each throttled push eases them toward the real sim
  vectors via frame-rate-independent **exponential smoothing**
  (`smoothed += (target − smoothed)·(1 − exp(−dt/τ))`, the pure static `SmoothVectorToward`), and **ALL**
  pushed uniforms are derived from the SMOOTHED vectors (`_Flow`/`_FlowDir` from smoothed current;
  `_WindDir`/`_Roughness` from smoothed wind — reusing the existing `FlowSpeed`/`FlowDirection`/
  `WindDirection`/`Roughness` helpers). So **every** wind/current-driven layer — current scroll, wind chop,
  rolling swell, foam streaks, foam drift — inherits the **same** momentum: the whole body eases round
  together (cohesive), not layer-by-layer.
- **Why smooth the VECTOR (not heading + magnitude apart).** When the flow reverses heading, the smoothed
  vector travels THROUGH a low-magnitude region as it rotates, so the surface **speed dips** mid-turn and
  recovers — *"slows, turns, then speeds back up"* for free. Smoothing heading and magnitude separately
  would hold the speed flat through the turn (the very snap we're removing).
- **One tunable (rule 6) — `Flow Response Time`** (`_flowResponseTime`, seconds, **default 3**). The time
  constant τ: heavier (larger) = more sluggish inertia; lighter (smaller) = livelier/snappier; **0 = no
  smoothing** (instant snap, the old behaviour). It is a **`WaterSurface` serialized field, NOT a material
  property** — the knob is on the component, tuned in the Inspector with no builder re-run. Frame-rate AND
  refresh-rate independent (the smoothing law composes, so the look doesn't change with `_refreshHz`).
- **Presentation only (rule 5).** This smooths the **visual** uniforms; it does **not** change the
  deterministic sim. The boat physics still read the **real** `EnvironmentSample` directly — only what the
  player SEES lags the sim slightly, and **that lag IS the momentum**. It saves nothing and feeds no
  simulation, exactly like the §5.6–§5.9 cosmetic layers.

The smoothing law has a pure-C# twin tested headless (`SmoothVectorToward` in `ArtRenderingTests.cs`): it
eases toward a steady target, the magnitude **dips below both endpoints on a reversal** (the slows-through-
the-turn property), it is **frame-rate independent** (sub-stepping reaches the same end state), and it is
deterministic — the guards for the momentum feel without opening Unity.

### 5.11 Foam density + whitecap lifecycle — dense solid core, milky edge, born-on-the-crest (shipped upgrade)

The §5.9 living-foam pass gave the foam a **soft (metaball) threshold** so blobs merge/separate — but the
owner saw it read **MILKY EVERYWHERE**, losing the **dense, solid-white** whitecaps the painted `_FoamTex`
(`_UseFoamTex` ON) used to give. The milky look is right for **calm / dissipating** foam, but a
**building / rough** sea needs solid density. The owner also wanted a natural **wave lifecycle**: foam
**forms** as waves build → peaks into dense **whitecaps** → **collapses** / dissipates. This pass is
**additive on #100/#101** — it keeps their merge/separate + the milky soft fade as the **LIGHT/dissipating
end**, and adds (1) a **dual-zone density** (solid-white core + milky edge), (2) **condition-driven density**
(sea-state widens/solidifies the foam), and (3) the **form→whitecap→collapse lifecycle**. Like every prior
addendum it is **visual-only** — it touches only `col.rgb` / `col.a` and **never** `depth`, `clip()`, the
deep-tint, the caustic gate, or `_WaterLevel`; it drives no sim and saves nothing (P1 integrity, CLAUDE.md
rule 5). Every constant is a material property (rule 6), every field stays **pixelized** (decision (2)), and
the new levers default **ON at a modest strength** so the change reads immediately yet dials fully back.

**(A) Dual-zone density — a SOLID-WHITE CORE + a milky soft edge (`SolidCore`, `FoamDensity`).** The #101
mask was a single `smoothstep(thr − soft, thr + soft, field)` — a smooth ramp, so even a field maximum only
reached partial coverage = milky. This pass keeps that smoothstep as the **milky band near the threshold
boundary**, but adds a **solid core**: where the evolving field is **WELL above** the threshold (above a new
`_FoamSolidThreshold`, which sits **above** `_FoamThreshold`), the foam coverage is lifted to **full
opacity** — `coverage = lerp(milky, 1, SolidCore(field))` — so the painted solid-white `_FoamTex` shows
through at the **dense heart**, with the milky smoothstep surviving only at the **soft edge**. Result: a
dense solid heart with soft milky edges, not milky-everywhere. Applied to **both** the shoreline foam fringe
and the open-water whitecaps.

**(B) Condition-driven density — calm sparse/milky, rough dense/solid/widespread (`FoamDensity`).** A master
`_FoamDensity` is **raised by wind** via `_FoamDensityWind` (× the existing `_Roughness`, which `WaterSurface`
already drives from the sim wind): `density = saturate(_FoamDensity + _Roughness · _FoamDensityWind)`. Density
both **lifts** the solid-core opacity and **widens** the solid zone (it slides the effective solid level
**down toward** the threshold as the sea roughens, so more of the field reads solid). So **CALM → sparse +
milky** (the #101 end) and **ROUGH → dense, solid, widespread whitecaps**, automatically, as the weather
shifts — the owner's "milky for some conditions, dense for others" with **no manual retuning**.

**(C) Wave lifecycle — form → peak → collapse, keyed off the swell crest (`WhitecapLifecycle`).** The
open-water whitecaps are tied to the **rolling-swell crest factor** (`SwellField`, §5.8 — reused, no new
field). A whitecap is **BORN dense & solid on the breaking crest** (a sharp break band at the crest top,
narrowed by `_WhitecapFormSharpness`, at `_WhitecapPeakDensity` opacity — which also **replaces the old hard
`0.6` cap-opacity ceiling**), then **AGES into milky residual** as the crest passes
(`crest^_WhitecapCollapseRate` decays the solid lift; faster rate = more milky residual off-crest), the
residual **spreading downwind** through the existing wind-streaked aniso coord (`_FoamStreakStretch`). Off the
crest / in the trough the solid lift fades to nothing and **only the milky soft mask remains** — exactly the
dissipating look #101 nailed. This is a **separate axis** from the existing `_FoamCrestGate` (which gates
*where* caps appear): the lifecycle shapes *how dense/solid* they are across their life stage.

> **Why no C# uniform.** The dual-zone core, the density coupling, and the lifecycle are all derived
> **in-shader** off the already-pushed `_Roughness`/`_WindDir`/`_FlowDir` + `_Time` — **no new uniform**,
> `WaterSurface.cs` pushes nothing new and is untouched. The evolving foam FIELD is GPU value-noise (not
> unit-testable headless), but the three shaping functions — `FoamDensity` / `SolidCore` /
> `WhitecapLifecycle` — are pure functions of the uniforms + the crest factor, mirrored as C# twins and
> unit-tested headless (`Assets/Tests/EditMode/Art/FoamDensityLifecycleTests.cs`): wind raises density and
> saturates; the solid core is 0 near the threshold and 1 well above it yet **always keeps a milky band**
> (the dual zone, never all-milky nor all-solid); density **widens** the solid zone; the lifecycle **peaks on
> the breaking crest and collapses in the trough**, ages monotonically off-crest, and **density gates the
> whole solid look** (calm = milky everywhere, rough = dense crests). The CI shader-compile guard
> (`WaterShaderCompileGuardTests.cs`) continues to force-compile the shipped `Water.mat` variant: no `+` in
> any `[Header]`/property string, no `[unroll]` over a runtime bound (the magenta class stays guarded).

> **Property summary (all additive — none of the owner's existing tuned values changed):**
> *density* — `_FoamSolidThreshold` (0.78, the field level above the soft band that reads SOLID; sits above
> `_FoamThreshold`), `_FoamDensity` (0.6, master), `_FoamDensityWind` (0.5, wind→density coupling).
> *lifecycle* — `_WhitecapFormSharpness` (0.5, how abruptly foam breaks at the crest), `_WhitecapPeakDensity`
> (0.95, newborn-crest opacity, replaces the old hard 0.6), `_WhitecapCollapseRate` (1.5, how fast it ages to
> milky off-crest). To revert toward the #101 milky-everywhere look, set `_FoamDensity` to 0 and
> `_WhitecapPeakDensity` to ~0.6 (the old ceiling); the merge/separate soft mask is then the whole look again.

### 5.12 Shoreward swell + foam bias — waves roll IN near the coast (shipped upgrade)

The owner saw the sea's surface artifacts / movement / foam appear to **ORIGINATE AT THE SHORELINE and travel
OUTWARD to sea** — "foam blowing out of the sand." It reads unnatural: a real ocean's swell and foam roll
**INWARD** toward the shore. **Root cause (a shader/sim direction split):** the cohesion pass (§5.8) keyed the
rolling **swell** axis (`SwellDir()`) and the **foam-drift** axis (`FoamDriftDir()`) off the **wind** (and the
tidal current) — both **wander over time** (the P1 "sea has moods" sim), and the wind blows **offshore part of
the time**. When the wind pointed land→sea, the swell crest bands and the near-shore foam streamed **OUT** from
the beach. Real swell is generated far offshore and propagates **shoreward regardless of the local wind**; foam
at the wet edge runs **up** the beach and recedes, it does not stream seaward.

The fix derives a per-pixel **shoreward direction from the seabed height map** the shader already samples, and
**biases** the swell + foam direction toward it **near the coast**, fading back to the wind/current direction in
deep water (the open sea keeps its §5.8 wind-driven cohesion). Like every prior addendum it is **visual-only** —
it steers only the swell-brightness bands + the foam/whitecap **dressing**, and **never** touches `depth`,
`clip()`, the deep tint, the caustic gate, or `_WaterLevel`; it drives no sim and saves nothing (P1 integrity,
CLAUDE.md rule 5). Every constant is a material property (rule 6), the gradient sampling stays **pixelized**
(decision (2)), and the bias defaults **ON at a modest strength** so the roll-in reads immediately yet dials
fully back. **Crucially the open sea is unchanged** — the bias fades to nothing past the falloff depth, so out at
sea the swell/foam still follow the wandering wind/current (the §5.8 cohesion). The wind may still scatter
chop/spray on top (§5.7) — this only stops it dragging the **wave trains + foam offshore near the beach**.

- **Shore direction from the height gradient (`ShoreDir`)** — the seabed elevation **rises toward land**, so the
  **gradient** of the elevation points toward shallower water = **toward the shore**. `ShoreDir(worldXY)` samples
  the baked `_HeightTex` (via `SeabedElevation`) at `± _ShoreSampleStep` metres on each axis (a central
  difference) and normalizes. It returns `(0,0)` on a flat seabed / when no height map is baked, so a region with
  no `TidalTerrain` (the open-water fallback) keeps the pure wind/current direction — **no behaviour change
  there**. Reads the **same** height map the depth/foam already use (one source of truth); it is a **visual
  direction only** — the gradient never feeds `depth`/`clip` (P1).
- **Near-shore weight (`ShorewardWeight`)** — **full** (= `_ShorewardBias`) at the wet edge (`depth ≈ 0`), fading
  smoothly to **0** by `_ShorewardFalloff` metres deep. So waves/foam roll in near the coast and the open sea is
  untouched. `_ShorewardBias = 0` disables it everywhere (the old wind-led behaviour).
- **Bias the swell + foam axes (`BiasTowardShore`)** — `SwellDir()` and `FoamDriftDir()` now `lerp` their existing
  wind/current axis toward `ShoreDir` by the near-shore weight, re-normalized (NaN-safe; a zero shore direction or
  zero weight returns the base axis unchanged). `SwellField` and both foam-drift call sites pass the per-pixel
  `depth`, so the crest **bands advance toward the beach** and the foam **runs up the shore** near the coast.

> **Why a C# twin (but not the gradient).** The height-gradient sampling is **GPU-side** (it reads `_HeightTex`)
> and can't be evaluated headless — no C# mirror, as expected. But the **direction-blend + the near-shore
> weight** — the part that decides whether waves roll IN — are pure functions with C# twins
> (`WaterSurface.ShorewardWeight` + `WaterSurface.BiasTowardShore`), unit-tested headless
> (`ArtRenderingTests.cs`): the weight is full at the edge, zero past the falloff, monotonic non-increasing, and
> bias-0/zero-falloff safe; the blend steers toward the shore by the weight, keeps the base axis when there is no
> shore direction (open water), and is NaN-safe on opposed directions. The CI shader-compile guard
> (`WaterShaderCompileGuardTests.cs`) continues to force-compile the shipped `Water.mat` variant: no `+` in any
> `[Header]`/property string, no `[unroll]` over a runtime bound (the magenta class stays guarded).

> **Property summary (all additive — none of the owner's existing tuned values changed):**
> *shoreward bias* — `_ShorewardBias` (0.7, master strength; 0 = old wind-led behaviour), `_ShorewardFalloff`
> (2.5 m, the depth over which the bias fades from full at the wet edge to none in deep water), `_ShoreSampleStep`
> (0.4 m, the world step the height gradient is sampled over; larger = a smoother/broader shore direction). To
> turn the roll-in OFF (back to the §5.8 pure wind/current cohesion everywhere), set `_ShorewardBias` to 0.

---

## 6. Edges: tiles vs shader (the division of labour)

- **Static terrain-type boundaries** (grass↔sand↔rock; road/wharf edges) → **Rule Tiles** (the
  existing autotile approach, art-bible §5 / §2.1). These don't move, so they're authored once.
- **The live, moving waterline + foam** → **the shader** (the depth≈0 band, §5.3). The waterline moves
  with `WaterLevel` every tide; **do not re-stamp tiles per frame** — that's per-frame authoring churn
  and forks the shoreline truth away from the height map (ADR 0010 decision (4)).

Rule of thumb: *if it moves with the tide, it's in the shader; if it's a fixed material boundary, it's
a tile.*

---

## 7. Phasing & what lands when

| When | What | Owner | Notes |
|---|---|---|---|
| **Now (St Peters greybox)** | **Height map** + a **flat depth-tint** (shallow→deep colour, no animation) | world / gameplay | Gameplay-relevant: the height map *is* the walkability data (ADR 0009 seam). A readable depth tint aids the fun-check. **Not** the shader. |
| **M1 VS-24** | The water + global-grade **backbone** (art-bible §3.6/§6) | lead-architect + art-pipeline | The first real shader pass once mechanics prove fun & placeholder art is dropped. |
| **M2** | Wet-surface tide effects; foam fringe maturing on real region art | art-pipeline | art-bible §6.1. |
| **M3** | The heavy pass: runtime-shader **vs 3D-water→2D bake** decided by a profiled spike; parallax-underwater preview | lead-architect + art-pipeline | art-bible §6.1, OQ2. The layer recipe here applies either way. |

The full shader slots onto the **same height-map data** the greybox already authored — it is a new
*consumer* of an existing field, **no data migration**.

---

## 8. Determinism, save & performance (the guardrails)

- **Determinism (rule 5).** The render is a **pure function** of the deterministic `WaterLevelAt(t)`
  (recomputed from `(worldSeed, gameTime)`, never saved) + the authored read-only height map. Surface
  & caustic **animation** is driven by `time` for *visual motion only* — it feeds **no** simulation and
  influences **no** walkability, grounding, or saved state.
- **Save (ADR 0008).** Nothing about water rendering is saved; the height map is authored content, not
  save state.
- **Performance (ADR 0005 — 60fps desktop, mobile-portable).** A small fixed set of texture samples +
  noise per pixel; **no per-frame CPU allocation** (`WaterLevelAt` is a material float set on tide
  change / slow tick, not rebuilt per frame); pooled/static materials; mind texture memory for the
  foam/caustic/specular textures. The runtime-shader-vs-bake fork is a profiled call (§7, M3).

---

## 9. Open questions (for the art pass / owning lanes)

- **Height-map authoring source + a possible Core sampler.** ADR 0009 takes `terrainElevation` as a
  caller-supplied parameter; how the world authors it per position (tile heightfield texture vs
  per-feature zones — world-and-regions §9.4, time-tides-weather §3.5) and whether shader + sim should
  share a Core-owned **per-position sampler** is a build-time call (its own additive ADR if needed).
- **Runtime shader vs 3D-water→2D bake** (art-bible §6.1, OQ2) — profiled spike in the art pass.
- **Per-region water-plane offset** — a region that offsets its water plane from raw tide overrides
  `IEnvironmentService.WaterLevelAt`; the shader reads whatever that returns (no shader change).
- **Foam band width / depth thresholds / palette ramps / caustic intensity** — art-pipeline tunables,
  exposed as material/Def values (rule 6), not hard-coded in the graph.
- **Tide→visual-cue mapping (time-tides-weather OQ1).** This doc resolves the *rendering* side
  (continuous depth gradient + depth≈0 foam band); whether discrete waterline states / wet-dry tile
  swaps are *also* wanted for non-shader fallbacks is an art-pipeline call coordinated with that doc.

---

## 10. Owner-painted texture slots (art-direct beyond procedural)

> **Status: the owner's six hand-painted tiles are now IMPORTED + ASSIGNED.** They live at
> `Assets/_Project/Art/Textures/Water/` (`Foam.png`, `Caustics.png`, `SurfaceRipple.png`,
> `Whitecaps.png`, `Sparkle.png` 32×32, `DepthRamp.png` 256×8) and are wired into every matching slot
> on `Water.mat` with their `_Use…` toggles **ON** and each strength at the visible default `1`
> (`_PaintScale` 0.25 / `_SparkleTexScale` 0.5 left at defaults). They import as **Default** textures
> (not Sprite): **Point** filter, **no compression**, **mipmaps off** — **Repeat** wrap for the five
> seamless tiles, **Clamp** for the 1-D `DepthRamp`; **sRGB on** for the colour ramp, **off** for the
> five grayscale/mask tiles (per the import table below). So the default `Water.mat` now renders the
> owner's painted look; every strength remains a tunable to dial back toward the procedural fallback.

The shader's first pass draws every layer **procedurally** (value-noise + math) so it ships with no art
dependency. To let the owner/art-pipeline **art-direct the exact look**, the shader exposes **six
optional texture slots** on `Water.mat`. Each one **blends with or overrides the matching procedural
layer when assigned**, and **falls back to the shipped procedural look when the slot is empty** — so the
default material (every slot empty, every toggle off) renders *exactly* the first pass, unchanged.

**How the fallback works.** Each slot is paired with a `Use…` toggle (a shader keyword). The material
ships with all toggles **off** and all slots **empty**, so the procedural branch runs. To use a slot:
**assign the texture *and* tick its `Use…` toggle** in the Inspector. (Assigning a texture without
ticking the toggle does nothing — the toggle is the on-switch; this keeps the procedural path the
guaranteed default.) A per-slot **strength/blend** `[0..1]` then dials procedural ↔ painted
(`0` = pure procedural, `1` = fully painted), except `_DepthRamp`, which is a hard replace when on.

**Universal import settings for every slot** (so painted detail stays on-look):

| Setting | Value | Why |
|---|---|---|
| **Filter Mode** | **Point (no filter)** | no bilinear AA — keeps the pixel-art read (LOCKED §3) |
| **Wrap Mode** | **Repeat** | a small seamless tile covers the whole sea plane |
| **Compression** | None (or high-quality) | avoid block-artefacts on tiny tiles |
| **sRGB** | **on** for `_DepthRamp` (it's colour); **off** for the grayscale/mask tiles | masks are data, not colour |
| **Alpha** | keep for the white-on-*transparent* tiles (foam, whitecap) | coverage comes from alpha |

All slots are sampled on the **pixelized world grid** (PPU-snapped, like every procedural layer) and
**tiled by `_PaintScale`** (tiles/unit; sparkle has its own finer `_SparkleTexScale`). Time-animated
layers (surface, caustics, sparkle, foam, whitecap) **scroll the painted tile with the current**, so a
single static tile still "swims" — no flip-book frames needed.

### The six slots

| Slot (material property) | Drives / blends into | On-switch + strength | Suggested authoring | Procedural fallback (slot empty) |
|---|---|---|---|---|
| **`_SurfaceTex`** | the layer-2 surface ripple/wave detail — augments **or replaces** the procedural scrolling value-noise that produces swell + the surface tint + the foam/spec coords | `_UseSurfaceTex` · `_SurfaceTexStrength` | **~64×64**, **seamless**, **grayscale** (mid-grey ≈ flat; light/dark = crest/trough) | the two-octave scrolling value-noise (`SurfaceNoise`) |
| **`_FoamTex`** | the layer-3 foam fringe pattern, **masked to the waterline/shallows** (the depth≈0 band) — the painted shape breaks the foam line in place of the procedural churn | `_UseFoamTex` · `_FoamTexStrength` | **~64×64**, **seamless**, **white-on-transparent** (alpha = foam coverage; opaque tiles fall back to luminance) | the value-noise `churn` term inside the foam band |
| **`_CausticTex`** | the layer-5 caustics, **distorted by time** (two counter-scrolling samples) and **depth-gated to the shallows** — painted light-veins over the visible seabed | `_UseCausticTex` · `_CausticTexStrength` | **~64×64**, **seamless**, **grayscale** (bright = caustic vein) | the ridged dual-value-noise caustic, same shallow gate |
| **`_SparkleTex`** | the layer-4 specular glint pattern — replaces/blends the procedural posterized glint, still **gated by the implied-sun facing** (one-sun discipline, ADR 0006) | `_UseSparkleTex` · `_SparkleTexStrength` (+ `_SparkleTexScale`) | **~32×32**, **seamless**, **white-on-black** (white = a glint dot) | the noise-gradient facing glint, posterized to pixel sparkles |
| **`_DepthRamp`** | the layer-1 depth **colour** — a **1-D shallow→deep ramp** sampled by depth (`u=0` shallow → `u=1` deep). When assigned it **drives the depth colour instead of** the `_ShallowColor`/`_DeepColor` lerp (a hard replace; the depth-band posterization still applies *before* the lookup) | `_UseDepthRamp` (no strength — hard replace) | **64×1** or **256×1** (1px tall), **sRGB colour**, shallow at the **left** (`u=0`); alpha in the ramp drives water opacity too | the `lerp(_ShallowColor, _DeepColor, dt)` two-colour gradient |
| **`_WhitecapTex`** | the open-water, wind-driven whitecap pattern — coverage **scaled by the `_Roughness` (wind) uniform** and gated to deeper water, blended over the procedural speckle | `_UseWhitecapTex` · `_WhitecapTexStrength` | **~64×64**, **seamless**, **white-on-transparent** (alpha = cap coverage) | the wind-thresholded value-noise speckle |

> **Notes.**
> - `_PaintScale` (default `0.25` tiles/unit) sets how large the painted tiles read on the sea for all
>   slots except sparkle, which uses `_SparkleTexScale` (default `0.5`, finer). Both are tunables, not
>   hard-coded (rule 6).
> - **`_UntileStrength` (0..1, default `0.6`, ON)** breaks up the painted tiles' repeat grid (visible at
>   CALM) for the four scrolling slots — `_SurfaceTex`, `_FoamTex`, `_CausticTex`, `_SparkleTex` — via an
>   IQ-style hash-untile + domain warp, kept pixel-snapped. `0` = the raw grid; raise it until the tile
>   square stops reading. See §5.6(A).
> - Slots blend **in their own layer only** — e.g. a painted foam tile still appears *only* in the
>   depth≈0 band, painted caustics still fade out into deep water. The owner paints the *texture*; the
>   shader keeps the *placement* tied to the tide-truth (the P1 integrity rule — render and sim still
>   read one height map). A painted tile cannot move the waterline.
> - **Determinism & save (rule 5) are unaffected:** these are read-only authored textures sampled for
>   *visuals only*; they feed no simulation, influence no walkability/grounding, and enter no save —
>   exactly like the procedural look they replace.

### Ownership

Per [`../../agents/coordination.md`](../../agents/coordination.md) §1.1 ("Water/fog/lighting"):
**lead-architect** owns the **slot plumbing** (the properties, keywords, sampling, blend math — this
section); **art-pipeline** owns the **textures** (painting the seamless tiles + ramp to the §4 palette
and tuning the strengths). The slots are the seam where the two lanes meet — author the tiles to the
import table above and tune together.

---

## 11. Painted seabed-height authoring (ADR 0014) — hand-paint the §4 height map

The §4 height map (the *single source of truth* for render + walkability + boat-cross) can be authored
**two ways**, and they feed the **exact same** `depth = waterLevel − terrainHeight` equation:

1. **Analytic zones** (`World.TidalTerrain`) — elevation composed in code from a few blended zones
   (island / sandbar / channel / deep). The shipped St Peters default.
2. **A hand-painted height map** (`World.PaintedHeightMap`, ADR 0014) — the owner paints elevation with
   the **Terrain Paint Tool (height + look)** (`Hidden Harbours ▸ Tools ▸ Terrain Paint Tool (height +
   look)` — renamed from "Seabed Paint Tool"). The painted texture's R channel encodes elevation over a
   world rect + min/max range — **the same `_HeightTex` / `_HeightWorldMin` / `_HeightWorldSize` /
   `_HeightMin` / `_HeightMax` this shader already samples** (§5.1 `SeabedElevation`).

**Paint a terrain TYPE — look + height in ONE stroke.** The tool's headline brush paints a tunable terrain
*type* (Deep / Channel / Beach / Sandbar / Grass / Cliff): one stroke (a) sets the height-map cells to the
type's elevation AND (b) stamps the type's ground **tile** on the scene's ground tilemap (underwater types —
Deep / Channel — paint no tile and CLEAR any there, so the water shows). The **height side stays the single
source of truth** for water + tide (this section is unchanged by the type brush); the tile is authored
*visual* content, like normal Tile-Palette painting, never sim. A toggleable **edit-mode height colour
overlay** (deep blue → cyan → sand → green → rock, with a legend + the preview waterline) lets the owner SEE
the elevation he's shaping — a designer aid drawn ONLY in the Scene view that never serializes and never
renders in Play or a build (`World.TerrainHeightPalette` owns the pure ramp).

**One map, both consumers, no drift.** The painted texture is **CPU-readable**, so the sim decodes it once
into a cached `float[]` (`PaintedHeightField`, sampled by `PaintedTidalTerrain : ITidalTerrain`) using the
**identical** world→uv bilinear mapping this shader uses; the render feeds the **same texture** straight to
`_HeightTex` (`WaterSurface.DepthSource.PaintedHeightMap` — no re-bake). So the visible depth and the
gameplay depth come from the same bytes — the one-height-map / three-consumers rule (§4) holds by
construction. Painting forks neither a "visual seabed" nor a "physics seabed" — the exact drift §4 / ADR
0009 forbid.

**See the coast WHILE editing (the headline UX).** `WaterSurface` is `[ExecuteAlways]` with a serialized
**preview tide level**: in the Scene view (not playing) it drives `_WaterLevel` so the painted coast is
visible — land dry, the bar baring, the channel flooded — and a slider scrubs any tide WITHOUT pressing
Play. Presentation only (feeds no sim, saves nothing — rule 5); at runtime the live `WaterLevelAt(t)`
overrides it.

**Seed from today's coast.** "Export analytic St Peters → painted map" samples the shipped `TidalTerrain`
zones into a painted map (committed seed: `Assets/_Project/Data/Terrain/StPetersSeabed.asset`), so the owner
paints **from** the existing coast. Adopting the painted map (swap the scene's `TidalTerrain` for a
`PaintedTidalTerrain` + point `WaterSurface` at it) is an **explicit** step — the shipped St Peters look is
not silently changed.

**Determinism & save:** the painted map is **authored DATA committed like a tilemap** — read at runtime,
never written at runtime, no RNG; the tide is still recomputed from `(worldSeed, gameTime)` and nothing new
is saved (rule 5; ADR 0014).

---

## 11. Sky reflections — strong + sharp on CALM water, gone in a storm (shipped upgrade)

A reflection layer shipped on `HiddenHarboursWater.shader`: the sea now reflects the **sky**. On
**CALM / glassy** water it adds a clean, mirror-like sheen — the **current sky colour** smeared down the
surface plus a **brighter sun streak/glitter** sitting toward the sun. As the **sea-state** rises the
reflection **breaks up** (smears/scatters across the chop) and **fades**, reaching **~0 by a tunable
sea-state** (a storm doesn't mirror). So **calm → strong + sharp**, **lively → broken + dim**, **gale →
gone**. It serves **P1 ("The Sea Has Moods")**: the reflection *is* a sea-state tell.

It is a **faked, single-pass, in-shader** reflection — **NO reflection camera, NO extra render pass**
(those need wiring we can't verify and would blow the rule-7 perf budget). The "reflection" is the sky
colour stamped down the surface as a stylized **vertical-ish band** (the pixel-art cue for a mirror) plus a
sun-aligned glitter streak — pixelized on the PPU grid like every other layer (§3).

Like every prior addendum it is **visual-only** — it adds to `col.rgb` like every other water layer and
**never** touches `depth`, `clip()`, the deep tint, the caustic gate, or `_WaterLevel`; it drives no sim
and saves nothing (P1 integrity, CLAUDE.md rule 5). Every constant is a material property (rule 6). It is
composited **after** the caustics + specular (the mirror sits over them) but **before** the foam (so
whitecaps/fringe read on top of the reflection). **It defaults ON at a modest strength** so it reads
immediately, yet `_ReflectionStrength = 0` returns the exact pre-feature look.

### 11.1 Sea-state drives everything (NO new C# uniform)

The calm↔stormy behaviour is read **entirely from the sea-state uniforms `WaterSurface.cs` already
pushes** — `_Chop` (0 = glass .. 1 = storm; set from `Choppiness(SeaState)`) and `_Roughness` (the wind
whitecap scalar). **No new uniform push; `WaterSurface.cs` is untouched.** Two in-shader curves shape it,
each a pure function of those uniforms:

- **Strength** (`ReflectionStrength()`): `1` on glass, faded by `1 − smoothstep(0, _ReflectionFadeChop,
  _Chop)` to `0` by the fade-out sea-state, **further dimmed** by wind (`1 − _Roughness·_ReflectionWindFade`),
  scaled by the master `_ReflectionStrength`. So a storm (or master 0) yields no reflection.
- **Sharpness** (`ReflectionSharpness()`): `1` (a clean mirror) at calm, falling toward `0` (smeared)
  against a combined agitation `_Chop·_ReflectionChopScatter + _Roughness·_ReflectionWindScatter`. The
  shader uses it to **widen the vertical smear** (a sharp mirror is a tight band; a smeared one is broad)
  and to **broaden the sun streak**.

### 11.2 The reflection reflects the CURRENT sky (day/night)

The reflected sky colour is the **day/night `_DayNightTint` global** (the same sky/scene colour the
DayNightController multiplies the frame by, ADR 0013) so the mirror reads **warm at dusk, dark at night,
bright at noon** — dialed by `_ReflectionSkyTint` against the material's `_ReflectionColor` base. The
**sun streak** sits toward `_SunDir` (the same global the specular uses) and **fades out as the sun sets**
(`_SunElevation`). When the day/night cycle is **not running** (the global defaults to near-black /
`_SunDir == 0` — e.g. a bare art scene or editor preview) the layer falls back to the authored
`_ReflectionColor` and treats the sun as up — mirroring the specular's existing `_SunDir == 0` fallback,
so it never paints a black sky from an unset global.

### 11.3 Tunables (all additive — none of the owner's existing tuned values changed)

| Property | Default | What it does |
|---|---|---|
| `_ReflectionStrength` | 0.6 | **Master** opacity. **0 = off / today's look.** |
| `_ReflectionFadeChop` | 0.6 | the `_Chop` sea-state at which the reflection has fully faded to nothing. |
| `_ReflectionWindFade` | 0.5 | how much wind/`_Roughness` **additionally dims** it (0 = wind ignored). |
| `_ReflectionChopScatter` | 1.5 | how much chop **smears** (softens) the reflection. |
| `_ReflectionWindScatter` | 0.8 | how much wind **smears** the reflection. |
| `_ReflectionSkyTint` | 0.85 | weight of the live day/night sky vs `_ReflectionColor`. |
| `_ReflectionColor` | (0.62,0.74,0.86,1) | base reflected-sky colour (used when the cycle is off). |
| `_ReflectionSmear` | 1.6 m | vertical smear length of a SHARP (calm) reflection. |
| `_ReflectionSunStreak` | 0.9 | intensity of the brighter sun glitter/streak. |
| `_ReflectionSunSharp` | 6.0 | tightness of the sun streak at calm (higher = narrower/hotter). |

To turn reflections OFF entirely (the pre-feature look), set `_ReflectionStrength = 0`.

### 11.4 Determinism guard (headless C# twin)

The reflection FIELD (the smear band + glitter) is GPU value-noise (not unit-testable headless), but the
**sea-state response curves** — the part that decides *how strong* and *how sharp* the reflection reads as
the sea changes mood — are pure functions mirrored as C# twins in
`Assets/_Project/Code/Art/WaterReflection.cs` (`WaterReflection.ReflectionStrength` /
`ReflectionSharpness`, reusing `WaterSurface.Smoothstep`), unit-tested headless in
`Assets/Tests/EditMode/Art/WaterReflectionTests.cs`: strength is full on glass, monotonically fades to 0 by
the fade-chop and stays gone past it, wind dims it further, and the master 0 turns it off at every
sea-state; sharpness is a mirror at calm and smears monotonically toward 0 with chop + wind, clamped (no
negative smear). The twins are **not pushed** to the material and **not** in `WaterSurface.cs` — they read
the existing sea-state uniforms, so there is no new C# uniform. The CI shader-compile guard
(`WaterShaderCompileGuardTests.cs`) continues to force-compile the shipped `Water.mat` variant: no `+` in
any `[Header]`/property string, no `[unroll]` over a runtime bound (the magenta class stays guarded).

### 11.5 Sky CONTENT — drifting clouds, a LIVING moon glitter path, faint stars (shipped upgrade)

§11 reflected the sky *colour* + a sun glint. **Because this is a ¾ top-down game the player never sees the
sky directly — the water's reflection is the ONLY place the sky appears** — so the owner asked for the sky's
*content* to reflect too. This layer adds three things ON TOP of the §11 mirror, all in
`SkyContentReflection()` (the DAY share is composited after `SkyReflection()`, before the foam; the NIGHT-gated
share is composited after the palette grade, overlay-compensated — see §11.6):

1. **Drifting CLOUDS (day + night).** Soft, elongated pale bands built from an FBM field on a coord
   **compressed across the wind** (so the cloud cells elongate into wisps ALONG it) and **scrolled along the
   shared sim wind** global `_WindWorld` (the SAME wind the grass + water already read — declared here as a
   read-only global; **no new push**, falling back to a gentle +X creep when nothing publishes it). A soft
   threshold (`_CloudSoftness`) shapes pale clumps with clear sky between; the clouds tint toward the current
   sky (warm at dusk). `_CloudStrength` / `_CloudScale` / `_CloudDriftSpeed` / `_CloudColor` tune them.
   The cloud FBM coord is **camera-anchored** (`worldXY − _WorldSpaceCameraPos.xy`) exactly like the moon
   disc below, so distant clouds — a reflection of the sky at infinity — **stay put as the follow-cam tracks
   the sailing boat** and drift **only** with the wind at `_CloudDriftSpeed` (owner playtest fix, 2026-07-05:
   sampling the raw `worldXY` scrolled them past at BOAT speed, which is why lowering `_CloudDriftSpeed` alone
   never fixed it — that dial only rode ON TOP of the boat-motion scroll). `_WorldSpaceCameraPos` is the URP
   built-in the moon/sun anchors already read — no new uniform. (Stars remain world-anchored, unchanged.)
2. **The LIVING MOON** — a reflected disc + a shimmering **vertical GLITTER PATH** (the classic moonlight
   column: broken, wavy, animated highlights descending toward the viewer; pixelized so it reads as pixel
   art). The money shot on **calm night water**. It is **alive**:
   - **It MOVES** — the moon rises east, arcs overhead, and sets west across the night, so the reflected disc +
     glitter **travel** over the water. The current arc direction comes from the **`_MoonDir` global**
     published by the new self-installing **`MoonCycle`** service (mirrors `GrassWindBridge` /
     `DayNightController`; reads `GameServices.Clock`; **`DayNightController` is NOT touched**).
   - **It is ANCHORED AT THE CAMERA** — the reflected disc sits offset along the arc direction from the
     **camera's ground position** (`_WorldSpaceCameraPos.xy`), so it travels **with the viewer** like a real
     reflection of a body at infinity (the classic "the moon follows you along the shore") and always lands on
     water near the play area. (It was anchored at the height-map world centre — on St Peters that is the
     middle of the bared **sandbar**, ~40 m from the play area, so the owner never actually saw it.)
   - **It has PHASES** — `_MoonPhaseState` carries a signed **terminator** the shader carves the disc with
     (new → crescent → quarter → gibbous → full → waning), and a **brightness** that dims a thin crescent.
   - **It is TIED TO THE TIDES** — `MoonMath.Phase01` derives the phase from the **same lunar period** that
     drives `TideModel`'s spring/neap envelope, so **full moon ↔ spring tide** (proved in a headless test;
     vision-and-pillars §5.5). A tunable links per-night presence to phase: a **new moon** is a genuinely dark
     night you need the boat spotlight for (P1/P5). Tunables: `_MoonStrength` / `_MoonSize` / `_MoonGlitter` /
     `_MoonGlitterLength` / `_MoonColor` on the material; the lunar period + moonrise/set + phase→presence on
     `MoonCycle`.
3. **Faint STAR sparkle (night).** Tiny, sparse, per-cell-phased twinkling glints from a high-frequency hash
   field, pixelized to single pixels, very subtle. `_StarStrength` / `_StarDensity` / `_StarTwinkleSpeed`.
4. **The SUN GLITTER PATH (golden hour)** — the moon column's daytime/dusk twin: a **warm golden glitter
   column toward the LOW sun** at dawn and dusk (the classic "path of light to the sun" across calm water).
   Same camera-anchored column structure as the moon's glitter path (decorrelated noise so the two never read
   as copies), but gated by **`SunGlitterGate` over `_SunElevation`** instead of night: it rises just above
   the horizon (full by elevation 0.02), holds through the low-sun band, and is **gone by ~0.5 elevation** (a
   high sun glints via the specular, not a column) and **at/below the horizon** (the moon takes over; the
   unset cycle-off elevation of 0 also gates it to 0 — no phantom glitter in a bare scene). It **reuses the
   moon's geometry knobs** (`_MoonGlitterLength` = reach, `_MoonSize` = width basis; rule 6) and adds only
   two tunables: **`_SunGlitterStrength`** (default 0.6; 0 = off) and **`_SunGlitterColor`** (warm gold
   `(1.0, 0.82, 0.55)`). It is routed into the **compensated post-grade share** (§11.6, alongside the
   moon/stars/boat beam) so the dusk tint's downstream multiply can't mute its authored warm gold — at midday
   the tint is ~1 so the compensation is a natural no-op, and the gate is ~0 there anyway (midday water is
   effectively unchanged). Inherits the sea-state fade + sharpness smear like all sky content.
   **Form (11-22).** `_SunGlitterForm` chooses how the path is drawn: 0 = the noise lanes above (the shader
   default), 1 = **sparkles** (shipped in `Water.mat`). Seen from above, the noise lanes drew metre-wide
   loops and worms on open water. The sparkle form is a world-fixed grid of cells (`_SunGlitterCell`: cell
   size, share of cells lit, lives per second); each lit cell holds one short level dash (`_SunGlitterDash`:
   half length, half thickness) that is born short, flares and dies in three steps. A lane through the viewer
   along the sun's bearing (`_SunGlitterDash.z` half width) and the sunward side raise the **count** of
   glints, never their brightness; `_SunGlitterDash.w` is the thin scatter outside the lane and
   `_SunGlitterSpark` a gain on this form only. Pure in (position, time).
5. **The LOW SUN sea (11-22).** The day/night overlay multiplies the frame by the tint, and a multiply can
   only darken: under a red-gold tint the sea was the noon sea made dark and brown, with no light on it,
   while white foam took the tint whole and stood far above it. Three dials on the water material answer
   that, inside one window over the sun's elevation (`_LowSunWindow`: below-horizon end, high-sun fade start
   and end; the weight is exactly 0 at high sun, at night and with no cycle, so noon cannot move):
   - **`_LowSunSheen`** (strength, wave relief, reach in view half-heights, lane lift): the glowing sky the
     sea mirrors, added with the sky mirror (under the foam, so foam ages back to this sea), `_LowSunSkyNear`
     toward the sun and `_LowSunSkyFar` away from it, brighter on faces tipped to the sun. It is divided by
     the tint so it reads on screen as authored, and it fades with the tint's own saturation
     (`_LowSunWindow.w` = the saturation for a full sheen), so an overcast evening has none, and with the
     tint's brightness (its strongest channel), so a storm's dark dusk and the blue hour get little. Rain removes it.
   - **`_LowSunHueHold`**: how far the finished sea keeps its own hue under the coloured light (0 = takes the
     tint whole, 1 = takes only its brightness). Brightness is never changed by it.
   - The hull waves' low-light shade (sized on the dark sea) is scaled by how far the sheen lifted the sea.
     **`_LowSunWakeHold`** sets how: 0 keeps a wake's swing in levels, 1 keeps it as a share of the lit sea.
   Every shader default is the passthrough; the look ships in `Water.mat`. Twins: `WaterLowSun`
   (`Weight`, `Colourful`, `Bright`, `Clear`, `Sheen`, `HullWaveDilute`, `HueHoldFactor`, `SparkleLitShare`, `SparkleLength`),
   tested in `Assets/Tests/EditMode/Art/WaterLowSunTests.cs`.

**Invariants (all hold):** everything **inherits the §11 sea-state fade** (reuses `ReflectionStrength()` /
`ReflectionSharpness()` — strong on CALM, gone in chop/storm); the moon + stars additionally **gate by night**
(`NightFactor()`, the darkness of the global `_DayNightTint`, the same convention the boat-light night-gate
uses), clouds read day + night. It is **col.rgb-only** — the DAY share is added before the foam and graded by
the **palette guard-rail** as before; the NIGHT-gated share is added **after** the grade, pre-compensated for
the day/night multiply overlay so complete dark can't crush it (§11.6) — it composes with the day/night
overlay (multiplies on top) and the weather palette. **`_SkyReflectionStrength = 0` returns the §11
look.** `WaterSurface.cs` is **untouched** (no new water uniform).

**Determinism guard.** The cloud/moon/star FIELDS are GPU value-noise (not unit-testable headless), but the
moon's deterministic state is pure: `Assets/_Project/Code/Art/MoonMath.cs` (`Phase01`, `IlluminatedFraction`,
`TerminatorSigned`, `MoonArc`, `NightProgress`) + `MoonCycle.ComputeState` are unit-tested in
`Assets/Tests/EditMode/Art/MoonMathTests.cs` (phase cycles 0..1, full-moon-on-spring-tide /
quarter-on-neap, arc rises→peaks→sets, down by day, new dimmer than full). The reflection-curve twins gain
`WaterReflection.MoonDirection` / `NightFactor` / `SkyElementStrength`, tested in `WaterReflectionTests.cs`.
The sun glitter's golden-hour window is the pure twin `WaterReflection.SunGlitterGate` (window constants
`SunGlitterRiseEnd` / `SunGlitterFallStart` / `SunGlitterFallEnd`), pinned there too (zero at/below the
horizon, peak through the low-sun band, gone by high sun, monotonic dawn rise / noon fall).

### 11.6 Complete-dark fix — light content is PRE-COMPENSATED for the day/night multiply (post-grade)

The owner reported two night-visual bugs with the same root cause: at **complete dark** the boat spotlight's
water beam and the reflected moon/glitter/stars all but vanish. The day/night system (ADR 0013) draws a
whole-frame **MULTIPLY** overlay after the water renders; at deepest night the tint is
`skyTint(0.12, 0.16, 0.34) × intensity floor 0.18 ≈ (0.022, 0.029, 0.061)` (since 2026-12-13 the slate night
`(0.15, 0.18, 0.27) × 0.18 ≈ (0.027, 0.032, 0.049)`, still above the 0.02 divide floor), so any light the water added to
itself survived on screen at **~3–6%, blue-shifted**. A secondary crusher: at deep night the §13 palette
grade's day/night value floor saturates (`floorPre = 1`) and pulls **all** pre-overlay water toward luma 1 at
`_PaletteGradeStrength`, flattening lit-vs-unlit contrast.

**The fix (in `HiddenHarboursWater.shader`'s `frag()`):** the light content — `BoatLightTerm()` plus the
NIGHT-gated share of `SkyContentReflection()` (moon disc + glitter + stars + the clouds' night portion) — is
now added **after `PaletteGrade()`**, divided by `max(_DayNightTint.rgb, DN_COMP_MIN_CHANNEL)` so the
overlay's downstream multiply **cancels** and the light reads at its authored brightness however dark the
night is. This is the same pre-compensation pattern the guard-rail's `PaletteValueFloorDayNight` already uses
(ADR 0015). Key properties:

- **`DN_COMP_MIN_CHANNEL = 0.02`** bounds the boost at ≤ 50× so a near-zero tint channel can't explode the
  divide; the shipped deepest-night channels all exceed it, so cancellation there is **exact** (no hue shift).
- **Daylight is pixel-identical**: the beam is night-gated to 0 by day, the night share is 0 by day, and the
  clouds' day share still composes pre-grade exactly where the whole layer used to sit.
- **The clouds' night share is MOONLIT, not fully compensated (owner playtest 2026-07-23 — the "whole sea
  becomes white" fix).** The exact-cancel compensation meant the night clouds read at FULL authored
  strength over a sea the overlay had dimmed to a few percent — a milky whole-frame veil that smothered
  every water detail from dusk on (the night factor saturates by a dusk tint of luma ~0.35). Clouds are a
  REFLECTION of the sky, not a light source: at night they read only by moonlight. The night share's
  weight is now `night × saturate(moonPresence × moonBrightness) × _CloudMoonlitVis` (default 0.35 —
  faint moonlit bands under a full high moon; a moonless/new-moon night shows none; the no-MoonCycle
  fallback keeps a bare-scene preview sane). `_CloudMoonlitVis = 1` restores the pre-fix full-strength
  night share exactly. The moon disc/glitter/stars/beam/rain rings are genuine LIGHT content and keep
  the compensated bucket ungated. Twin: `WaterReflection.MoonlitCloudVisibility`
  (+ `DefaultCloudMoonlitVisibility`), pinned in `WaterReflectionTests`; the rendered-frame pin is
  `WaterWhiteoutShoreSwirlAcceptanceTests.WhiteOut_DuskClouds_AreMoonlit_NotAVeil` (moonless dusk ⇒ no
  veil, full moon ⇒ faint share survives, visibility-1 sabotage ⇒ the veil magnitude is visible to the
  assert).
- **Cycle off (edit mode / bare art scene / demo)**: the tint global is near-black (unset) → the content is
  added **raw** (there is no overlay to compensate for) — the tuning/preview look is preserved.
- **HDR dependency**: this works because the URP asset has **HDR ON** (`UniversalRP.asset m_SupportsHDR: 1`) —
  the compensated values are far above 1 and must survive the framebuffer to reach the overlay's multiply. A
  later mobile port that disables HDR silently regresses this; re-check there.
- **Post-grade on purpose**: the guard-rail still bounds the SEA the light sits on, but no longer clamps the
  compensated (>1) light values or floor-flattens the lit pool. Known side-effect: once the water-beam's
  night gate saturates (~mid-dusk) the lit pool reads at full authored brightness — brighter than the crushed
  look the owner saw at dusk; it stays tunable via the existing beam strength.
- **Determinism guard**: the divide is mirrored headless in `LightMath.CompensateForDayNightTint`
  (+ `LightMath.DayNightCompensationMinChannel`) and pinned in `LightMathTests` (on-screen constancy across
  tint luminances, exact deepest-night cancellation, cycle-off untouched, the 50× bound).

---

## 12. Water presets — saved sea-mood material variants + the apply/generate/save menu

> The owner asked to *"save the current ocean tune as a material preset, along with several variations."*
> This section is the result: a small **library of complete `HiddenHarbours/Water` material variants**, each a
> distinct sea MOOD, plus an editor menu to **apply** one onto the live water, **generate** native Unity
> `.preset` assets, and **save** the owner's own tune as a new variant. It is **art-direction only** — no
> shader, code-sim, or save change (rule 5). Tunable: every value lives on the material assets (rule 6).

### 12.1 The sim-override caveat (read this first)

At runtime the `WaterSurface` component **overrides** the sim-driven knobs — `_Chop`, `_Roughness`, `_Flow`,
`_FlowDir`, `_WindDir` — from the deterministic sea-state every tick (§0, ADR 0010/0013). So **calm vs storm
happens automatically with the weather**, on *any* preset: a preset cannot make the sea permanently flat or
permanently raging. A preset instead expresses mood through the **non-sim-overridden VISUAL knobs**:

- **Palette** — `_DeepColor` / `_ShallowColor` / `_FoamColor` / `_SpecColor` / `_CausticColor` /
  `_ReflectionColor` / `_FbmTint`, plus `_SurfaceTint` and `_DepthBands`.
- **Foam character** — `_FoamDensity` / `_FoamDensityWind` / `_FoamThreshold(Soft)` / `_FoamSolidThreshold` /
  `_FoamStreakStretch` / the `_Whitecap*` lifecycle (form sharpness / peak density / collapse rate).
- **Swell** — `_OceanSwellStrength` / `_OceanSwellScale` / `_OceanSwellSharpness` (the rolling cohesion bands).
- **Specular** — `_SpecAmount` / `_SpecSharpness` / `_SpecSwellBias`.
- **Caustics** — `_CausticAmount` / `_CausticScale` / `_CausticDepth`.
- **Reflection** — `_ReflectionStrength` / `_ReflectionColor` / `_ReflectionSkyTint` / `_ReflectionSmear` /
  `_ReflectionSunStreak(Sharp)` / the chop+wind scatter/fade knobs.

The **structural** knobs are **identical** across every variant (so applying one never moves the gameplay
waterline): the height map (`_HeightMin/Max/WorldMin/WorldSize`), `_WaterLevel`, every `_Use*` keyword toggle,
the painted texture references, `_PixelsPerUnit`, `_PaintScale`, and the shoreward bias
(`_ShorewardBias/Falloff`, `_ShoreSampleStep`). The sim-driven knobs above are also left at the base value
(they're overwritten at runtime anyway). Each variant is therefore a **complete, valid `HiddenHarbours/Water`
material** — assigning it to the Sea "just works", and the CI magenta guard (`WaterShaderCompileGuardTests`)
force-compiles every one.

### 12.2 The variant library (`Assets/_Project/Art/Materials/WaterPresets/`)

| Variant | Mood (one line) |
|---|---|
| **Water_NorthAtlantic** | The current shipped tune **verbatim** — the cold teal-navy "home" / default. |
| **Water_GlassyCalm** | The mirror showcase: reflections up + sharp, restrained milky foam, gentle round swell, soft cool spec, clear cold caustics. Serene. |
| **Water_StormGrey** | Cold grey gloom (P5 teeth): desaturated grey-blue palette, dense whiter whitecaps, stronger broader swell, reflection near-off (storms don't mirror), dark brooding deeps. |
| **Water_FoggySmother** | Pale, desaturated, low-contrast, eerie (The Smother): washed cold-grey colours, minimal spec + caustics, a soft diffuse pale reflection, low-contrast foam. |
| **Water_WarmShelter** | A gentler, slightly **warmer** sheltered-harbour mood: warmer shallow + spec + reflection tint (tasteful, not tropical), calmer foam, a touch more caustic clarity. |

All five are cold North-Atlantic-family except **WarmShelter**, which leans a careful step warmer for the
sheltered-harbour feel — still in-palette.

### 12.3 The menu (`Hidden Harbours ▸ Art ▸ Water Presets`)

The editor menu lives in `Assets/_Project/Art/Editor/WaterPresetMenu.cs`:

1. **Apply to live Water ▸ &lt;variant&gt;** — the recommended non-dev path. Copies the chosen variant's shader
   properties onto the shipped `Assets/_Project/Art/Materials/Water.mat` (via `CopyPropertiesFromMaterial`),
   then dirties + saves it. Because the St Peters Sea plane uses `Water.mat` (`StPetersBuilder` hard-sets
   `sharedMaterial = Water.mat`), this swaps the in-game look **immediately** AND **survives a "Build St Peters
   Scene" re-run**. It asks before overwriting and is **Undo-able** (Edit ▸ Undo). One item per variant.
2. **Generate native .preset assets** — creates a real Unity `UnityEditor.Presets.Preset` (`new Preset(mat)`)
   next to each variant `.mat` in the WaterPresets folder. These are genuine Unity "material presets" the owner
   can drag onto any material's Inspector. They are **generated by this menu** (Unity authors them at runtime),
   never hand-written `.preset` YAML (fragile).
3. **Save current Water as new variant...** — duplicates the live, tuned `Water.mat` into the WaterPresets
   folder under a name the owner picks (a save dialog), so the owner can bank his own tweaks as a reusable
   preset variant.

The live `Water.mat` is **only ever changed by the explicit "Apply" command** (that is the intent) — the
variants are read-only sources the menu copies *from*.

---

## 13. Palette guard-rail — a tunable final-stage soft grade that bounds the sea to a palette (ADR 0015)

> The owner asked for a **guard-rail** on the water's FINAL output so the increasingly rich, sea-state-driven
> look (§5.6–§11) can never **wash out** (too bright) or go **muddy** (too dark), while keeping the dynamic
> diversity. He chose **SOFT** rails — bound the extremes and gently PULL toward the palette, **NOT a hard
> lock**. This section is the result: a **final colour-grade stage** in the water frag (`col.rgb` only, the
> LAST thing before `return col`) plus **palette presets** integrated with the §12 library. Decision of
> record: [`../adr/0015-water-palette-guard-rail.md`](../adr/0015-water-palette-guard-rail.md).

### 13.1 What the grade does (three soft ops, scaled by a master)

After every layer composites, `PaletteGrade(col.rgb, dayNightLuma)` applies, in order:

1. **VALUE (luminance) FLOOR + CEILING** — no mud, no blowout. A hue-preserving multiplicative re-scale
   clamps the colour's luminance into `[floor, ceil]`. The **floor is DAY/NIGHT-AWARE** (see §13.2); the
   ceiling is a plain luminance cap.
2. **SATURATION CAP** — HSV-style `(max−min)/max` capped at `_PaletteSatCap`; above the cap the colour is
   pulled toward its own grey just enough to hit the cap (luminance preserved — it only desaturates).
3. **ANCHOR PULL** — a soft `lerp` toward the **nearest palette anchor by luminance** (a continuous
   piecewise blend across `_PaletteDeep` / `_PaletteMid` / `_PaletteShallow` / `_PaletteFoam`) at
   `_PalettePullStrength` (~0.3–0.4 — a rail, not a cage).

The whole graded result is lerped back toward the raw colour by the master `_PaletteGradeStrength`, so
**`_PaletteGradeStrength = 0` is an EXACT passthrough (today's look, byte-for-byte)** — opt-in + revertible.
It is composited **after** the foam/whitecaps (it bounds the *finished* colour). `col.rgb` ONLY: it never
touches `depth` / `clip()` / the deep tint / the caustic gate / `_WaterLevel` / the height read / the sim
(P1 integrity, CLAUDE.md rule 5); it drives no sim and saves nothing.

### 13.2 The day/night floor — never muddy in daylight, still dark at true night (the subtle part)

The day/night system (ADR 0013) draws a **full-screen MULTIPLY overlay ABOVE the water** that multiplies the
WHOLE composited frame by the global `_DayNightTint`. So whatever the water shader emits is **multiplied
downstream** by the day/night tint's luminance. A naive constant floor in the water shader would be
**darkened away** by that multiply — forcing a bad choice between *daylight muddy* (floor too low) or
*killing the genuinely-dark nights* (floor too high).

The fix is **pre-compensation**: the water floors its PRE-overlay luminance at

```
floorPre = min(1, paletteFloor / max(dayNightLuma, eps))
```

so that AFTER the overlay's `× dayNightLuma`:

- **Daylight / overcast** (`dayNightLuma ≈ 1`): `floorPre ≈ paletteFloor` → the on-screen water lands at
  ~`paletteFloor` — **never muddy**.
- **True night** (`dayNightLuma` small): the quotient **saturates at 1** (water full-bright pre-overlay), so
  the overlay still multiplies it down to **genuine dark** — the owner's dark-nights vision is preserved.

`_PaletteNightFloor` (an on-screen luminance, default **0**) optionally keeps a faint readable sea at night
(it raises the deep-night floor a touch, inert in daylight). **`_PaletteNightFloor = 0` lets night go as dark
as the overlay takes it** (the default). When the day/night cycle is NOT running the global `_DayNightTint`
is near-black (the same "unset" convention the reflection/specular use) — the grade then treats it as full
daylight (`dayNightLuma = 1`, the daylight rail) so a bare art scene / editor preview never paints a
phantom-dark floor.

**The DAY KNEE (`_PaletteFloorKnee`, default 0.45 — owner playtest 2026-07-23, the "whole sea becomes
white" fix).** The raw quotient above SATURATES through dusk: at a dusk tint (dnLuma ~0.17–0.34) it held
the on-screen floor at the full daylight `paletteFloor` while the whole scene dimmed around the sea, and —
worse — the pre-overlay clamp level rose into the middle of the sea's value distribution, flattening most
of the frame to ONE value (the dusk-storm repro measured 99.7% of on-screen pixels within ±0.05 of the
median). The knee bounds the divisor:

```
floorPre = min(1, paletteFloor / max(dayNightLuma, _PaletteFloorKnee))
```

- **At/above the knee** (daylight incl. storm-overcast): byte-identical to the shipped curve — the
  on-screen floor lands at `paletteFloor`, never muddy.
- **Below the knee** (dusk → night): the pre-overlay floor stops growing (it holds at `floor/knee`), so
  the ON-SCREEN floor rides down with the scene (`× dnLuma/knee`) and the clamp stays at the BOTTOM of the
  value distribution — dusk keeps its crest/trough/foam structure and genuinely darkens.
- `_PaletteFloorKnee = 0` restores the pre-fix saturating curve EXACTLY (the legacy passthrough).
- The NIGHT floor (`_PaletteNightFloor`) keeps its saturating divide untouched — its whole job is to
  survive deep night.

Twin: `WaterPaletteGrade.ValueFloorDayNight(paletteFloor, dnLuma, nightFloor, floorDayKnee)` +
`WaterPaletteGrade.DefaultFloorDayKnee`, pinned by `WaterPaletteGradeTests` (identity at/above the knee,
the dusk ride-down, knee-0 legacy passthrough); the rendered-frame pin is
`WaterWhiteoutShoreSwirlAcceptanceTests.WhiteOut_DuskStorm_KeepsValueStructure_OnScreen` (with a knee-0
sabotage arm proving the assert sees the defect).

### 13.3 Palette presets (the palette IS a material property set)

A palette = its four **anchor colours** + its **bounds** (floor / ceil / sat-cap / pull-strength /
night-floor), all material properties, so a Water variant **carries its palette**. The live `Water.mat`
ships **North Atlantic** at the soft default (`_PaletteGradeStrength = 0.35`). Three NEW palette variants
join `WaterPresets/` alongside the §12 moods:

| Variant | Palette (one line) |
|---|---|
| **Water_StirredBrown** | Turbid brown-green estuary: low saturation, mid value, muddy olive-tan anchors. |
| **Water_DeepBlue** | Saturated deep open-ocean blue: higher contrast, vivid navy→blue-teal anchors. |
| **Water_Tropical** | Turquoise / cyan, brighter higher-sat shallows — the deliberate WARM/BRIGHT outlier (everything else is cold North-Atlantic-canon). |

The existing 5 mood variants gained the **same palette property key set** with per-mood-appropriate bounds
(e.g. StormGrey: low floor + low ceiling + tight sat-cap + stronger pull for cold gloom; FoggySmother:
high floor + tight sat-cap for pale low-contrast eerie), so **every variant is a complete material with one
property key set** (the CI magenta guard force-compiles them all). All eight appear in the
`Hidden Harbours ▸ Art ▸ Water Presets ▸ Apply to live Water` submenu and the "Generate native .preset
assets" list (`WaterPresetMenu.cs`).

### 13.4 Tunables (all additive; `_PaletteGradeStrength = 0` = the pre-feature look)

| Property | Default (Water.mat) | What it does |
|---|---|---|
| `_PaletteGradeStrength` | 0.35 | **Master** — lerps the whole grade back toward raw. **0 = today's look.** |
| `_PaletteValueFloor` | 0.10 | Daylight on-screen luminance FLOOR (no mud). |
| `_PaletteValueCeil` | 0.85 | Luminance CEILING (no blowout). |
| `_PaletteSatCap` | 0.55 | HSV-style saturation CAP. |
| `_PalettePullStrength` | 0.35 | Anchor PULL strength (soft; a rail). |
| `_PaletteNightFloor` | 0.0 | On-screen luminance floor permitted at NIGHT (0 = night goes dark). |
| `_PaletteDeep/Mid/Shallow/Foam` | (palette) | The four anchor colours the grade pulls toward, by luminance. |

To turn the guard-rail fully off (the pre-feature look), set `_PaletteGradeStrength = 0`. The floor + ceiling
live in `_PaletteValueFloor` / `_PaletteValueCeil`; switch palettes via the preset menu (§12.3).

### 13.5 Determinism guard (headless C# twin)

The grade math is mirrored exactly in a pure `Assets/_Project/Code/Art/WaterPaletteGrade.cs`
(`WaterPaletteGrade.Grade` + `ValueFloorDayNight` / `CapSaturation` / `AnchorForLuma` / `ScaleToLuminance`)
and locked headless in `Assets/Tests/EditMode/Art/WaterPaletteGradeTests.cs`: strength 0 = identity at every
input + day/night state; the floor lifts mud to the palette floor in daylight and the pre-comp lands
on-screen at the palette floor after the multiply; **true night still reaches genuinely dark**; the night
floor keeps a faint sea only when asked; the ceiling caps blowout; the sat cap desaturates while preserving
luminance; the anchor pull is soft (moves toward, never snaps to, the anchor) and continuous in luminance.
The CI shader-compile guard (`WaterShaderCompileGuardTests.cs`) continues to force-compile the shipped
`Water.mat` AND every WaterPresets variant: no `+` in any `[Header]`/property string, no `[unroll]` over a
runtime bound (the magenta class stays guarded), and every variant carries the same `_Palette*` key set.

---

## 14. Weather-driven water palette — the deterministic weather EASES the sea's mood through the presets (ADR 0017)

> The owner asked the weather to *"cycle through the water presets, in a realistic fashion."* This section is
> the result: a runtime **weather → water-mood** blend on `WaterSurface` that, when enabled, EASES the sea's
> MOOD/COLOUR through the §12 preset library as the **deterministic** `EnvironmentSample` shifts (calm ↔ storm
> by sea-state, pulled toward fog by low visibility — P1 "the sea has moods"). It is **opt-in** (off = today's
> static look), **MPB-only** (the `Water.mat` asset is never written), and it drives **only** the mood props —
> **never** the physics props `WaterSurface` already feeds from the sim. Decision of record:
> [`../adr/0017-weather-driven-water-palette.md`](../adr/0017-weather-driven-water-palette.md). This **answers
> the §13 / ADR 0015 open question** ("per-region palette by mood/weather").

### 14.1 The realistic model (a pure 2-axis blend across four anchor moods)

`WeatherWaterPalette` (a pure C# static class, `Assets/_Project/Code/Art/WeatherWaterPalette.cs`) turns the
deterministic sample into 0..1 weights over **four anchor preset MOODS** — a region **BASE**, a **CALM** mood,
a **STORM** mood, and a **FOG** mood — that sum to 1:

1. **Sea-state axis** — `SeaStateAxis01(SeaState)` (Glass=0 .. Storm=1), shaped by a tunable threshold + curve
   (`ShapeAxis`), drives a **CALM ↔ STORM** lerp. Low sea-state = serene; rising = the greyer/choppier/
   desaturated **Storm** mood.
2. **Fog axis** — `(1 − Visibility)`, shaped by its own threshold + curve, pulls the whole mood toward the
   **FOG** mood (pale, desaturated, low-contrast, soft).
3. **Combine** — the sea-state lerp makes a calm↔storm base mood; the fog amount then pulls THAT toward fog:
   `storm = (1−fog)·seaAmt`, `calm = (1−fog)·(1−seaAmt)·calmReach`, `fog = fogAmt`, the **base** backfilling
   the rest. So a **foggy storm reads mostly fog** (the smother dominates), a **foggy calm reads pale-serene**,
   and a **clear gale reads storm** — the realistic ordering.

The default anchors (St Peters) — the calm/storm/fog presets are from `Art/Materials/WaterPresets/`; the
**BASE / calm anchor is left UNWIRED so it resolves to the Sea's own LIVE `Water.mat`** (the calm baseline
then tracks the owner's `Water.mat` tuning; weather-off / strength-0 = exactly `Water.mat` — ADR 0017):

| Axis end | Anchor preset | Mood |
|---|---|---|
| **Base** (fair/clear/calm-ish) | _unwired_ → the live `Water.mat` | the renderer's own tuned look (the cold teal-navy "home"); assign an explicit preset only to *pin* the calm look |
| **Calm** (lowest sea-state) | `Water_GlassyCalm` | serene mirror, gentle swell, restrained foam |
| **Storm** (highest sea-state) | `Water_StormGrey` | grey gloom, dense whitecaps, reflection near-off |
| **Fog** (lowest visibility) | `Water_FoggySmother` | pale, low-contrast, soft, eerie |

### 14.2 Integration — `WaterSurface`'s opt-in mode, pushed via the EXISTING MPB

`WaterSurface` already reads the `EnvironmentSample` each throttled tick and owns the per-renderer
`MaterialPropertyBlock`. The weather blend is an **opt-in mode** on it (master enable + strength, four
assignable anchor materials, the axis tunables). Each tick — the same tick that pushes the physics props — it:

1. reads the `EnvironmentSample`;
2. computes the target weights (`WeatherWaterPalette.BlendWeightsNonAlloc`, no alloc);
3. **EASES** the visible weights toward the target (`EaseWeights` — a frame-rate-independent exponential ease,
   the same form as the flow-momentum `SmoothVectorToward`, so the mood never POPS; first push snaps);
4. applies the master **strength** (`ApplyStrengthInPlace` — lerp the weights back toward the BASE anchor;
   **0 = base only = today's look**);
5. blends the MOOD props by reading each anchor material's value **per key** and writing the weighted result
   onto the **same** MPB — alongside (never replacing) the physics props.

Because it rides the MPB it **never mutates `Water.mat`** (rule 5) and is **cleared on disable** like every
other `WaterSurface` override.

### 14.3 What it blends — only the mood/colour props (DISJOINT from the physics props)

The blend writes exactly the §12.1 **non-sim-overridden** keys (palette grade `_Palette*`; colours
`_DeepColor`/`_ShallowColor`/`_FoamColor`/`_SpecColor`/`_FbmTint`/`_CausticColor`/`_ReflectionColor`; swell
`_OceanSwellStrength`/`Sharpness`/`Scale`; foam character `_FoamDensity`/`_FoamThreshold*`/`_FoamStreakStretch`/
`_FoamSolidThreshold`/`_FoamCrestGate`/`_FoamSoftness`/`_FoamWidth`/`_FoamNoise`/`_FoamTexStrength`/
`_WhitecapTexStrength`/`_Whitecap*`; `_SurfaceTint`/`_SurfaceTexStrength`/`_FbmStrength`/`_SparkleTexStrength`;
specular `_SpecAmount`/`_SpecSharpness`/`_SpecSwellBias`; caustics `_CausticAmount`/`_CausticScale`/
`_CausticDepth`/`_CausticTexStrength`; reflection `_Reflection*`). The key set is **read from the anchor
materials at runtime** (per-key, `HasProperty`-guarded), so it **can't drift** from what the presets carry.

It **deliberately EXCLUDES** every PHYSICS prop `WaterSurface` already drives — `_Chop`, `_Roughness`, `_Flow`,
`_FlowDir`, `_WindDir`, `_WaterLevel`, `_HeightTex`/`_Height*`. The two sets are **disjoint and compose**: the
sim drives the motion (chop/foam roughen physically with the sea-state), the weather blend sets the look. **No
double-drive.**

### 14.4 Composition (guard-rail + day/night)

The blend sets the material's mood VALUES; everything downstream still applies on top:

- the **§13 / ADR 0015 palette guard-rail** still bounds the FINAL `col.rgb` (and its `_Palette*` bounds are
  themselves part of the blended set, so a stormier sea gets stormier guard-rail bounds);
- the **ADR 0013 day/night overlay** still MULTIPLIES the whole frame on top.

Both are downstream of the values blended here, so they compose by construction (verified by the disjoint
key-set + the headless tests).

### 14.5 Tunables (rule 6; off = today's exact look)

All on the Sea's `WaterSurface` component (St Peters defaults):

| Tunable | Default | What it does |
|---|---|---|
| **Weather Palette Enabled** | **off** | Master enable. **Off = the Sea reads its `Water.mat` preset exactly (today's look).** |
| **Weather Palette Strength** | 1.0 | 0 = base anchor only (inert / today's look); 1 = the full weather-driven blend. |
| **Base / Calm / Storm / Fog Mood Material** | NA / Glassy / StormGrey / FoggySmother | the four anchor presets the blend mixes. |
| **Sea State Threshold** | 0.15 | sea-state axis (0..1 over Glass..Storm) below which no storm pull. |
| **Sea State Curve** | 1.4 | shaping exponent (1 = linear; >1 = the storm bites LATE — only a real blow goes grey). |
| **Fog Threshold** | 0.25 | fog axis (0..1 over 1−visibility) below which no fog pull (light haze leaves it alone). |
| **Fog Curve** | 1.2 | shaping exponent (>1 = only a thick smother goes pale). |
| **Calm Reach** | 0.8 | how far the lowest sea-state pulls toward the pure CALM preset vs the BASE (0 = base is calm). |
| **Weather Palette Response Time** | 8 s | the ease time constant — how slowly the mood slides between presets (0 = snap). |

To turn it fully off, untick **Weather Palette Enabled** (or set **Strength = 0**) — the Sea is then exactly
its authored preset.

### 14.6 Determinism guard (headless C# twin)

The model is a **pure function** of the deterministic sample + tunables, so it's fully unit-testable headless
(`Assets/Tests/EditMode/Art/WeatherWaterPaletteTests.cs`): the axes normalise/shape monotonically; the weights
always sum to 1 and stay non-negative across the whole weather space; CALM clear water reads serene (no storm,
no fog); a rising sea-state grows the storm mood monotonically; low visibility grows the fog mood monotonically
and **fog dominates** on top of any sea-state (a foggy storm reads mostly fog; a foggy calm reads pale-serene);
a clear gale reads storm-led; `calmReach`/the thresholds behave (calmReach 0 leaves glassy water on the base, a
higher sea threshold delays the storm); the ease is **frame-rate independent** (one step over `dt` == N steps
of `dt/N`); and **STRENGTH 0 / disabled == identity == today's static look** (the base anchor only, at every
weather). The GPU blend of the actual props can't be tested headless, but the WEIGHTS that decide the mood can
— the same precedent as `WaterReflection` / `WaterPaletteGrade` / `DayNightMath`.

## 15. Boat spotlight on the water — the beam lights the sea FROM WITHIN the water shader (ADR 0016)

The boat spotlight (ADR 0016) is an additive glow **quad** that lights **land** at night. It did **not** read on
the **water**: the URP 2D renderer draws the custom-shader water `SpriteRenderer` over the additive `MeshRenderer`
regardless of sorting order / Sort-as-2D / camera-depth pinning (two quad-sort fixes failed). The fix is to light
the water **inside the water's own fragment** — the same idiom the water already uses for the day/night sun
(`_SunDir`), the sky reflection, and the palette grade: read a **published global** and modify `col.rgb`.

- **The beam is published as GLOBAL shader uniforms** by `HiddenHarbours.Art.BoatSpotlight` (on its existing
  throttled tick, ~20 Hz, via `Shader.SetGlobal*` — no per-frame alloc): `_BoatLightPos` (world lamp xy at the
  bow), `_BoatLightDir` (world beam axis = the boat heading `transform.up`), `_BoatLightColor`, `_BoatLightParams`
  (`x` = intensity, `y` = range m, `z` = `cos(halfAngle)`, `w` = `cos(innerAngle)`), `_BoatLightParams2`
  (`x` = radial edge softness, `y/z/w` = night-gate threshold / softness / cycle-off fallback). The half-angle is
  a **cosine** so the water tests the cone with one `dot`, no per-pixel trig. **No boat / off** → intensity 0 →
  the water term is skipped (no stuck beam). **One light** for now (the boat spotlight is THE night-nav light);
  arrays + a count extend it cleanly later.
- **The water frag adds the cone** (`HiddenHarboursWater.shader`, `BoatLightTerm()`, **after** the palette
  guard-rail, pre-compensated for the day/night multiply overlay — the complete-dark fix, §11.6; the rail
  bounds the sea the beam sits on, but no longer clamps/flattens the lit pool): for the pixel's `worldXY`
  (pixel-snapped → the pool reads as **pixel art**) it computes the cone (lamp→pixel within range + within the
  cone, **radial × angular** falloff), scales by the **same night-gate** the land cone uses (off by day, full at
  deep night, off-by-dawn, read from `_DayNightTint`; cycle-off → the tunable fallback), and **ADDs** to
  `col.rgb` divided by `max(_DayNightTint.rgb, 0.02)` so the beam survives complete dark at authored brightness. **Sorting-INDEPENDENT** — it is part of the very draw that was winning the order tie, so it cannot be
  overdrawn like the quad. **`col.rgb` ONLY** — never `depth` / `clip()` / `_WaterLevel` / the height read / the
  sim (the P1-integrity / determinism invariant of every prior addendum holds; the beam is purely cosmetic and
  saves nothing).
- **One beam, two surfaces.** The **same** `BoatSpotlight` tunables (colour / intensity / range / cone / softness)
  drive **both** the land quad and the water term — tuning the spotlight tunes both. A water-side strength
  multiplier (`BoatSpotlight._waterStrength`, default **1.4**) balances how strongly the beam reads on water vs
  land. The effect defaults **ON and strong** so a midnight beam is an obvious raking pool of light on the dark
  sea. **No new material property** → `Water.mat` (and its presets) are untouched.
- **Magenta-safe:** no `+`/operator char in any `[Header]`, no `[unroll]` over a runtime loop, define-before-use
  (the day/night luma is inlined in `BoatLightTerm` since `PaletteLuma` is defined later); the shipped `Water.mat`
  variant is force-compiled by `WaterShaderCompileGuardTests` so a broken term fails CI red, not magenta-in-build.
- **Determinism guard (headless C# twin).** The pure cone/gate maths the water term mirrors live in `LightMath`
  (`CosFromHalfAngleDeg`, `ConeFalloffCos`, `WaterConeTerm`) and are unit-tested in `LightMathTests` (within-cone
  vs behind/outside, range falloff, off-axis dimming, at-the-lamp core, night-gate off-by-day). The GPU term
  itself is verified by the owner at **deep night** driving over open water (the beam is **night-gated**, so it
  fades toward off near dawn — verify ~midnight).

## 16. The shared wave field — whitecaps ride REAL crests (ADR 0018, Arc B1)

The swell layer's next life. §5.8's `SwellField` was **paint** — value-noise brightness bands that existed
only in HLSL, so the whitecap lifecycle (§5.11) gated on noise: the owner's verdict, *"unconvincing… a foggy
white soup."* ADR 0018 replaced the truth: **one deterministic directional wave field** (up to
`WaveTrains.MaxTrains` = **8** wave trains since the ADR 0027 P2 widening; `TrainsFrom` still derives 4 until
the spectrum re-weights them — `Core/Environment/WaveMath.cs`) that BOTH the boat (B2 rocking,
`BoatWaveMotion`) and the water shader sample.
B1 is the shader side: the trains become the water's **primary swell brightness source**, and the whitecaps are
re-keyed to **form → break → streak → fade on real, advancing crests** — foam that visibly **travels with the
wave**, which is what kills the static-soup read.

### 16.1 The bridge (`Art/WaveFieldBridge.cs`) — the same eased sea the hull rides

A self-installing `[RuntimeInitializeOnLoadMethod]` host (the `GrassWindBridge`/`MoonCycle` pattern). Every
frame it ticks the **same `WaveFieldAnimator`** (ADR 0018 addendum) `BoatWaveMotion` ticks — eased train
parameters chasing the weather-derived `WaveMath.TrainsFrom` targets, dispersion speed re-derived from the
**eased** wavelength (speed is never free), phase accumulated **incrementally in double** and baked into each
train's `PhaseOffset` — then publishes the trains as **global vectors** (outside every CBUFFER; `Water.mat`
untouched):

> `_WaveTrain0..7` — `xy` = unit travel direction, `z` = wave number `k = 2π/λ` (precomputed; the shader never
> divides by a wavelength), `w` = amplitude (m). Dead slots publish zero.
> `_WavePhases` / `_WavePhases2` — per-train phase for trains 0–3 and 4–7 (radians, wrapped to `[0, 2π)` in C#
> **double** before the float cast).
> `_WaveFieldParams` — `x` = live train count (**0 = nothing published → the LEGACY §5.8 path holds**),
> `y` = crest sharpening p, `z` = total amplitude (the crest normalizer), `w` = the **dominant (spectral-peak)
> slot index**.

⚠️ **The width is a seam (ADR 0018 amendment, 2026-07-29).** `WaveTrains.MaxTrains`,
`PackedWaveField.MaxTrains`, the bridge's uniform push, the shader's `WAVE_MAX_TRAINS` loop bound and the
shore-seam proof shader must all agree. Widening some of them is **not a compile error** — it is a reader
quietly sampling a narrower sea than the shader draws. The whole payload therefore travels as one
`PackedWaveField` (so no signature knows the width), publishing goes through the single
`WaveFieldBridge.PublishGlobals` (so the uniform names live in one place), and `WaveFieldSeamWidthTests`
asserts the width structurally — including by reading both shader sources as text, the only way a C# test can
hold the HLSL half of a twin.

⚠️ **`_WaveFieldParams.w` was `reserved` and always 0.** It now carries the spectral-peak slot, which is what
the whitecap lifecycle keys its face sign on and what the rocking consumers read the phase of. Under the flat
weighting the peak IS slot 0, so the published bytes are unchanged — but "the dominant train" stopped being
"whichever one is first" the moment a spectrum could re-weight it.

**No time uniform exists**: the shader evaluates `θ = k·(dir·worldPos) + φ` — the advancing time lives entirely
in the phase the animator accumulates, so the unbounded game time never touches float trig on the GPU.
Cycle-off (EditMode / a bare art scene / no sim) publishes count 0 → the pre-B1 look, the
`_DayNightTint`/`_MoonDir` "unset" convention. The bridge's `WaveFieldSettings`/`WaveFieldAnimatorSettings`
start at the same `Default`s `BoatWaveMotion` uses — keep them identical until a later Arc B PR unifies them on
`GameConfig`.

⚠️⚠️ **"Both consumers tick the same animator code with the same inputs" is NOT the same sea — and this
paragraph used to claim it was** (owner playtest 2026-08-07; closed by the `SharedWaveField` seam below).
`WaveFieldAnimator` is stateful *on purpose*: it accumulates travel phase `Φ += k·c·dt` from **zero at its own
first tick, and again at every `Reset()`**. The bridge resets on wake and on every scene load; a
`BoatWaveMotion` resets in its own `OnEnable` — when she is skinned, when a region loads, when a hull is
swapped, whenever she is re-enabled at all. Two animators seeded at two different moments therefore hold two
different `Φ`, and their trains differ by an arbitrary constant phase: **the same wave, at the wrong moment**.
The hull heaved on a sea of exactly the right size, period and direction that was not the sea drawn around her
— she lifted as the water fell — and no flotation datum could have made her settle at her waterline. The old
parity claim compared the code and the inputs, which were never in doubt; nothing measured the STATE.

**The bridge therefore PUBLISHES the eased trains** to the Core seam `SharedWaveField`
(`Core/Environment/SharedWaveField.cs`, the `DisplacedSea` pattern), in the same statement pair as the shader
push so a rider cannot be even one tick behind the pixels. `BoatWaveMotion` samples the published trains (at
`timeSeconds = 0` — the accumulated travel already rides in each train's `PhaseOffset`) and falls back to its
own local animator when nothing has published, so EditMode, bare demo scenes and edit-time builders stay
byte-identical. This is the **phase** half of the one-sea rule; ADR 0023 closed the **wavelength** half at
`DisplacedSeaState.FreqScale` (#331). `HullWaterlineSettleTests` measures it end-to-end and its sabotage arm
releases the seam to watch the waterline wander.

⚠️ Six other water-riders still tick private animators — `BuoyWaveVisual`, `BoatWakeEmitter`,
`TrapHaulController`, `FoamInjector`, `SeaweedPresenter`. Each is a one-line repoint at `SharedWaveField` now
the seam exists; nothing is *worse* in the meantime (they were already mutually decorrelated), but a buoy
beside a settled hull is still bobbing to its own clock.

### 16.2 The HLSL twin (`WaveFieldSample()`) and the §(6) transition mapping

A line-by-line transcription of `WaveMath.Sample` (mirrored headless by `WaveFieldBridge.ShaderTwinSample`;
change one, change all **in the same PR**): sharpened sine height, analytic slope, crest factor — plus
`primaryCos`, the primary train's face sign (negative = the wave's front face, the crest is arriving; positive
= behind, it just passed) that drives the foam lifecycle's fore/aft asymmetry. Fixed `[unroll]` bound of 4 with
the live count masked **inside** (never `[unroll]` a runtime count — the #96 trap); pow bases floored at 1e-6
(HLSL `pow(0,0)` NaN guard).

When trains are live, `swellCrest` — the 0..1 crest driver every downstream layer already reads (spec bias
`_SpecSwellBias`, whitecap gate `_FoamCrestGate`, sky-reflection lit faces) — comes from the real field, and
the owner's tuned `_OceanSwell*` values **map on instead of resetting** (ADR 0018 §(6)):

> `_OceanSwellStrength` → the brightness amplitude (`swellSigned × strength × 0.30`). **The brightness now
> reads the SHARPENED crest, not raw height** (owner playtest fix, 2026-07-05): `swellSigned` derives from
> `swellCrest` — `swellSigned = (swellCrest × 2 − 1) × swellLive` — so a **narrow bright ridge sits over a
> broad dark trough (a DEFINED crest)** instead of four summed trains smearing into a wide soft "white
> cloud". Raw un-sharpened height (the old `height/totalAmp`) never reached the eye's brightness; only the
> whitecap gate saw the sharpening. The gain nudged `0.25 → 0.30` because a pinched crest covers less area.
> `swellLive = saturate(_WaveFieldParams.z × 40)` gates the band by the field's un-clamped total amplitude so
> **glass = zero bands = the untouched mirror** stays true even though the remap alone would floor at −1.
> `_OceanSwellSharpness` → the crest-shaping exponent on the 0..1 crest signal (its exact legacy role);
> **default raised 1.4 → 2.2** so the brightness sharpening agrees with the wave field's own crest geometry.
> (The owner's Water.mat override, if any, still wins — his tuned swell dials now read as more DEFINED, so he
> may want to re-tune `_OceanSwellStrength`/`_OceanSwellSharpness`.)
> `_OceanSwellScale` → a **visual wavelength scale**, normalized to the shipped default **0.025**: at 0.025 the
> water renders the field's TRUE wavelengths (pixel == hull); the current tuned 0.07 renders ~2.8× shorter
> waves — retune toward 0.025 when the B2 rocking should visibly match the crests on screen.

**Not carried over** (out of Arc B scope — shore breakers were a later arc, ADR §(5); that arc is now **ADR 0040**, whose `BreakerMath` shoals the field over the painted depth and breaks it at γ·d): the legacy path's
*shoreward crest-bias* — live trains run downwind everywhere; the foam **drift** shoreward bias (§5.12) is
untouched. The legacy `SwellField` path itself stays byte-for-byte behind the count-0 fallback until the owner
signs off the reworked look.

### 16.3 The whitecap rework — form, BREAK, streak, fade (the soup fix)

Open-water caps only (`_Roughness > 0.01` branch); the §5.3 fringe foam is untouched. With live trains the
**lifecycle places the foam on the advancing wave** (`WhitecapLifecycleWave()`, C#-twinned in
`WaveFieldBridgeTests`) and the §5.9 evolving wind-streaked cap field only **textures** it — nothing is a
field-wide veil any more:

- **FORM** — on the wave's **front face** (`primaryCos < 0`) the foam whitens in as the crest builds toward the
  break band.
- **BREAK** — a **tight band at the crest tip**: the `SolidCore` dense heart over the pixelized cap field →
  bright, **crisp pixel-art edges**, not soft alpha fog. `_WhitecapFormSharpness` narrows the band (its legacy
  role); wind lowers it (`− _Roughness × 0.35`, the cap-threshold discipline) so **a gale breaks more crests —
  marching whitecaps**.
- **STREAK** — the residual spreads **downwind** through the existing wind-aniso coord (`_FoamStreakStretch`,
  reused as-is).
- **FADE** — behind the crest (`primaryCos > 0`) the milky remnant decays at `_WhitecapCollapseRate` (its
  legacy role). `_WhitecapPeakDensity` still caps the newborn opacity; `_FoamCrestGate` still dials how tightly
  foam hugs the crest — the same knobs, a truer crest.
- **Sea-state coupling through the trains' amplitudes**: the one new knob, **`_WhitecapOnsetAmp`** (default
  0.5 m) — full caps by that much total train amplitude, first foam from ~10% of it. Glass = zero amplitude =
  **zero foam, automatically** (and the crest factor is already exactly 0 on dead glass — the mirror keeps the
  §11 reflections at full strength).

Composition unchanged: everything is `col.rgb`-only (P1, rule 5 — never depth/`clip()`/`_WaterLevel`/the sim),
sits **below** the palette guard-rail (§13) and **below** the post-grade compensated light block (§11.6 / §15);
the sky reflection's sea-state fade keeps working (it keys off `_Chop`/`_Roughness`, untouched).

### 16.4 Determinism guard (headless C# twins)

`WaveFieldBridgeTests` pins: the **packing layout** (k = 2π/λ, dead slots zero, empty field all-zero); **twin
parity** — `ShaderTwinSample` (the C# mirror of the HLSL) vs the reference `WaveMath.Sample` across the
WaveMathTests sweep, AND through the full runtime path (5 000 uneven animator ticks → `Pack` → reconstruct ==
`animator.Sample`, phases still wrapped — the hull/water same-sea contract); **glass silence**; and the
**lifecycle gates** (forms only on the front face, breaks at the tip, residual dies behind at the collapse
rate, wind widens the breaking population, zero density/troughs = nothing). The shipped `Water.mat` variant is
force-compiled by `WaterShaderCompileGuardTests`, so a broken twin fails CI red, not magenta-in-build.

### 16.1b Where the settings live — `GameConfig.WaveField`, and nowhere else (ADR 0018 §(5))

The derivation constants and the smoothing are on **`GameConfig`**, read through
`GameServices.WaveField` / `.WaveFieldAnimator`, wired once by `GameRoot`. Unwired (EditMode, a bare
art scene, any test rig) falls back to `Default`, so nothing breaks.

**There used to be eight copies** — the bridge, `BoatWaveMotion`, `BoatController`'s sim path,
`BoatWakeEmitter`, `BuoyWaveVisual`, `TrapHaulController` and `SeaweedPresenter` — each annotated
*"keep identical to the others"*, which is a comment, not a mechanism. They agreed only for as long
as nobody tuned anything, and ADR 0027's `SpectrumBlend` made divergence a one-slider mistake.

⚠️ **The sharpest edge this closed:** `WaveFieldBridge` is a runtime-created `HideAndDontSave` host
with no inspector, so **the water's copy was the one the owner could never reach**. A tuned config
would have moved the hull, the wake and the buoys while the drawn sea stayed at `Default` — the
see/feel split ADR 0018 exists to prevent, arriving through the tuning surface itself.

⚠️ **`Config != null`, never `?.`/`??`** — `GameConfig` is a `UnityEngine.Object` and the
null-propagating operators bypass its overloaded `==`, so a destroyed asset reads as alive and throws.
Resolved per read rather than cached, so dragging a slider during play moves the sea live.
`WaveFieldSettingsUnificationTests` scans the assemblies and fails if any type outside `GameConfig`
declares one of these structs as a field.

### 16.4b The JONSWAP spectrum — variance, a fan, and GROUPS (ADR 0027 #5, P2)

The owner's P0 verdict was that the sea reads as *"a rigid pattern"* at every non-storm weather. The
hand-authored field is a primary plus three shorter cross-chop trains at fixed fractions (1 / 0.55 / 0.38 /
0.22) — four sizes, three discrete axes, forever. `WaveSpectrum` replaces the weighting with a spectrum:

| Symptom | Mechanism | Where |
|---|---|---|
| no variance in sizes | JONSWAP amplitudes `√S(ω)`, `S = r⁻⁵e^(−1.25r⁻⁴)γ^…` | `WaveSpectrum.JonswapShape` |
| three discrete directions | `cos^2s(θ−θ_wind)` over a stratified, hash-jittered fan | `DirectionalWeight` + `AngleOffsetRadians` |
| nothing builds or dies | neighbouring frequencies **beat** — that IS a wave group | `FrequencyRatio` (spacing = the group dial) |

**Grouping is not code.** There is no group oscillator; it falls out of the frequency spacing, and
`BeatPeriodSeconds` = `2π/(ω_p·spacing)` exists so a test can prove the period is readable (≈25 s calm to
≈60 s gale at the shipped 0.08 — tens of seconds, not minutes).

**`SpectrumBlend` is a continuous morph, not a switch.** Every slot lerps from its legacy self toward its
spectral self; slots 4–7 have no legacy counterpart so they fade in from **exactly zero amplitude**, which is
why the field is continuous even though the live count jumps 4 → 8 the instant the dial leaves 0. It ships at
**0** (the ADR 0027 passthrough discipline), so the sea is byte-identical until the owner dials it in.

⚠️ **The amplitude ENVELOPE (Σ A) is preserved, deliberately.** Preserving *energy* (Σ A²) is the more
physical normalization, but Σ A is the crest-factor normalizer the whitecap lifecycle divides by AND the bound
the watertight hull clamp scans against — growing it would quietly reduce foam and raise every hull. Preserving
the envelope instead means the spectrum's peaks reach the height the hand-authored sea reached, and what it
adds is **the lulls between them**: exactly *"building and collapsing"*, at no risk to two calibrated systems.

⚠️ **Measuring grouping: run length, not variance.** The obvious metric — coefficient of variation of crest
heights — separates the two fields by only 17 % (0.53 → 0.63) and reads as "the spectrum barely helps". It
does not: the hand-authored field's four trains sit at frequency ratios 1 / 1.35 / 1.62 / 2.13, so they beat
FAST and irregularly. Big and small alternate almost every wave — high variance, and still a rigid pattern.
What the spectrum changes is the **timescale**, so the measure is the mean **run length** of consecutive
above-average crests ("three big ones then a lull" is literally a run of three). `WaveSpectrumTests` pins it.

### 16.5 Swell READ legibility — the passing swell you can SEE (`_SwellReadStrength`)

**Owner playtest (2026-07-08):** working the trap-haul minigame — which times a heave against the passing
swell — the owner reported *"it's hard to see the swells and to know when to time the heave,"* and localized it
to **the water itself**, not the cue: he could not see the wave rise and pass under the boat. The stock
crest/trough brightness (`_OceanSwellStrength × 0.30`) is tuned **subtle** — the shipped `Water.mat` sits at
`_OceanSwellStrength 0.09` × `_OceanSwellSharpness 6`, a swing of only **~±0.027** and a razor-thin pinched
ridge. See must equal feel (P1): the crest the haul samples has to be legible on screen.

The fix is a dedicated, **ON-by-default** legibility knob that amplifies the crest→trough **VALUE contrast** of
the **same shared wave field** (§16) the hull rocks on and the haul times against — value contrast is the
single biggest readability win and works on calm water too. It reads the **BROAD normalized crest**
(`waveHN`, pre-sharpen) rather than the pinched `swellCrest`, so the swell reads as the water **rising/falling**
in a wide moving band instead of a thin line, and adds `readBand × _SwellReadStrength × 0.25` to `col.rgb`
right after the stock swell add. It carries **its own gate, independent of `_OceanSwellStrength`** (so it reads
even where the owner dialed the stock swell down), and **inherits the field's `swellLive` amplitude gate — so
glass stays glass** (a dead-flat sea shows no band; the §11 mirror is untouched).

- `_SwellReadStrength` (default **0.35**) — master contrast amount. `0` = exact passthrough (the pre-feature
  look). At 0.35 the swing is **±0.0875** (~3× the owner's tuned stock swell) — a clearly legible band; the
  §13 palette guard-rail's value floor/ceiling bounds the extremes so troughs never go muddy nor crests blow
  out.
- `_SwellReadBands` (default **0** = smooth) — optional pixel-art posterize of the moving band into N discrete
  value steps for a crisp marching-contour read, mirroring `_DepthBands` / `_SpecBands`.

`col.rgb`-only, additive like every water layer — **never** `depth` / `clip()` / the deep tint / `_WaterLevel` /
the sim wave field (P1 integrity, CLAUDE.md rule 5): the waterline the player wades and the crest the haul
samples are byte-identical, so the sim is provably unchanged. No new C# uniform and no twin — it reads only the
already-sampled `waveHN`; `WaveFieldSample` / `WaveFieldBridge` / `WaveMath` are untouched. Legacy count-0
path (edit mode / cycle off) reuses `swellSigned` so the knob still reads there.

### 16.6 Convergence (Jacobian) foam gate (ADR 0027 #3)

Foam was tall-wave only — `_FoamCrestGate` + the §16.3 lifecycle key everything to the crest factor —
so **crossing trains never foam at their intersections**. Real foam also spawns where the surface
**pinches**: surface water drifts toward crests (the Gerstner horizontal displacement), and where that
drift field compresses — its Jacobian determinant dropping below 1, negative when the surface folds —
the sea whitens. `_FoamConvergenceStrength` (default **0** = today's foam EXACTLY, bit-identical
composite) adds that term as an **additional placement driver alongside the crest factor, never
replacing it**: four taps of the same `WaveFieldSample()` (same `waveFreqScale`, each on the pixelized
world grid) central-difference the field's **analytic slope** into the three second derivatives, and
`ConvergenceGate` — C#-twinned by `WaterFoam.Convergence`, change one change BOTH in the same PR —
computes `saturate(1 − J)` with `J = (1 + q·h_xx)(1 + q·h_yy) − (q·h_xy)²`, `q =
_FoamConvergencePinch` (metres, ≈ the Gerstner `Q/k`). Curvature is negative at a crest so a crest
converges; `h_xy` is the cross term two crossing trains write. The output is **textured by the same
thresholded cap field** (`capMilkyT` — already banded/dithered), so it feeds the existing foam
threshold and inherits the existing quantization — no new one. Still inside `waveGate` (glass = zero
foam, automatically) and the cap shore fade; trains-live path only (the legacy count-0 path has no
field to difference and is untouched). `col.rgb`-only dressing — never `depth` / `clip()` /
`_WaterLevel` / the height read / the sim (P1 integrity, rule 5). Twin tests
(`WaterFoamTests`): flat sea ⇒ 0, zero pinch ⇒ 0, crest converges / trough does not, crossing crests
out-converge either train alone and follow the determinant (not a plain sum), the cross term adds
exactly `q²·h_xy²`, and a golden value pins the arithmetic. Deliberately NOT added to
`WaterSurface.MoodFloatNames`; whether the strength should be mood-eased is an open question for the
owner.

| Property | Default | Effect |
|---|---|---|
| `_FoamConvergenceStrength` | `0` (**OFF**) | Master; 0 = today's foam exactly. The owner's dial. |
| `_FoamConvergencePinch` | `4` m | How far surface water is drawn toward a crest (≈ Gerstner Q/k); higher = more of the sea pinches past the gate. |
| `_FoamConvergenceStep` | `0.5` m | Finite-difference step of the four slope taps. |

## 17. Shallow-water reads: the bottom through the column + day-gated caustics (Arc C, superseded in part by ADR 0027 #7)

Owner-opt-in shallow-water effects, all shipping **OFF** (their strength = 0), so the shipped `Water.mat`
look is byte-identical until the owner dials them in — exactly like `_ReflectionStrength` / `_SkyReflectionStrength`
(rule 6). They live entirely in `HiddenHarboursWater.shader`, touching **only `col.rgb`** — never
`depth` / `clip()` / `_WaterLevel` / the height read / the sim (P1 integrity, CLAUDE.md rule 5). All key off the
read-only `depth` (`_WaterLevel - seabedElevation`, metres), so they naturally hug the moving shoreline.

### 17.1 See-through shallows — RETIRED by §17.7 (kept as the record of what it was)

Arc C showed the bottom by making the water slightly **translucent** right at the shore, so a **seabed sprite
drawn behind the Sea plane** (lower sorting) bled through the shader's `Blend SrcAlpha OneMinusSrcAlpha`:

```hlsl
// RETIRED (ADR 0027 #7). Kept here so the reasoning is legible, NOT as a live path.
float shallowT = 1 - saturate(depth / max(_ShallowSeeThroughDepth, 1e-3));   // 1 at the waterline -> 0 deep
col.a *= lerp(1, _ShallowMinAlpha, shallowT * saturate(_ShallowTranslucency));
```

**Why it went.** Three things were wrong with it, and none was tunable:

1. **The water shader never saw the bottom's colour**, so it could not absorb it — the seabed arrived
   **ungraded**, which is why `_ShallowMinAlpha` carried a "keep it above 0.5" warning: a hole in the sea.
2. **A scalar alpha cannot express per-channel transmission.** Real water eats red first; one alpha eats
   everything equally, so the shallows could only get *fainter*, never *bluer*.
3. It fought the caustics it sat on top of (§17.3), so both had to be tuned around each other.

`_ShallowTranslucency` was **0 in every material** from the day it shipped — `Water_FoggySmother` set it to 0
explicitly and no other preset overrode it (ADR 0027 finding 2). §17.7 supersedes it; it was **not revived**.
`_ShallowTranslucency`, `_ShallowSeeThroughDepth` and `_ShallowMinAlpha` are gone from the shader, from
`Water.mat`, from `Water_FoggySmother.mat`, and `_ShallowTranslucency` is gone from
`WaterSurface.MoodFloatNames` (nothing else read any of them).

### 17.2 Day-gated caustics (`col.rgb` only)

Folds a **day gate** into the existing shallow caustic add so the sun-dappled light nets only show when the sun
is up. The driver is **`saturate(_SunElevation)`** — 1 at noon, naturally 0 below the horizon at night (this is the
right curve; it is deliberately **not** `SunGlitterGate`, which peaks at *golden hour* and falls to 0 by high sun —
backwards for caustics). When the day/night cycle is **not running** (`_DayNightTint` sum ≈ 0: editor / bare art
scene) it treats the world as **full day**, the same "unset" convention `NightFactor` and the palette grade use —
**not** `_SunElevation == 0`, which is a legitimate value at real sunrise/sunset. An optional `_CausticShallowBias`
pushes the caustic band a little deeper off the very edge (see below).

### 17.3 The interaction — DISSOLVED, not tuned around (ADR 0027 #7)

This section used to say: see-through lowers `col.a` in the **same shallow band** where caustics live in
`col.rgb`, so under the `SrcAlpha` blend the lowered alpha **fades** the caustic-lit water and the two effects
partly cancel — mitigate with a conservative `_ShallowMinAlpha` and/or a `_CausticShallowBias` that pushes the
dapple just inside the see-through fringe.

**That cancellation no longer exists.** §17.7 composites the bottom **inside the shader**, so `col.a` stays
opaque and there is no alpha for the caustic add to be faded by. The interaction is gone **by construction**
rather than by tuning — which was the point of doing it in the shader at all. `_CausticShallowBias` survives as
an independent art dial (push the dapple off the very edge if you want to), no longer a mitigation for anything.

### 17.4 Tunables (rule 6; all default to today's look)

| Property | Default | Effect |
|---|---|---|
| `_CausticDayGate` | `0` (**OFF**) | 0 = caustics always on (today); 1 = day-only (fades out at night). |
| `_CausticShallowBias` | `0` m | Push the caustic band deeper off the very edge (0 = today's band). |
| `_CausticClarity` | `1` (owner, 2026-10-08) | Full attenuation of the caustic add by the seabed's RGB transmission. Explicitly 1 in Water.mat and all eight presets; held fixed across moods (§17.12). |

`_CausticDayGate` is in `WaterSurface.MoodFloatNames`, so the weather-driven palette (§14) and the preset
library (§12) **ease** it per mood — e.g. a `FoggySmother` preset can kill the sun-dapple. This is art-lane
dressing, not a sim change. (`_ShallowTranslucency` used to sit in that list too; §17.7's `_Turbidity`
replaces it there.)

### 17.5 Composition + guard

The caustic day gate rides the pre-existing `col.rgb` caustic add, which sits **before** the palette guard-rail
grade (§13, `col.rgb`-only) and the post-grade compensated light content (§11.6), both left untouched, so they
compose cleanly. The shipped `Water.mat` variant is force-compiled by `WaterShaderCompileGuardTests`, so any
HLSL slip fails CI red (not magenta-in-build).

### 17.6 Field-driven caustics (ADR 0027 #2)

The `_Caustic*` layer scrolled an independent noise, so the seabed shimmer had no relationship to the
swell visibly rolling over it. `_CausticCurvatureBlend` (default **0** = today's independent noise
EXACTLY) re-derives the caustic brightness from the local **curvature** of the SAME `WaveFieldSample()`
the swell bands / whitecaps / hull ride (§16): a finite-difference Laplacian over 4 axis taps at
`_CausticCurvatureStep` metres around the already-sampled centre height, on the same pixelized world
grid (the crawl law, §3) — brightest where the surface is locally **convex toward the sun** (a dome
focuses light; `−lap × _CausticCurvatureGain`, saturated). Composition unchanged: the curvature signal
replaces only the vein VALUE inside the existing `_CausticDepth` gate, the `_CausticDayGate` sun gate
(§17.2), `_CausticAmount` and `_CausticColor` — every downstream multiplier intact, and the painted
`_CausticTex` blend still applies before it at its own strength. Gated by the field's amplitude (the
`swellLive` idiom, `saturate(_WaveFieldParams.z × 40)`): with no live trains (edit mode / a bare art
scene) or on dead glass the blend eases back to the independent noise, so a bare scene never loses its
dapple — and physically a flat surface focuses nothing. No new C# uniform (the curvature needs no new
sim-pushed data — the ADR 0027 "no new uniform" ruling; the three knobs are material properties,
rule 6). `col.rgb` only — never `depth` / `clip()` / `_WaterLevel` / the height read / the sim
(P1 integrity, CLAUDE.md rule 5). Cost: 4 extra `WaveFieldSample` calls inside
`if (_CausticCurvatureBlend > 0.001)` — zero at the shader default. C1 serializes a candidate blend
of 0.5 on the live material and all eight presets, and carries all three curvature properties through
`WaterSurface.MoodFloatNames` (see §17.11). This branch precedes the day-gate multiply: a night frame
or an absent field does not by itself avoid the four taps. GPU timing is required before acceptance.

| Property | Default | Effect |
|---|---|---|
| `_CausticCurvatureBlend` | `0` (**OFF**) | 0 = today's independent noise exactly; 1 = fully field-driven. The owner's dial. |
| `_CausticCurvatureStep` | `0.5` m | Finite-difference step of the curvature taps (bigger = broader, softer light nets). |
| `_CausticCurvatureGain` | `12` | Contrast of the field-driven veins (scales the raw Laplacian into 0..1). |

### 17.7 Seabed absorption — the bottom seen THROUGH the column (ADR 0027 #7)

The one place the physics does work no existing knob does. **Absorption applies to the transmitted seabed,
never to the water's own colour** — that distinction is the whole decision, and it is what makes this
compatible with the hand-painted ramp instead of a replacement for it.

**Why not drive the water body with `e^(−σd)`.** `_USE_DEPTHRAMP` is ON with a painted texture assigned, so
the base colour is a lookup into a **hand-painted 1D LUT** over a linear depth axis. A LUT is **strictly more
general** than any closed-form absorption curve: anything `e^(−σd)` can compute, the owner can already paint,
per channel, including non-physical shapes he prefers. `_DeepBlueStrength: 0.45` is standing evidence that the
physical answer was **already overridden by hand** (ADR 0027 finding 1). Beer-Lambert on the base colour would
remove owner control and add no expressiveness. It is **rejected**, permanently.

> **Narrowed 2026-10-28 (water gains 2; the ruling of 2026-10-15, recorded in the ADR 0027 #7 amendment):** a region's
> water type tints the body toward its own colour by an in-scatter weight, 1 − exp(−σ_in × 2d) (see "The water
> type" below). The ramp stays the body's colour authority: the tint moves the painted colour toward the type's,
> never replaces the LUT, and a region with no type draws exactly the ramp.

**Why the bottom needs it.** The LUT cannot describe the bottom at all — see §17.1 for the three ways the old
alpha-blend approach failed. Handing the shader the bottom's **albedo** is what makes per-channel transmission
possible in the first place.

#### The three pieces

**(1) `_SeabedTex`, baked over the height map's rect.** The bottom's albedo, baked over the **same world
rect** as `_HeightTex` — `_HeightWorldMin` / `_HeightWorldSize`, ADR 0014's established pattern — so the
shader needs **no new uniform** to place it and the bottom is registered to the elevation that decides how deep
it is. Its **alpha is COVERAGE, not opacity**: where the terrain painted no ground tile (the Deep / Channel
types deliberately CLEAR theirs) coverage is 0, nothing is composited, and open water with no baked bed is
**unchanged by construction**. Off the baked rect the shader zeroes coverage rather than smearing the Clamp
edge texel across the sea.

**(2) Per-channel Beer-Lambert.**

```hlsl
float3 sigma = max(_Turbidity, 0) * max(_AbsorptionRatio.rgb, 0);   // 1/m, per channel
float3 T     = exp(-sigma * (2.0 * max(depthC, 0)));                // 2d: light descends AND returns
T            = AbsorptionBand(T, _AbsorptionBands);                 // posterize (ON by default)
col.rgb      = lerp(col.rgb, bed.rgb, saturate(T) * saturate(bed.a) * inRect);
```

The path is **2d**, not d — light descends the column, reflects off the bottom and comes back. σ is factored as
**one** turbidity scalar × a fixed per-channel ratio, which is what lets ADR 0017 ease turbidity per weather
through a *float* while the per-channel character stays authored art. Red extinguishes first at the default
ratio `(1, 0.18, 0.08)`, so the characteristic depth-colour shift comes free — a sandy bottom goes warm →
green → gone rather than merely dimming. **One turbidity parameter replaces the two independently-tuned depth
constants** the old path needed (`_ShallowSeeThroughDepth` = 0.6 m against the ramp's own 0.15/4.0 m axis).

It reads `depthC` — the **cosmetic** organic-fringe depth (`== depth` when `_ShoreNoise = 0`) — so the bottom
fades with the *visible* shore rather than a clean iso-contour. Read-only, as always.

**(3) Pixelized + posterized.** The seabed sample coordinate is snapped on the **world** PPU grid (the
`Pixelize` helper — the crawl law, §3), so a bottom cell belongs to a place on the seabed and stays there while
the camera pans; the texture is imported **Point + Clamp** so nothing smears between cells. `_AbsorptionBands`
then quantizes **transmission** into discrete steps, **default ON** — the concrete form of ADR 0027's
"every layer carries its own quantization control", which matters here precisely because `_DepthBands: 0` means
the base ramp contributes no pixel character of its own. Quantizing T (not depth) makes the steps crowd where
the bottom is actually fading.

#### Passthrough — twice over

`[Toggle(_USE_SEABEDTEX)]` is **off** on the shipped material, so the whole block **compiles out**; and inside
it, σ = 0 (`_Turbidity = 0` and no water type) skips it anyway (`ABSORPTION_EPS`). Either alone is exact.

> ⚠️ **σ = 0 means "no absorption model", NOT "perfectly clear water".** Perfectly clear water would show the
> bottom at **full** strength at every depth, so the transition from 0 to 0.001 is a deliberate discontinuity,
> not a fade-in. This is safe in practice — clear water is not a sea state, useful σ starts near 0.05, coverage
> confines the effect to the painted shallow band, and the shipped presets carry real values — but drag the
> slider knowing it is a switch at the bottom of its range.

#### Tunables (rule 6; all default to today's look)

| Property | Default | Effect |
|---|---|---|
| `_UseSeabedTex` | `0` (**OFF**) | The keyword. Off = the block compiles out entirely. |
| `_SeabedTex` | none | The bake. RGB = the bottom's albedo, **A = coverage**. Point + Clamp, no mips. |
| `_Turbidity` | `0` (**OFF**) | σ in **1/m**. **Mood-eased** (§14) — see below. |
| `_AbsorptionRatio` | `(1, 0.18, 0.08)` | Per-channel extinction ratio, red = 1. A `Vector`, not a `Color`, so it is passed through verbatim (no gamma conversion on a physical quantity). |
| `_AbsorptionBands` | `6` (**ON**) | Transmission posterize steps; 0 = smooth. |

#### Turbidity is mood-eased, which makes a murky sea a DERIVED state

`_Turbidity` joins `WaterSurface.MoodFloatNames`, so ADR 0017 eases it per weather **from the eight preset
materials in `Art/Materials/WaterPresets/`, not from `Water.mat`** (§14.3 — tuning a mood-eased prop in
`Water.mat` does nothing at runtime). The shipped spread:

| Preset | σ (1/m) | Preset | σ (1/m) |
|---|---|---|---|
| `Water_Tropical` | 0.12 | `Water_NorthAtlantic` | 0.6 |
| `Water_GlassyCalm` | 0.25 | `Water_FoggySmother` | 1.2 |
| `Water_DeepBlue` | 0.3 | `Water_StormGrey` | 1.6 |
| `Water_WarmShelter` | 0.5 | `Water_StirredBrown` | **3.0** |

`Water_StirredBrown` stops being a hand-picked colour and becomes **high σ over the same painted ramp** — the
sea goes murky because the water is murky. These values are inert until the owner ticks `_UseSeabedTex` and
assigns a bake; the `Water.mat` baseline stays 0.

#### The bake tool

`Hidden Harbours ▸ Dev ▸ Bake Seabed Texture (_SeabedTex)` — an explicit region rect (auto-filled from the open
scene's `WaterSurface.HeightWorldRect`), a resolution, and the scene's ground Tilemap as the source. It writes
an external PNG **next to the painted height map** (`Data/Terrain/<base>_SeabedTex.png` — the `_HeightTex`
convention) and configures the importer: sRGB **on** (colour, unlike the height map's linear metres), Point,
Clamp, no mips, uncompressed, alpha from input. Tile pixels are read via a **GPU readback** (blit → RT →
`ReadPixels`) so no importer is mutated behind the owner's back — which also means the tool needs a graphics
device and is **editor-only**; nothing in it is reachable from a test.

**Budget (rule 7), measured:** 512² RGBA32, point-filtered, no mips, uncompressed = **1.0 MB** of texture
memory for a whole region, against `_HeightTex`'s 192² R8 = **36 KB**. Over St Peters' 160 × 120 m rect that is
0.31 × 0.23 m per texel (≈ 10 × 7.5 screen pixels at PPU 32) — which the world-grid pixelize and
`_AbsorptionBands` posterize further downstream. A bottom, not a photograph. 256 → 0.26 MB, 1024 → 4.2 MB; the
field is exposed so the owner can trade.

#### Composition + guard

The composite sits **after** the depth block settles the base colour and after the deep-blue enrichment, and
**before** every additive layer — so swell tint, FBM, specular, caustics and foam all ride **on top** of the
composited bottom, which is where they physically belong. It is upstream of the palette guard-rail (§13) and
the post-grade compensated light content (§11.6), both untouched. `col.rgb` only: never `depth` / `clip()` /
`_WaterLevel` / the height read / the sim (P1 integrity, rule 5). Twins: `WaterAbsorption`
(`Sigma` / `Transmission` / `BandTransmission` / `Composite`) and `SeabedBake` (the world↔texel mapping the
bake and the shader must agree on) — **change one, change both in the same PR.**

#### The water type: coloured by place and by rain (water gains 2 and 3, 2026-10-28)

The ADR 0027 #7 amendment of 2026-10-28 carries the rulings and the reasoning; this is the live spec.

A region's water is a **water type** (`WaterTypeDef`, `Data/Water/Types/`, `water.snake_case`): what it carries
when dry and how rain muddies it. The type's extinction joins the mood's inside `AbsorptionSigma()`:

σ = `_Turbidity` × `_AbsorptionRatio` + stain × S_stain + algae × S_algae + silt(t) × S_silt

silt(t) = dry silt + response × (the rain averaged over the window before t)

The mood eases `_Turbidity` per weather as before; the type adds per channel and never subtracts. The rain at a
past time is the rain rings' own rain (`AmbientParticleMath.RainIntensity` over that time's visibility and sea
state), read through Core (`IVisibilitySource` beside `IWaveWindSource`) and averaged on W4-2's world-time tap grid
(`WaveMemory.AverageSignal`), so the silt is pure in (worldSeed, gameTime) and nothing is saved.

| Field | Default | Unit, range | Effect |
|---|---|---|---|
| `Stain` | 0 | 1/m, 0–2 | Dissolved stain (tea). Spectrum (0.10, 0.28, 1): it takes blue first. |
| `Algae` | 0 | 1/m, 0–2 | Algae (green). Spectrum (0.40, 0.20, 1): it spares green. |
| `DrySilt` | 0 | 1/m, 0–2 | Silt (brown) when dry. Spectrum (0.80, 0.88, 1): it dims every channel. |
| `SiltResponse` | 0 | 1/m per unit of mean rain, 0–4 | The silt a wet spell adds. 0 = rain changes nothing. |
| `SiltWindowDays` | 3 | game days, 0.25–14 | The clearing window: how long a wet spell is remembered and how long the water takes to clear. |
| `SiltTaps` | 24 | taps, 4–64 | Taps across the window on the fixed grid (one every 3 game hours at the default). |
| `StainColour` / `SiltColour` | tea (0.42, 0.27, 0.12) / mud (0.52, 0.40, 0.27) | sRGB, each 0–1 | The colours the body moves toward, mixed by stain's and silt's shares. |
| `BodyStrength` | 0 | 0–1 | How far a thick stained or silty column moves the body toward them. 0 = no tint. |

Each spectrum is itself a field (linear, each channel 0–1).

**The body tint.** Weight = `BodyStrength` × band(1 − exp(−(stain + silt) × 2d)), banded by `_AbsorptionBands`;
`col.rgb` lerps toward the body colour by it, after the depth block settles the base colour and before the seabed
composite (which then sees the bottom through the tinted column), so every additive layer rides on top and the
palette grade bounds it. Body strength 0 skips it exactly.

**Placement.** The type sits on the region's `WaterSurface` (`_waterType`), never on `Water.mat`. The surface folds
it on its slow tick (125 ms) and writes plain globals, outside `UnityPerMaterial` and never Properties, into its
own property block: `_WaterTypeSigma` (rgb σ_type, a = stain + silt), `_WaterTypeBody` (premultiplied colour,
a = strength), `_WaterTypeRect`, `_WaterTypeSeam` (`_waterTypeSeamMeters`, 32 m: the type fades to the default
across it inside the rect, so regions never meet at a step), and up to four plumes (`_WaterPlumeShape` = mouth x,
y, reach, feather; `_WaterPlumeSigma`; `_WaterPlumeBody`; `_WaterPlumeCount`). A plume is a `WaterPlumeDef`
(`water_plume.snake_case`, `Data/Water/Plumes/`). The read is on the world PPU grid (`Pixelize`), so a plume's rim
is a pixel edge that stays put. Unset, every global reads 0: today's sea bit for bit.

**Shipped types.** `water.nine_mile_creek`: stain 0.35, algae 0.05, dry silt 0.05 with a muddier silt spectrum
(0.6, 0.8, 1), response 0.8 over 3 days on 24 taps, body 0.5. `water.st_peters_open_atlantic`: clear when dry,
response 0.15 over 1 day on 16 taps, body 0.25. Neither is on a region's surface yet: placing one is a scene edit.
Every other region keeps the default. No plume ships.

**The crest glow (water gain 3).** A third reader of σ. On the one signed facing `_SwellFaceShade` and
`_SunSideStrength` read, and under the sun side's hoisted elevation gate, it lights the thin top of a swell's back
when the sun is low and behind it: the face shade darkens the back (value), the sun side cools it (hue), and the
glow adds light to its top, `_DayNightTint` through exp(−σ × `_CrestGlowThickness`). It needs live trains and the
calm gate open, lands after the sun side and under the palette grade, and is light, not foam.

| Property | Default | Effect |
|---|---|---|
| `_CrestGlowStrength` | `0` (**OFF**) | Master, 0–2; 0 is an exact passthrough. A mood float: the fog anchor reads 0, so fog takes it away. |
| `_CrestGlowTop` | `0.55` | Onset on the envelope-relative crest height; above it is the thin top. |
| `_CrestGlowThickness` | `1.5` | Metres of water the light crosses. |
| `_CrestGlowBands` | `3` | Posterize bands; 0 = smooth. |

The add ceiling is 0.15, the swell read's idiom.

**Twins and guards.** `WaterType` and `WaterAbsorption.Sigma(turbidity, ratio, typeSigma)` against the shader's
`WaterType*` functions and `AbsorptionSigma`; `CrestGlow` against the glow block. By name: `WaterTypeTests`
(among them `WaterType_Default_IsTodaysSigma_BitForBit`, `WaterType_NoType_DrawsExactlyAsToday` and
`TheShader_CarriesTheWaterTypeTwin`), `CrestGlowTests`, `WaterSiltEnvironmentTests`,
`WaterAbsorptionTests.Sigma_WithAType_AddsItsOwnSigma_PerChannel_NeverSubtracts` and the content validator's
`WaterTypesAndPlumes_HaveStableIdsAndValidValues`. **Change one, change both in the same PR.**


### 17.8 Activation — the cove's committed bake, and why it is baked from ELEVATION

§17.7 shipped the capability dormant. This is what turned it on for the current playable region.

**The bake source had to change, because the cove has nothing painted.** §17.7's bake tool reads the
ground TILEMAP — the honest source where a bottom has been painted. The committed `Greybox.unity` has
**no tilemap at all** (it carries markers, a GameRoot and a Wharf; the whole `--LOGIC--` tree is
builder output, created on a builder run and never committed). A tilemap bake there is a fully
transparent texture and absorption stays invisible. So the tool gained a second source: **terrain
ELEVATION through `SeabedPalette`**, which needs no painting because every region already authors its
depth.

> ⚠️ **`SeabedPalette` is deliberately NOT `World.TerrainHeightPalette`.** That one is the editor's
> hypsometric DESIGNER OVERLAY and its underwater stops are navy and blue, because it is showing you
> how deep something is. Feed it to `_SeabedTex` and you paint the water's own colour onto the bottom:
> the blue doubles up and absorption — whose whole job is taking the red out of a warm bottom — has
> nothing left to take. A seabed is sand, silt and rock; the blue is the water's job, and the water
> already does it. Pinned by a test that asserts the bottom is never bluer than it is red.

**The bake is reproducible, not hand-made.** `Hidden Harbours ▸ Dev ▸ Bake Cove Seabed` (and
`CoveSeabedBakeEntry.Run` for `-executeMethod`) builds the cove's terrain **from the builder's own
constants** in a throwaway object — no scene opened, so it works from a clean checkout and there is
nothing that could dirty a committed scene. A committed texture nobody can regenerate is a texture
nobody can correct.

Committed: `Data/Terrain/CoveSeabed_SeabedTex.png`, 512² over the 80 × 50 m cove =
0.16 × 0.10 m per texel (≈ 5 × 3 screen px at PPU 32), **1.0 MB RGBA32**, LFS-tracked like every PNG.

### 17.9 `_SeabedTex` is per-REGION, and the trap that makes that load-bearing

**`Water.mat` is shared by every region**, and a bake belongs to ONE region's world rect — assigning it
on the material would stretch the cove's bottom across St Peters' coast. So the texture rides the same
per-surface `MaterialPropertyBlock` push the world rect already uses: `WaterSurface.ConfigureSeabedTexture`,
wired by each region's builder.

> ⚠️ **And a region with no bake must PUBLISH a transparent 1×1, not leave the slot unbound.**
> `_USE_SEABEDTEX` is a MATERIAL keyword, so turning it on for the region that has a bake turns the
> shader block on for **every** region sharing the material. A surface that pushed nothing would then
> sample the material's default `"black"` texture — which is **opaque** black, alpha 1 — and composite
> a black bottom across its whole shallows. `WaterSurface` therefore pushes an explicit clear 1×1 on
> enable, unconditionally, so "no bake" means coverage 0 and composites nothing. Same lesson, same
> shape, as the interior guard's black 1×1 and the reflection target's clear one. Pinned by a test.

### 17.10 Played-region shallows: S1 activation (2026-09-28)

S1 explicitly serializes the seabed toggle/keyword, the existing six absorption bands and
the existing (1, 0.18, 0.08) extinction ratio on all eight water presets. Their turbidity
values are unchanged. Runtime mood blending already pushes turbidity through the surface
property block; the separate editor "Apply water preset" action copies the entire material,
including keywords. A preset that omitted the toggle could therefore disable the bottom.

The texture remains per-surface. Neither the preset nor the shared Water.mat receives a
region's bake. ShallowsActivationTests checks preset copying, region isolation and the real
displaced-chunk copy path. It also contains committed-region acceptance cases for St Peters
and Nine Mile Creek, using the WaterSurface script identity rather than scene line numbers.

Both regions now bind a 1520 x 1520 seabed colour bake made with the explicit-terrain
SeabedBakeTool overload. Each source is the active terrain component in its committed
scene: TidalTerrain in St Peters, MainlandTidalTerrain in Nine Mile Creek. Their world
rectangles are unchanged (St Peters: minimum -380,-260, size 760,520; NMC: -380,-280,
size 760,560). The two scene changes are only WaterSurface._seabedTexture references:
StPeters.unity line 178290 and NineMileCreek.unity line 420982 on base 45a09dd6.
St Peters keeps GUID 4f2c5d2a7b42a5e4bbd474103eb31267; NMC uses
6c34e797a389d8947b0468d83edd9f95. Both imports are sRGB RGBA32, uncompressed,
point-filtered and clamped, without mips or NPOT scaling. All 14 ShallowsActivationTests
cases passed in Unity 6000.5.0f1. Scene export was retired by #900; no exporter output
is part of this change.

The colour bake's 1520 samples span at most 0.5 m on the long axis and cost 8.8135 MiB per
RGBA32 texture without mips. This does not fix register row 31's height-resolution clamp.
Do not change depth, height textures, clip, walkability or the retired scalar-alpha path.
The owner accepted ground/seabed continuity and six bands on 2026-09-28. There is no S1b or S2.

**Dated 2026-10-18 (W4-4):** ruling 7 of 2026-10-10, "Shallows: 2B. 2A stays unbuilt as the mobile-port
fallback.", supersedes "There is no S1b or S2". The sea draws the ground's own textures as its floor in clear
shallows (2B, §17.13); 2A, the splat's colours baked into `_SeabedTex`, stays unbuilt.

### 17.11 C1 candidate: wave-linked, daylight-gated caustics (2026-09-28)

C1 activates the existing §17.6 approximation without changing the shader. Water.mat and all eight
water presets explicitly carry curvature blend **0.5**, step **0.5 m** and gain **12**. Blend 0.5
retains half the independent texture signal when the wave field is fully live; it is a candidate
for the owner's plates, not a visually validated setting. Step and gain retain their shader defaults.
Water.mat's day gate changes from 0 to **1**, matching every preset: a running day/night cycle fades
caustics with positive sun elevation. An unset cycle retains the existing full-day fallback.

The three curvature properties join the weather float-copy list so preset values reach the renderer's
property block. All anchors currently agree, but later data edits remain effective. `_CausticShallowBias`
stays at its effective zero and outside that list; C1 does not retune depth gates. Amount, scale, depth,
texture strength, absorption, seabed bindings and gameplay waterline are unchanged.

`CausticMath` is a plain C# arithmetic twin, not a second runtime wave or lighting driver.
`CausticMathTests` contains 26 cases with explicit expected numbers: nine serialized-material checks,
twelve day-gate examples, three flat/tilted-surface examples, one finite-difference numeric check and
one blend/fallback check. `CausticMoodCopyTests` adds one Unity case for material copying and distinct
weather-anchor values reaching the property block. The nine material cases were red on main's data
before activation; all 26 plain cases passed offline using NUnit. All 27 new cases subsequently passed
in Unity 6000.5.0f1 during the owner-granted C1 slot. Water/weather regressions and the shader compile
guard passed; the separately run, known golden-hour sun-side plate test reproduced main's failure.

The slot produced 56 paired gameplay-scale images in both played regions: blend 0 versus 0.5 at sun-up,
noon, sunset and night, calm and blowing, plus caustic-amount-zero controls and night day-gate 0/1 arms.
All 16 frame groups restored pixel-for-pixel. Calm's zero-energy fallback preserved the independent
pattern; blowing daylight showed curvature changes, and the night gate removed the caustic add.
The owner still decides the look. Captures and timing records remain in Evidence~/, outside commits.

GPU timing on an RTX 4060 / Direct3D11 at 1920 x 1080 used the shared `HH IsoFacet Hulls` marker (six
GPU blocks per sampled frame), with 60 measured frames per arm per region after warmup. Its median
off/on values were 3.567/3.736 ms in St Peters and 12.219/10.820 ms in Nine Mile Creek. The latter's
7.643-19.102 ms spread makes its negative delta inconclusive, not a speedup. This is an incremental
shared-pass comparison, not an isolated shader timer or a 60 fps certification. The first Direct3D12
capture attempt crashed in GPU readback; the accepted captures use Direct3D11. No shader, scene, bake,
depth, clip, walkability or simulation change belongs to C1.

### 17.12 C2a: caustic clarity attenuation (ships at 1, 2026-10-08)

The light nets previously added on top of an already absorbed seabed. C2a gives that add the same
optical law: `sigma = AbsorptionSigma()` and `T = AbsorptionTransmission(sigma, depth)` =
`exp(-sigma * 2d)`, followed by `AbsorptionBand(T, _AbsorptionBands)`. The new factor is
`Tc = lerp(1, bandedT, saturate(_CausticClarity))`; the final caustic add multiplies by `Tc`
after its existing depth and day gates. The pure `CausticMath.ClarityTransmission` twin calls
`WaterAbsorption.IsActive`, `Transmission` and `BandTransmission`, with no second optical law.

Three choices keep the effect consistent with light travelling through water:

- Use **`depth`, the real water column**, not bias-shifted `causticDepth`. The shallow bias places
  the light pattern; it must not shorten the optical path. The seabed uses cosmetic `depthC`
  at its organic shore fringe; C2a deliberately uses the real column while sharing its 2d law.
- Use **per-channel RGB transmission**, so red fades first and the nets shift toward cyan with
  depth, like the seabed. No separate grey approximation or extinction ratio is introduced.
- Apply **the same `_AbsorptionBands` before the clarity blend**. Six bands retain the seabed's
  pixel-art steps; values below 1 keep smooth transmission. Partial clarity blends toward those steps.

Clarity 0 is an exact factor of (1,1,1), and the summed sigma at or below `ABSORPTION_EPS`
also returns exactly (1,1,1), at any clarity. Water.mat and all eight presets explicitly serialize
`_CausticClarity: 1`, so the editor's wholesale `CopyPropertiesFromMaterial` restores one even
onto a material seeded with 0. Clarity stays outside `WaterSurface.MoodFloatNames`: it is owner
look policy; the existing mood-eased `_Turbidity` still changes the shared extinction.

Worked example: StirredBrown turbidity 3 and ratio (1, 0.18, 0.08), at 0.5 m, give smooth
T = (0.04978707, 0.58274825, 0.78662786). Six bands give (0, 0.5, 5/6); clarity 0.5 gives
(0.5, 0.75, 11/12). At the waterline smooth and six-band T are (1,1,1).

Source cost is one `exp` per channel per active shallow pixel, inside the existing `causticGate`
branch and guarded by positive clarity and active sigma. There is no new texture sample, keyword,
or property-block write. No extra optical work runs outside that branch; at zero clarity the new
exponential is skipped. At shipped clarity 1, the branch computes clamped sigma, its active-sigma
check, the down-and-back depth product and RGB exponential, band saturation/multiply/add/floor/divide,
clarity saturation/lerp and the final RGB multiply inside the caustic gate. Transmission and banding are skipped for
inactive sigma. Measured GPU cost remains **NOT VERIFIED**; Phase C supplied the owner-reviewed plates.

The 28 new EditMode cases cover independent worked numbers, depth/turbidity monotonicity, bit-exact
passthrough of the arithmetic factor, strength/depth clamps, all nine serialized ones, all nine preset
copies from a seeded 0, shader wiring, and the mood-policy exclusion. Phase A+B used source/text
checks without Unity; CI compiles and runs the tests. Phase C captured clarity 0/0.5/1 plus
caustics-off controls in both played regions at noon and golden hour.

**Phase D (owner, 2026-10-08).** The owner chose clarity **1** and accepted the measured default-off
GPU residual: 91 changed RGB channel values in 28 of 96 fixed-clock pairs, maximum absolute
difference 0.00048828125, isolated to the new final factor. The zero path is unchanged; the strict
local diagnostic stays failing and uncommitted, with no relaxed test bar. GPU price is **NOT VERIFIED**.
Water, DeepBlue, FoggySmother, GlassyCalm, NorthAtlantic, StirredBrown, StormGrey, Tropical and
WarmShelter each serialize 1. The bare shader default also moves to 1 so fixtures and new materials
start from the shipped sea. `WaterPresetMenu.ApplyVariant` copies the complete variant material, and
`DisplacedWaterSurface` clones/copies the live material; both therefore carry 1. The eight older
native `.preset` twins omit `_CausticClarity` altogether, so they contain no competing zero pin;
they are not regenerated here. `WaterSurface` blends only its named mood properties and does not
override clarity. The C# twin takes clarity explicitly and has no default to move. Part A changes
data and matching guards without Unity. Part B needs a later owner-granted slot for isolated GPU
timing, the Phase C clarity-1 anchors through shipped materials without an override, and the GPU
classes whose measured premises predate clarity 1.

### 17.13 The floor in the shallows (W4-4, 2026-10-18)

Ruling 7 (2026-10-10): "Shallows: 2B. 2A stays unbuilt as the mobile-port fallback." In clear, calm, shallow
water the sea's bed is the ground's own textures, the splat paint, kit tiles, macro drift and wet band the terrain
draws, seen through the column by §17.7's law: darker and bluer with depth, stepped by the six bands, lit by the
caustics, graded, and gone in a murky or stormy sea. The shore plants wholly under the water lie on that floor and
take the same law (W4-4c); the rocks keep the waterline their sprites carry. Above the water nothing changes. ADR
0027 #7's amendment and ADR 0028's note (both 2026-10-18) carry the decision; this section is the live spec. The
three switches default OFF in code and ship ON in `GameConfig.asset`, since the project lead accepted the W4-4 plates
on 2026-10-20.

#### One ground, two readers (W4-4a)

The ground's albedo lives in one include, `Art/Shaders/Include/TerrainSplatAlbedo.hlsl` (`TSA_` prefix): the hem,
the weights of the six splat maps, the kit sum over its 21 materials, the macro drift and the wet band. The
terrain calls its five functions with its old statements in its old order, so its pixels are unchanged; the sea
includes the same file and calls the same five. `TerrainSplatSurface.WriteGroundFloor` binds the ground's look to
its region's sea from the values it binds the ground with, so the two cannot disagree; a ground whose kit is not
loaded writes `_DetailLoaded` 0, which keeps the floor off. No scene changes.

The terrain also stops shading ground the displaced sea covers opaquely: its frag opens with a gated `discard`
where the sea's coverage target (`_HHWaterScreenTex`) holds alpha 1. The margin is the overlay's own blend weight,
zero metres, so the fringe, the swash and still water keep their ground. ADR 0028's note has the detail; the
switch is `GameConfig.TerrainUnderwaterClip`.

#### The floor (W4-4b)

In the sea's frag the floor replaces `bed` after the bands and before the lerp, and nowhere else:

```hlsl
half4 bed = SAMPLE_TEXTURE2D(_SeabedTex, sampler_SeabedTex, bedUV);   // the bake: coverage, and the fallback
float3 bedT = AbsorptionTransmission(absSigma, max(depthC, 0.0));      // §17.7: per channel, path 2d
bedT = AbsorptionBand(bedT, _AbsorptionBands);
#if defined(HH_SHALLOWS_FLOOR)
[branch]
if (_ShallowsFloor > 0.5 && _DetailLoaded > 0.5 && bedIn > 0.0 && max(bedT.r, max(bedT.g, bedT.b)) > 0.0)
    bed = ShallowsFloorBed(bed, worldXY, waveSlope, max(depthC, 0.0), elevation + depth, floorDx, floorDy);
#endif
col.rgb = lerp(col.rgb, bed.rgb, saturate(bedT) * saturate(bed.a) * bedIn);
```

So the floor is absorbed per channel by the mood's own depths, then the caustics (C2a's clarity included) light it
at the pixel's own `depth`, then the palette grade takes it with everything else.

- **What the helper reads.** The height at the bent point (`SeabedElevationLod`: LOD 0, unmipped, the texel the
  terrain reads) and the ground's hem from it; at hem 0, below the ground's paint floor, the bake's bed returns
  untouched. Otherwise the six splats, the kit (two slices for each material over 0.4% weight), the macro drift,
  and the wet band at the water's own level there (`elevation + depth`: the tide, or still water above it).
- **The share.** The ground over the bake, the over operator in straight alpha: `a = hem + bed.a × (1 − hem)`,
  colour `lerp(bed, ground, hem / a)`.
- **Unlit, as the bake is.** The floor is the kit's albedo; the terrain's relight maps are not applied. The sea's
  own light, the caustics and the grade with the day, lights it as it lit the bake.
- **The gate's skip is exact.** Off, unbound, off the rect, or where every channel's banded transmission is 0, the
  call cannot change a pixel: either the bed stays the bake or the lerp weighs it 0.
- **The wave sample is the frag's own.** The bend reads the slope the swell already sampled, moved above the bed
  column unchanged: its inputs are written once and its outputs by the sample alone.

#### The bend, on the ground's grid

`wp = worldXY + round(slope × depth × k × ppm) / ppm`. `slope` is the shared wave field's gradient (the surface the
swell draws and the hulls ride), `depth` the fringe depth the bands use, `k` = `GameConfig.ShallowsFloorRefraction`
= 0.25 (about 1 − 1/1.33, light entering sea water from straight above; 0 holds the floor still) and `ppm` =
`_PixelsPerMetre` = 32.

- **The grid is the ground's own.** The floor is pixelized as the terrain is: the kit point-sampled at
  world-anchored coordinates, 32 texels a metre, and the splats read as the terrain reads them. Since the art-grid
  fix of 2026-11-26 (§ "The sea on the art grid" below) the sea's own `Pixelize` cell is 32 px/m too, so the two
  grids are one: at the waterline the floor and the dry ground beside it are the same pixels.
- **It never crawls or swims.** The offset is a whole number of ground pixels, so the floor steps by whole texels as
  the swell passes and the tide turns, and a point read never lands between two. Its grid and its offset are both
  functions of world position and time, so a camera pan moves the view over the floor and never the floor.
- **Under the displaced sea** the fragments carry the undisplaced ground position (`OUT.worldXY`) while the lift
  moves them on screen, so there the floor rides the lift by a few pixels: part of the wobble, for the plates to
  judge.

#### How deep the floor shows, per mood

A channel's banded transmission rounds to 0 under half the lowest step, 1/12 at six bands, so the floor loses that
channel at d = ln 12 / (2σr), with the shipped ratio r = (1, 0.18, 0.08). No mood's value changes.

| Mood (material) | σ (1/m) | Red gone at | Green gone at | Blue gone at |
|---|---|---|---|---|
| `Water` (the base anchor unless a region assigns one) and `Water_GlassyCalm` | 0.25 | 4.97 m | 27.61 m | 62.12 m |
| `Water_Tropical` | 0.12 | 10.35 m | 57.52 m | 129.42 m |
| `Water_DeepBlue` | 0.3 | 4.14 m | 23.01 m | 51.77 m |
| `Water_WarmShelter` | 0.5 | 2.48 m | 13.81 m | 31.06 m |
| `Water_NorthAtlantic` | 0.6 | 2.07 m | 11.50 m | 25.88 m |
| `Water_FoggySmother` | 1.2 | 1.04 m | 5.75 m | 12.94 m |
| `Water_StormGrey` | 1.6 | 0.78 m | 4.31 m | 9.71 m |
| `Water_StirredBrown` | 3 | 0.41 m | 2.30 m | 5.18 m |

In clear calm water the floor keeps its warm colours down to about 5 m and its greens to about 28 m; in a brown
sea its red goes at 0.4 m and the whole floor by 5.2 m; in a storm by 9.7 m. The played height maps bottom at −4 m
(St Peters) and −6 m (Nine Mile Creek), so in the clear moods the floor shows wherever the ground lies. More or less
floor is a mood's `_Turbidity` (every depth above scales as 1/σ) or the ratio (the colour order); neither moves here.

#### The plants under the water (W4-4c)

A shore plant wholly under the live water is laid into the sea's bed over the floor, before the lerp, so the
column's transmission and bands, the caustics and the grade take it with the floor beside it: it darkens, shifts
colour, steps, catches the light and grades exactly as the floor does, by the one law applied once.

```hlsl
#if defined(HH_SHALLOWS_FLOOR)
// ... the floor's gate and call (above) ...
[branch]
if (_HHUnderWaterLive > 0.5 && bedIn > 0.0 && max(bedT.r, max(bedT.g, bedT.b)) > 0.0)
    bed = ShallowsPropsBed(bed, worldXY, waveSlope, max(depthC, 0.0));
#endif
col.rgb = lerp(col.rgb, bed.rgb, saturate(bedT) * saturate(bed.a) * bedIn);
```

- **Who is under.** The plant's own submerged test, the one that already sorts it under the sea
  (`ShorePlantTideMath.IsSubmerged`: over its ground by at least its drawn standing height), sets rendering-layer
  bit 27 (`UnderWaterRegistry.RenderingLayer`, beside the silhouette's 28, the reflection's 29 and the displaced
  sea's 30) while `GameConfig.ShallowsSubmergedProps` is on, in play only. It reads the level the sea draws by
  (`WaterLevelAt`, which the sea eases to with a 0.5 s response: millimetres at tidal rates). The bit is written
  only when it changes and `UnderWaterRegistry` follows it; a disabled plant leaves the set and gives the bit back.
  No scene stores it and no `ShorePlantDef` or `ShoreRockDef` field is new: membership is derived, not authored.
- **The pass.** `IsoFacetHullFeature` draws one more filtered renderer list, every renderer with the bit and an
  `HHUnderWater` pass, sorted `CommonTransparent` as the main pass sorts them, into one ARGB32 sRGB target at camera
  resolution, cleared first, published as `_HHUnderWaterTex`. The lit sprite's `HHUnderWater` pass draws the sprite
  where it stands with the main pass's tint, albedo and clip, premultiplied and unlit, because the light under the
  water is the sea's. Its `UnityPerMaterial` rows come from the main pass's macros, so the shader keeps one layout.
  Every placed plant draws with `LitShorePlant.mat`, whose shader is the lit sprite.
- **The read.** `ShallowsPropsBed` bends the point by `ShallowsBend`, the floor's own helper (whole ground pixels),
  finds the screen pixel that point was drawn at, reads that texel and lays it over the bed (premultiplied over
  straight alpha). The floor and the plant wobble together on the ground's grid, and under the displaced sea both
  ride the lift by the same few pixels. The helper holds no absorption, caustic or grade.
- **The flag is this camera's.** `_HHUnderWaterLive` is lowered for every camera before its passes are added and
  on Dispose, and raised only by that camera's props pass once it has drawn; the water pass declares the read, so
  the render graph orders the props first. Before the pass, or with nothing under, the sea reads a clear 1×1 and a
  flag of 0.
- **What the player sees.** Wholly under at low, mean and high water: 0, 9 and 27 plants at St Peters, 80, 495 and
  1087 at Nine Mile Creek. Today the sea covers them all. With the switch on they show through clear water with the
  floor and fade with it in murky or stormy moods, each in the tide column it wears now. A plant whose tip stands
  above the water (St Peters 0, 9 and 3; Nine Mile Creek 197, 516 and 54) draws above the sea as today, the part of
  it below the surface included; only a wholly submerged plant goes through the column. Still water is not a
  plant's level (`ShorePlantTideView` reads the tide), so a pond plant's state follows the tide, as before.
- **For the plates.** The plant bake already tints a submerged column cooler and darker (the rig's ramp) and the
  column darkens it again: whether both stay is the art director's call. A plant is absorbed at the depth of the
  ground under each of its pixels, not at its own height. The plants ship with the floor: alone they would bend
  against the unbent bake.
- **The plant field's weed (2026-11-17, the kelp beds).** The procedural plant field (`PlantField`, the Plant
  shader) joins the same list, chunk by chunk: a chunk whose species has a tide ladder and which sorts under the
  sea plane (its submerged order, or the lying order, which also sits under the Sea) takes bit 27 and registers,
  while both `PlantFieldDefinition.UnderWater` and `GameConfig.ShallowsSubmergedProps` are on
  (`PlantField.JoinsUnderWater`). The Plant shader's own `HHUnderWater` pass draws the chunk's albedo and clump
  tone, premultiplied and unlit, so the depth darkening, caustics and grade stay the column's alone. Two things are
  the weed's own, both data: a per-species hue (`PlantSpeciesDef.UnderWaterTint` and `UnderWaterTintAmount`, which
  take a sheet baked in a cold wet ramp back toward its colour in air at each pixel's own brightness, so the column
  does not blue it twice; sugar kelp 0.8, every other species 0), and a soft surge sway along the wind
  (`PlantFieldDefinition.UnderWaterSwayM`, `UnderWaterSwayPeriodS`, `UnderWaterSwayWavelengthM`; 0.12 m, 7 s, 9 m)
  in place of the wind bend and walker push. Membership is rebuilt with the chunk on the field's slow tick, so
  nothing is per frame.
- **The kelp reads as a bed (2026-11-17, tuning).** Two more dials, both data. `PlantSpeciesDef.UnderWaterShade`
  darkens a species' fronds after the hue (1 as bright as the sheet; sugar kelp 0.8, tint 0.38/0.33/0.13 at amount
  1, every other species 1). `GameConfig.UnderWaterWeedClarity` (0.85, capped at 0.9, code default 0) is the column
  law's ONE named exception, `UnderWaterPropTransmission` with the C# twin `WaterAbsorption.WeedTransmission`:
  where a prop covers the bed, the column's own banded transmission is raised to the power `1 - clarity`, so the
  fronds, which stand up toward the light, are read through less water than the floor they grow from. Same
  per-channel order (red still goes first, so a bed at 3-6 m reads green-blue, an olive-brown one at mid tide),
  same bands, no second exponential and no second depth. `ShallowsFloorShaderTests.TheWeedsClarity_IsTheOneNamedExceptionToTheColumnLaw`
  pins the helper's body and that it is the only one. Measured at St Peters: after the composite the bed's
  contrast is cut to about a quarter by the layers drawn over it (envelope bands, swell read, sky, palette grade),
  which is why the weed needs the extra transmission rather than only a darker frond; a darker frond alone reads
  less at high water, dark on a dark sea.

#### Why the sea draws them: the three routes

| | (i) above the sea, a column material | (ii) the sea lays them in (built) | (iii) baked into the floor |
|---|---|---|---|
| What the player sees | the plant over the swash, foam and surface light: on the water, not in it | the plant in the water, under every surface layer, with the floor | the plant in the water, held at one tide |
| GPU | the column in each plant pixel | one projection and one texel read per shown sea pixel; the plants' pixels drawn once more | nothing new at draw time |
| Draw calls, batching | two passes a plant for per-channel light, in a new band | one more draw per wholly submerged plant on screen, batched as the main pass batches it (each plant's light block already keeps it out of the SRP batcher) | none for a baked plant |
| Pixel grid | the plant's own | the plant's own, read through the floor's whole-pixel bend | the bake's texels |
| Tide swap | kept | kept | lost: a bake holds one column |
| Determinism | look-only | look-only | look-only |
| `SortingBands` | a new rung over `Sea` (an ADR 0032 amendment), and the submerged order moves | none | none |
| Tests it moves | `SortingBandsTests`, `ShorePlantTideTableTests`' submerged order | four W4-4b premises (below) | the bake's tests, and a builder change (1377 plants at Nine Mile Creek; St Peters cannot be rebuilt) |
| The law | a second material runs it | the floor's, applied once | the bake's, fixed |

(ii) is built in the form that needs no new sorting layer. The seat's form, a URP 2D sorting-layer texture, is a
TagManager and ADR-sized change on a one-layer project; a rendering-layer bit with a pass tag picks the same
renderers inside the feature that already draws the sea's coverage, reflections and foam.

#### The rocks keep their one waterline

Every placed rock (33 at St Peters, 18 at Nine Mile Creek, under `Shoreline/ShoreRocks`) draws with URP's
Sprite-Lit-Default above the sea (orders 619 to 1629 against the sea's −5), so the sea never covers one. An awash
rock's sprite is clipped at the sea plane its bake assumed
(`RockRigBakeTests.AnAwashRockIsCLIPPED_NotFlooded_SoNoWaterIsEverBaked`): that clip is its waterline, and the sea
shows below it. W4-4c draws no rock under the water, so nothing draws a second line to disagree with it.

Its below-water pixels should go through the column too: one law for everything under the water. A rock would know
which of its pixels are under by each pixel's height above its foot (its row ÷ 32 px/m, capped at the rock's
height) against the sea's own level over the DRAWN ground at its foot: the painted height map the sea reads, never
the simulation's ground, which under St Peters' rocks lies a median 1.10 m below the drawn one and up to 4.58 m off
(at Nine Mile Creek the two are one map). It would wear its wet row, unclipped, and the live level would cut it:
above the line in the main pass, below it through the props target. That is a material change for every rock in
both played scenes and a drawn-ground source per rock, so it is raised before it is built;
`AnAwashRock_DrawsNoSecondWaterline` guards today's state and moves with that change.

#### Switches (off is today's pixels)

| Switch | Lives in | Default | Off |
|---|---|---|---|
| `TerrainUnderwaterClip` | `GameConfig` (code and asset) | false in code; true in the asset | the terrain's gate is never taken |
| `ShallowsFloor` | `GameConfig` (code and asset), pushed by `WaterSurface` | false in code; true in the asset | the sea's gate skips the call; the bed is the bake |
| `ShallowsFloorRefraction` | `GameConfig` (code and asset) | 0.25 | read only while the floor is on; 0 holds it still |
| `ShallowsSubmergedProps` | `GameConfig` (code and asset), read in play | false in code; true in the asset | no plant takes the bit; the feature draws no props pass and binds a clear 1×1; the sea's flag stays 0 |
| `HH_SHALLOWS_FLOOR` | the water shader | defined unless `SHADER_API_MOBILE` | a mobile build compiles today's bed, without the props read |

A stale asset that deserializes a switch as 0 reads off. `WaterSurface` pushes the floor's switch and bend beside
the salience knobs, in the edit-mode preview and in play; with no config wired it reads the defaults, off.

#### Cost (rule 7; counted from the source, timed on the slot)

- **Off:** two screen derivatives a sea pixel (they feed only the floor) and, inside the absorption block, one
  uniform branch.
- **On, where the floor shows:** one height read, six splat reads and two kit reads for each material over 0.4%
  weight (9 to 13 reads at one to three materials) and the terrain's own albedo arithmetic. The gate keeps it to
  in-rect pixels where some channel passes light; below the ground's paint floor it is the height read alone.
- **Against it,** the clip skips the ground's shading wherever the sea covers it opaquely. The terrain already
  discards below its paint floor after one height read (`TSA_Hem`), so the full shading the clip saves (six splat
  reads, the kit's reads and the relight) is the painted ground under the opaque sea: by the height maps at least
  9.0% of St Peters' rect at mean water and 12.2% at high, 12.4% and 18.5% of Nine Mile Creek's, and almost none at
  low water (0.0% and 0.2%). The 2B estimate's 81% and 34% are the always-wet share of each rect, mostly below the
  paint floor, where the clip saves the one height read. So the floor's reads mostly move from the terrain to the
  sea, and add where both still draw: the fringe, the swash and still water. Both sides are timed on the slot.
- **Samplers:** two inline states (linear clamp for the splats, point repeat for the kit) take the water shader
  from 10 to 12 of D3D11's 16. **Memory:** nothing new; the ground's textures are bound, not copied. **CPU:** no
  per-frame allocation; two floats more in each block write.
- **The plants (W4-4c).** Off: nothing, no pass, no target, the sea's gate never taken. On: one more draw per wholly
  submerged plant on screen, its own pixels drawn once more, and in the sea one projection and one texel read per
  shown pixel. **Memory:** the props target, 4 bytes a pixel at camera resolution (8.3 MB at 1920×1080, 33 MB at
  3840×2160), held only while the switch is on and a plant is under, released otherwise. **CPU:** no per-frame
  allocation; a plant writes its bit and the set only when its state changes. A build without `HH_SHALLOWS_FLOOR`
  compiles the read out with the floor, so the switch stays off there.
- **The 2A line** (proposed with W4-4, for acceptance with its plates): a port turns to 2A (the splat's colours
  baked into `_SeabedTex`, no new read) if the floor's own price, floor on minus floor off with the clip on in both,
  times above 0.5 ms a frame at the 14 m dory framing over St Peters' low-water intertidal on that port's typical
  device. No 2A now: the line is a port's, ruling 7 keeps 2B on PC, and a mobile build already compiles without
  `HH_SHALLOWS_FLOOR`. As measured on this PC (2026-10-18, noon, mean and high water, the clip off in both arms),
  the floor costs +0.76 to +1.37 ms a frame at 1920×1080 and +3.9 to +5.0 ms at 3840×2160 over both played regions,
  so any slower port is over the line and 2A is its path. A build without `HH_SHALLOWS_FLOOR` already draws today's
  bed, so 2A is a bake into a texture the sea already reads; nothing here makes it harder.

#### Determinism and tests

Look-only (rule 5): static textures, the recomputed tide and still water. Nothing the simulation, the CPU
classifier or a placement reads changes; the floor writes only `col.rgb`. `ShallowsFloorShaderTests` (text guards
on the two shaders and the include) and `ShallowsFloorTests` (data, binding and the switches) pin it:
`WaterAndTerrain_ShareOneSplatInclude`, `TheTerrain_DrawsTheSharedAlbedo_AndKeepsNoCopyOfItsOwn`,
`TheIncludesTables_AreTheTerrainsTables_EntryForEntry`, `TheTerrainClips_OnlyUnderTheSeasOwnWaterLevel`,
`TheFloor_GoesThroughThePaletteGrade`, `TheFloor_IsAbsorbedPerChannel`, `TheCaustics_LightTheSplatFloor`,
`TheFloor_BendsByWholeGroundPixels`, `SameFrame_IsOneMapPlacement`,
`EachPlayedRegion_SeaAndGround_ShareOneHeightFrame`, `TheClipFlag_IsRaisedOnlyByThisCamerasOwnWaterPass`,
`TheGroundFloor_BindsEveryUniformTheIncludeReads` and `SwitchOff_IsTodaysPixels_BitForBit` (clip, floor, props).
HLSL does not compile headless: `WaterShaderCompileGuardTests` and `LitSpriteShaderCompileGuardTests` in the editor
and the slot's plates prove what text cannot.

W4-4c adds `TheFloorAndThePropsShareOneColumnLaw`, the props case, and `ShallowsPropsTests`'
`ASubmergedPlant_IsSeenThroughTheWater` and `AnAwashRock_DrawsNoSecondWaterline`. It moves four W4-4b premises,
each named in its test: `TheFloor_GoesThroughThePaletteGrade` (what comes before the composite, 5dab2083's frag
:5162-:5165: the floor's call, `#endif`, the lerp), `TheFloor_IsAbsorbedPerChannel` and the floor case (the column's
sequence, :5149-:5165), and `TheFloor_BendsByWholeGroundPixels` (the bend, inline at :2256-:2257, now `ShallowsBend`'s
body, unchanged). The plants' bit and set are render state, read only by the plant view, its math and the feature
(the rock guard's scan), so the simulation reads nothing new.

## 18. Current drift lines — the tide's SET reads on the surface (Arc C water visuals)

Faint foam **streaks aligned with the tidal current** so the player can **read which way the sea is setting**
(P1 *The Sea Has Moods*) — the same way real drift lines, foam windrows, and slicks betray a tide rip. It ships
**OFF** (`_DriftLineStrength = 0`), so the shipped `Water.mat` look is byte-identical until the owner dials it in
(rule 6, like `_ReflectionStrength`). It lives entirely in `HiddenHarboursWater.shader` and touches **only
`col.rgb`** — never `depth` / `clip()` / `_WaterLevel` / the height read / the sim (P1 integrity, CLAUDE.md rule 5).

### 18.1 It reads the CURRENT for free (NO new C# uniform)

The lines are built from the **same `_FlowDir` / `_Flow`** the surface scroll already uses. Those are pushed by
`WaterSurface.cs` from **`EnvironmentSample.CurrentVector`** — the tide's **smoothed set** (direction + speed) via
the `CurrentModel`. So the streaks orient with, and drift downstream along, the live current with **no new uniform
push**. This is the same "reuse an already-published uniform" trick the sky reflection (§11.1) uses with the
sea-state — the cheapest correct wiring.

Note the **correction baked into the design**: the aniso streak basis is keyed to **`_FlowDir` (the current)**, not
`_WindDir` (the wind) — the wind drives *roughness / whitecaps* (§5.8), the current drives *where the water is
going*, which is what a drift line shows.

### 18.2 The streak build (`col.rgb` only)

A small HLSL helper `DriftLines(worldXY, dt, t)` added in the **same pre-grade dressing zone the foam + whitecaps
occupy** (after the whitecap block, **before** the palette guard-rail §13), so the guard-rail bounds it like all the
other dressing:

- **Flow-aligned anisotropic basis** — the wind-streak idiom (§5.8), keyed to the current:
  `flowdir = normalize(_FlowDir.xy)`, `flowperp = (-flowdir.y, flowdir.x)`.
- **Advance downstream over time** — `along = dot(pp, flowdir) / _DriftLineStretch − t·_Flow·_DriftLineSpeed`, so
  the streaks **travel with the current**. The along-axis is **stretched** by `_DriftLineStretch` so a round noise
  cell reads as a long thin lane running *with* the flow.
- **Thin ridged-noise lanes across the flow** — the shader's own `pow(saturate(1 − |g1−g2|·k), n)` ridge idiom
  (the same one the caustics/moon glitter use) over two `ValueNoise` samples of the stretched coord → bright thin
  veins = the streaks.
- **Wander** — a slow low-freq `ValueNoise` nudge on the along-coord so the lanes **bend and drift** instead of
  reading as a marching ruler grid.
- **Pixelized** coords throughout (pixel-art faithful, ADR 0010), and the noise is the shader's existing
  `ValueNoise` / `Hash21` + `_Time.y` — **deterministic, no new RNG** (rule 5).
- Tinted faintly toward `_FoamColor` (or the optional `_DriftLineColor`), added — *streaks, not a paint layer*.

### 18.3 The sea-state WINDOW — a BELL, not a fade

The lines **peak on calm-to-moderate water** and are **zero on dead glass** *and* **zero in a storm's chaos**:

- **Zero on dead glass** so the glassy mirror (§11) stays a mirror — a drift line on perfectly still water would
  read as noise, not information.
- **Zero in a storm** because whitecaps + chop (§5.11) already scream the sea-state; drift lines there would just
  add mud to the "foggy white soup" the whitecap rework fought.

So it is a **band over `_Chop`**, not a monotone fade: rises from `_DriftLineSeaStateLo`, holds through the middle,
falls back to 0 by `_DriftLineSeaStateHi` (`rise·fall` of two `smoothstep`s). It **also** eases **down as wind
roughness `_Roughness` rises** (the foam-dodge) so the streaks don't fight the whitecaps, and fades out at the very
**shore** via the read-only depth key `dt` so they live on **open, navigable water**, not the wet foam edge.

> Implementation note: the foam-dodge gates on **`_Roughness`** (a CBUFFER uniform, always in scope), **not** the
> block-local `foamCoverage` (which is computed *inside* the foam branch and is out of scope where the lines are
> added). Simpler and correct.

### 18.4 Tunables (rule 6; all default to today's look)

| Property | Default | Effect |
|---|---|---|
| `_DriftLineStrength` | `0` (**OFF**) | Master; 0 = `col.rgb` untouched (today). The owner's main dial. |
| `_DriftLineSpeed` | `0.5` | How fast the streaks drift downstream, as a multiple of `_Flow`. |
| `_DriftLineStretch` | `5` | Along-flow stretch — higher = longer, thinner lanes. |
| `_DriftLineScale` | `0.3` | Lane density (lanes per world unit). |
| `_DriftLineSeaStateLo` | `0.05` | `_Chop` where the lines start rising (below = glass, none). |
| `_DriftLineSeaStateHi` | `0.6` | `_Chop` where the lines are gone (above = storm, none). |
| `_DriftLineColor` | `(…, a=0)` | Optional streak colour; **`a = 0` reuses `_FoamColor`**. |

**How the owner steers it:** raise `_DriftLineStrength` on **calm-to-moderate** water and watch faint streaks trace
the current across the surface — they vanish on dead glass and vanish in a storm. `_DriftLineStretch` /
`_DriftLineScale` tune how ropy vs fine the lines read; `_DriftLineSpeed` how briskly they run with the set.

### 18.5 Composition + guard

`DriftLines` returns an additive `col.rgb` term placed **after** the whitecap block and **before** the palette
guard-rail grade (§13, `col.rgb`-only) and the post-grade compensated light content (§11.6) — the same slot the
foam + whitecaps occupy, so the guard-rail bounds it and it composes cleanly with everything downstream. No
`WaterSurface.cs` change is needed (it reuses `_FlowDir` / `_Flow`). The shipped `Water.mat` variant is
force-compiled by `WaterShaderCompileGuardTests`, so any HLSL slip fails CI **red** (not magenta-in-build).


### 18.6 The Arc C upgrade — the lines join the SHARED drift and the SHARED field

§18 shipped drift lines that read the current on their own and knew nothing about the wave field
underneath them. Three knobs join it, each defaulting to the shipped behaviour **bit-for-bit**. Nothing
here duplicates the streak build, the bell, the wander or the tint — **this is an upgrade of §18, not a
second drift-line layer.** A parallel copy is exactly the mistake #323 spent a PR undoing.

#### (1) The basis follows the SHARED foam drift (`_DriftLineFoamDrift`)

§18.1 keyed the streak basis to `_FlowDir` and recorded that as a deliberate correction against using
`_WindDir` — *"the wind drives roughness / whitecaps, the current drives where the water is going."*
That reasoning was right about wind-vs-current and **still incomplete**: the foam on this very surface
already drifts along `FoamDriftDir()`, a wind/current blend that also carries the shoreward bias, so the
lines and the foam they are *made of* were reading two different directions. A real windrow follows the
blend, not either force alone.

So the choice becomes a dial: `0` = today's raw current, `1` = the shared `FoamDriftDir()`. It reuses
the shared function rather than re-deriving a blend, so it cannot drift out of step with the foam.

#### (2) Scum GATHERS where the surface converges (`_DriftLineConvergence`)

A drift line is not a texture that happens to be long — it is floating material **collected on a
convergence line**, which is why real ones sit in bands with clean water between them. The shared field
already exposes that term: ADR 0027 #3's `ConvergenceGate` (twinned by `WaterFoam.Convergence`). The
lanes multiply by it, so the drift lines and the convergence **foam** agree about where the surface is
folding instead of holding two opinions about one piece of physics. Four `WaveFieldSample` taps, inside
`if (_DriftLineConvergence > 0.001)` — unreachable at the default.

**Measured:** at full weight the gate retains **11.6%** of the lane energy — the lanes really are
confined to bands rather than merely dimmed.

#### (3) The grid is chosen, not inherited (`_DriftLineGrid`)

ADR 0027's Pixelation section asks for deliberately **different** grids per layer rather than every
feature edge snapping to one shared lattice. `PixelizeGrid(p, divisor)` gives this layer its own cell as
a multiple of the PPU cell; divisor 1 is bit-identical to `Pixelize`.

> ⚠️ **The finding worth recording: the drift lines were ALREADY coarser than the caustics, by
> accident.** `DriftLines` pixelizes the *scaled* coordinate (`Pixelize(worldXY · _DriftLineScale)`), so
> its quantum is `1/ppu` in scaled space and `1/(ppu·scale)` in world metres — at PPU 32 and the shipped
> `_DriftLineScale` 0.3 that is **10.4 cm**, against the caustics' **3.1 cm** on the raw world grid. The
> hierarchy the ADR asks for partly existed before anyone chose it. The divisor makes it deliberate and
> tunable; `WaterDriftLines.WorldCellMetres` is where the arithmetic lives, and a test pins it.

**Recommended: `_DriftLineGrid` = 3** (≈ 31 cm cells) when the layer is dialled in. A drift lane is
*metres* long, so a cell that size reads as lane texture; the 10.4 cm default reads closer to pixel
noise at lane scale. Left at 1 so the default is the passthrough — this is a recommendation for the
preset, not a new default.

#### Passthrough — what proves what

| Claim | Proved by |
|---|---|
| The **shipped** look is untouched | Inspection: `_DriftLineStrength` is 0, so `DriftLines()` returns before it reaches any new code. |
| The three defaults are **bit-exact** identities | `WaterDriftLinesTests`, with **exact** equality (no tolerance) — blend 0 short-circuits before the lerp, convergence 0 returns literally 1, divisor 1 lands on `Pixelize`'s lattice. Plus the two unreachable `if` guards. |
| No **visible** change at the defaults, on a GPU, through the real material | `DriftLineProbeTests`, against a **measured temporal floor** (see below). |

> ⚠️ **Why the probe measures a floor instead of asserting byte-identity.** This water is time-driven and
> `_Time` advances between `Camera.Render()` calls, so two frames of the *same* material differ —
> **9366 px** on that test's first draft, which a naive byte-comparison reported as a broken passthrough.
> The probe now measures the floor first (**6505 px**) and states each claim against it: the knobs at
> their defaults move **4993 px** (inside the floor), while swinging the basis onto the shared drift
> moves **26 230 px** (4× the floor).

#### Tunables (rule 6; all default to today's look)

| Property | Default | Recommended when dialled in | Effect |
|---|---|---|---|
| `_DriftLineFoamDrift` | `0` (today's current) | `1` | Swing the streak basis onto the shared `FoamDriftDir()`. |
| `_DriftLineConvergence` | `0` (**OFF**) | `0.6` – `1` | Confine lanes to convergence lines (bands with clean water between). |
| `_DriftLineGrid` | `1` (today's grid) | `3` | This layer's pixel cell, in multiples of the PPU cell. |

`col.rgb` only — never `depth` / `clip()` / `_WaterLevel` / the height read / the sim (P1 integrity,
rule 5; the interior-mask clamp stack never notices). Twin: `WaterDriftLines`.

## 19. Surface rain rings (night-visible) + storm foam lanes (Arc C water visuals — final piece)

The closing Arc C shader pass adds two opt-in `col.rgb`-only dressings that read the live sea mood: **surface
rain rings** (dimple rings where rain strikes the water) and **storm foam lanes** (long downwind foam streaks
that come up in a blow). Both default **OFF** (strength `0` = today's look byte-identical) and, like every
water dressing, never touch depth / `clip()` / `_WaterLevel` / the height read / the sim (P1 integrity, rule 5).
They sit in **opposite** day/night buckets on purpose — see below.

### 19.1 The shared `_RainIntensity` derivation (derived ONCE in C#, never in HLSL)

Rain has no signal in the sim, so its strength is **derived** from two mood axes exactly like the falling-rain
particles (§`RainEmitter`, PR #156): `AmbientParticleMath.RainIntensity(visibility, seaState01, baseline,
seaStateWeight, visOnset, visFull, seaOnset)` — rain is an **occasional squall** that needs BOTH real murk AND
real chop, via **two onsets, not a leaky linear gate**: a **murk gate** (`smoothstep(visOnset, visFull,
visibility)`, `0` while the air is clear at/above `visOnset`, ramping to `1` as visibility falls to `visFull`)
times a **sea-state onset** (`smoothstep(seaOnset, 1, seaState01)`, `0` on near-glass). So a clear or
lightly-choppy night stays **dry** — the fix for the owner playtest where the old `(1-g)+g·fog` gate leaked
~40% of the sea-state drive through even in perfectly clear air (constant rain on any Moderate sea).
`WaterSurface.PushUniforms` computes it **once** (reading the deterministic `EnvironmentSample`) and pushes it
to the cached `_RainIntensity` uniform right next to the `_Chop` push. The shader **never re-derives** rain from
`_Chop`: `_Chop == SeaState01` today but is a distinct retunable knob, so the C# passes `s.SeaState01` directly.
`_RainIntensity` is a **physics-style derived push, NOT a per-mood colour**, so it is deliberately kept **out**
of `MoodFloatNames` (putting it there would double-drive it via the weather-palette blend).

The shape floats are serialized on `WaterSurface` (`_rainBaselineIntensity` `0`, `_rainSeaStateWeight` `1.0`,
`_rainVisOnset` `0.65`, `_rainVisFull` `0.40`, `_rainSeaOnset` `0.30`) with defaults **matching
`RainConfig.Default`** so the surface **rings** and the falling **rain particles** agree out of the box. **If
the owner retunes rain feel, match BOTH** this and `RainEmitter`'s `RainConfig` — a future refactor can unify
them into one shared rain config (flagged, not built here).

### 19.2 Surface rain rings — `RainRings()` (`col.rgb` only; **night-visible, post-grade compensated**)

`_RainRingSpan` 3, on every water material, draws **one opening ring per drop**; `0` is the older form described here.

Expanding concentric **dimple rings** stippled over the water where rain strikes (P1). A pixelized value-noise
grid (`_RainRingScale`) seeds ring **centres**: each cell that passes the `_RainRingDensity` lottery (a stable
per-cell `Hash21`) hosts one raindrop strike, its centre jittered inside the cell and its phase offset per-cell
so the rings do not pulse in lockstep. `RAINRING_TAPS` concentric rings expand from each centre — radius =
`frac(strike phase)` so a ring is born at the centre, grows, and recycles; a thin bright edge (a narrow band
around the growing radius) is the ring line, fading as it expands (a dying ripple). The whole term is gated by
the derived `_RainIntensity` and masked to **open water** via the **read-only** depth key (`dt`) so rings never
stipple the dry shore. The tap count is a **compile-time `#define`** driving a bare `[unroll]` (the `FBM_OCTAVES`
idiom) — **never an `[unroll]` over a runtime count** (the #96 magenta trap).

**OWNER RULING (2026-07-05): the rings must STAY VISIBLE THROUGH THE DARK — a night squall still shows rain on
the water.** So `RainRings()` is added in the **post-grade, overlay-compensated** light block (§11.6), folded
into the same `lightContent` bucket as the boat beam + moon/sun glitter: `float3 lightContent =
BoatLightTerm(...) + skyNightRGB + RainRings(...)`. That bucket is divided by `max(_DayNightTint.rgb,
DN_COMP_MIN_CHANNEL)` when the day/night cycle runs, so the downstream night **MULTIPLY** (ADR 0013) cancels
and the rings read on **black water day AND night**; when the cycle is off (edit mode / bare art / demo) the
same branch adds the content **raw**. This is the deliberate opposite of the storm foam lanes below.

### 19.3 Storm foam lanes — `StormFoamLanes()` (`col.rgb` only; **dims with the night** like the foam)

`_StormFoamLaneForm`.x 1 on `Water.mat` draws **bent, broken lanes** (y pieces, z how broken, w the wind's exponent);
x `0` is the ridge described here.

Long **downwind** foam streaks that come up in a building sea (P1) — the storm sibling of the drift lines (§18),
but keyed to the **wind** (the `_WindDir` aniso basis reused from the whitecaps) not the current, and gated by
`_Roughness` as a **monotone** rise (`blow = _Roughness²`): **gone on calm, strong in a gale** (not a bell).
It reuses the living-whitecap `EvolvingField` + the `pow(saturate(1 - |g1-g2|·k))` ridged-lane streak idiom,
the coord **stretched along the wind** by `_StormFoamLaneStretch` so a round cell reads as a long thin lane,
streamed downwind over time (`t · _Flow`). Depth is read **only** via `dt` (fade at the wet shore edge). Its
locals are named `laneAlong` / `laneAcross` to avoid shadowing the `cross` intrinsic / other helpers' locals.

**Tightened to crisp streaks (owner playtest, 2026-07-05):** the ridge exponent was raised `3.0 → 5.0`
(`pow(saturate(1 − |g1−g2|·2.2), 5.0)` — thinner, more defined veins) and the output multiplier dropped
`0.4 → 0.25`, so the lanes stay **tight streaks even at max `_StormFoamLaneStrength`** instead of blooming
into a broad white wash. `_StormFoamLaneStrength`'s default is unchanged (`0` / off).

`StormFoamLanes()` returns an additive `col.rgb` term placed **pre-grade**, right after the whitecap block and
before the drift-line call — the **same** foam dressing zone the whitecaps occupy — so the palette guard-rail
(§13) bounds it **and** so it **dims with the night** overlay like the rest of the foam. That is the opposite of
the rain rings, which sit post-grade in the compensated bucket to survive the dark.

### 19.4 Tunables (rule 6; all default to today's exact look)

| Property | Default | Meaning |
|---|---|---|
| `_RainIntensity` | `0.0` | **C#-driven** (derived), not hand-tuned; `0` = no rings. |
| `_RainRingStrength` | `0.6` | Master rain-ring strength; `0` = an exact passthrough (off). **Raised 0 → 0.6 on `Water.mat` by the 2026-07-31 activation pass**, once the owner ratified the weather look-target — the rings had shipped dark since Arc C. Useful band ≈ `0.35` (a whisper) … `0.9` (a hard squall); past ~`1` a heavy squall starts to read as white confetti, because the derived `_RainIntensity` already multiplies in. Deliberately **not** in `MoodFloatNames`: `_RainIntensity` scales the rings by {sea-state, visibility} and the weather blend runs on those *same* two axes, so mood-blending the strength would multiply one signal by itself. Every `WaterPresets/*.mat` therefore carries the key with a per-mood value (fog `0.45`, storm `0.75`, else `0.6`) — not for blending, but because the editor's "Apply water preset" is a wholesale `CopyPropertiesFromMaterial` and a preset missing the key would stamp the shader default `0` onto `Water.mat` and switch the rain off. |
| `_RainRingScale` | `6.0` | Ring-centre cell scale (**cells/unit — BIGGER = smaller rings**; the label misled: it is cells-per-unit, so a larger value shrinks each ripple). Raised 0.4 → 6.0 (owner playtest, 2026-07-05): at 0.4 one cell was 2.5 world units, so a ripple spanned ~2.5 tiles (a dinner plate); at 6.0 a cell ≈ 0.17 units → fine sub-tile dimples. Pure default change, no math (radius/band are already in cell-units and shrink with the scale). |
| `_RainRingDensity` | `0.35` | Fraction of cells that host a strike. Dropped 1.0 → 0.35 (owner playtest) so drops **scatter sparsely** instead of striking every cell. |
| `_RainRingSpeed` | `1.5` | Ring expansion speed (rings/sec). |
| `_RainRingColor` | pale cool white | Ring line colour. |
| `_StormFoamLaneStrength` | `0.0` | Master storm-lane strength; `0` = off / today. |
| `_StormFoamLaneStretch` | `6.0` | Along-wind stretch (thin lanes). |
| `_StormFoamLaneScale` | `0.3` | Lane scale (lanes/unit). |

Plus the C#-side shape floats on `WaterSurface`: `_rainBaselineIntensity` `0`, `_rainSeaStateWeight` `1.0`,
`_rainVisOnset` `0.65`, `_rainVisFull` `0.40`, `_rainSeaOnset` `0.30` (mirror `RainConfig.Default`).

**How the owner steers it:** the rain rings are **on** (`_RainRingStrength` `0.6`); raise or lower that one
number on `Water.mat` to taste, and raise `_StormFoamLaneStrength` (still `0`/off) if you want the storm lanes
too. Then sail into a building blow. Rain rings dimple the surface and **read even at night** (per the owner
ruling); the storm lanes streak **downwind** and **dim with the dark** like the foam they belong to. The
surface rings and the falling-rain particles share the one derived `_RainIntensity`, so they thicken together —
and both stay **dry** until the weather brings **real murk AND real chop**.

### 19.5 Composition + guard

`StormFoamLanes` is `col.rgb`-only, added **pre-grade** with the whitecaps (bounded by the §13 guard-rail).
`RainRings` is `col.rgb`-only, added **post-grade** inside the §11.6 overlay-compensated `lightContent` bucket
(so it survives the night multiply). `WaterSurface.cs` gains the derived `_RainIntensity` push (reusing the
shared `AmbientParticleMath.RainIntensity`). Arc C shipped `Water.mat` **byte-identical OFF**; the
**2026-07-31 activation** turned the rings on there (`_RainRingStrength` `0.6`) and wrote the ring key set into
the whole preset library, changing **no HLSL** — the shader block was already opt-in by design. The shipped
`Water.mat` variant is force-compiled by `WaterShaderCompileGuardTests`, so any HLSL slip fails CI **red** (not
magenta-in-build); `RainActivationTests` pins that the rings stay on and that no preset can silently zero them.

## 20. Aesthetic pass — clumping foam, deep blues, crest-face shading (owner mandate, 2026-07-08)

> The owner delegated taste (verbatim): *"feel free to tune the water in whatever fashion you think will lead
> to better looking waves, better clumping of foam, deep blues."* This pass builds ON his committed baseline
> (#183 — his own `Water.mat` tuning is the canon this refines, never bulldozes; his locked `_Flow`/`_WindChop`
> stay locked and untouched) and COMPOSES with the #182 swell-read. Three additive levers, one per ask, each a
> named tunable defaulting **ON at a modest strength** (this pass IS the mandate) and each an **exact
> passthrough at 0**. All three are `col.rgb`/`col.a` dressing only — never `depth`/`clip()`/`dt`/
> `_WaterLevel`/the height read/the wave-field sample/the sim (P1 integrity, CLAUDE.md rule 5) — and all three
> sit **pre-grade**, so the §13 palette guard-rail remains the single final colour owner and bounds them like
> every other layer (they are water colour, not light content — they correctly dim with the night overlay;
> the §11.6 post-grade compensated bucket is untouched).

### 20.1 Deep-blue enrichment (the `_USE_DEPTHRAMP` trap, resolved)

The shipped material's base colour comes from the owner's **hand-painted `_DepthRamp`** (`_USE_DEPTHRAMP` ON) —
the `lerp(_ShallowColor, _DeepColor, dt)` path does not run, so `_DeepColor` alone is inert, and repainting his
ramp would bulldoze his art. The lever chosen instead: a **bounded pull of the settled base colour** toward a
rich navy, keyed to the read-only deep fraction `dt`, applied immediately after the base block — **before every
additive layer** (the #182 swell-read, swell bands, spec and foam ride on top at full amplitude; nothing is
washed out) and **before the guard-rail**. `smoothstep(_DeepBlueStart, 1, dt)` leaves the shallows and mid ramp
untouched. The default target `(0.02, 0.09, 0.30)` is the deeper-saturated cousin of the owner's own
`_PaletteDeep` anchor `(0.02, 0.08, 0.26)`, so the grade's anchor pull agrees with it; the enriched deep sits
below his `_PaletteSatCap 0.78` and above his value floor `0.08`, so the rail neither greys it nor lifts it.

| Property | Default (Water.mat) | Meaning |
|---|---|---|
| `_DeepBlueStrength` | `0.45` | Master pull toward the navy; `0` = the painted ramp exactly. |
| `_DeepBlueColor` | `(0.02, 0.09, 0.30)` | The navy target (per-mood: FoggySmother pins strength `0`, StormGrey `0.1`, Water_DeepBlue `0.7`). |
| `_DeepBlueStart` | `0.25` | The `dt` fraction where the pull begins (shallower water untouched). |

### 20.2 Foam clumping — windrows + crest-shed rafts (`_FoamClump*`)

The open-water whitecaps read as an **even sprinkle** — organic per-fleck (§5.9) but statistically uniform.
Real foam **gathers**: wind rows (lanes of foam down the wind) and rafts shed by breaking crests, with bare
water between. A second, much **broader and slower** `EvolvingField` (reused helper; pixel-snapped; evolving at
0.35× the foam boil rate — rafts morph slower than the flecks riding them), **stretched along the wind** like
the caps and sampled on the same drifted coord, **REDISTRIBUTES** the cap coverage: a soft patch mask
(`smoothstep(0.35, 0.65, field)` around the field's midline) lifts in-patch coverage ×1.25 (saturated) and
thins between-patch coverage toward bare water. The same foam, gathered instead of thinned. Applied to **both**
whitecap paths (trains-live and legacy) via one gate on `capOpacity`; the §5.3 shoreline fringe is deliberately
untouched (the sprinkle complaint is the open water; the fringe already has the swash/churn character).

| Property | Default (Water.mat) | Meaning |
|---|---|---|
| `_FoamClumpStrength` | `0.55` | Master gathering; `0` = today's even sprinkle. |
| `_FoamClumpScale` | `0.10` | Patch frequency (patches/unit) — smaller = broader rafts, wider clear lanes. |
| `_FoamClumpStretch` | `2.5` | Wind anisotropy — `1` = round rafts, higher = long thin windrows. |

### 20.3 Swell face shading — the modelled wave (`_SwellFaceShade`)

`WaveFieldSample()` already computes the field's **analytic slope** (`waveSlope`) for twin parity — previously
unused in the composite. This shades each swell face against the **one implied sun** (`_SunDir`, falling back
to `_LightDir` — the ADR 0006 single-light discipline, the specular's exact fallback): the surface normal's
ground component is minus the height gradient, so `-dot(waveSlope, lightDir)` is positive on the **lit face**
and negative behind the crest. Where the #182 swell-read is **symmetric** (crest bright / trough dark), this is
**antisymmetric** (lit face vs shaded back) — they compose into a directional, modelled wave instead of
doubling one band into glare (combined worst-case crest add ≈ 0.16 pre-grade, inside the rail's ceiling). The
×2 slope normalizer and the 0.15 add ceiling follow the swell-read's documented-constant idiom (at the 0.22
default the swing is ±0.033 — shading, not glare). **Self-gating:** glass publishes zero amplitude ⇒ zero slope
⇒ zero term (the §11 mirror is untouched); the legacy count-0 path leaves `waveSlope` at 0 (pre-B1 look
unchanged there). No new uniform and **no C# twin needed** — it consumes `WaveFieldSample`'s existing outputs
(the #182 precedent); `WaveMath`/`ShaderTwinSample` are untouched.

| Property | Default (Water.mat) | Meaning |
|---|---|---|
| `_SwellFaceShade` | `0.22` | Lit-face/shaded-back contrast; `0` = flat bands (FoggySmother `0.2`). |

### 20.4 Composition, registration + guard

Perf (rule 7): +1 `EvolvingField` (4 value-noise taps) per **whitecap-branch** pixel when clumping is on, one
`smoothstep` chain for the deep pull, one dot/clamp for the face shade — no new texture fetches. The new float
keys join `WaterSurface.MoodFloatNames` (+ `_DeepBlueColor` in `MoodColorNames`) so the §12 preset library and
the §14 weather blend ease them per mood — look props only, disjoint from the physics set (no double-drive).
`Water.mat` serializes the new keys explicitly at their defaults (and pins the previously-unserialized
`_SwellReadStrength 0.35` / `_SwellReadBands 0`); the owner's tuned values are otherwise byte-identical. The
shipped `Water.mat` + every `WaterPresets/` variant stay force-compiled by `WaterShaderCompileGuardTests`
(no `+` in any `[Header]`, no `[unroll]` over a runtime bound — the magenta class stays guarded).

## 21. The shore seam — displacement dies at the walkable waterline (ADR 0023, displaced-water arc step 1)

The displaced-water arc (owner greenlit 2026-07-22; decision + full derivation in
`docs/adr/0023-displaced-water-surface.md`) will lift the water as a real mesh surface — the same
deterministic field, vertically displaced through the ADR 0022 off-screen pattern. Before any surface ships,
the arc's step 1 solves and proves its one hard problem: **displacement must reach exactly zero at the
walkable waterline or the coast tears** (water drawn over dry sand at a crest; a bared strip at a trough).

**The mechanism — `Core.ShoreFadeMath` (pure, additive):**

```
fade = smoothstep(0, band, depth)        depth = WaterLevelAt(t) − ElevationAt(pos)
lift = waveHeight × exaggeration × fade  (ShoreFadeMath.DisplacedHeight — EVERY consumer reads this)
```

The fade's zero set is the depth-0 iso-contour of the painted seabed **itself** — the same
`WaterLevelAt − ElevationAt` read the water shader, walkability and boat-cross already share (the one
height map gains its **fourth consumer**). As the tide moves the waterline, the seam moves with it; there is
no second contour to drift. The falloff band is **derived, not tuned** (rule 6):
`band = 2 × envelope × exaggeration × shoreGradient` (`RecommendedBandMeters` — overlap bound 1.125,
in-band fold bound 1.5, coefficient 2 holds both with margin), giving a steepness-independent ground
footprint of `2 × envelope × exaggeration` ≈ 3.1 m of shallows at the reference sea × 1.5.

**Proof shipped with step 1** (the numbers live in ADR 0023 and
`Assets/_Project/Code/Tools/Editor/ShoreSeamProof/Evidence~/proof-log.txt`):

- `ShoreFadeMathTests` (headless, CI-safe): displacement exactly 0 on the contour at three tides; shore
  transects over four profiles × three tides never cross the waterline and never fold — including the
  100%-envelope event (t = 1513.5 s, pinned as a regression guard) parked adversarially at mid-band; past
  the band the seam is bit-invisible.
- The `ShoreSeamProof` editor harness (GPU, evidence committed): rendered water/land boundary vs the
  analytic contour = **0 px** deviation on every north shore at every tide (±1 px south, sub-pixel
  rasterization); the seam-OFF control tears 31 px / gaps 50 px; open-sea render at the event moment is
  pixel-identical with the seam active (0 of 518,400).

**Contracts binding on the later phases** (the production surface, hull heave, glitter/whitecap retunes —
ADR 0023 §Phases): one sea (displace the existing field only), ONE shared exaggeration constant read through
`DisplacedHeight` by surface and hulls alike, the style law (solid bands, dithered edges, world-locked
cells, owner palette anchors), and the HLSL twin discipline — the production vertex shader's fade must be a
line-for-line twin of `Fade01`, changed only in lockstep.


## 22. The displaced surface in production — the water joins the off-screen pass (ADR 0023, arc step 2·1)

Step 1 of phase 2 puts the displaced surface IN the game, behind a dev A/B toggle (the owner's
readability verdict instrument). The wiring, for anyone touching it:

- **Two passes, one program.** `HiddenHarboursWater.shader` now holds its whole program in a
  SubShader-scope `HLSLINCLUDE`; the flat `Universal2D` pass and the new off-screen
  `HHWaterDisplaced` pass (LightMode `HHWater`) share every declaration, helper and the FULL
  fragment — the displaced sea cannot drift from the flat sea because it IS the flat sea's
  fragment on lifted geometry. The A side of the A/B is byte-identical to today: same pass, same
  vertex, same pragmas.
- **The vertex twin.** `vertDisplaced` lifts each vertex by
  `height × _WaveExaggeration × ShoreFade01(stillDepth, _ShoreFadeBand)` — the same
  `WaveFieldSample` the fragment paints with (one field, two sampling densities, same visual
  frequency scale), the same painted-seabed depth read (`SeabedElevationLod` — the LOD-0 vertex
  twin of `SeabedElevation`; the height map has no mips, so the reads are byte-identical), and the
  line-for-line HLSL twin of `Core.ShoreFadeMath.Fade01` (§21). The fragment receives the
  UNDISPLACED ground position, so `clip()`, bands, foam and every layer are painted at the ground
  coordinate and ride the lift — the walkable waterline and clip contour are untouched by
  construction.
- **The ADR 0022 route, with one refinement.** The displaced mesh joins `IsoFacetHullFeature`'s
  off-screen recording and shares the facet passes' PRIVATE depth buffer (never the scene depth —
  a depth-writing mesh there punches holes in every later sprite). It writes its OWN colour target
  (`_HHWaterScreenTex`, ARGBHalf so the night light content's pre-compensated >1 values survive;
  alpha = the water's own translucency), NOT a fifth MRT attachment: the facet buffers' alpha is
  the hull-id contract, and water pixels inside them would starve the keyline flood of the empty
  neighbours it floods into. The keyline resolve is byte-identical with or without water; the
  shared z-buffer is the part phase 3's waterline-on-the-hull needs. Membership in the off-screen
  renderer list is an EXPLICIT rendering-layer bit (`DisplacedWaterRegistry.RenderingLayer`), so
  the flat Sea sprite and the owner's preset materials — which carry the same shader — can never
  ride into the pass by accident.
- **The in-scene face** is `WaterOverlay` (`HiddenHarboursWaterOverlay.shader` + the committed
  `WaterOverlay.mat`): a quad sampling `_HHWaterScreenTex` at its own SV_Position, sorted through
  a SortingGroup at the flat sprite's exact layer/order — boats, characters and props stack
  against the displaced sea exactly as against the flat one.
- **Plumbing** (`DisplacedWaterSurface`, beside `WaterSurface` on the Sea): chunked vertex grid
  (default one vertex per 8 px — the ADR perf envelope; chunk math pinned by
  `DisplacedWaterMathTests`), the flat renderer's MaterialPropertyBlock copied each throttled tick
  (one sea, two representations), the displaced material a runtime instance of the LIVE Water.mat
  with the `Universal2D` pass disabled, and the fade band DERIVED each tick:
  `band = coefficient × live envelope × exaggeration × shoreGradient`
  (`DisplacedWaterMath.BandMeters`, pinned bit-equal to `ShoreFadeMath.RecommendedBandMeters`).
  Exaggeration (×1.5) and coefficient (2) are **owner data** (arc step 3, shipped):
  `GameConfig.DisplacedWater` on `Assets/_Project/Data/Config/GameConfig.asset` is the live source
  — the component re-reads it every tick, so tuning the asset in Play moves the sea within a
  second; the component's serialized fields are the unwired fallback and mirror the config
  defaults. Phase 3's hull heave reads the SAME value through `GameConfig.WaveExaggeration` (the
  shared-constant accessor — never a per-consumer copy). `DisplacedWaterConfigTests` pins
  config == shader defaults == twin constants, so a wired config is a visual no-op until the owner
  actually tunes it. The per-coast shore gradient stays on the component (scene data, not world
  policy).
- **The A/B**: `O` at runtime (rebindable, the DevBoatPicker pattern) flips flat ↔ displaced in
  place. OFF is a contract: nothing registers, the feature records nothing, the flat water renders
  exactly as today.

Still ahead in the arc (ADR 0023 §Phases): the screen-anchored-layer reviews (phase 4 — moon
glitter, rain rings, drift lines, flotsam riding the surface). The envelope-relative
band/whitecap retune (step 2) shipped — §23 below; the GameConfig exposure (step 3) shipped —
the paragraphs above and §23's threshold table; the hull waterline (phase 3 step 1) shipped —
§24 below; the shared heave + resting draft (phase 3 step 2) shipped — §24's heave-honesty
paragraph; the watertight hull clamp (the owner's 2026-07-23 flooding defect) shipped — §24's
watertight paragraph.


## 23. Envelope-relative salience — the big wave wears the solid foam core (ADR 0023, arc step 2·2)

Step 2 of phase 2 retunes the SHARED fragment (both passes inherit it — flat and displaced are one
program, §22) so the rare big wave is *marked*, by foam **and** by shade. The flat water's caps used
to mark every local crest with equal salience — the spike's control image showed the 100%-envelope
event (t = 1513.5 s, h = 1.045 m of a 1.047 m envelope) sitting invisible in uniform speckle. Now
salience keys on **height relative to the field's envelope** (`height / _WaveFieldParams.z`, the
crest factor the shared wave field already publishes — ADR 0023 §(4)):

- **Whitecap solid cores are RESERVED for near-envelope crests.** In the trains-live cap path the
  dense breaking core (`solidPart`) is gated by `CapEnvelopeGate(waveCrest, …)`: zero at and below
  the envelope threshold, a Bayer-dithered binary fringe just above it, hard 1 past the solid
  margin. Ordinary chop keeps only the thin milky residual streaks (which were already
  envelope-keyed through `crestF`). Result: the everyday tallest crest of the reference sea
  (crestF ≈ 0.61) wears no core; the envelope event (crestF ≈ 0.996) wears a solid one on every
  dither cell — both pinned by `WhitecapSalienceMathTests`.
- **Envelope value bands** (a new pre-grade layer after the swell face shading): the
  envelope-relative height (`vN = h/A × 0.5 + 0.5`) is posterized into SOLID value steps shaded
  from the owner's palette anchors (`_PaletteDeep/Mid/Shallow` — ADR 0015 keeps applying), and
  blended over the composited base at `_EnvelopeBandStrength`. Because the axis is
  envelope-relative, the TOP band is reachable only by a near-envelope crest — the big wave is
  marked by shade even before its foam. Gated by trains-live, the glass gate (`envelope × 40`) and
  the shared modelled-swell calm gate (`_SwellReadSeaStateLo/Hi`) — glass stays glass, calm stays
  serene, and the bands melt with the swell they mark.
- **The style law, mechanised (ADR 0023 §(3)):** `BandValue01` dithers ONLY inside a window around
  each rounding boundary — outside it the step is hard (solid bands, dithered edges; full-range
  Bayer reconstructs the smooth gradient — the spike's measured airbrush trap). The dither reads
  `BayerWorld` — the rigs' 4×4 matrix indexed by the PPU-quantised WORLD cell, zero crawl by
  construction.
- **Near shore the caps die with the SEAM** (ADR 0023 §Whitecap salience): `capOpacity` is faded by
  `ShoreFade01(depth, _ShoreFadeBand)` — the same twin, the same band the displaced vertex stage
  reads (pushed derived per tick on the displaced pass; the material default 0.5 m gives the flat
  pass a thin graceful band, and a zeroed band degrades to "no fade", never a divide). The dying
  displaced edge cannot wear open-sea caps; shore foam/swash stays the separate dressing layer,
  untouched.
- **And so do the VALUE BANDS (owner playtest 2026-07-23, "shoreline looks a bit swirly").** The
  envelope bands originally did NOT fade with the seam, so their band-edge dither drew worm
  contours crowding along the shore over the bright shallow ramp — envelope-relative shade marking
  waves that visibly are not there on the dying displaced edge. The band blend weight is now
  multiplied by `bandSeam = ShoreFade01(depth, _ShoreFadeBand)` — **the same curve, the same band
  as `capShoreFade`** (one contour, never a second). Exactly 0 at the walkable waterline, exactly
  1 past the band, so the open sea's marked-wave read is untouched and `_EnvelopeBandStrength = 0`
  stays an exact passthrough. Twin: `WhitecapSalienceMath.BandShoreSalience` (pinned in
  `WhitecapSalienceMathTests`); the rendered-frame pin (in-seam band imprint ≪ open-water imprint,
  with a degenerate-band sabotage) is
  `WaterWhiteoutShoreSwirlAcceptanceTests.ShoreSwirl_EnvelopeBands_FadeWithTheSeam`.
- **The swirl's other half — slope-blind shore cosmetics — is fixed beside it (§5.6):** the beach
  swash and the ADR 0012 fringe wiggle offset a cosmetic DEPTH, so their visible contour excursion
  was `amplitude ÷ beach slope` — metres-wide swinging worm tongues on the gently painted bar.
  Both offsets are now scaled by the LOCAL painted slope (`SeabedSlopeMag`, saturated at the
  1 m/m authoring reference), making the authored amplitudes read as CONTOUR metres on any coast
  (steep shores keep today's look; `_SwashAmplitude`/`_ShoreNoise` now mean metres of visible
  wet-edge excursion). Pinned by
  `WaterWhiteoutShoreSwirlAcceptanceTests.ShoreSwirl_CosmeticContourExcursion_IsSlopeTrue`.

**Thresholds and where they live** (rule 6 — named material properties on Water.mat, spike-tuned
defaults from `spike/3d-water` VERDICT.md / IsoWaterSpike.shader / SpikeWaterRenderer; the three
OWNER knobs moved to GameConfig with arc step 3 — `GameConfig.DisplacedWater` on
`Assets/_Project/Data/Config/GameConfig.asset`, pushed by `WaterSurface` onto the flat renderer's
MPB each tick, which the displaced pass copies, so one push covers both passes; the four style
constants stay material-level):

| property | default | owner source (step 3) | provenance |
|---|---:|---|---|
| `_CapSalienceStrength` | 1.0 | `GameConfig.DisplacedWater.CapSalienceStrength` | master; 0 = the legacy even salience, exactly |
| `_CapEnvelopeThreshold` | 0.62 | `GameConfig.DisplacedWater.CapEnvelopeThreshold` | spike `_CapThreshold` |
| `_CapSolidMargin` | 0.3 | material (style constant) | spike `_CapSolid` |
| `_CapDitherBand` | 0.25 | material (style constant) | spike `_CapDither` |
| `_EnvelopeBandStrength` | 0.35 | `GameConfig.DisplacedWater.EnvelopeBandStrength` | production blend (spike rendered full-replacement) |
| `_EnvelopeBands` | 7 | material (style constant) | spike run value (`SpikeWaterRenderer`) |
| `_EnvelopeBandDitherWin` | 0.4 | material (style constant) | spike `_DitherWin` |

The C# twin is `HiddenHarbours.Art.WhitecapSalienceMath` (`CapEnvelopeGate` / `BandValue01` /
`BayerThreshold` / `CapShoreSalience`) — line-for-line with the HLSL, changed only in lockstep;
`WhitecapSalienceMathTests` pins the twin to the reference sea's numbers AND scrapes the shader
source so a drifted property default fails red, and `DisplacedWaterConfigTests` closes the
triangle: the `DisplacedWaterSettings.Default` config values must equal the same shader defaults
and twin constants, so config, shader and twin can never disagree silently. The owner's presets
predate these properties, so a preset apply leaves them at the material/shader defaults — sane by
construction (and the config push, being per-tick on the MPB, rides OVER whatever a preset left on
the material — the config wins wherever it is wired). The three knob keys are deliberately NOT in
`WaterSurface.MoodFloatNames`: they are owner policy, not weather mood — adding them there would
double-drive the push.


## 24. The waterline on the hull — one calibrated iso z-buffer (ADR 0023, phase 3 step 1)

The owner's explicit ask ("water changes height on the hull"), the spike's probe productionised:
with the displaced sea ON, the surface truthfully covers and uncovers a mesh hull's lower planking
as swell passes — the waterline climbs the planking (~1 m per dominant period in the reference
sea, spike-measured). Two mechanisms, both riding ONLY while a `DisplacedWaterSurface` is active;
displaced OFF renders byte-identically to before this step (pinned in pixels by
`HullWaterlineAcceptanceTests`).

**The calibrated cross-object z convention.** The shared private depth buffer (`_HHHullZ`) now has
ONE meaning for every object in it:

```
z(point) = waterPlaneZ + (groundAnchorY − _HeightWorldMin.y) · cos(elev) − heightAboveStillWater · sin(elev)
```

- **The water already computes exactly this per vertex** (`vertDisplaced`:
  `ws.z += (ground.y − _HeightWorldMin.y)·_WaterIsoDepth.x − lift·_WaterIsoDepth.y`) — the water
  is the REFERENCE side of the convention and is unchanged by this step.
- **A hull joins it as ONE per-hull constant translation.** `DisplacedWaterSurface` publishes the
  frame (`DisplacedWaterRegistry.WaterIsoDepthFrame`: `_HeightWorldMin.y`, `_WaterIsoDepth.xy`,
  the sea plane's world z — read from the SAME live material the shader samples, each throttled
  tick); `IsoFacetHullRenderer.ApplyPose` translates the FacetMesh child to
  `DisplacedWaterMath.HullDepthBias(rootY, heaveMetres, frame)` =
  `baseZ + (rootY − refY)·cos − heave·sin`. Constant per hull, so every intra-hull depth relation
  — the rig's own `ry·cos − rz·sin` self-occlusion (the golden-master truth), the deck-pass
  contract, the keyline's depth-difference darkening (the resolve is id-gated and reads only
  differences between solid pixels) — is preserved exactly. Never correct the hull per vertex: the
  rig's intra-hull convention IS the golden master, and re-scaling its ground term would change
  facet self-occlusion.
- **Why the compare is truthful at the contact line:** hull planking and the water lapping against
  it share a ground anchor, so the ground terms cancel and the z-test reduces to
  `heightAboveStillWater vs surfaceLift` — water covers exactly the planking below the lifted
  surface. The residual is the baked-iso ground-term mismatch away from the contact line (rig
  ground metres vs world metres, `ry·cos(1−sin)` ≈ 0.27 m of depth per rig-metre of `ry`): a small
  static offset of the resting waterline toward the hull's near rail, NOT a motion error — the
  climb itself moves at `(cos+sin)/(cos²+sin)` ≈ 1.15 rig-metres per metre of lift at the fleet's
  40°, effectively 1:1. (In height terms the far-rail penalty is ≈ 0.17 m per rig-metre of
  half-beam; the watertight line below absorbs it as data.)
- **The hull is WATERTIGHT — the waterline climbs the planking but never boards the boat
  (owner playtest 2026-07-23: "water enters hull on the mesh models").** The truthful z-test has
  no concept of a shell: a hull's LOW interior surfaces (cockpit sole, hold floor, inner
  bulwarks, working deck) are just geometry below a big enough lift, and in a storm the
  differential between the hull's single-point ride and the local surface — wave slope across a
  hull-sized footprint, plus the beam residual above — exceeded the interior's freeboard and
  painted the sea over the boat's inside. Early phase-3 called that flooded cockpit "the known
  intermediate state"; the owner has judged it: it is a defect, and it is now impossible by
  construction. The fix stays inside the per-hull-constant discipline (never a per-vertex touch
  of the rig's own convention) and is a PER-POINT law, measured into shape in pixels — the
  lineage matters: a 1:1 differential clamp flooded the cockpit (the projections are not 1:1); a
  blanket footprint-max bound dry-docked the dragger (distant crests that cannot touch a hull
  still inflated it); a root-line-only per-point law re-flooded the far rail (the beam residual
  is per-ground-line). Each cut was adjudicated by the acceptance suite before the complete law
  below replaced it:

  - ⚠️ **TWO TERMS WERE MISSING FROM THIS LAW UNTIL 2026-07-25, and both are the same story:
    a quantity that was worth nothing when the law was written became dominant later.** The law
    below is stated for a hull whose own screen heave `H` is ZERO, and for a sea sampled at the
    published trains' true wave numbers. Neither held in production:
    (1) **The hull's own screen heave.** Its image is translated in world/screen Y by `H` while
    `HullDepthBias` anchors its depth at the root line, so the pixel-share is really
    `r(ry) = (Δ + L − H)/cos − tan·ry` and the win test carries a further `− H·cos`. Drop them and
    the demand is `H·cot(elev)` ≈ 1.19·|H| too LOW — and `H` is NEGATIVE most of the time (the ride
    always subtracts the resting draft, and the sharpened field sits below still water for most of
    its period), i.e. exactly when the boat is down in a trough with the sea standing over her. It
    was written when a mesh hull's heave was the rig's ~0.04 m rock bob; phase 3 step 2 made the
    channel metre-scale. The 0.4 m ramped safety only ever covered |H| ≤ 0.34 m.
    (2) **The drawn sea's frequency scale** — see the `_OceanSwellScale` note under "The data".
    Both fixes are inert at their old values (`H = 0`, scale 1), which is *precisely* why nothing
    went red: `HullWaterlineAcceptanceTests.SetPose` pins `_hull.HeavePixels = 0f` inside every GPU
    render, and the EditMode pin re-implements the same H-free formula, so **the suite and the code
    agreed with each other and disagreed with the game.** A test that shares an assumption with the
    thing it guards cannot see that assumption break.
  - **Who fights whom.** The hull's height projects at cos(elev) px/m and its ground at
    sin(elev); the water's lift moves its pixels at 1 px/m (`ws.y += lift`); both depths obey
    the calibrated convention above. Solving the pixel-share: a water sample at ground offset
    `Δ` from the hull's ROOT line with lift `L` fights, on EACH hull ground line `ry`, exactly
    the height `r(ry) = r_f − tan(elev)·ry` where `r_f = (Δ + L)/cos`, and wins iff
    `r(ry)·(cos²+sin) < L·(cos+sin) − zHeave·sin + ry·cos·(1−sin)` — the climb rate ≈1.146
    rig-m per metre of lift at 40°, a z-heave counterweight of only ≈0.523, and the far-rail
    beam residual as an exact per-line term.
  - **The clamp** (`DisplacedWaterMath.WatertightZHeaveMeters`, per pose push): scan the
    footprint (x ±half the rig cell's width, step 2 m; y ±6 m — all the water that can share a
    pixel with the hull — step 0.5 m, the axis that bounds the blind spot), evaluate the
    shader-twin field (`WaveFieldBridge.ShaderTwinSample` over the SAME published `_WaveTrain*`
    globals the water's vertex stage lifts with — the ONE-SEA rule closed at the globals —
    times the frame's published effective exaggeration, shore fade taken as 1: an offshore
    bound that can only over-dry, never flood). Every sample whose root-line fight lands ON OR
    ABOVE the deck line (`r_f ≥ WatertightDeckHeightMeters`) demands protection of the WORST
    ground line it threatens — `ry* = min(WatertightHalfBeamMeters, (r_f − deckHeight)/tan)` —
    i.e. `zh ≥ (L·(cos+sin) − (r_f − tan·ry*)·(cos²+sin) + ry*·cos·(1−sin))/sin`; the Z-BIAS
    heave (and ONLY the z bias — the on-screen ride stays the honest shared heave) is raised to
    the maximum demand plus an engagement-ramped safety
    (`WatertightDemandSafetyMeters` = 0.4 zh-m: full where protection binds hard, exactly zero
    at the no-clamp boundary — daily seas stay bit-untouched; it buys out the discrete scan's
    between-station residue, measured as 16–53 px single-instant leaks without it). Samples
    fighting the open planking BELOW the deck line demand NOTHING — the exterior waterline
    keeps every centimetre of truthful climb the interior allows, storms included.
  - **The data.** `HullMeshDef.WatertightDeckHeightMeters` + `WatertightHalfBeamMeters` are
    GAME-SIDE per-hull data like `RestingDraftMeters` (the baker never writes them; deck height
    0 = clamp off, byte-identical pre-fix render): the rig sources' own constants — lobster
    sole DECK 0.50 / half-beam 2.5 (station 2.20 committed generous: the washboards ride the
    sheer outside the station line, and only this value answers in the capped protection
    branch), side dragger working deck DECK 2.05 / half-beam 3.50 ("max beam 7 m"). All
    measured green 2026-07-23.

    ⚠️ **And it is data, which means it can be MISSING — it was, for nine hulls (owner playtest
    2026-07-25: "water shader is leaking onto deck of iso hulls making boats look semi
    submerged").** The clamp shipped 2026-07-23 against the only two mesh hulls that existed;
    ADR 0022 phase 6 landed the other nine a day later with all three flotation fields at 0, so
    every boat the player actually sails had the clamp switched off and the sea drew inside her.
    Nothing went red, because the watertight asserts reach two hulls by literal asset path and
    the fleet-wide fixture's oracle is a fresh rig extraction — and these fields have no rig
    counterpart by design. The enumeration guard now lives with the fleet, CPU-only so CI
    adjudicates it: `HullMeshFleetTests.EveryCommittedHullMesh_CarriesTheWatertightClampAndAWaterline`.
    The committed fleet, deck height / half-beam / resting draft in rig metres:

    | hull | deck | half-beam | draft | deck height read from |
    |---|---|---|---|---|
    | dory | 0.06 | 0.85 | 0.11 | no `DECK`; open sole `floorPt` = `kz + FLOOR`, min keel z 0 |
    | punt | 0.06 | 0.90 | 0.19 | no `DECK`; open bilge sole, battens sit higher |
    | console skiff | 0.28 | 1.25 | 0.21 | `DECK = 0.28` (sole hatch is a lid, not a hole) |
    | sport skiff | 0.28 | 1.25 | 0.19 | `DECK = 0.28` |
    | lobster boat | 0.50 | 2.50 | 0.50 | `DECK = 0.50` |
    | cape islander | 0.72 | 2.40 | 0.53 | `DECK = 0.72` (flat sole, does not follow the rocker) |
    | side dragger | 2.05 | 3.50 | 1.10 | `DECK = 2.05` |
    | stern trawler | 1.75 | 4.70 | 1.60 | ⚠ the open STERN RAMP floor, not her `DECK = 3.5` |
    | stern trawler mk2 | 1.75 | 4.70 | 1.63 | same envelope as her sister |
    | coastal packet | 5.00 | 5.50 | 1.90 | `DECK = 5.0` (flush-decked; hold is closed) |
    | tanker | 8.60 | 9.00 | 2.47 | `DECK = 8.6`, the lowest of her three deck levels |

    Two of those are judgement calls, not measurements, and are the first knobs if a storm run
    disagrees: the **trawlers' 1.75** (their stern ramp is open to the sea, so the lowest open
    interior surface is 3.4 m below the working deck — "lower = drier = safer" says 1.75, but if a
    wet ramp mouth is correct art, 3.5 is a one-field revert) and the **tanker's 0.38-ratio draft
    2.47**, the one hull where the ratio and the rig disagree — her painted boot line sits at
    z 3.25–3.95, so 3.60 is the rig's own answer.

    **The regime split this data creates, in plain terms.** Reducing the clamp at 40° elevation,
    a hull's zero-lift demand is `0.4257·halfBeam − 1.913·deck`; when that exceeds `−draft` the
    clamp binds even in a dead calm. The dragger (`−2.43`), packet and tanker keep an honest
    living waterline; the lobster (`+0.108`) is pinned at her marks, and the **dory (`+0.247`) and
    punt (`+0.268`) are the most-clamped hulls in the fleet** — their soles sit 6 cm above the
    keel, so they trade "semi-submerged" for "sitting ON the sea". That is the safe direction and
    the shipped lobster's accepted precedent, but there is no data cure: the real one is the
    per-face interior mask named above.

  Result: water still climbs the exterior planking with every wave, but the moment a crest would
  put water inside the bulwarks, the calibrated frame rides up exactly enough that it cannot.
  Per-hull looks follow the geometry honestly: the DRAGGER (real freeboard — 2.05 m deck over
  1.1 m draft) keeps her daily-sea waterline essentially clamp-free (her reference-sea demands
  measure ≈ 0) and wears a bounded band even in the gale; the LOBSTER — whose sole sits AT her
  design waterline — is pinned at her marks whenever the local sea could top them, so her share
  of the living waterline is the trough swing (the sea drops away, bares her planking, and
  returns to her marks). ⭐ **The per-face interior mask named here as "the known upgrade" is now
  BUILT and SUPERSEDES this whole clamp — see §24.1.** Displaced OFF there is no frame and no clamp
  (the A/B byte-identity contract holds); a silent wave field demands nothing and the clamp is
  inert.
  Proof: `HullWaterlineAcceptanceTests` — the per-point law, its worst-line term and the ramped
  safety pinned HEADLESS (CI-adjudicated) against an independent reconstruction over the packed
  reference field, plus the OFF states (deck height 0 / silent field) bit-exact; the GPU storm
  suite (reference wind ×2.2, sea state 1.0 — a full gale) pins BOARDED water (covered hull
  pixels disconnected from the bottom-contiguous waterline run) at SPECK LEVEL — ≤ 64 px, a
  1–2 px thin-rigging residue tolerance sitting 30–150× under the measured defect class
  (1,800–9,900 px of solid interior water) — for BOTH committed hulls at the storm's most
  dangerous instants (crests scanned at the root and four footprint offsets; a gale deliberately
  demands DRYNESS only — interior protection may occupy the whole freeboard there); the
  reference-sea production tests own the climb contract — the dragger's living daily band, the
  lobster's trough swing, speck-level boarding in daily seas (lobster measures exactly 0); and
  the unclamped control (deck height 0, the pre-fix state) must flood loudly or the metric
  proved nothing.
- **Deck corollary (phase-4 note):** while the sea is displaced, a deck occupant that wants to
  interleave with ITS hull must ride the hull's frame (parent under the hull renderer or apply the
  same registry frame) — a raw world-z≈0 deck renderer sits far NEARER than a calibrated hull.

### 24.1 The per-face interior mask — the sea is told what it may not draw on

**The clamp above hit its ceiling, in two directions at once** (owner playtest 2026-07-25, after the
H-term and frequency-scale fixes landed): *"when the bow faces south you see water at the stern,
also a lot of the boats ride very high in the water now with props not submerged."* Both are the
same limit. The clamp guards ground-lines only out to `WatertightHalfBeamMeters`, but a bow-on hull's
ground-lines span her half-LENGTH, so the stern lies outside the guarded band; and closing that gap
costs **+0.42 m (dory) to +2.50 m (side dragger)** of extra shove on every boat — which is the second
complaint, and is the same wall that "dry-docked the dragger" in the clamp's own lineage. A blunt
whole-hull z shove cannot keep a sole dry without also lifting the planking, the transom and the
propeller out of the water with it.

**So stop guessing the hull's reach and ask the GPU.** Each face of a baked hull now carries an
INTERIOR flag in `UV0.w`. A guard pass (`HHHullGuard`, a second pass on the facet shader riding the
SAME `vert`) rasterises the fleet into a one-channel `_HHHullGuardTex` with `ZWrite On / ZTest LEqual`
against **its own** depth buffer, so the surviving value at each pixel is the flag of the NEAREST hull
surface there. The displaced water's fragment then `discard`s where that reads interior — killing the
colour *and* the depth write, so the pixel keeps the hull's depth and the hull composes normally.

Per-pixel exact, orientation-free, and **no wave maths is duplicated anywhere** — which matters,
because a duplicated copy of the lift is precisely what caused the frequency-scale defect. The
exterior is left completely alone: the waterline climbs the planking truthfully at every heading, an
outboard's leg and prop stay wettable, and hulls float at their tuned resting draft because nothing
is shoving them nearer the camera. `IsoFacetHullRenderer` bypasses the clamp when the mask is on AND
that hull's mesh actually carries flags, so an un-rebaked hull keeps her clamp rather than silently
losing all protection.

**Why not a stencil** (the first design, rejected): `Stencil Ref` is per-PASS fixed state in ShaderLab
while "interior" is per-FACE; `SV_StencilRef` is SM5.1 and would burn the mobile port; and it was
never established that the Depth32 buffer even has stencil bits. **Why not `ZTest Equal`** on the
facet pass: after the water writes, `LEqual` already selects the identical fragment set — `Equal`
adds only a hard dependency on two separately-compiled vertex programs agreeing bit-for-bit, a
silent GPU-only failure (the boat vanishing in patches) that CI can never see.

**The classifier — "can the sea see it?"** A face is EXTERIOR iff it is frontmost at even one pixel
from even one direction at or below the horizon, all round. It reads no normal, no material and no
rig source, and each of those was measured false first: **normals do not survive mirroring** (on 7 of
11 hulls the majority of paired faces carry the shared winding, so half the planking would be
misclassified); material names do not separate (the dory's whole palette is `{wood, iron}`); `b <= -1`
includes the boot stripe and excludes every sole; an inset threshold is a continuum, not a split.
Two structural details are load-bearing: the raster is **two-phase** (a winner-takes-all pass loses
every coplanar decoration band to the plank beneath — 184 wrongly-interior faces on the dory alone),
and it **samples strictly below elevation 0** (see the ring's two fences immediately below).

⚠️ **The sampling ring is fenced on BOTH sides, for two different reasons.**

*Above 0* — at +1° an upward-facing deck becomes visible and leaks into the wettable set (18 dory /
18 lobster / 44 packet faces flipping), i.e. decks becoming floodable fleet-wide.

*At exactly 0* — the ray is **level**, and a level ray clears a low gunwale and lands on the **inner
planking of the far side**. Sheer curve makes that routine rather than a graze, since freeboard is
lowest amidships; one frontmost pixel then condemns the whole face. This shipped in the first mask
bake and the owner found it by eye (playtest 2026-07-26): *"it doesnt seem to affect the lower floor
deck though, now its just the interior walls of the boat"* — with the diagnosis attached, *"the waves
need to read on the exterior walls to give the submerged effect but the walls considered interior
need to not show any water shader."* It was wave-independent (unchanged at `WaveExaggeration = 0`),
never touched the sole (a level ray cannot hit an upward-facing floor — edge-on at 0, backfacing
below), and hit only the vertical interior surfaces, which is exactly the set a level ray can reach.

**Why every existing check passed it.** The cross-check below measures the *lowest* interior face,
which the sole satisfies on every hull — the metric is structurally blind to the walls above it. Same
shape as the clamp's post-mortem in §24: the test and the code agreed with each other and disagreed
with the game. Removing the ring is surgical, because every remaining elevation looks **upward** at
the hull and can only ever reach her outside; −8° is what actually decides the topsides. The
classifier asserts the fence rather than commenting it.

⚠️ **It is a GOLDEN MASTER, not a formula** — 5–30% of sea-band faces move under a doubling of the
azimuth count, so the sampling constants are committed data and a change to them is a deliberate
re-bake with re-measured pins.

**The evidence it is right.** The classifier's lowest interior face, from geometry alone, against the
deck heights measured independently by hand off the rigs' own `DECK` constants:

| hull | interior faces (0° ring → without) | lowest interior | deck line | Δ |
|---|---|---|---|---|
| dory | 116 → **134** /472 | 0.060 | 0.06 | **0.000** |
| punt | 138 → **156** /575 | 0.060 | 0.06 | **0.000** |
| console skiff | 126 → **150** /663 | 0.271 | 0.28 | −0.009 |
| sport skiff | 107 → **136** /621 | 0.271 | 0.28 | −0.009 |
| lobster boat | 135 → **167** /676 | 0.491 | 0.50 | −0.009 |
| cape islander | 95 → **122** /509 | 0.710 | 0.72 | −0.010 |
| side dragger | 163 → **194** /792 | 2.034 | 2.05 | −0.016 |
| stern trawler | 117 → **158** /793 | 1.750 | 1.75 | **0.000** |
| stern trawler mk2 | 121 → **188** /1210 | 1.750 | 1.75 | **0.000** |
| coastal packet | 178 → **197** /1254 | 4.731 | 5.00 | −0.269 ⚠ |
| tanker | 204 → **250** /1760 | 8.582 | 8.60 | −0.018 |

Ten of eleven within 18 mm, by two methods sharing no code and no input. The coastal packet is the
one outlier and is also the least stable hull under sampling perturbation — she is named in the guard
rather than hidden by a loose tolerance. Pinned by
`HullMeshFleetTests.EveryCommittedHullMesh_CarriesTheInteriorMaskAndAgreesWithItsDeckLine` and
`InteriorClassifier_SamplesStrictlyBelowTheHorizon`.

**Reading the walls re-bake (2026-07-26).** Every hull gained 18–67 protected faces and **every
lowest-interior height is bit-identical** across the change. That pairing is the whole proof: the
faces that flipped all sit *above* the sole (the interior walls), and none dropped toward the keel —
so no outer planking became interior and the waterline still climbs her exactly as before. The
failure mode this rules out is the opposite one named above: coarser sampling over-classifies, which
would have shown as a dry patch on the planking where the sea should be washing.

**The stern ramp stays wet** (owner ruling 2026-07-26: *"you can keep the ramp wet. its a cool
effect"*), and the same column proves it rather than promising it. A stern ramp cuts *down* from the
deck toward the water, so its floor spans heights below the deck line; if any of it had flipped to
interior, the trawlers' lowest-interior would have fallen below 1.750. Both are still pinned exactly
at 1.750, so the ramp mouth is still exterior. This closes the open §24.1 question — no `DECK = 3.5`
move, no rig change.

### 24.2 The rail — the sea has a LEVEL

Removing the level ray fixed the walls and nothing else, and the next playtest found the next
instance: *"stern washboards are still being covered"*, then *"some in the bow still show, some of
the elevated decks on bow show it, some of the larger vessels show it on what looks like deck."* The
owner named the real problem rather than the instances: **"fixing one surface at a time feels
tedious, there must be a better solution, like defining the exterior walls of a boat or something."**
He was right, and visibility was the wrong primitive all along.

**Light reaches places water cannot.** It enters through the gap over a gunwale. It falls on the
UNDERSIDE of an overhanging washboard — which rides the sheer outside the station line — and the
classifier then wets its *top*, because `Raster` takes `Mathf.Abs(area)` and has no idea which side
of a face it is looking at. It cannot be given one either: winding does not survive mirroring on 7 of
the 11 hulls, which is why normals were rejected in the first place. Every one of these is a separate
patch under a visibility rule.

**Water is not light: it arrives from outside and it has a level it cannot climb above.** So the rule
gains a second half — a face is EXTERIOR iff the sea can *see* it **and** the sea can *rise* to it.
`RigMeshInteriorClassifier.DeriveRailHeight` traces the sheer station by station (the highest vertex
still out at that station's own half-beam, so cabins and consoles are excluded by geometry rather
than by name) and takes a low percentile, because water enters where the sheer is lowest. Anything
lying wholly above that is out of reach whichever way it faces. **No sidedness required** — the level
does the work that winding could not.

| hull | rail | deck | interior (visibility → +rail) | lowest interior |
|---|---|---|---|---|
| dory | 0.460 | 0.06 | 134 → **203** /472 | 0.060 |
| punt | 0.347 | 0.06 | 156 → **335** /575 | 0.060 |
| console skiff | 0.607 | 0.28 | 150 → **336** /663 | 0.271 |
| sport skiff | 0.622 | 0.28 | 136 → **323** /621 | 0.271 |
| cape islander | 1.403 | 0.72 | 122 → **277** /509 | 0.710 |
| lobster boat | 1.173 | 0.50 | 167 → **410** /676 | 0.491 |
| side dragger | 2.600 | 2.05 | 194 → **533** /792 | 2.034 |
| stern trawler | 3.500 | 1.75 | 158 → **610** /793 | 1.750 |
| stern trawler mk2 | 4.550 | 1.75 | 188 → **670** /1210 | 1.750 |
| coastal packet | 5.007 | 5.00 | 197 → **1011** /1254 | 4.731 |
| tanker | 8.600 | 8.60 | 250 → **1475** /1760 | 8.582 |

**Every rail clears its deck line** (pinned by `HullRailHeightTests.EveryHullsRail_SitsAboveHerDeck-
Line`); a rail at or below the deck would mean the derivation had lost the hull side. **Every
lowest-interior is unchanged**, so the independent deck-height cross-check survives the rewrite
untouched. And the derivation recovered real structure nobody fed it: the stern trawler's rail landed
at exactly **3.500**, the shelter-deck height §24.1 had previously guessed at by hand.

The change is **monotone** — it only ever removes wettable faces — so it cannot introduce flooding
anywhere. The only way it can be wrong is by drying something that should be wet, which is the
failure direction this document has always preferred.

⚠️ **The accepted cost (owner-accepted in advance).** A level cuts both ways: the sea also stops
drawing on her OUTSIDE above the rail, so she no longer takes green water over the topsides in a
heavy sea. That was judged the right trade, because a boat that read as swamped was the defect being
removed. If it ever reads as too tame, the knob is `RigMeshInteriorClassifier.RailPercentile` — and
raising it is a deliberate re-bake, not a tweak.

**Accepted artefact:** the mask is binary and depth-blind, so a crest genuinely between camera and
boat that overlaps her cockpit leaves an interior-shaped island of dry boat. No existing metric can
see it — the storm suite counts water-over-hull and this is hull-over-water, so it reads as MORE hull
and every assert passes. Owner verdict pending.

**Rollback:** one serialized bool, `IsoFacetHullFeature._interiorMask`. Off ⇒ no guard pass, no
discard, and the whole-hull clamp resumes — exactly the shipped behaviour, with no data edits.

**The waterline composition — draw order IS the waterline.** The water pass now records BEFORE the
facet/deck passes (`IsoFacetHullFeature`). Hull fragments below the lifted surface fail the shared
z-test and never enter the facet MRT; the resolved hull texture holds only the EMERGENT hull, so
the hull overlay (sorted above the sea, as boats always were) composes planking only where it is
truly above water, and the WaterOverlay (at the flat sprite's slot, under every boat) shows the
sea where the submerged planking used to be. Water pixels behind a hull stay in the water target
and are simply covered in-scene by the hull overlay's sort. The keyline resolve is untouched: it
floods the emergent silhouette, so **the hull outline follows the waterline and reads OVER the
water** — the sprite fleet's ink-over-water convention at the flat waterline, kept.

⚠️ **The composing WINDOW has to travel with the boat — the second half of the 2026-07-25
"semi submerged" defect, and it is not a z-test bug at all.** A mesh hull's only in-scene face is
the `HullOverlay` quad, and its shader is a 1:1 screen-space `Load()` that exists ONLY where that
quad rasterises: a hull pixel outside the quad is never composed, and what shows there is whatever
sorts beneath — the WaterOverlay, which covers the whole sea rect under every boat. The quad is the
rig CELL rect (+1 px for the keyline), baked once and parented at the un-heaved root. That was
sound while `HeavePixels` carried only the rig's own rock, which is an animation INSIDE the cell
(the rig subtracts it from screen y after projecting, so it clips at the cell edge too — matching
that is the golden master) and runs 1.0–1.6 px across the fleet, well inside the authored margin.
Phase 3 step 2 then began pushing the displaced ride through the same channel in metres ×
PxPerMetre — **20–100× that budget**. On a crest the hull's image slid up out of a window that
stayed behind, her top band was dropped, and the sea drew through the gap: a hard horizontal cut
that reads exactly like a swamped boat. On the dory (cell 156 px, pivot 88 from the top) the
headroom is ~21 px ≈ 0.65 m against a reference-sea crest ride of ~1.4 m.

The fix separates the two, because they are physically different things wearing the same units:
the Core seam gains `IHullMeshRenderer.RidePixels` — *how much of `HeavePixels` is world ride
rather than rig rock* — which `MeshHullDriver` reports alongside the unchanged total, and
`IsoFacetHullRenderer.ApplyPose` translates the overlay quad by. The rock keeps clipping at the
cell as the rig does; the boat moving through the world carries her window with her. Y only, never
the calibrated z (meaningless to an in-scene quad under the ortho camera, and large enough to throw
it out of frame). Ride 0 ⇒ window at localPosition 0 ⇒ byte-identical to before, so the flat-sea
A/B contract holds unchanged. Note the interaction the two defects had: both worsen with sea state,
so they presented as one symptom, and the acceptance suite could see neither — it pins
`HeavePixels = 0` and builds its own screen-sized water overlay.

**Heave honesty (phase 3 step 2 — SHIPPED): boats ride the sea they are drawn on.** While the
displaced sea is active, every hull's vertical ride is the same displaced-height rule the surface
lifts with: `ShoreFadeMath.DisplacedHeight(h, stillDepth, band, exaggeration)`, where `h` is the
one wave sample `BoatWaveMotion` already rocks on (the ONE-SEA rule), `stillDepth` is the game's
one depth rule (`BoatCrossing.DepthAt` — open water reads +∞ ⇒ fade 1), and
exaggeration + band are the ACTIVE surface's own per-tick effective values, published through the
Core seam `DisplacedSea` (`Core/Environment/DisplacedSea.cs`) — never a per-consumer config read,
so boat and sea cannot disagree even mid-tune (the surface re-reads `GameConfig.DisplacedWater`
and re-publishes every ~8 Hz tick). Delivery differs by hull kind, agreement doesn't:

- **Mesh hulls** take the ride through the presenter seam
  (`IBoatHullPresenter.SetDisplacedHeaveMeters` → `MeshHullDriver`), which folds
  `(ride − restingDraft)` into the renderer's heave-pixels channel — so the screen lift and the
  calibrated waterline z (`HullDepthBias`'s heave term, above) move together by construction and
  the waterline stays truthful for free. **The resting draft** sinks the keel-origin rig
  (rig z = 0 is the KEEL BOTTOM) to a design waterline: per-hull data,
  `HullMeshDef.RestingDraftMeters` — a GAME-SIDE field the baker never writes (it survives
  re-bakes; the natural long-term home is a waterline symbol in the rig's gameplay sidecar —
  migrate when the export contract grows one). Lobster boat 0.5 m (the spike's own probe framing:
  `spike/3d-water` `Spike3dWaterMenu.cs`, "sunk half a metre of draft"); side dragger 1.1 m (the
  same ≈0.38 visual-to-gameplay-draught ratio applied to her 2.9 m `DraughtMeters`). The draft
  applies only while the displaced sea is active. The expedition yacht 120 and motor yacht 84 instead
  keep their rigs' real drafts (2.74 m and 1.80 m), with gameplay draught rounded to 0.05 m;
  `FleetHullDefLadderTests.RigDraftYachts` names this clause and holds both fields to those numbers.
- **Sprite hulls** (the dory's rock-grid path and the legacy transform path alike) ride the same
  displaced height as a plain screen-vertical lift of the visual — no waterline clipping to keep
  honest, just the same sea under the whole fleet. The legacy path's bob cap deliberately does
  NOT apply to the ride (never re-scale one consumer alone).
- **The A/B contract extends to boats:** displaced OFF clears the seam — no ride, no draft, and
  every hull's pose is byte-identical to the pre-phase-3 flat-water render
  (`SharedHeaveTests` / `SharedHeavePlayTests` pin the whole law).

**RULED and shipped — seakeeping FORCES read the displaced height (SEE==FEEL).** The owner
closed the ADR's open question on 2026-07-23, verbatim: **"Yes seas push should match"** —
overriding the keep-sim-true recommendation previously on file (his call, deliberate). While the
displaced sea is active, every height-scaled seakeeping force term (the wave push + the wave yaw
torque, both linear in the field's amplitude via its slope) is multiplied by
`SeakeepingForcesMath.DisplacedForceScale` = the surface's **published** exaggeration ×
`ShoreFadeMath.Fade01(depth, band)` — the same wave sample, the same factor the vertex stage and
the visual ride use, read from the Core `DisplacedSea` seam (never a per-consumer config read).
Boats now *feel* calm water inside the shore-fade band and *feel* the ×exaggeration drama
offshore — the sea's push matches what the player sees, and `GameConfig.WaveExaggeration`
deliberately becomes a handling dial as well as a readability one. Displaced OFF the scale is
exactly 1: forces read the raw sim height byte-identically — the A/B contract extends to
physics. Design consequence accepted with the ruling: while the dev A/B toggle exists, handling
depends on a presentation toggle; once the displaced sea ships as the default that distinction
collapses. Laws pinned by `SeeEqualsFeelForcesTests` (EditMode: OFF byte-identity, open-water
×exaggeration, shore-fade parity, linearity in the published exaggeration, and the
output-scaling ≡ displaced-field-read equivalence) and `SeeEqualsFeelForcesPlayTests` (PlayMode:
an adrift hull's push stills at published exaggeration 0, hardens at 2, and returns exactly when
the seam clears — deterministic scripted clock).

**Proof** (`HullWaterlineAcceptanceTests`, the IsoFacetUrpPassTests pattern — production path via
`Camera.Render()`, Null-Device-gated for CI; measured RTX 4060 / D3D12 2026-07-23 and pinned): a
CI-safe headless pin that `HullDepthBias` is the water's vertex depth and reduces to heights at
the contact line; the GPU acceptance rendering the lobster hull beam-on in the reference sea at
its deterministic trough/crest instants (found by scan, not authored: h −1.046 m / +0.950 m) —
the trough leaves the planking bone dry (0 covered px), the crest puts a bottom-contiguous
covered run up the planking in EVERY measured column (median 10 px, p90 13 px, 8,719 submerged
px, keyline riding the cut; bars 6/10 px), nothing is ever covered in the silhouette's top 40 %
(wheelhouse/mast country), and turning the sea OFF restores today's render with 0 differing
pixels; and the sabotage — flip the sign of the water's `_WaterIsoDepth` height term (a lifted
crest steps farther instead of nearer) and the crest goes bone dry (median run 0). Harness traps
honoured: fresh material (never Water.mat's baked height map), `_USE_HEIGHTTEX` off AND a black
height texture, plain `LEqual` through the render-graph camera path (no hand-rolled reversed-Z),
shader warm-up before measuring. The test can dump its three adjudicated frames as PNGs
(`HH_WATERLINE_DUMP=<dir>`) for a human eye on a red run.

### 24.3 Sidedness — the inner strake, and why a face's two sides are two different surfaces

The rail retired the over-the-lip family, and the next playtest found the survivor: *"its still on
the console walls, in the cape islander its at the wall intersection with the floor"* — mainly the
interior wall boards (console vertical wall sections), the upper bow interior, the rear washboards.
The rigs model a separate **inner skin** (`skin(side,u,frac,inset)`; dory `TH = 0.035`, console
`0.045`, cape `0.05`), inset by `TH` at the sheer and narrowing toward the floor. From in under the
covering board, a below-horizon ray **genuinely reaches its BACK** — this is not a sampling
artefact: raising the raster from 16 to 96 px/m (62.5 → 10.4 mm) changed the console and cape by
exactly **0 faces**, at 836 s of classify time. But the surface the player looks at is its FRONT.
One face, two sides, two different relationships to the sea — and a face-level flag cannot say both.

**So the classification is per SIDE** (`RigMeshInteriorClassifier.ClassifySides`): each side of a
face is exterior iff the sea can see THAT side and can rise to the face (the rail caps both sides).
`UV0.w` becomes a side code — `0` exterior both sides (and every pre-mask bake / every fitting),
`1` interior both sides, `2` interior on the FRONT only, `3` interior on the BACK only — and the
guard pass decodes which side the camera is rendering before writing the mask.

⚠️ **This is NOT the sidedness that was rejected when normals were tried as a classifier.** That
attempt needed the normal to point OUTWARD — an orientation claim mirroring breaks on 7 of the 11
hulls (mirror twins share winding, so one twin's normal points into the boat). Here the first-three-
vertex normal is only a **LABEL** telling a face's two sides apart, and it does not matter which
side it lands on: the classifier sorts a view into front/back by `sign(dot(faceNormal, eye))`, and
the guard vertex stage recomputes the same quantity in world space
(`sign(dot(worldNormal, towardCamera))`, third row of the view matrix) — the object matrix is
orthogonal (rotation × the deliberate det −1 mirror), and **orthogonal maps preserve dot products**,
so bake and render agree face by face however the mirroring fell. `SV_IsFrontFace` was deliberately
NOT used: its winding convention would have to survive the reflection and the shared-winding twins,
which is exactly the parity minefield the label sidesteps.

| hull | fully interior (= old interior) | front-dry (code 2) | back-dry (code 3) |
|---|---|---|---|
| dory | 203/472 | 83 | 117 |
| punt | 335/575 | 62 | 93 |
| console skiff | 336/663 | **90** | 134 |
| sport skiff | 323/621 | 93 | 129 |
| cape islander | 277/509 | **49** | 104 |
| lobster boat | 410/676 | 66 | 117 |
| side dragger | 533/792 | 54 | 110 |
| stern trawler | 610/793 | 13 | 66 |
| stern trawler mk2 | 670/1210 | 196 | 170 |
| coastal packet | 1011/1254 | 49 | 89 |
| tanker | 1475/1760 | 9 | 107 |

(⚠️ Superseded one revision later: §24.4 moves the rail test from the face to the HIT and re-bakes
every count in this table. The fully-interior *heights* are unchanged there too.)

**The golden master survives untouched by construction.** "Fully interior" (code 1 — the sea reaches
neither side) is exactly the set the side-blind classifier produced, so every fully-interior count
and every lowest-fully-interior height above is **identical to the §24.2 table**, and the deck-line
cross-check re-pins nothing. The change is again **monotone**: codes 2/3 only ever dry a side that
was previously wettable (the sea's own reachable side stays wet), so it cannot introduce flooding.
The bolded numbers are the cure for the reported defect: the console's and cape's inner strakes are
front-dry, so the wall the player looks at no longer takes the sea, while its outboard back — where
the water genuinely laps under the covering board — stays honest. Guards:
`HullMeshFleetTests.EveryCommittedHullMesh_CarriesPerSideInteriorCodes` (every hull has one-sided
faces; console + cape specifically carry code-2 faces), and the fully-interior cross-check now
filters to code 1. Rollback unchanged: `IsoFacetHullFeature._interiorMask` off ⇒ no guard pass at
all; a pre-sidedness mesh (0/1 only) renders exactly as before through the new shader.

### 24.4 The rail belongs to the HIT, not the face — the wall that straddles it

Sidedness cured the inner strake and the owner's next look found what it had not (2026-07-27,
screenshots): *"on dory it seems to be just the lowest hull interior boards, not the deck, same
situation for the punt, centre console boats it seems to be the centre console walls themselves,
then the cape islander/lobster boat it seems to be the stern interior wall."*

The console wall and the stern bulkhead are the same shape of thing: **a surface standing up inside
the boat, straddling the rail.** Its base sits on the deck — below the rail — so §24.2's cap, which
only retires faces lying *wholly* above the rail, never fired on it. Yet the only pixels of it the
sea can see are the ones a shallow ray reaches by clearing a low stretch of gunwale, and geometry
forces those to lie at or above that sheer: the ray descends as it travels outward, so its crossing
of the hull side is always *lower* than what it lands on inside. Water at its level cannot make that
entry. The face was condemned by a hit the sea could never have made.

**So the level applies per HIT, not per face.** A visible pixel counts as sea-reachable only if the
hit point's own height is below the rail — evaluated inside the raster, on the interpolated model
height, in the same test that already checks frontmost-ness. This **subsumes** the whole-face cap (a
face wholly above the rail has no below-rail pixel to be seen at, so it still classifies interior)
and retires the over-the-gunwale-entry family with it. A face is now exterior iff **some point of it
that the sea can see is also a point the sea can reach.**

⚠️ **The exact gate in front of the interpolated one is load-bearing, not defensive.** A barycentric
sum of three corner heights can land a hair *below* the minimum corner, and the tanker's and
trawler's decks sit bit-exactly AT their rails (8.600 / 3.500). Without a corner-exact
`min(z) < railZ` pre-test, FP jitter marked **13 tanker and 2 trawler** exactly-at-rail faces
wettable — a measured regression against the previous bake, caught by the counts, not by a test.
Corner comparison is exact; interpolation is not.

| hull | fully interior (§24.3 → §24.4) | front-dry | back-dry | lowest fully-interior |
|---|---|---|---|---|
| dory | 203 → **211** /472 | 81 | 115 | 0.060 |
| punt | 335 → **337** /575 | 65 | 96 | 0.060 |
| console skiff | 336 → **372** /663 | 87 | 126 | 0.271 |
| sport skiff | 323 → **357** /621 | 88 | 124 | 0.271 |
| cape islander | 277 → **298** /509 | 52 | 95 | 0.710 |
| lobster boat | 410 → **426** /676 | 68 | 111 | 0.491 |
| side dragger | 533 → **583** /792 | 49 | 94 | 2.034 |
| stern trawler | 610 → **626** /793 | 14 | 67 | 1.750 |
| stern trawler mk2 | 670 → **719** /1210 | 186 | 169 | 1.750 |
| coastal packet | 1011 → **1029** /1254 | 41 | 82 | 4.731 |
| tanker | 1475 → **1481** /1760 | 6 | 104 | 8.582 |

Every hull gains interior faces (+2 to +50 — the standing walls joining), and **every
lowest-fully-interior is unchanged from §24.2 and §24.3**, so the hand-measured deck-line
cross-check survives its third rewrite untouched. Monotone again: moving the level test from the
face to the hit can only *withdraw* wettable evidence, never add it, so no bake this rule produces
can flood something a previous one kept dry.

**Still open, and NOT this mask's to fix:** the dory's and punt's lowest interior boards. Those two
have no standing wall — geometry says an over-gunwale ray can only land *above* the entry sheer —
and the owner reported in the same breath that *"a lot of the boats seem to be sitting very low …
nearly submerged."* A hull riding too deep loses the shared z-test to the drawn sea, so her lower
interior fragments never enter the facet MRT and the flat sea sprite shows through from underneath.
No interior mask can intercept that; it is a DRAFT/ride problem (`HullMeshDef.RestingDraftMeters`
and the §24 ride law), banked by the owner for its own session — **that session is §24.5**. Triage
rule: a classifier miss is a whole face wet regardless of sea state and unchanged at
`WaveExaggeration = 0`; a draft flood rides up and down with the swell and hugs the lowest surfaces.

### 24.5 The settle level — a metre of sink is not a metre of waterline

Owner playtest 2026-08-07: *"the hulls of most boats do not tend to stay at the waterline level, its
normal in waves for them to bounce and heave out of the water, but generally they should level out at
the boats water line."* The bounce is **wanted and untouched** (ADR 0018 B2.5 loft, and he said so in
the same sentence). The defect is the MEAN level, and there were two independent causes.

**(1) The iso projection gain.** Both objects move by a plain world +Y translation — the water's
vertex stage does `ws.y += lift`, the hull's frame does `HeavePixels / PxPerMetre` — but they are
*compared* through the calibrated iso-depth convention, and depth and screen-y foreshorten
differently. Taking §24's own z-test at the root line (`ry = 0`) with the honest, unclamped
`zHeave = H`:

```
water covers a face at rig height r  ⟺  r·(cos²E + sinE) < L·(cosE + sinE) − H·sinE − H·cosE
⇒  the drawn waterline sits at   r_wl = (L − H) · (cosE + sinE) / (cos²E + sinE)
```

`(L − H)` is exactly the sink the driver applied, so **the sea climbs 1.14574 rig-metres of planking
per metre of sink** at the fleet's 40° bake. `MeshHullDriver` applied `RestingDraftMeters` raw, so
every mesh hull floated **14.57 % deeper than her own data claimed** — a constant, not a wobble, so no
amount of heave averages it out:

| hull | datum W (m) | drawn before (m) | error | applied sink now (m) |
|---|---|---|---|---|
| dory | 0.11 | 0.126 | +16 mm | 0.096 |
| punt / sport skiff | 0.19 | 0.218 | +28 mm | 0.166 |
| console skiff | 0.21 | 0.241 | +31 mm | 0.183 |
| lobster boat | 0.50 | 0.573 | +73 mm | 0.436 |
| cape islander | 0.53 | 0.607 | +77 mm | 0.463 |
| side dragger | 1.10 | 1.260 | +160 mm | 0.960 |
| stern trawler | 1.60 | 1.833 | +233 mm | 1.397 |
| stern trawler mk2 | 1.63 | 1.868 | +238 mm | 1.423 |
| coastal packet | 1.90 | 2.177 | +277 mm | 1.658 |
| tanker | 2.47 | 2.830 | +360 mm | 2.156 |

`Boats/HullSettleMath.cs` inverts the projection: `AppliedSinkMeters(W, E) = W / IsoWaterlineGain(E)`,
with the gain **derived from the def's own `ElevationDeg`** — an art fact the baker writes, so a rig
baked at a different elevation is right for free and there is no magic number (rule 6). The gain is
well-conditioned across `[0°, 90°]` (denominator ≥ 1, exactly 1 at both ends; the gain peaks at
≈1.2257 near 63°) and returns exactly 1 at a degenerate side-on or plan bake. `W = 0` sinks by exactly
0, which is what keeps every sprite compass byte-identical.

**Why every test stayed green through it:** `SharedHeaveTests` and `SharedHeavePlayTests` both pinned
`heave = (ride − draft)·px` — the line against itself. Nothing measured the waterline the sea actually
draws. The suites now derive the sink from `HullSettleMath` and assert the *drawn* waterline against
the datum, and `HullWaterlineSettleTests` re-derives the gain from §24's inequality by **bisection**
rather than restating the formula, so the C# and the thing that draws cannot agree by construction.

**(2) The hull rode a phase-decorrelated sea** — see the ⚠️⚠️ block in §16.1. A flotation datum is
meaningless if the hull is heaving on a different instant of the sea from the one drawn around her;
the `SharedWaveField` seam closes it, and this section's data fix only becomes visible once it is.

**The datum is DATA, on all fourteen hull visuals.** `HullMeshDef.RestingDraftMeters` is the design
waterline for the thirteen mesh visuals (eleven distinct meshes — the punts and the sport skiffs share
one); `BoatVisualDef.DesignWaterlineMeters` (append-only, default 0) carries it for the sprite
`FishingBoat`, whose compass is already drawn at its waterline. `BoatVisualDef.ResolveDesignWaterlineMeters()`
is the ONE place the precedence lives, and it follows the skinner's own gate (a usable `HullMesh`
wins), so the sink is always taken from the hull the player is looking at. The values themselves are
unchanged and remain the owner's to tune — raising one number floats that hull deeper.

⚠️ **The sink is applied in two places, once each, and that split is load-bearing.**
`MeshHullDriver` applies it as it folds the ride into the heave-pixels channel — a mesh hull with no
`BoatWaveMotion` wired at all must still sit at her waterline, which `SharedHeaveTests` pins —
and `BoatWaveMotion` applies it on the sprite transform paths. `IBoatHullPresenter.SetDisplacedHeaveMeters`
therefore carries the **sea's lift**, never a settled ride: sinking it on the way in would sink a mesh
hull twice.

**(3) A THIRD cause was found, measured, and deliberately left to #414.** B2.5's heave chase is
asymmetric on purpose: downward acceleration capped at g (so she unweights and falls off a sharpened
crest — the owner asked for it, twice) while buoyancy upward is uncapped and a hard band stops her
ever riding below the surface. A one-sided constraint set carries a DC bias. Swept over the sea-state
axis on the shipped tuning (lobster datum 0.5 m, 30 s per case, exaggeration 1.6, freqScale 2.8; the
numbers are pinned on `HullWaterlineSettleTests`'s TestCases):

| sea state | median drawn waterline | mean bias | airborne |
|---|---|---|---|
| 0.30 (below the storm band) | 0.500 m | +0 mm | 0 % |
| 0.50 | 0.500 m | +0 mm | 0 % |
| 0.70 | 0.499 m | −20 mm (0.7 px) | 0 % |
| 1.00 (storm ceiling) | **0.421 m** | **−472 mm** | **27.3 %** |

Below the storm band the filter is the exact passthrough, so the settle law is bit-exact. Through a
fresh breeze the residual is sub-pixel. **Only at the storm ceiling does it bite**: the level she is
at more often than not sits 79 mm (2.5 px) high, and the 27 % airborne tail drags the *mean* to
472 mm. The owner's report was a work skiff turning at speed, not a gale, so causes (1) and (2) cover
what he saw — but a gale currently does not level out at her waterline, and the lever is
`StormRockMath.StepHeaveWeight`, not this section. Two candidate fixes, neither taken here because
both change #414's owner-tuned feel: **gate the free-fall cap on being AIRBORNE** (a floating hull in
green water genuinely can be driven down faster than g; "obey gravity" is a statement about a body in
air), or **low-pass the chase target over the hull's own waterplane length** (she is currently riding
waves shorter than herself as if she were a point — at freqScale 2.8 the dominant train is 5.7 m under
a 4.9 m dory, which is what makes the surface accelerate at 2.5 g beneath her).

⚠️ The MEDIAN is what carries the guarantee in the tests, not the mean: the loft is a fat one-sided
tail by design, and a mean lets wanted behaviour argue about where the hull floats.

## 25. Sea-state band scaling + dispersion — the octaves stop sliding over each other (ADR 0027 #4 + #9)

The two items land together — the ADR is explicit that building #4 without #9 leaves waves that grow
longer but do not speed up. Both default **OFF = today's fixed wavelengths and hand-set speeds
EXACTLY** (bit-for-bit passthrough: the frequency factor divides by exactly 1.0 at response 0, the
dispersion blend is a lerp whose 0 endpoint is the legacy value, and a zero shoal shift adds
exactly 0). C# twin: `WaterDispersion` — `BandFrequencyFactor` / `DeepPhaseSpeed` / `PhaseSpeed` /
`BandSpeed` / `SwellPhaseRate` / `ShoalShift`, mirrored one-for-one by the shader's `BandFreq` /
`Dispersion*` helpers — **change one, change BOTH in the same PR** (`WaterDispersionTests` pins the
laws headless, including the bit-exact passthrough).

### 25.1 #4 — band wavelengths scale with sea state

Real seas grow in **wavelength** as they build, not only in amplitude; the visual octaves' spatial
frequencies were fixed, so a storm read as the same-sized water moving harder. Every band read of
`_NoiseScale` / `_WindChopScale` / `_CrossSwellScale` (and the legacy `_OceanSwellScale` band) now
goes through `BandFreq(scale) = scale / (1 + _BandScaleResponse · _Chop)` — wavelength grows
linearly in the already-pushed sea state (`_Chop` is sim-pushed; read, never authored — §12.1).
**One uniform, one meaning:** every visual consumer of each scaled uniform applies the same law —
the untile warp fields, the spec normal-tilt read and the whitecap blob scale all coarsen with the
same growing sea. Two reads are deliberately excluded, with reasons stated where they live:

- **the depth-read warp** (`worldXY * _NoiseScale + 7.3` feeding `SeabedElevation` → `depth` →
  `clip()`): scaling it would move where the gameplay waterline shimmers — Tier A must never touch
  the height read/clip (rule 5);
- **the wave-field `freqScale` mapping** (`_OceanSwellScale / 0.025` in the fragment, the displaced
  vertex stage, and `DisplacedWaterSurface.PublishIsoDepthFrame`): the trains already carry the
  wavelength-growth law at the sim level (`WaveMath.TrainsFrom`, `DominantWavelengthPerWindSpeed`),
  so scaling the mapping would double-apply it — and it moves drawn geometry the interior-mask /
  watertight-clamp stack guards (the `_OceanSwellScale` incident, 2026-07-25). All three freqScale
  computations remain textually identical to each other, so hull and water cannot disagree.

### 25.2 #9 — band speeds derived from wavelength (dispersion)

Each octave carried an independent hand-tuned speed with no relation to its wavelength — and the
legacy set is **anti-dispersive** (the 40 m swell band's 0.72 m/s world speed is a fraction of what
dispersion gives it relative to the 1.4 m chop's 0.09 m/s) — a large part of why the multi-scale sea
read as stacked layers sliding over each other. Each band's wavelength is `λ = 1/BandFreq(scale)`
(the noise cell size in metres; for the legacy swell band it is the literal sine wavelength). Speeds
blend from the legacy value toward `bandMult × √(gλ/2π)` by the master `_DispersionScale`; the
per-band multipliers keep the owner's art direction (rule 6), and their 0.06 default **anchors the
wind-chop band on its legacy 0.09 m/s at full dispersion** so the master re-ties the slower bands to
physics around an unchanged fastest band. Octave A's scroll is `_Flow` — the tidal current, not a
wave phase speed — so #9 leaves it alone. The trains need nothing: `WaveTrain.PhaseSpeed` has been
the dispersion relation since ADR 0018 ("speed is never free").

**Shallow water — why the scroll rate stays depth-uniform and the shoal enters as a bounded static
drift.** A per-pixel depth-dependent scroll RATE on an absolute-world-coordinate band accumulates
unbounded domain shear (the pattern offset between two depths differs by `Δc·t`; on the legacy swell
band that is ~26× the base wavenumber of spurious frequency after 600 s over a typical shoal — a
shimmer/spiral generator at every shoreline). The stable equivalent ships instead:
`DispersionShoalShift = saturate(s) · bunch · λ · (1 − c(λ,d)/c_deep)` — a **bounded** (≤ bunch·λ),
**static** drift along the band's travel direction, keyed to the full finite-depth relation
`c = √(gλ/2π · tanh(2πd/λ))` off the **same read-only depth** every other layer consumes. Where the
drift's along-travel gradient compresses the domain by a factor m, the band's local wavelength AND
its apparent phase speed both drop by m — waves genuinely **slow and bunch approaching shore**, with
zero time-accumulating artefacts. The octaves read one guarded, still (unwarped) seabed sample for
it (free at the defaults). `_ShorewardBias` (§5.12) is untouched — whether #9 subsumes part of it is
an open question to be **measured later**, per the ADR.

### 25.3 Tunables (rule 6; all default to today's exact look)

| Property | Default | Effect |
|---|---|---|
| `_BandScaleResponse` | `0` (**OFF**) | Wavelength growth per unit sea state (λ_eff = λ·(1 + r·_Chop)). |
| `_DispersionScale` | `0` (**OFF**) | 0 = today's hand-set speeds exactly; 1 = fully wavelength-derived. The master. |
| `_DispersionChopMult` | `0.06` | Feel multiplier, wind-chop band (default anchors it on its legacy 0.09 m/s). |
| `_DispersionCrossMult` | `0.06` | Feel multiplier, cross-swell band. |
| `_DispersionSwellMult` | `0.06` | Feel multiplier, legacy ocean-swell band (native-rate blend — scale 0 keeps 0.018 bit-for-bit). |
| `_DispersionShoalBunch` | `1` | Shoal drift bound, × wavelength at zero depth (bunches + slows wavefronts near shore). |

None of the six is mood-eased (no `MoodFloatNames` entry — no double-drive); whether
`_BandScaleResponse` / `_DispersionScale` should be is an open question for the owner. The see/feel
gap this opens (drawn octaves speed-scaled, the ride unchanged) is accepted and explicit for P1 —
the promotion into the field is P2, gated on an ADR 0018 amendment.

## 26. Object reflections — a filtered renderer list into an RT, wave-warped (ADR 0027 #8)

**R3 mesh path (2026-10-01; shipped default ON from 2026-11-21):** [Hull mesh reflections](hull-reflection-mesh.md)
adds a bounded physical-height reflected draw of current hull/leaf/fitting/figure meshes,
with retained submerged colourless depth occlusion. The legacy hull overlay below never drew
in the game: it records before the hull keyline resolve that publishes `_HHHullScreenTex`,
and the render graph rebinds that global to black after each graph (measured and pinned, see
the linked page). Water look assets and lookup are unchanged.


Boats, wharf structures and bankside trees **reflect in the water**. This is the project's first render
target in the water path, and it reopens a settled rejection — so both halves are recorded here.

### 26.1 Why ADR 0010 addendum 8 was reopened

That addendum rejected reflections on a **fact about the codebase**, not a matter of taste: a reflection
pass "would need a second camera + render target wired into the 2D URP renderer (**unverifiable here**)
and a second draw of the scene."

Both clauses stopped being true. **ADR 0022 phase 3 shipped `IsoFacetHullFeature`** — a working
RenderGraph injection into the 2D renderer, registered in `Renderer2D.asset`, with per-camera
`RTHandle`s, LightMode-filtered renderer lists and an explicit zero-cost-when-idle contract, under test.
The wiring is in the repo. And the cost is not a second scene draw: it is **one filtered list of
near-water objects**. A new fact is the only thing that justifies reopening an ADR; this is one.

What is **still** rejected, unchanged: a planar reflection camera re-drawing the scene (the cost verdict
was right), screen-space reflections (the 2D renderer has no depth/normals to march, and a boat's
reflection would pop at the screen edge), and per-object mirrored duplicates (no single place to warp by
the wave field, and it doubles renderer count and sorting complexity).

### 26.2 The pass — a fourth renderer list

`HHReflect` joins the existing recording in `IsoFacetHullFeature`, beside the facet MRT, the deck list
and the displaced water:

- **One `ARGBHalf` target** per camera (`_HHReflectTex`), at camera render resolution, **point**-filtered.
  Half float for the same reason `_HHWaterScreenTex` is: a night-lit source writes its colour
  **pre-compensated** for the day/night multiply (far above 1), and an 8-bit target would clamp it.
- **No depth buffer, no interior mask, no self-occlusion** — the flat mirrored silhouette §26.6 found
  sufficient. Premultiplied blending (`One OneMinusSrcAlpha`) inside the pass means overlapping
  reflectors composite in one target with no sorting contract.
- **Zero cost when idle**, and that is also this feature's *passthrough proof*: with no live
  `ReflectiveObject` the registry count is 0, `AddRenderPasses` enqueues nothing, and there is no
  "reflections off" branch to keep byte-identical — only an absent pass.

### 26.3 The mirror axis is the ground-contact pivot — and it must be PUBLISHED

A reflection is the source reflected in the plane it stands on. ADR 0026 already settled that a rig's
pivot **is** its ground contact, so the axis needs no new convention: `y' = 2·pivotY − y`, in the vertex
stage. For a mesh hull the same formula runs against the ADR 0023 calibrated iso-depth waterplane.

> 🔴 **`unity_ObjectToWorld` is IDENTITY for a SpriteRenderer.** Unity submits sprite meshes with their
> vertices **already in world space**, so the object origin reads `(0,0)` for every sprite in the scene.
> A shader that mirrors about "the object origin" reflects the whole scene about the **world origin** —
> not a subtle error, a total one. This repo measured the same trap in the tree lane on 2026-07-29 (a
> 3 m-range lamp lit three trees equally), and the facet renderer learned it earlier with `_HullOrigin`.
> **It is not an edge case; it is every sprite.**

So `ReflectiveObject` publishes the pivot per renderer into the MaterialPropertyBlock as
`_HHReflectOrigin` (`xy` = the pivot, `w` = 1 meaning "published"). With `w = 0` the HLSL **refuses to
mirror** and collapses the geometry to a clipped point: a missing reflection is a bug you go and find, a
reflection pinned to the world origin is a bug that looks like a haunted sea.

**Hull property ownership (water R1).** `IsoFacetHullRenderer.ApplyPose()` reads each target
renderer's own block before publishing the hull-owned draw fields back to it. The scratch block is
reused, but each read replaces it: the overlay's `_HHReflectOrigin` and `_HHReflectLit` survive,
and neither those fields nor a sibling's unrelated overrides travel between FacetMesh, DoorLeaf
and HullOverlay. Deck-slot depths are still computed once per pose. `ReflectiveObject` keeps its
existing refresh cadence; this preserves its last published pivot, not a new per-frame pivot update.
The tree/building reflector path is unchanged. Current-frame hull-image availability is separate
water-plan R2 work; the first/settled, still/moving contact plate still requires an editor slot.

> ⚠️ **World Y is the mirror axis but NOT "height".** In a top-down game world Y is a ground-plane
> coordinate (north); the art fakes height by drawing up the screen, which is exactly why mirroring
> about the pivot's world Y is the right *visual* mirror. The distance gate below is a different
> quantity and reads terrain **elevation** off the one height map (§4). Conflating them cost a red test
> in this PR and would have excluded every reflector at the north end of the map.

### 26.4 The lookup — warped by the wave field, snapped in WORLD space

The water shader samples `_HHReflectTex` with the lookup displaced by the **same `WaveFieldSample()`
the hull rides** (ADR 0018, consumed as a black box — never forked), so a reflection wobbles on the very
crests the boat is riding. That is the payoff, it needs **no new uniform**, and it is the reason this
beats per-object mirrored duplicates: **one place to do the warp.** The displacement widens as
`ReflectionSharpness()` falls, so a breaking sea scatters the mirror.

> ⚠️ **The snap is in WORLD space, never screen/RT space.** A render target is screen-space by nature,
> and with `CameraFollow` panning continuously behind the boat a lookup quantized on the RT's own grid
> **crawls** on every pan — the one artefact that would make this read as a screen filter instead of a
> reflection (ADR 0027's Pixelation section names this exact case). Snapping the *sample position* on the
> world PPU grid means a reflection cell belongs to a place on the water and stays there. Measured:
> across a sub-pixel camera pan the screen-snapped lookup travels ~0.97 px and changes cell repeatedly;
> the world-snapped one does not move at all.

The read uses `Load()` at integer pixel coordinates rather than a uv sample: the target is exactly
camera-render-resolution so the map is 1:1, and `Load` shares `SV_POSITION`'s coordinate convention —
which removes the render-target Y-flip ambiguity a uv fetch would smuggle in.

### 26.5 Composition — over the sky, under the foam, pre-grade except the lit share

Placed **after** the §11 sky mirror and sky content (a boat reads on top of reflected cloud — hence a
premultiplied **over**-operator rather than an add) and **before** the foam (whitecaps read on top of
the boat). **Pre-grade**, so it dims with the night like the rest of the sea.

**Except night-lit sources.** A lit wheelhouse reflected in black water is *light content*; left
pre-grade the day/night multiply crushes it to ~3% and the boat appears to douse her lamps in her own
reflection. Those ride the §11.6 post-grade compensated bucket, exactly as the moon glitter does.

The split needs **no flag channel, no second target and no extra uniform**. The pass writes
*premultiplied* colour, so an ordinary reflection's rgb can never exceed its coverage; a night-lit
source writes its colour already divided by the day/night tint, which at night puts it far **above**
coverage. The excess over coverage *is* the light content:

```hlsl
float3 ordinary = min(refl.rgb, cov.xxx);          // pre-grade
float3 lit      = max(refl.rgb - cov.xxx, 0.0);    // post-grade, compensated
```

By day the compensation factor is ≈ 1, so a lit source stays under coverage and the whole sample lands
pre-grade — daylight unchanged, which is correct rather than a special case. Twin:
`WaterReflectionWarp.SplitLitShare`.

### 26.6 The fidelity probe — a flat mirrored silhouette IS enough at PPU 32

ADR 0027 left this open: *is a flat mirrored silhouette enough, or must reflections honour the interior
mask and hull self-occlusion? Cheapest correct answer wins; probe before building.*

**Probed, and the cheap answer wins.** `ObjectReflectionProbeTests` renders the cheapest version
end-to-end — a sea quad on the real water material, one reflective sprite, the real feature pass, at
PPU 32 through `Camera.Render()` on the project's own 2D renderer — and it reads: 256 source pixels
above the waterline, **255 reflected below**, tapering *away* from the waterline (so it is a mirror, not
a translated copy), and not bleeding into open water. No interior mask and no self-occlusion were
built, and none is needed at this pixel scale.

> The probe's own first draft had **no water in it** and measured 0 reflected pixels — correctly.
> `_HHReflectTex` is a private target, not the camera's colour buffer: without a sea to composite it,
> the pass draws into a texture nobody reads. Worth knowing about the architecture.

### 26.7 Bounding the reflective set (the ADR's open question)

An unbounded reflective set is this item's perf failure mode. The rule, all three parts data (rule 6):

| Half | Rule |
|---|---|
| **Layer** | The renderer must carry `ReflectionRegistry.RenderingLayer` (`1 << 29`), which only `ReflectiveObject` sets. ⚠️ The `HHReflect` **tag alone is not enough** — the tree shader carries that pass, so tag-only filtering would sweep every tree in the scene into the list. Same trap ADR 0023 hit with the flat Sea sprite sharing the water shader. |
| **Distance** | The reflector's **ground elevation** must be within its own `maxHeightAboveWater` (default 3 m) of the water level. A clifftop tree does not reflect in the harbour below it. Throttled, never per frame. |
| **Frustum** | Unity's own culling drops off-screen reflectors for free — the list is built from `cullResults` like every other. |

**Worst case: 64 renderers** (`ReflectionRegistry.MaxReflectors`), one extra filtered renderer list and
one `ARGBHalf` target at camera resolution. Exceeding the cap **logs once** and still draws — a silent
truncation reads as "everything is covered" when it is not.

### 26.8 Tunables (rule 6; all default to today's look)

| Property | Default | Effect |
|---|---|---|
| `_ObjectReflectStrength` | `0` (**OFF**) | Master; 0 skips the whole block. Multiplies the §11 sea-state curve. |
| `_ObjectReflectWarp` | `0.35` m | How far a unit of wave slope displaces the lookup. 0 = a flat mirror. |
| `_ObjectReflectSink` | `0.35` | How much the reflection fades as the water deepens under it. 0 = no fade. |
| `ReflectiveObject.pivotOffset` | `(0,0)` | Offset to the ground-contact pivot when the art's own pivot is not the contact point. |
| `ReflectiveObject.useWaterLevel` | `false` | Take the axis from the live tide (the ADR 0023 waterplane) — for anything that floats. |
| `ReflectiveObject.maxHeightAboveWater` | `3` m | The distance gate. |
| `ReflectiveObject.nightLitSource` | `false` | Route this source's reflection to the post-grade compensated bucket (§26.5). |

### 26.9 Determinism, guards + what ships enabled

`col.rgb` and one render target only — never `depth` / `clip()` / `_WaterLevel` / the height read /
`_WaveFieldParams` / anything the hulls ride (P1 integrity, rule 5). Nothing enters the save.
Twins: `WaterReflectionWarp` (mirror, world-snapped warp, and the pre/post split) with measured
sabotages; `ReflectiveObjectTests` pins the published-pivot contract against the **renderer**, because
"the pivot reached the block" is exactly what silently does not happen when a shader tries to derive it.
The shipped `Water.mat` variant is force-compiled by `WaterShaderCompileGuardTests` and the tree shader
by `TreeWindShaderCompileGuardTests`, so an HLSL slip in either `HHReflect` pass fails CI red rather
than magenta-in-build.

**Nothing ships reflective** — ⚠️ **the PRE-ACTIVATION state, as §26 first shipped it; superseded by
§26.10 below, which opted the fleet and the trees in and raised the strength.** The `HHReflect` pass
exists in `HiddenHarboursTreeWind`; no prefab carries a `ReflectiveObject`, so no pass is enqueued and
`_ObjectReflectStrength` is 0. Opting a boat, a wharf or a treeline in is: add the component, then
raise the strength.

### 26.10 Activation — what actually reflects, and where each wiring lives

§26 shipped the capability with nothing carrying a `ReflectiveObject`. This is what opted the first
renderers in — **in the builders**, never by editing a committed scene. A committed scene here is
builder OUTPUT, so a feature activated by hand survives exactly until the next builder run erases it,
and nothing fails: the effect just quietly stops being there.

| What reflects | Where the wiring lives | Why there |
|---|---|---|
| **The Acadian rig trees** | `AcadianTreeCatalog.Configure` | The ONE place such a tree is configured — the Tree Paint Tool comes through it too, so a *painted* treeline reflects without the owner touching a component. |
| **The hand-drawn trees** (`Tree01..43`) | `DecorPrefabBuilder` | Their prefabs are built there, with the TreeWind material that carries the `HHReflect` pass. |
| **The fleet** (every mesh hull) | `IsoFacetHullPresentationService.Install` | Hulls are constructed at RUNTIME from Defs, never authored into a scene, so "wire it where the thing is made" lands in the service that installs them. |

**The fleet needed the reflect pass on the OVERLAY shader, not the facet one.** A mesh hull's visible
image is not what the facet MRT holds — it is what the keyline resolve made of it, which the overlay
quad re-composes from `_HHHullScreenTex`. Mirroring the facet pass would reflect raw facet colour with
no keyline, no darkening and no hull-id filter: recognisably the wrong boat. So the reflection mirrors
the **overlay quad** and re-composes from the same resolved texture — which means the quad rasterises
**mirrored** while sampling **unmirrored**, flipping the fetch back about the pivot's screen row
(computed once in the vertex stage through `ComputeScreenPos`, which carries the render target's Y-flip
convention).

**What is NOT wired, and why.** Wharf structures and props sit on the **default sprite material**,
which has no `HHReflect` pass — a `ReflectiveObject` on one of those would join the filtered list and
draw nothing. Giving them a pass means a project sprite shader for decor, which is its own piece of
work. The wharf TILE kit is a tilemap, so it cannot carry a per-renderer component at all; when it is
wired it wants one reflector on the tilemap renderer with a pivot override, because that kit pivots
TOP-LEFT and its breakwaters on the CREST.

> ⚠️ **`useWaterLevel` was removed from `ReflectiveObject`, unused.** It set the mirror axis (a world-Y
> POSITION) from the tide (an ELEVATION in metres above datum) — different quantities, the same
> conflation the distance gate had. A floating hull needs no such option anyway: her pivot already
> rides the swell with her.

---

## 27. The capillary ripple band — the finest octave, gated by wind, face and framing (ADR 0027 #10)

The finest thing this shader drew was `_WindChopScale` at 0.7 — a **1.4 m** band, which is *chop*, not
ripples. §27 adds the ~0.12 m octave riding **on** the larger waves: the thing that makes water read as
*water* close up. It ships **OFF** (`_RippleStrength` 0 in `Water.mat`), so the owner's tuned sea is
byte-identical until he dials it in. C# twin: `WaterRipple` — `WindGate01` / `WindwardGate01` /
`FramingFade01` / `Band01` / `Amplitude01` / `SignedAdd`, mirrored one-for-one by the shader's
`RippleWindGate` / `RippleWindwardGate` / `RippleFramingFade` / `RippleField` — **change one, change BOTH
in the same PR** (`WaterRippleTests` pins the laws headless; `RippleBandProbeTests` proves the pixel
claim on a GPU and skips loudly without one).

**Tier A permanently.** `col.rgb` brightness only — never `depth`, `clip()`, `_WaterLevel`, the height
read, `_WaveFieldParams`, or anything the hulls ride. The ADR says it in as many words: *a ripple is not
a force*. Nothing enters the save.

### 27.1 Where it sits in the composite

Drawn **after** the §23 envelope value bands and **before** the caustics/foam/specular. Both sides are
deliberate: the envelope bands `lerp` `col.rgb` toward the palette anchors, so a ripple added before them
would be partly washed away — texture belongs on top of shade — while breaking water and glints
physically belong on top of the ripple. The swing is capped at **±0.10** (`RIPPLE_ADD_CEIL`), below the
swell-read band's 0.25 and the face shading's 0.15: the finest layer on the sea is the one most able to
turn into glare. The ADR 0015 palette guard-rail still owns the final colour downstream.

### 27.2 The three gates

| Gate | Reads | Off end | Why |
|---|---|---|---|
| **Wind** | `_Roughness` (sim-pushed) between `_RippleWindOnset` and `_RippleWindFull` | exactly 0 at/below the onset | No wind, no ripples — glass stays glass. Monotone and **saturating**: by a gale the whitecaps own the surface. |
| **Windward face** | `dot(waveSlope, windDir)` — the *shared* field's slope, already sampled for the §20 face shading | `_RippleWindwardGate` 0 returns exactly 1 (ripples everywhere) | Going **downwind** you climb the windward face, so a positive projection *is* that face. Ripples sit there and thin to `_RippleLeeFloor` in the lee — sheltered, never glass. **No new uniform.** |
| **Framing** | `_SeaFramingHeight` (metres of sea on screen) between `_RippleFadeNear` and `_RippleFadeFar` | `_SeaFramingHeight` ≤ 0 (unset) returns exactly 1 | The anti-**density** guard — see §27.3. |

> ⚠️ **The windward gate is skipped when the trains are not live.** A dead field publishes zero slope,
> which the gate would read as "not a windward face" and would erase the band on the legacy /
> edit-mode / bare-art-scene path. The fragment tests `trainsLive` and passes 1 there.

`Amplitude01` composes them as a **product**, so any single gate at zero kills the layer, and
`_RippleStrength = 0` is the exact passthrough the shipped material sits at.

### 27.3 ⚠️ The fade is keyed to the FRAMING, not to the zoom tier — and that is an ADR amendment

ADR 0027 made #10 conditional on a **per-discrete-zoom-tier amplitude fade**, on the premise that *"at a
wider zoom tier a ripple falls below one pixel"*, and told the build to drop the item if that fade could
not be made stable. **That fade does not exist and must not be built.** A report-only spike measured the
camera instead of assuming it:

- `PixelPerfectCamera.assetsPPU` is **locked at 32** (`ArtCameraSetup`, mirrored by
  `CameraFollow.AssetsPPU`), and `CameraFollow` frames a tier by changing the **reference resolution**,
  never world-metres-per-pixel (`upscaleRT` is never set; `gridSnapping = PixelSnapping`).
- So one pixel is 1/32 m = 3.125 cm at **every framing the game has**, and a 0.12 m ripple is **3.8 px**
  from the 5.625 m live-haul framing to the 90 m Coastal Packet. It never goes sub-pixel.
- Pinned by `RipplePixelFootprintTests`, which is a **tripwire**: unlock `assetsPPU`, or let a framing
  path drive the orthographic size independently of the reference resolution, and #10's original kill
  condition is live again with the band already shipped.

What **does** vary is the **cycle count**: the widest framing shows 33.75 m of sea against the tightest's
5.625 m, so ~**6× more ripple cycles** down-screen at the same pixel size. Close in, the band reads as
texture on the swell; wide open it reads as a dense field competing with the swell bands. Hence a fade
over *how much sea is on screen*.

`_SeaFramingHeight` is published by `WaterSurface.PushCameraFraming` via `Shader.SetGlobalFloat` — the
`WaveFieldBridge` / `GrassWindBridge` pattern — **every frame, not on the throttled tick**, because the
framing eases over the `CameraFollow` zoom tween and a few-Hz push would visibly step the density
through the ease. It is a **global**, not an MPB property, because it belongs to the *camera* rather than
to the water renderer.

> ⚠️ **It is a derived-physics PUSH, never a mood float.** `_SeaFramingHeight` must not enter
> `WaterSurface.MoodFloatNames` — anything in that list is eased from the eight preset materials and
> would double-drive it, the same trap `_Chop` / `_Roughness` / `_Flow` are kept out of (§12.1).

> **Unset means NO fade, deliberately.** Edit mode publishes 0 (rather than leaving a stale value from a
> previous Play session) and the shader's `<= 0` branch turns that into full strength — so the owner
> tuning in the Scene view sees the band he is tuning, instead of a silently blank sea. Same convention
> as `_WaveFieldParams`' "count 0 = not published".

### 27.4 Pixelation — the crawl law and the layer's own quantization

Both halves of the ADR's pixelation demand for #10 ship, and only the zoom half was retired:

- **World-grid quantization.** `RippleField` snaps the sample position on the **world** PPU grid
  (`Pixelize(worldXY)`, *then* scales) so a ripple cell belongs to a place on the water and stays there
  while the camera pans. Never screen space — that is the crawl law §3 states and the shader's Bayer
  dither, the §26 reflection lookup and the ADR 0022 facet pass all hold.
- **The layer's own quantization, DEFAULT ON.** `_RippleBands` (3) posterizes the band into solid steps
  through the shared `BandValue01`, Bayer-dithered only inside `_RippleDitherWin` around each boundary,
  indexed by the world-locked cell (`bay`, already read for the envelope bands — one dither read). This
  matters most here because `_DepthBands` is 0, so the base ramp lends no pixel character of its own and
  a smooth ripple would read as airbrushed shimmer. **Dither at the EDGE only**: full-range dither
  dissolves the steps back into the gradient this game is not (spike-measured, §3).

The wavefronts are broken out of a ruled grating by a slow pixelized value-noise wander (the §5 swell
idiom at this band's scale) — `RIPPLE_WANDER_*`, bounded under a half cycle so wavefronts stay
wavefronts.

### 27.5 Speed, and why it rides the §25 dispersion blend

`_RippleSpeed` is a world speed **along the wind**, defaulting to **0.09 m/s** — the wind-chop band's own
speed, so the ripple sits in the sea's established (deliberately slow) feel family at ~0.75 wavelengths
per second. The *physical* deep-water speed for 0.12 m is 0.43 m/s; at 3.8 px per cycle that reads as
temporal shimmer rather than ripple, which is why the shipped default is the feel value and not the
physical one.

It still goes through `DispersionBandSpeed` with its own `_DispersionRippleMult` (0.06, the same
convention as the chop / cross-swell / swell bands), so dialling `_DispersionScale` up does not leave the
ripple as the one band ignoring the relation. At the shipped `_DispersionScale = 0` this is bit-exact
`_RippleSpeed`.

### 27.6 Recommended starting values (the owner's dial-in)

`Water.mat` ships every one of these at its property default with **`_RippleStrength` at 0**. To see the
band, raise the strength; the rest are already at the recommended settings.

| Property | Shipped | Recommended | Note |
|---|---|---|---|
| `_RippleStrength` | **0** | **0.45** | The only knob that must move. 0.45 gives a ±0.045 brightness swing. |
| `_RippleWavelength` | 0.12 | 0.10–0.15 | 3.2–4.8 px at PPU 32. Below ~4 px it starts to moiré against the grid; the ADR's band is 0.08–0.15. |
| `_RippleSpeed` | 0.09 | 0.06–0.12 | Faster reads as shimmer, slower as a static texture. |
| `_RippleWindOnset` / `_RippleWindFull` | 0.05 / 0.45 | as shipped | Glass at a whisper, full band by a good breeze. |
| `_RippleWindwardGate` / `_RippleLeeFloor` | 0.7 / 0.15 | as shipped | 0.7 keeps the face read legible without emptying the lee. |
| `_RippleBands` / `_RippleDitherWin` | 3 / 0.5 | as shipped | Three solid steps is the pixel-art read; drop to 0 to compare against smooth. |
| `_RippleFadeNear` / `_RippleFadeFar` / `_RippleFadeFloor` | 16 / 30 / 0.2 | as shipped | Full through every small-boat framing, thinning across the trawler/packet tiers. |

---

## 28. The advected foam buffer — a wake as a mark on the sea (ADR 0027 #6)

**Status: SHIPPED 2026-08-01, OFF by default.** The ADR deferred this item to the fleet era on
2026-07-29; the owner overturned that on 2026-08-01 and, in the same sentence, gave it a look-target
the original spec never had:

> *"I want foam to move to now as well. The hull doesn't create realistic foam when bobbing etc."*

That second half is the reason this is built now. Everything the ADR's decision text says about #6 is a
*multi-boat* payoff — trails that merge, unbounded persistence at fixed cost — which is exactly why
deferring it was defensible. **Bobbing churn is a one-boat defect**, it is visible on a single moored
dory, and nothing in the project serves it: `BoatWakeEmitter` keys on **speed** (`SpeedOnset` is 0 at
rest, correctly, because it draws a *wake*), so a boat at her mooring is silent.

### 28.1 What it is

One persistent single-channel render target per camera, ping-ponged each frame, holding *"how much
churned foam is on this patch of sea"*. Each frame `IsoFacetHullFeature` runs one blit
(`HiddenHarboursFoamBufferAdvect.shader`) that:

1. **scrolls** the previous buffer by a **whole number of world cells** (the camera window's move plus
   the wind/current drift);
2. **decays** it by an exponential half-life factor;
3. **injects** a capsule of foam along each churning hull's swept segment.

The water shader samples the result as a coverage mask that **ADDS** to the foam already composed
(`WakeFoamCoverage`, in the same pre-grade dressing zone as the fringe foam and whitecaps, so the ADR
0015 palette guard-rail bounds it and it dims with the night like every other foam layer).

**`BoatWakeEmitter` stays.** The emitter is the young, bright churn at the stern; the buffer is the
mark left on the sea that persists and drifts after the boat has gone, plus the bobbing case. They add.
Whether the emitter's trail should later be *thinned* in favour of the buffer is an **owner look call**
and is deliberately not pre-empted.

### 28.2 🔴 The cell law — the one thing this can get catastrophically wrong

A render target is screen-space by nature. If the buffer's cells are camera-relative, the whole trail
**crawls** under every pan — the one artefact that would make this read as a screen filter rather than
foam on water. So:

- the window's origin is **snapped onto a world cell lattice** (`FoamBuffer.WorldCellOrigin`). It does
  not move *at all* for a camera pan smaller than one cell, and moves by whole cells otherwise;
- **the wind drift is quantized the same way** (`FoamBuffer.AdvectCells`), with the sub-cell remainder
  **banked** into the next frame. This goes further than the ADR's warning asks, and for a second
  reason beyond crawl: a fractional scroll has to be **resampled**, and resampling a buffer into itself
  every frame is a blur filter — the wake would smear into a smudge within seconds. Whole-cell moves
  are exact integer copies. Banking the remainder is what stops the foam travelling slower than the
  wind that is carrying it;
- the advect pass reads with `Load()` at integer texels, not a uv sample — no filtering, and no
  render-target Y-flip ambiguity (the `ObjectReflection` precedent, same reason);
- the water shader's read is a **world** position mapped through the cell-snapped window
  (`_HHFoamBufferWorld`) into a point-filtered target. There is no screen-space step anywhere in it.

`FoamBuffer.CameraRelativeOrigin` exists **only** as the wrong answer the tests measure the crawl
against. Nothing ships calling it. `FoamBufferTests` reports the sabotage as a number: across a camera
pan of **0.123 m — less than one 0.125 m cell** — camera-relative addressing slides a fixed patch of
sea **0.969 of a cell** inside its own cell (the boundary sweeps clean across the mark), while
world-anchored addressing slides **0.000**.

> ⚠️ **The buffer owns its grid constant, and this is not a style preference.** `FOAM_CELLS_PER_UNIT`
> is **8 cells/m** (0.125 m = **4 screen px** at PPU 32), mirrored by `FoamBuffer.CellsPerUnit` and
> pinned by a tripwire that reads the shader source. It is deliberately **not** the material's
> `_PixelsPerUnit`: that is an art knob the owner drags (it shipped at 24 until the art-grid fix of
> 2026-11-26 set it to 32 on all nine materials) — and
> the C# side cannot read a material, so quantizing through it would let the two halves of the seam
> disagree silently. Same ruling, same reason, as `FETCH_MARCH_PPU`. It is also deliberately *coarser*
> than the pixel grid, which is the ADR's own "foam coarser than caustics" scale hierarchy.

### 28.3 Injection — both components of hull-vs-water relative motion

`FoamInjector` (drop it on any hull) reads two channels and adds them:

| Channel | Signal | Why |
|---|---|---|
| **Horizontal** | speed **through the water** — world velocity minus the tidal current | A boat carried along by the stream is stationary relative to the water she floats on and leaves no wake in it. |
| **Vertical** | \|relative heave rate\| — how fast the gap between hull and wave surface is opening or closing | **The owner's ask.** Zero speed, and she still churns. |

**How the bob signal is obtained.** A hull that tracked the surface perfectly would displace nothing and
churn nothing — **the churn is the hull's inertia losing the race with the wave face**. So the injector
samples the same displaced sea the ride already samples (`WaveFieldAnimator` + `ShoreFadeMath.DisplacedHeight`
through the `DisplacedSea` Core seam, at the surface's own `FreqScale` so it reads the sea *as drawn* —
the documented `_OceanSwellScale` defect class) and models the hull's response as a first-order lag
(`FoamBuffer.FollowSurface`). `hullResponseSeconds = 0` returns the surface exactly, so the bob channel
falls identically silent — a real off switch, not an approximation of one, and pinned as a test.

⚠️ **It reads the ride and never writes it.** No force, no pose, no heave goes back to Boats, and the
component holds no reference to any boat class — so a buoy, a raft or a swimmer can carry one later
without touching Boats or breaking rule 4 (Art references only Core).

**The slap shaping is super-linear.** `FoamBuffer.Shape01` normalises a rate against a knee and raises
it to an exponent (default **2.5** for the bob channel, **1.0** for the wake). Above 1 the response is
super-linear: the gentle end is pushed down toward nothing while a hard slap still reaches full white.
That is *"a hull slapping at the waterline churns, a hull breathing on a swell does not"* as a curve,
rather than as a steeper straight line. Every knee, exponent and weight is a tunable (rule 6).

Deposits are **capsules** along the segment swept since the last tick, not points: a boat at 3 m/s
crosses about a cell and a half per frame at 60 fps and several on a frame hitch, so a point deposit
would lay a trail that gets dashier the worse the frame rate.

### 28.4 Zero cost when idle — both gates

Nothing is recorded unless **both** are true (the `IsoFacetUrpPassTests` contract, CLAUDE.md rule 7):

- **a hull is churning water** — `FoamInjectionRegistry.Count > 0`. Every `FoamInjector` unregisters the
  moment it is off the water (hauled out, or over ground that has bared on the ebb), so a boat ashore
  costs nothing;
- **the owner has dialled the look in** — `_WakeFoamStrength > 0`, mirrored out of the live material by
  `WaterSurface` each push. At 0 the water shader draws nothing from the buffer, so filling one is pure
  waste.

The shipped state has **both gates shut**: `_WakeFoamStrength` is 0 in `Water.mat` and in all eight
presets, and nothing in any scene carries a `FoamInjector`. So there is no "buffer off" branch to keep
byte-identical — only an **absent pass**, which *is* the passthrough proof (the #8 shape exactly).

When the pass stops running, `FoamInjectionRegistry.BindIdle()` rebinds a **black 1×1** and zeroes the
window. Without that, a buffer that stops being filled would leave its last frame bound and a **frozen
wake** would hang on the sea for the life of the scene. The fallback is black, not grey: the mask is
read as coverage, and Unity's grey unbound placeholder would wash the entire sea with half-strength
foam on the first frame of every scene (the interior guard's lesson, verbatim).

### 28.5 Budget (rule 7 — and the later mobile port)

| | |
|---|---|
| Format | `R8` — a coverage mask needs one channel, and 256 levels are more than a posterized foam edge can show |
| Resolution | **Derived**: `extent × FOAM_CELLS_PER_UNIT`. At the 96 m default that is **768²**, so "one texel = one world cell" holds by construction and cannot be broken by typing a different number |
| Memory | 576 KiB × 2 (ping-pong) = **1.1 MB per camera** — against the `_SeabedTex` bake's 1.0 MB per region |
| Per frame | **one** fullscreen blit, over a **fixed 8-slot** injection loop (a compile-time bound — `[unroll]` over a runtime bound is a known magenta trap) |
| Window | 96 m square, camera-centred. Must comfortably exceed the widest framing (33.75 m down-screen, ~60 m across) or wake scrolls out of the window while still on screen |

### 28.6 Determinism boundary — the one knowing exception, and it is bounded

The buffer is **accumulated visual state**. It is **not** a deterministic function of
`(worldSeed, gameTime)` and **is allowed to differ run-to-run** with frame pacing, exactly as particles
are. It therefore:

- feeds **no simulation** — nothing in Boats, Fishing, Economy or the wave field may read it;
- enters **no save** (rule 5 / ADR 0008), and needs none: it is regenerated by sailing;
- is read by **the water shader's foam compose and nothing else**. That last clause is what contains the
  exception, and it is the invariant to defend in review.

Every function in the `FoamBuffer` twin is nonetheless pure and deterministic in its own arguments,
which is what keeps the maths testable headless even though the accumulation is not.

### 28.7 Recommended starting values (the owner's dial-in)

`Water.mat` ships every one of these at its property default with **`_WakeFoamStrength` at 0**, and no
scene carries a `FoamInjector`. Two steps to see it:

1. add a **Foam Injector** component to the dory (Add Component → Hidden Harbours → Art);
2. raise `_WakeFoamStrength` on `Water.mat`.

| Property | Shipped | Recommended | Note |
|---|---|---|---|
| `_WakeFoamStrength` | **0** | **0.8** | The only material knob that must move. Above ~1.2 the churn goes solid white and stops reading as foam. |
| `_WakeFoamThreshold` | 0.12 | 0.10–0.20 | Lower shows more of the trail's faint fringe; too low reads as a grey wash rather than churn. |
| `_WakeFoamSoftness` | 0.18 | as shipped | The soft edge of the band. |
| `_WakeFoamBands` | 3 | as shipped | Three solid tones is the pixel-art read; drop to 0 to compare against smooth. |
| Feature: foam window | 96 m | as shipped | Raise only if wake visibly stops at the screen edge at the widest framing. Cost is quadratic. |
| Feature: foam half-life | 6 s | 4–10 s | Visible lifetime is roughly 4× this. At 6 s a wake is half gone at 6 s and essentially gone by 30 s. |
| Injector: `strength` | 1 | as shipped | Per-hull scale. |
| Injector: `radiusMeters` | 0.9 | ≈ the hull's beam | A dory wants ~0.9; a coastal packet several times that. |
| Injector: `hullResponseSeconds` | 0.2 | as shipped | The hull's vertical inertia (matches `BoatWaveMotion`'s own smoothing). **0 disables the bob channel entirely.** |
| Injector: `slapExponent` | 2.5 | 2.0–3.5 | Higher = only genuinely hard slaps churn. |
| Injector: `slapRateKnee` | 0.5 m/s | as shipped | Measured: a 0.2 s hull in a 0.6 m / 0.48 Hz chop peaks at ~0.89 m/s relative heave, so 0.5 saturates on the hard hits and stays quiet on a lazy swell. |

**What to look for.** Moor the dory in chop with the strength up: foam should churn around the
waterline while she bobs, streak downwind, and fade over seconds. Sail a circle: the wake should stay
painted on the sea *where the boat went*, drifting with the wind, not glued to the stern. Pan the
camera with foam on screen: **nothing may crawl.**

> ℹ️ **One stated divergence.** The buffer advects along the **global** wind/current blend
> (`WaterSurface.FoamDriftDirection` × `_Flow`), without `FoamDriftDir()`'s per-position shoreward bias:
> a rigid buffer scroll is uniform by construction and cannot carry a position-dependent term. So near a
> beach, buffered foam drifts on the wind/current axis while the shader's own fringe foam also leans
> shoreward. Small, and stated rather than discovered.

---

## 29. The living wake — the age ramp, and bubbles (owner ask 2026-08-27)

> *"i want to see bubbles form and drift but they arent entirely noticeable, everything looks very
> organized and shader-like and not particle like, the wakes behind the boat are still a solid white
> foam from wherever the boat interacts with, this should churn through different shades of blue,
> distort and fade into the ambient ocean over time."*

Three complaints, and the first two share one root cause.

### 29.1 The defect: age existed, and never reached colour

Every wake element shipped before this section drew at **one serialized colour for its whole life** and
varied only its **alpha**. `BoatWakeEmitter` did `var col = foamColor; col.a = alpha;` for the foam
puffs, the crest lines and the bow droplets; the water shader did
`lerp(col.rgb, _FoamColor.rgb, saturate(wakeFoam) * _FoamColor.a)` for every texel of the advected
buffer, fresh churn and week-old drift alike.

Both sides already **knew** each element's age and threw it away:

| Side | The age it was already carrying |
|---|---|
| Particles | `life01 = age / lifetime` — computed every frame, used only to fade and spread |
| The foam buffer (§28) | its own **decayed coverage** — the buffer decays, so how much survives at a texel *is* how old that churn is |

So "solid white foam" was never a missing feature. It was one channel that ended at alpha and should
have continued into hue.

### 29.2 The ramp — `WakeFoamAgeing` (Core), and its HLSL twin

`Core/Environment/WakeFoamAgeing.cs`. Foam is born at the sea's **foam** anchor and walks **into the
water it rides on** — **foam → the water lifted → the water** — over its life, through three
owner-tunable knots (W4-1, design 3A, ruled 2026-10-10; §47):

| Knot | Default | Means |
|---|---|---|
| `WhiteHold` | 0.12 | fraction of life held at pure white — *"white only at the moment of churn"* |
| `BlueReach` | 0.45 | life at which it has become its water, lifted (the mid stop; ≈ 3.45 s astern on the band) |
| `DeepReach` | 0.85 | life at which it IS its water, and stops (≈ 10.95 s astern on the band) |

**The colours are never invented.** The white stop is the live ADR 0015 foam anchor; the other two are
the water at that spot. Every value returned is a convex combination of the foam and that water (the lift
lies between them in every channel), so a preset swap or a mood turn carries the wake with it. That
containment is a *provable* property, and `WakeFoamAgeingTests.EveryShade_StaysInsideTheSeasOwnPalette`
pins it as a derived bound rather than a tolerance.

**The walk ends ON the water.** Until W4-1 the ramp stopped at the mid anchor and left the last leg to the
alpha fade; on any water darker than that anchor the old wake read as a fixed light marine blue stripe
(the owner's 2026-10-09 finding 3). Now the end stop is the water itself, so the fade has nothing left to
hide. In the shader that water is the LIT sea under the foam, `col.rgb` at the layer's own composite
(C2, §47.6).

`_WakeFoamAgeStrength = 0` (shader) / `WakeAgeRamp.Strength = 0` (C#) is a **bit-exact** passthrough to
the single-white look. The usual A/B contract.

> ⚠️ **Twin discipline.** The knot curve and the three-stop lookup exist in both C# and HLSL
> (`WakeFoamKnots` / `WakeFoamRamp3` in `HiddenHarboursWater.shader`). Change one, change **both** in the
> same PR — `WakeFoamAgeingShaderTests` scrapes the two source files and compares the function bodies
> after normalising for language, so drift goes red on CPU-only CI.

### 29.3 The buffer's age proxy — ⚠️ round 1 got this wrong, and here is the measurement that says so

**Round 1 (#665) derived age from coverage:** `age = saturate(1 - coverage / _WakeFoamFreshCover)`, on the
reasoning that a decaying buffer's surviving coverage *is* its freshness, so no second channel was needed.
It reads well. It cannot work, and the owner's eyeball found it in one playthrough: *"the big foam band
stays white — never disperses."*

**Why, measured** (`WakeFoamAgeingMeasurementTests` simulates the whole shipped chain headlessly):

| | |
|---|---|
| Coverage **saturates** | a dory at 3 m/s lays 36 frames of deposit into one texel and pins it at 1.000; two texels of different ages read the same number |
| …then the compose **destroys the rest** | `smoothstep(0.12, 0.30)` maps the entire useful range onto 1.0, and `_WakeFoamBands` 3 posterizes what is left |
| So the proxy's input has **three values** | {0, 0.425, 0.85} at the shipped material — and a ramp indexed by three values is three colours |
| Result | **72–81 % of the visible band drew at age exactly 0**, at every speed from 1.5 to 8 m/s |

Retuning `_WakeFoamFreshCover` was therefore never the fix. Swept across its **whole** legal range
(0.05 → 1) the visible band still takes at most `_WakeFoamBands` shades and one of them still covers
**over 60 %** of it — the knob only chooses *which* flat colour dominates. The owner would have
reported the same defect in a different hue.

**Round 2 stores true age.** The buffer is `RG16`:

- **R = coverage** — how much churn is on this water. Accumulates, decays, saturates. Unchanged.
- **G = freshness** — how recently it was churned. A **clock**: a hull that is working the water at all
  `max`es it back to 1 (never an add), and it decays on its own, shorter half-life. Because the mark is
  bounded by 1 and the update is a max, this channel *cannot* clamp, so it is monotone in
  time-since-churn by construction — exactly the property coverage lost.

⚠️ **The mark is a GATE, not a scale, and the first draft got this wrong.** Scaling it by the hull's
vigour looks obviously right and is the same category error one level down: it conflates *how hard* with
*how long ago*. The measurement fixture caught it on its first run — at 1.5 m/s a dory's mark was 0.5, so
her brand-new churn was born half-aged and could never draw white at all. Marked as a gate, fresh churn
reads 1.0 for every hull at every speed, so the ramp means the same thing everywhere. How MUCH foam is on
that water is the R channel's job, and it already does it.

The price is one byte per world cell: 768² × RG16 × 2 (ping-pong) = **2.4 MB per camera** at the 96 m
window, up from 1.1 MB. Twin: `FoamBuffer.Freshness` ↔ the advect shader's `fresh` line; proxy twin:
`WakeFoamAgeing.Age01FromFreshness` ↔ `WakeFoamAge01`.

**The age half-life must stay SHORTER than the coverage half-life** (4 s vs 6 s, both on
`IsoFacetHullFeature`, pinned by test). Equal or longer puts the sea's blues in the tail the alpha has
already faded to nothing — which is the round-1 defect arriving by a second route.

The dissolve into the ambient sea still comes free, because the lerp **weight** is the coverage while the
**colour** is the freshness: the oldest foam is both the bluest *and* the faintest.

### 29.4 Bubbles — and why the ones that already existed did not count

`WakeFoamTexture`'s aeration pass (#443) already drew bubbles — **baked into the foam puff's texture**.
That is precisely the *"organized and shader-like"* read: a bubble that is part of a texture is a
**pattern**, and every puff of a churn wears the same pattern in the same places.

`Boats/WakeBubbleSystem.cs` is the answer: one pooled stream where the thing on screen and the thing in
the pool are the same object. Four properties buy "particle-like", and **none of them is more shader**:

| Property | Why |
|---|---|
| **Bursty arrival** (`BurstCount`) | a deterministic Bernoulli over `BurstSlots` slots, not `rate × dt`. Long-run rate identical; any given moment uneven. A metered rate is a metronome and the eye reads a metronome as machinery. |
| **Heavy-tailed size** (`SizeAt`) | `min + (max−min)·u^SizeBias`, bias 2.6 — a haze of small bubbles with a scatter of big readable ones. A uniform draw gives a uniform field. |
| **Pop, not fade** (`AlphaAt` / `SizeOverLife`) | holds full opacity, then in the last 22 % of life **swells** and goes. Deliberately *unlike* `WakeParticleSystem.LifeFade`; two streams that die the same way read as one stream. |
| **Own clocks** | lifetime ±55 %, size, ramp position and drift all per-bubble off the birth seed. |

They form at the two points where the hull works water — the **stern churn** and the **stem** — split by
`BowFraction`, both anchored to the *drawn* hull ends, and both scattered over a radius expressed as a
**fraction of hull length**, so the cluster grades with the boat without a second constant. Rate and
birth opacity ride `WakeGrading.Magnitude01` (size × weight × speed): a dragger boils where a dory
fizzes, which is the bow half of the original 2026-07-23 ask.

Bubbles take a **larger share of the wind** than foam (0.35 vs the trail's 0.30) — they stand proud of
the surface where the air reaches them, where a foam raft lies in it. That difference is what makes a
bubble visibly *leave* the trail it formed in.

### 29.5 The sea palette seam

`Core/Environment/SeaPalette.cs`, mirroring `DisplacedSea` in shape and ownership discipline.
`WaterSurface` publishes its four anchors **after** each frame's mood blend, from the values that just
went onto the property block (MPB override where one exists, shared material otherwise — the precedence
the GPU will apply). Boats reads the seam; it never touches a material (rule 4).

**Publish the instance, never a copy.** The anchors are mood-eased every frame, so a consumer holding a
copy would keep yesterday's blues through a squall — the stale-twin bug this repo has paid for before.
No published palette ⇒ the ramp is skipped entirely and every element draws its flat serialized tint:
the OFF contract, reached by absence rather than by a flag.

### 29.6 What this deliberately does not do

- **No age gradient along the plume/spray sprites.** Those are boat-attached authored images with one
  tint each, depicting water whose age varies from apex to tail. That gradient belongs in the
  **artwork**. They draw at `ShadeFresh` — the sea's own white rather than a component constant — and
  the aged read astern is the deposited trail's job.
- **The wake WAVE keeps its near-white tint.** Its sprite already carries a lit crest and a dark hollow
  in its RGB; walking that tint down the palette would flatten the profile back into a painted line,
  which is the thing that sprite replaced.
- **Bubbles vs foam ordering within the wake band is not claimed.** Both sit at sorting order −1: safely
  above the Sea plane (−5) and below the hull (0), which is the ordering that matters. There is no
  integer between −1 and the hull.

### 29.7 Budget (rule 7)

| | |
|---|---|
| Bubble pool | 64 per boat, fixed, recycled round-robin. Steady state at the shipped 26/s × 1.1 s is ≈ 29 — `WakeBubbleSystemTests.TheShippedPoolCovers_TheShippedSteadyState` pins the two numbers as one budget. |
| Per-tick cap | `BurstSlots` (6) by construction — a long frame cannot empty the pool in one tick. |
| Sprites | 4 bubble films, 12 px each, built once at boot, shared by every bubble of every boat; mirrored per pool slot so 4 films cover 16 apparent shapes. Written once at build, never per frame. |
| Allocation | none after construction, on either stream. |
| The revert | `WakeBubbleConfig.Enabled = false` builds no films, no pool and no renderers — the off switch costs no memory either. |

### 29.8 What is tested, and what is the owner's eye

Pinned: the ramp's monotonicity and palette containment (derived bounds, not tuned tolerances), the
bit-exact A/B at strength 0, the scatter's spread and its scatter-0 control, the knot curve under a
mis-tuned config, the bubbles' four properties, both pool budgets, determinism on both streams, and the
C#↔HLSL twin.

**Not** pinned, and correctly so: whether it *looks* right. That is the owner's eyeball. Any pixel
number quoted about this lane must state which load regime produced it — the drift-line probe's traps
apply here unchanged.

---

## 30. Round 2 — the eyeball verdict, and the three things knobs could not fix

The owner played #665 on **2026-08-27**. **Bubbles passed** (*"look great"*) and are untouched. Four
defects came back; §29.3 above carries the first. The other three are recorded here because each is a
**code shape**, not a tuning — a lane that arrives at this file looking for a slider will not find one.

### 30.1 The band shifted as ONE unit — the drawn window must follow the drift

*"the whole foam band shifts by 1–2 px as ONE unit … it's noticeable it's a separate entity from the
water; they shift in large groups."*

The buffer scrolls its content downwind in **whole cells** and banks the sub-cell remainder — and it
must, because a sub-texel scroll resamples the buffer into itself every frame and smudges the wake into
a blur. The defect was that the buffer was also **drawn** at the bare lattice origin, so the bank was
invisible until it crossed a cell and the entire band teleported 0.125 m (4 screen px at PPU 32) at
once. Every texel moved together, because a buffer scroll is rigid — that is the *"one unit / large
groups"* read exactly, and it happened while the sea around it flowed continuously.

**The fix is one addition and it is exact.** Publish `lattice + residual` as the window
(`FoamBuffer.DrawOrigin`). Let `C` be the content's cumulative whole-cell displacement and `R` the
banked remainder; `AdvectCells` guarantees `C + R` advances by exactly this frame's drift for *any*
drift sequence. So the drawn position moves smoothly at the true drift speed, and on the frame the
content jumps a cell the residual drops by the same cell — the jump cancels to nothing.

⚠️ **Both shaders take the same origin.** The water's read maps a world position through it and the
advect pass stamps new injections through it, so a mark is born exactly under the hull that made it and
then drifts. Feeding them different origins tears the two apart by the residual.

Zero drift ⇒ `R` = 0 ⇒ bit-exact the window that shipped before, so a windless harbour cannot have
changed. Pinned in EditMode (the invariant, plus a sabotage that measures the teleport it replaces) and
in PlayMode (real frames, a real camera pan, real variable deltas).

### 30.2 The rear wake read as a baked sprite — the crests had to start living

*"the old static rear wakes now stand out … read as a sprite baked statically, are never manipulated,
and don't follow the deposited trail's pattern."*

⚠️ **A record correction first.** The brief named the `WakeSpriteLibrary` **plume tiers**. Those have
shipped **off** since 2026-08-06, when the deposited wake wave replaced them, and turning them back on
would be the opposite of the fix. What is actually astern is the **wake wave's crests** — and they were
the one wake stream with no variation of any kind: the same authored sprite, the same baked analytic
angle, the same length every deposit, and, uniquely, **a tint that never moved at all**, because #665
excluded them from the age ramp on purpose (a flat lerp would flatten the sprite's own lit-crest /
dark-hollow profile back into the painted line the wave replaced).

That objection was right about the *operator* and wrong about the *conclusion*. The cure is a
**multiply**, not a lerp: `WakeFoamAgeing.ShadeMultiply` scales the sprite's own light and dark
together, so the profile survives to the bit while the crest walks down the sea's blues. Strength 0
multiplies by white and is bit-exact.

Beside it, the bubble lane's doctrine applied to the crests — **per-thing variance, never more
pattern**: each crest takes its own length (`LengthJitter`) and a small orientation wobble
(`OrientJitterDeg`) off its own birth seed. The wobble is deliberately a few degrees: the baked analytic
angle *is* the emergent V, and orienting crests by anything looser was the 2026-07-23 "horizontal
dashes" defect.

The last boat-attached authored sprite in the wake, the **bow-spray sheet**, is retired here
(`BowSprayGradeConfig.SprayEnabled` → false, kept as the A/B) — see §30.3 for what stands in its place.

### 30.3 The bow read as the stern — because it *was* the stern

*"bow splash reads identical to the rear wake … not physics based or dynamic."*

It was the same machinery at both ends: an authored graded tier sprite pinned to the hull, particles
shed at a **metered** rate keyed to nothing but speed, and the same fade at the end. A wake is water the
hull has already disturbed streaming away behind her — continuous, long-lived. A bow splash is a
**collision**: it happens when the stem meets a face of water, it is over in a moment, and it is violent
in proportion to how hard the two met.

`BowImpactMath` (new) makes that the mechanism:

| property | how |
|---|---|
| driven by **encounter**, not speed | the sea is sampled twice through the shared `SeaLift` (the Core `DisplacedSea` seam) — at the drawn cutwater and at the hull's own centre — and the splash rides the **rate the gap between them opens**. A hull rising bodily on a swell lifts both and cancels; a stem burying in a face does not. `SeaGain` 0 restores a pure speed ramp, bit-exact |
| **bursty** arrival | a deterministic Bernoulli over `BurstSlots`, so a wave met head-on throws a cluster and the next moment throws nothing. The shipped `DropletCount` carried a remainder, which is *precisely* a device for making output even |
| **heavy-tailed** size | mostly fine spray, a few individually readable gouts |
| its **own** death | it HOLDS, then falls back and **shrinks** — the opposite sign from a bubble's burst swell and unlike the foam's whole-life fade. Three streams that die alike read as one stream |

Aged down the same ramp as everything else, deterministic from the tick counter (rule 5), hard-capped
per tick by the burst slots and pooled at 48 per boat (rule 7). `BowImpactConfig.Enabled` = false
restores the metered stream exactly.

### 30.4 The knobs the owner has now

All five age keys are serialized on **all nine** water materials as of this round. They were serialized
by **none** of them before — every material silently rode the shader Properties default, so the tooltips
promised a tuning the owner could not actually reach. That is the `_RippleWavelength` trap verbatim (a
key absent *everywhere* looks consistent and is invisible to a value-based check) and
`FoamRealnessTests`' preset guard now covers them.

| knob | where | what it does |
|---|---|---|
| `_WakeFoamAgeStrength` | the nine water materials | 0 = one flat white (the pre-#665 compose), 1 = full palette walk |
| `_WakeFoamFreshFloor` | ” | freshness that still reads as churning *now*. Ships at 1 so the white hold has exactly one owner |
| `_WakeFoamWhiteHold/BlueReach/DeepReach` | ” | the three knots, in age |
| `_WakeBodyLift` / `_WakeBodyWhiten` | ” (mood-eased) | the mid stop: the water ×2, whitened 5% toward the foam (W4-1, §47) |
| `_foamAgeHalfLifeSeconds` | `IsoFacetHullFeature` | how fast the colour walk runs. **Keep it under the coverage half-life** |
| `AgeStrength` / `LengthJitter` / `OrientJitterDeg` | `WakeWaveConfig` | how much the crests age, and how much they differ from one another |
| `SeaGain` / `ThrowPerSecond` / `BurstSlots` / `SizeBias` / `FallShrink` | `BowImpactConfig` | how hard the sea drives the bow, and how the throw reads |

### 30.5 What round 2 does not claim

The measurement fixture proves the colour walk now spans the visible band instead of living in
invisible pixels; the window tests prove the foam no longer moves relative to the water it sits in; the
bow tests prove the mechanism is an impact rather than a speed ramp. **None of them claims the sea looks
right.** That is the owner's next eyeball, and it is the only acceptance bar this round has.


## 31. The mirror — a glass calm has a SURFACE, not a wavelength (owner ruling 2026-09-02)

> *"glass calm, i trust your judgement for the game, but we need reflections on water."*

Water-fidelity PR 5, register rows 5 + 13. **Tier A, `col.rgb` only.**

### What was wrong, named by the instrument rather than by an opinion

§11's sheen stamps the sky down the surface as `pow(0.5 + 0.5·sin(2π·pp.y / smearLen), 3)` at calm —
a **1.6 m sine band in world-Y, cubed**. On a dead calm that is a rug of hard horizontal stripes, and
the plate diagnostic proved the stripes are not *on* the reflection, they **are** it: zeroing
`_ReflectionStrength` took the glass sea's mean luma from **0.46 to 0.05** and its row-band contrast
from 0.165 to 0.001. Row 13 is the same defect from the side: the band fades with `_Chop` on a ramp
rather than with the water, so at sea state 0.25 it still held three quarters of its glass contrast.

### The form: 1/(1 + k·|slope|)

`_MirrorTiltSoft` 1 on `Water.mat` squares the tilt first, so the sheen's peak is round instead of a sharp line; `0` is
the line shown below.

A mirror has no wavelength. It has a **surface**: a level facet returns the sky to the eye, a tilted
one returns something else, so the sheen breaks up exactly where the water tilts and nowhere else.

The tilt is the SHARED wave field's own analytic slope — the same `waveSlope` the swell face shading
and #691's beam relief read (ADR 0018: one field, one slope, one computation), at the drawn
`_OceanSwellScale` frequency and already sampled at `Pixelize(worldXY)`, so the break-up is pixel-art
by inheritance rather than by a second snap.

```hlsl
float tilt        = length(waveSlope) * _MirrorTiltScale;   // shipped 6
float mirrorShare = 1.0 / (1.0 + tilt);                     // 1 dead-flat, falling smoothly, never clipping
band = lerp(band, _MirrorSheen * mirrorShare, _MirrorForm);  // _MirrorForm 0 = the shipped stripe, exactly
```

**Chop dissolves it for free — chop IS tilt** — which is row 13 answered by construction instead of by
another ramp over `_Chop`. And the light half of row 13 was never missing: the mirror reflects `sky`,
which is `_DayNightTint`, so a night mirror is a dark mirror and the moon path still walks it (the sky
CONTENT layer, §11's second half, is untouched).

⚠️ **`_MirrorSheen`'s default 0.3125 is a derivation, not a taste.** `(0.5 + 0.5·sin)³` averages
0.3125 over a period, so a level facet returning that much sky puts the SAME light on a calm sea as
the stripe it replaces. **This changes the form, not the exposure.** Measured on the glass plate:
mean wet luma 0.4618 → 0.3418 open water, 0.4886 → 0.3727 over the sand — and every bit of that drop
is the glitter below, not the sheen.

### ⭐ Glitter needs ripples — and the plate is what said so

With the rug gone, the loudest thing on a dead calm was the **sun-streak glitter**: a dense field of
fine vertical glints over the whole frame, reading as RAIN. It had always been there; the stripes were
hiding it.

It is also wrong, and for the same reason the mirror is right. A glint is a facet turned by chance to
send the SUN at the eye — the one thing a LEVEL facet cannot do, because it is already sending the
sky. So the streak rides `tiltShare = 1 − mirrorShare`, the mirror's exact complement: **one surface,
accounted for once.** A dead calm returns the sky and almost no glitter; a light air breaks both ways;
the path lights up as soon as there is a ripple to light it.

### The evidence, and the passthrough

`WaterFidelityPlateSweepTests.TheGlassCalm_IsAMirror_AndNotAStripedRug` shoots THREE arms on one
frozen scene at two viewpoints — the shipped stripe, the mirror, and the reflection removed entirely —
and requires two numbers to move in **opposite directions**: the row-band contrast (the std-dev of the
per-row mean luma; horizontal stripes and almost nothing else score on it) must collapse, while the
mean luma must not, because a change that killed the stripes *and* the light would be the reflection
deleted wearing a mirror's name. Measured: row-band **0.165 → 0.063** and **0.168 → 0.064**, against a
reflection-off control at 0.001 / 0.004.

`_MirrorForm = 0` restores the shipped stripe and the shipped all-over glitter exactly — both are
`lerp(x, y, 0)`, the float identity — and the three dials are serialized on `Water.mat` and all eight
presets (`Apply water preset` is a wholesale copy).


## 32. The whitecaps — the field places them, and they age like every other foam (owner ruling 2026-09-02)

> *"let the procedural field replace the caps."*

Water-fidelity PR 7, register row 7. **Tier A, `col.rgb` only.**

### The placement: one number

`capField = lerp(capField, capPat, _WhitecapTexStrength)`. At the **0.865** every shipped material
carried, that is not a blend — **painted slots PLACE, they do not decorate** (§10's standing law). The
painted sheet is 16 mirrored copies of one mark, so it gave 1.35 % coverage in a blow where the field
gives 9.95 % (measured 2026-08-05 on the cap field itself), and its hard mirrored silhouette is the
"dark shards" the gale plates show cut into the foam lanes.

**`_WhitecapTexStrength` → 0 on all nine materials, and the shader's own default with them**, so a
material that does not carry the key gets the field rather than the sheet. `Whitecaps.png` is NOT deleted
and the slot is NOT removed: both stay reachable and 1 still hands the caps back to the sheet exactly as
before. It is the owner's art; this records which source SHIPS.

⚠️ **All nine, because `_WhitecapTexStrength` is MOOD-EASED** (`WaterSurface.MoodFloatNames`): the live
value is lerped between the preset anchors by the weather, so one preset left at 0.865 would be a sea that
goes back to the stamp sheet whenever the weather leaned that way.

### The colour: born into the one foam language (`_CapAgeStrength`)

The advected wake buffer already walks the palette — `_PaletteFoam → _PaletteShallow → _PaletteMid`
through `WakeFoamKnots` — and the whitecaps composited a single flat `_FoamColor`, so the sea had two
whites in it. The cap's own lifecycle already knows which end of that walk a pixel is on:
`WhitecapLifecycleWave` returns a `breakCore` (the crest tip) and a `residual` (the milky trail behind),
and their ratio IS the age. Nothing accumulated, nothing re-derived — the decaying-quantity law: read it
from geometry.

```hlsl
capAge01 = residualLife / max(breakCore + residualLife, 1e-4);   // 0 fresh break, 1 milky residual
```

The caps then take the **same ramp through the same knots** the wake ages on, so a cap and a wake at the
same age are the same colour. That is all "one foam language" has to mean before row 2 can unify the rest;
row 2 itself is NOT done here. `_CapAgeStrength 0` restores the single flat white, bit for bit.

### ⚠️ …and it SHIPS AT 0, because this instrument could not show it

Whitecaps sit at **0.02–0.09 luma** in the only weathers that have caps, so a colour change is invisible
to the eye on a plate. The sweep therefore measures the **mean colour of the brightest decile of open
water** — where the foam is at any exposure — and shoots an ageing arm beside the shipped one. In an
ISOLATED run it read exactly as intended:

| cell | ageing 0.75 | ageing off | red:blue |
|---|---|---|---|
| gale, open water | (0.076, 0.101, 0.122) | (0.098, 0.126, 0.147) | 0.62 vs 0.67 |
| blow, NMC steep | (0.051, 0.147, 0.148) | (0.070, 0.166, 0.168) | 0.35 vs 0.42 |
| glass, open water | (0.3996, 0.4550, 0.5101) | (0.3996, 0.4550, 0.5102) | inert |

In the FULL SUITE the same blow comparison read **0.467 vs 0.470**. The direction survived; the magnitude
did not. What moved between the runs is `_Time`: which crests happen to be breaking decides which pixels
land in the decile, and that swamps a subtle colour walk on foam this dark.

**A look change nobody can see is not a look change anybody should ship.** So `_CapAgeStrength` ships at
**0** — the mechanism built, gated and off. Row 2, the foam-language unification, judges wake, surf,
fringe and caps together against one palette; that is where a foam palette can actually be judged, and it
inherits the code, the dial and these numbers rather than having to invent them. The arm stays in the
sweep as a reported diagnostic. What IS asserted is that the ageing is exactly inert on a sea with no caps
in it, at any dial setting.

### What the plates can and cannot settle

The A/B pair (`SHEET-caps.png`) is for the eye, and the eye is the acceptance: the sheet arm's hard
mirrored shards against the field arm's soft wind-streaked lanes. **The coverage numbers are reported, not
asserted**, and three drafts of the instrument are why:

- a **distribution-relative** bar (p50 + half the way to p95) reported 18.65 % coverage on a **glass calm**
  — every histogram has a bright tail;
- an **absolute white** bar reported 0.00 % in a **gale**, where the whole frame including its foam sits
  under 0.03 luma — foam is only white relative to the sea it is on;
- inside the breaker contour the **surf's** own whitewater is white by design, so both arms read 65–83 %
  there. That is the surf, not caps — the coverage now excludes the breaking water rather than pretending
  to measure caps inside it;
- and the blow cell's mean luma is not stationary between two shots of the same sea (0.106 and 0.145
  across two runs), so an arm-to-arm difference at this frame size would be measuring `_Time`.

The claim is asserted where it is exactly true — on the assets and the shader, in
`WhitecapStampSheetTests.TheProceduralField_PlacesTheCaps_NotTheStampSheet`. What the plate *does* assert
is that a **glass calm does not notice this PR at all**: zero wave amplitude is zero cap opacity by
construction, so whichever source is placing the caps there is nothing to place, and the sacred state
comes through untouched (both arms within 0.002 of each other).

---

## 33. One foam language — the surf and the caps walk the sea's own blues (register row 2, owner ranking 2026-09-04)

**The owner, 2026-08-27:** foam should churn *"through different shades of blue, distort and fade into the
ambient ocean over time."* **His ranking, 2026-09-04:** of the register's remaining look rows, **row 2 —
the foam language — is next.**

### The defect, in one line of YAML

`_SurfColor` is **(1, 1, 1) on all nine water materials, and no preset has ever moved it.** Meanwhile
`_FoamColor` — the white the shore fringe draws, the white the caps were born at, the white the wake
buffer starts its walk from — is the preset's own: (0.92, 0.97, 1) on the hero material, **(0.86, 0.84,
0.74)** in `Water_StirredBrown`, **(0.86, 0.88, 0.89)** in `Water_FoggySmother`, (0.95, 0.99, 0.98) in
`Water_Tropical`. So a silt-brown estuary and a fogbound grey harbour both drew a **neutral** surf, and it
stayed that neutral white from the break line out to its dying edge while every other foam in the frame
walked down the sea's ramp. Two foam languages meeting at a seam — the register's row 2, and what its
plates show.

| layer | its white, before | did it age, before |
|---|---|---|
| advected wake buffer | `_FoamColor` (the preset's) | **yes** — `WakeFoamKnots` → `WakeFoamRamp3`, since #665 |
| whitecaps | `_FoamColor` (the preset's) | built #719, **shipped at 0** |
| shore fringe | `_FoamColor` (the preset's) | no — and correctly: the wet edge is renewed continuously |
| **the surf's whitewater** | **`_SurfColor` (1,1,1), its own** | **no** |
| **the surf's lip** | **`_SurfLipColor` (1,1,1), its own** | **no** |

### The fix is one function, not three agreements

The walk was lifted out of `WakeFoamAgedColor` into a shared entry point, and every layer with an age now
composes through it:

```hlsl
float3 FoamAgedColor(float age01, float3 legacy, float strength, float3 body)
{
    float s = saturate(strength);
    if (s <= 0.001) return legacy;                 // the A/B, bit-exact, for every layer at once
    float  t    = WakeFoamKnots(age01, _WakeFoamWhiteHold, _WakeFoamBlueReach, _WakeFoamDeepReach);
    float3 lift = WakeBodyLift(body, _PaletteFoam.rgb, _WakeBodyLift, _WakeBodyWhiten);
    float3 ramp = WakeFoamRamp3(t, _PaletteFoam.rgb, lift, body);
    return lerp(legacy, ramp, s);
}
```

(As of W4-1, §47. When this section was written the walk ran
`WakeFoamRamp3(t, _PaletteFoam.rgb, _PaletteShallow.rgb, _PaletteMid.rgb)`, and the measurements below were
taken on that walk.)

`WakeFoamAgedColor` became a two-line adapter onto it (the wake's freshness clock, `_FoamColor`,
`_WakeFoamAgeStrength`); the caps pass `capAge01` and `_CapAgeStrength`; the surf passes its own age and
`_SurfAgeStrength`. **Two layers at the same age are now the same colour because there is one function** —
not because three transcriptions of one ramp happen to agree this week, which is exactly how they came
apart in the first place. `OneFoamLanguageTests` counts the calls: `WakeFoamKnots` and `WakeFoamRamp3` are
each reached from `FoamAgedColor` and from nowhere else.

### The surf's age: the energy, read before anything compresses it

```hlsl
float surfAge01 = saturate(1.0 - surfAlive);
```

`surfAlive` is `exp(-(marched metres / √(g·d)) / τ)` — a smooth, strictly decreasing function of the
march's own geometry, and the *same* functional shape as the wake buffer's own age proxy
(`1 − freshness/freshFloor` over an exponential clock). **What matters is not that it is smooth but WHERE
it is read:** before the density lift, before the metaball threshold, before the posterize that
`surfCover` goes through. That ordering is the whole of the decaying-quantity law (§29, #665) —
saturation destroys ordering, thresholding destroys range, quantization destroys resolution — and none of
the three is upstream of this read. The guard is written as *"the age must not be taken from
`surfCover`"* rather than as a rule about smoothness, because that is the mistake that was actually made.

The **lip** composes at age **0** deliberately: it is the crest that has this instant pitched forward, the
newest water in the frame. So it stops being its own pure white and becomes the sea's own foam anchor —
still the brightest thing in the surf, but the brightest thing in *this* sea. The **barrel** is untouched:
a hollow in the water is a shadow, not churn, it has no age to walk, and its darkness is the whole reason
a tube reads as a tube.

### One strength, not three fractions

`_SurfAgeStrength`, `_CapAgeStrength` and `_WakeFoamAgeStrength` all ship at **1** on all nine materials.
That is arithmetic rather than taste: at 1 every layer is the *pure* ramp and its legacy colour has been
lerped entirely away, so the surf's (1,1,1) and the sea's `_FoamColor` converge on the same value at the
same age. At any fraction below 1 each layer keeps a different share of a different white and the sea has
two foams again, merely closer together — `TheSurfAndTheWake_AtTheSameAge_AreTheSameColour` is that
argument as a test. Each dial's **0 is still the exact passthrough**, per layer, which is the A/B a
reviewer takes.

The one thing this did *not* have to change, and could most easily lose: the fringe is already born where
the walk starts, because `_FoamColor` == `_PaletteFoam` on every material today. Nothing in the shader
couples them, so a retune that moved one and not the other would put a second white back in the sea
without touching a line of code — `TheSeaHasOneWhite_TheFringeIsBornWhereTheWalkStarts` holds them
together.

### What the band actually does now, measured (not asserted from memory)

`BreakerWhitewaterAgeMeasurementTests` runs the production chain — `BreakerMath`'s march and energy, then
`WakeFoamAgeing.Shade` itself, at the knots and palette anchors read out of `Water.mat`'s YAML — down the
drawn surf band of a 1:25 shoal:

| | as shipped before | one foam language |
|---|---|---|
| distinct colours across the drawn band | **1** | **61** |
| that one colour | `_SurfColor` (1.00, 1.00, 1.00) | — |
| born at the break line | (1.00, 1.00, 1.00) | **(0.92, 0.97, 1.00)** = `_PaletteFoam`, exactly |
| dying at the outer edge | (1.00, 1.00, 1.00) | **(0.08, 0.26, 0.50)** = `_PaletteMid`, exactly |
| distance travelled down the palette | 0.000 | **1.208 of the ramp's 1.208** — the whole walk |

⚠️ **A metric has to name what it counts, and this one nearly did not.** The first draft asserted the
#665 bar — *no single colour may own more than 10 % of the band* — and read **31.7 %**. That is not the
defect coming back: a three-knot ramp has two DELIBERATE flat runs, the white HOLD at the break line (the
churn itself) and the terminal anchor past `_WakeFoamDeepReach` (the tail, dissolved into the ambient blue
at vanishing coverage), and counting those scores the ramp's own design as the fault it was built to cure.
So the resolution claim is made over **the walk** — the samples strictly between the first and the last
knot, the stretch that used to be flat white — where **all 59 samples are 59 distinct colours**; and the
band-wide claim became *the commonest colour must be one of the ramp's own end-stops, never a value the
walk stalled on*. It is `_PaletteMid`, the tail's ambient blue, at 30.7 %.

> **W4-1 (§47) moved the far end.** The band now dies into the water it rides on, not into `_PaletteMid`:
> the test runs the sweep over Water.mat's water at 1 m (`DepthRamp.png` texel 56, #5e7e78), so "dying"
> is that water and the span is foam → water. The table above is the measurement as it was taken.

### …and what it does on the plates (`SHEET-foam.png`)

Both arms of each cell, scored over the water pixels the dial moved:

| cell | floor | moved | of the water | mean of those pixels: as shipped → one language | b − r |
|---|---|---|---|---|---|
| NMC sand shoal, blow, spring low | **0 px** | 194 500 | 25.2 % | (0.778, 0.828, 0.833) → (0.507, 0.609, 0.637) | 0.055 → **0.130** |
| NMC steep, blow, spring low | **0 px** | 76 809 | 13.9 % | (0.487, 0.513, 0.523) → (0.431, 0.479, 0.501) | 0.036 → **0.071** |
| open water, gale, mean | **0 px** | 381 867 | 41.4 % | (0.031, 0.048, 0.063) → (0.002, 0.005, 0.011) | 0.031 → **0.010** |
| open water, **glass**, mean | **0 px** | **0** | 0.00 % | — | — |

The surf cells are the row, delivered: a quarter of the sand shoal's water changes, and the foam the walk
touched ends up darker and **2.4× bluer**. Glass is untouched, exactly.

⚠️ **The gale cell is the one line on this sheet that wants the owner's eye, and it is the CAPS, not the
surf.** Those 381 867 pixels are cap pixels, and they lose almost all of their contribution: (0.031 →
0.002 mean, on a frozen arm where the caps are nearly the only content). The mechanism is in
`WhitecapLifecycleWave`: `capAge01 = residual / (breakCore + residual)`, and behind the crest `breakCore`
is 0 while `residual` is not — so a cap's age is graded *across* the crest and then pinned at 1 over the
whole back face. The caps therefore JUMP to the ramp's far end (`_PaletteMid`, (0.18, 0.24, 0.28) in
`Water_StormGrey`) instead of walking to it, and in a gale the milky residual all but disappears. That is
one dial — `_CapAgeStrength` — and it can be dialled back on its own without touching the surf.
**Logged as a register observation for the next pass rather than fixed here: giving the caps a graded age
is a new mechanism, and the ranking asked for a dial-and-blend.**

### The instrument: the arms shot on a stopped sea, over water, with the floor stated

#719 could not settle the cap ageing on a plate. Its proxy was the mean colour of the brightest decile of
open water, and it moved because `_Time` decides which crests are breaking and therefore which pixels land
in the decile: an isolated run read red:blue 0.62 vs 0.67 in a gale, the full suite read 0.467 vs 0.470.
The direction survived; the magnitude did not. **The fix was not a better bar — it was to get `_Time` out
of the comparison.** Two drafts were needed, and both failures are worth keeping:

1. **"Both renders in one call" does not hold in EDIT mode.** The tree-lighting lane reached a 0-px floor
   by shooting both arms inside one main-thread body, on the reasoning that no frame passes so `Time.time`
   cannot advance. In play mode that is true. In edit mode the shader clock follows *real* time, and each
   shot encodes a 1.6 MB PNG on the way past: the floor came back at **458 937 px of 921 600** — half the
   frame, from a boiling churn and a drifting sky. So the measurement arms are shot with every
   `_Time`-driven layer zeroed (`BreakerBoreLookTests.FrozenLayers`, which reaches 0 px on this same sea,
   plus the surf's own two clocks — `_SurfEvolveSpeed` and `_Flow` — which that fixture sets separately).
   The two LOOK columns of the sheet stay LIVE: the owner judges the sea he will actually see.
2. **…and the steep stretch still read ~1 270 px, which turned out to be this test keeping four stages
   alive at once.** Every other test in the sweep builds ONE stage and gets a full TearDown; this one walks
   four cells inside a single test, so four seas and two terrains were live together and a shot was of
   whichever of them published last. Tearing each stage down before the next is built takes every cell's
   floor to **0** — and it also fixed three sweep tests that were failing their orientation check with the
   island drawn as open water, because NUnit orders a fixture's tests alphabetically and `TheFoam…` runs
   before `ThePlateSweep…`. The metric also counts **wet pixels only**: foam is never on land, and land is
   where the layers no water dial can freeze live.

What is scored is the set of water pixels the dial MOVED — a set the metric can name — and the mean colour
of exactly those pixels on each arm. The null case is the glass calm: no waves, no cap opacity, no surf,
so the moved count must be **exactly zero**, and glass calm stays sacred by measurement rather than by
argument. `SHEET-foam.png` carries the live pair plus a ×6 difference column, because on dark water a real
colour change is a couple of LSBs and the eye needs it amplified before it can judge *where* it landed.

### Out of scope, and why

- **`_SurfDepositStrength` stays at 0.** The deposit (the surf marking the advected buffer, §28, built in
  #699) fires on the **bore's pulse** — one front per crest — and the drawn surf has no front until
  `_SurfBeatStrength` comes up, which is the owner's still-owed dials-ON call. Turning the deposit on
  alone would put beat-timed marks on a sea whose drawn surf is a standing band: a *third* language, not
  one. It goes up with the beat, in the same nod.
- **The shore fringe keeps its flat white.** It has no age — the wet edge is renewed continuously, which
  is `WakeFoamAgeing.ShadeFresh`'s doctrine — and it is already born at the anchor the walk starts from.
- **The barrel keeps `_SurfBarrelColor`.** A hollow in the water is a shadow, not foam.

### ⚠️ A debug colour composed through the walk is not a debug colour

`BreakerSurfRenderTests` and `BreakerBoreLookTests` measure the surf by painting it a colour nothing else
in the frame draws and subtracting a surf-off twin. At `_SurfAgeStrength` 1 the walk *replaces* whatever
colour it is handed with a convex combination of the palette anchors, so the estimator would score the
palette instead of the surf. Both fixtures now pin the walk to its passthrough on their debug arms and
keep the shipped value on their LOOK shots. ⚠️ **Either** colour, not just the sheet's:
`ThePlungingAnatomy_DrawsOnlyWhereTheSlopeEarnsIt` paints the **lip alone**, and keying the pin on the
sheet's colour left the walk live over a red lip — the lip came back as the palette's foam anchor and the
test read *"no lip was drawn"*.

## 34. The sun side — the light gets a colour and the swell gets a face to turn (register row 11, owner ranking 2026-09-04)

The owner: *"the light needs to affect the environment."* At golden hour ADR 0013 multiplied the whole
frame by the tint (0.866, 0.529, 0.356) and the sea took that orange exactly as the beach and the mirror
stripes did. The fragment's only sun terms were `_SwellFaceShade`, which adds the **same amount to r, g
and b** — a value, not a colour — and the glitter, which the register had already judged illegible
against row 5's stripes. So there was no warm side and no cool one.

### What it is

`_SunSideStrength` (0..2, **1.7** on all nine materials) adds a **COLOUR** where `_SwellFaceShade` adds a
**VALUE**, on the **same signed facing**. The facing was hoisted out of the shading block for this: there
is one field slope, it is turned into a facing in exactly one place, and both terms read it. Neither dial
can switch the other off, and the sea cannot grow a second normal on the next retune.

```hlsl
float3 sunChroma = tintRGB - tintGrey;              // the light's own hue, derived
float  sinSq     = 1.0 - e * e;                     // e = _SunElevation = cos(solarX * pi/2)
float  elevGate  = smoothstep(0.0, 0.12, e) * sinSq * sinSq;
col.rgb += sunChroma * (faceSigned * max(_SunSideStrength, 0.0) * elevGate * swellReadGate);
```

**The two colours are not authored.** They are `_DayNightTint`'s deviation from its own grey — at 17:00
that is (+0.282, −0.055, −0.228), orange, derived and never typed — and for the lee face, that deviation
**negated**, which is the complement the sky throws into a shadow. Warm sun, cool shade, the actual
physics of a low sun, and no new palette constant for a wholesale preset to forget (§13's trap). It is
deliberately **not normalized**: a colourless light has a zero deviation and the term self-cancels, with
no divide, no epsilon and no guard.

### ⚠️ The trap: the golden hour's sun is not low

The obvious gate is "strongest when `_SunElevation` is small". It is wrong here, and quietly so. Sunrise
6 / sunset 20 puts **solar noon at 13:00**, so the register's golden hour (17:00, found on the profile as
the warmest still-bright afternoon tint) sits only 4/7 of the way to the horizon and publishes
`e = 0.6235`. A `1 − e` gate would have been **weakest exactly where the register complains**, and the
plates would have shown almost nothing while the code read perfectly well.

The gate is instead `sin⁴` of the solar arc angle. Since `e = cos(solarX·π/2)`, `(1 − e²)` is `sin²`, so:

| hour | `_SunElevation` | gate |
|---|---|---|
| solar noon 13:00 | 1.0000 | 0 exactly |
| the plates' noon 12:00 | 0.9749 | **0.00245** |
| golden hour 17:00 | 0.6235 | **0.37364** |
| horizon 20:00 | 0.0000 | 1 |
| night 02:00 | −0.7818 | 0 (the `smoothstep`) |

A **152× separation** between the two hours the sheet photographs — which is what makes the noon column
provably blank rather than merely faint. The `smoothstep` is load-bearing and not decoration: `sin⁴` is
symmetric about the horizon and reads **0.151 at 02:00**, i.e. a sun side on a night sea.

### Measured, not argued (`SunSideMeasurementTests`, no GPU — CI runs it)

A sun side is a claim about a **split between two populations**, and the populations are not a screen
rectangle — they are the faces of a moving swell. So every number is a **centroid over faces**: each
sample is assigned to the sunward or lee population by its own facing.

| | value | as a fraction of the mirror's 0.063 row-band contrast |
|---|---|---|
| warm/cool split (r−b) at golden hour | **0.06298** | **1.00×** |
| the same split in luminance | 0.00908 | 0.14× |
| worst channel at noon | 0.000014 | 0.003 of one 8-bit code |

It is a **hue** signal, not a second brightness layer competing with the mirror — which is why it is
legible against stripes that own value.

**The controls are the point.** A term that lifts BOTH faces genuinely brightens (luma +0.011 on each) and
scores a warm/cool split of 0.0001 — 0.16 % of the real term's. And ⚠️ the honest baseline is not zero:
because ADR 0013 **multiplies**, the signed GREY `_SwellFaceShade` already in the sea comes out orange on
the lit face and blue on the shaded one all by itself — grey × orange is orange. It gets an **incidental
split of 0.00513 for free**. "The sunward face got warmer" is therefore *not* evidence of a sun side. The
claim is that this term is **12.3× that accident**, and that is the number that answers the register's
*"none is legible"*.

Sheet: `SHEET-sunside.png`, four cells, **0-px noise floor on every one**. Golden hour moves 1.05 % of the
shoal's water and 8.70 % of the open sea; **noon moves exactly 0 px, and a glass calm exactly 0 px** — the
term shares the modelled swell's calm gate, so row 5's sacred mirror is untouched by construction.

The shoal moves so much less than the open sea for a reason worth knowing: this term composes into
`col.rgb` **before** the surf band does (the sun side ~4863; the surf lerps over it at ~5233–5273), so
wherever whitewater covers the water it covers the sun side with it. `nmc-sand` at spring low aimed down
the longest surf run is mostly surf and drying beach; West Water is open swell with no surf at all.

Cost: **~25 scalar ops per fragment, no new texture read** (rule 7). `_SunSideStrength 0` is an exact
passthrough.

### ⚠️ What shipping it uncovered — register row 25

The term is correct and the controls are clean, but **it has nowhere legible to land on open water**, and
that is not row 11's fault. Two shipped decisions meet:

- the modelled swell's calm gate (`_SwellReadSeaStateLo 0.28` → `Hi 0.45`, the owner's 2026-07-08 tuning
  so a glassy calm shows no read) means the swell terms are **0 at glass and at light airs**, awake only
  at blow and above;
- at blow and above the drawn sea is **near-black**: open water's mean wet luma falls **0.176 → 0.012
  between light and blow at NOON**, a 15× cliff, and it is not a West Water quirk — `nmc-sand` at a blow is
  0.454 at spring low but **0.026 at mean tide**, because the bright low-water plate is exposed sand, not
  water.

So "the swell reads" and "the water is visible" barely intersect. PR 9 **refused to widen the owner's calm
gate** as a workaround for a defect that is not row 11's; row 25 carries the numbers and the two candidate
directions, both of which are his call.

---

## 35. The wake DISPERSES — an area-preserving stamp (register row 26b, water fidelity PR 11b)

**The owner, 2026-09-04 and 2026-09-06:** *"foam fades behind boat but doesnt disperse in width"* ·
*"the foam always stays to the original foam path, it doesnt widen over time and fade away."* Pillar P1.

PR 11a (#741) fixed where the trail is ROOTED — at the transom, foreshortened by the hull's own bake
elevation. It fenced the WIDTH deliberately, and this is that.

### 35.1 Why the buffer cannot simply blur

`FoamBuffer`'s cell law (§28) makes every frame's scroll an **exact integer texel `Load`**: the
window's origin is snapped onto a world lattice, so a foam cell belongs to a place on the sea and the
frame-to-frame copy is a move, never a resample. That is what stops the whole wake crawling under a
camera pan, and it is not negotiable. The price is that the buffer has **no diffusion term at all** —
a laid trail can decay, and it can drift bodily downwind, but nothing in it can spread. `RadiusMeters`
is a constant stamped at birth, so the band is exactly as wide at 25 m astern as it is at the transom.

PR 11a measured the two cheap ways out and both are dead:

- **A compose-only reveal cannot widen.** The drawn band already sits at **78 % of the stamp radius**
  (1.86 m of 2.4 m on the cape), where the profile has fallen to 0.425 and is heading for 0. Dropping
  `_WakeFoamThreshold` moved the band 1.86 → 1.91 m. You cannot reveal width that was never stamped.
- **A naive stamped skirt widens but MULTIPLIES.** Coverage accumulates over passes, so "faint enough
  to hide while it is young" is not one constant but a function of speed, deposit rate and dt. 11a
  measured the drawn integral going 9356 → 13052; measured again here per age bin, on the injection
  side, the same skirt lays **8.72× the shipped foam**.

So the width has to be laid **at injection, against each deposit's own age** — never as a filter over
the target between frames.

### 35.2 The family: area-preserving by construction

Take a deposit's lateral profile to widen with age while its amount falls by the ratio of the
profiles' integrals. The shipped injection profile is `falloff(d/w) = 1 − smoothstep(0.5, 1, d/w)`,
whose lateral integral is exactly `1.5·w`, so the family is

```
P_w(d) = (Φ / 1.5w) · falloff(d/w)        ∫P_w dd = Φ  for every w
```

Every member lays the same foam. Widening therefore changes the **distribution** of a hull's churn and
never its total — which is the charter's term, and it is what the naive skirt could not do.

The width law is a **slope**, bounded by the Kelvin wake's own half-angle:

```
w(s) = r₀ + κ·s          κ = fraction · tan 19.5°   (tan 19.5° = 0.354119)
```

`s` is distance astern, so the reach `S = (w_max − r₀)/κ` is the **same at any speed** — which is why
the track can be sampled at fixed spacing and no per-node width has to be sent to the shader.

### 35.3 ⚠️ The conserved quantity is the disc's AREA integral, not its cross-section

The obvious number to conserve is the lateral cross-section, `1.5·r₀`. It is the wrong one, and using
it makes an "area-preserving" stamp lay **1.4× the shipped foam** — measured, before it was caught.

A parcel of sea is not stamped once. It is stamped for its whole **dwell** under the passing hull, and
the shipped stamp is a disc, so what actually lands on a metre of track is the disc's *area* integral:

```
A_disc = ∬ falloff(|p|) dA = 2π ∫₀¹ falloff(ρ)·ρ dρ = 0.575π = 1.806416   (× r₀²)

Φ₀ = rate · A_disc · r₀² / speed          foam laid per METRE OF TRACK
```

`FoamBuffer.StampAreaIntegral` / `ShippedFoamPerMetre`. Note the `1/speed`: a slower hull dwells longer
over each parcel and correctly leaves a denser mark.

### 35.4 ⚠️ An additive buffer retains the ENVELOPE, not the current profile

Nothing can take foam back out of the core as a profile spreads. So what the sea ends up holding is not
`P_{w_max}` but the family's **envelope**:

```
envelope(d) = max over w∈[r₀, w_max] of falloff(d/w)/w
            = falloff(d/r₀)/r₀                  d ≤ x*·r₀      (flat core)
            = 0.5402084 / d                     the middle      (the band thins as 1/d)
            = falloff(d/w_max)/w_max            d > x*·w_max    (→ 0 at w_max)
```

`x* = 0.5796825` is `argmax x·falloff(x)`, the root of `8t³ − 3t² − 6t + 1` at `t = 2x − 1`;
`WakeDispersalStampTests` re-derives both by search rather than trusting them. Note that the outer
taper is **the family's own** — no third curve is chosen, so there is nothing here to tune.

Conservation is therefore stated on the envelope (`FoamBuffer.EnvelopeIntegral`, a 64-panel Simpson so
it stays pure and deterministic), not on the instantaneous profile. Stating it on the profile and
stamping the envelope anyway is how an area-preserving term still overshoots.

### 35.5 The dispersing share is DERIVED, not a third dial

How much of a hull's churn leaves her own band is the fraction of the fully-spread profile lying
outside the original half-width:

```
β = 1 − (4/3)·F(r₀/w_max)          F(x) = ∫₀ˣ falloff(u) du   (closed form; F(1) = 0.75)
```

0 exactly when `w_max = r₀`, 1/3 at a 2× envelope, **7/15 at the shipped 2.5×**. The stamp keeps
`(1 − β)` and the edge carries `β`, so the two together lay exactly `Φ₀`. Because β is 0 at the
passthrough, a spread dial of 0 leaves the injector's amount line **untouched, bit for bit**.

### 35.6 The stamp: the envelope's edge, laid once

The edge sweeps outward at `κ·speed` and lays the envelope value **once** at each lateral distance, as
a soft triangular ring of half-width `δ` whose integral over the passage is exactly 1:

```
amount(d) = gain · envelope(d) · max(0, 1 − |d − w(s)|/δ)
gain      = β · Φ₀ / ∫envelope · κ · dt / δ          ← FoamBuffer.EdgeGain
δ         = max(2 cells, 4·κ·speed·dt)               ← FoamBuffer.EdgeWidth (derived, not a dial)
```

**The speed cancels.** `Φ₀` carries `1/v` and the edge's advance carries `v`, so the gain has no speed
term at all: a hull losing way lays a fainter ring rather than dividing by nothing, and no
minimum-speed gate exists anywhere in the term.

Laying the envelope **once at the sweeping rim**, rather than re-stamping the whole widened profile
every frame, is not a stylistic choice — §35.8 is why it is the only version of this term an 8-bit
buffer can actually hold.

### 35.7 The two pre-checks the charter asked for, answered with numbers

**Pre-check 2 — does widening fight #724's age-walk?** It would have. The dispersal lands foam on water
the hull never churned, where the freshness channel was never marked, and an unmarked texel reads
`age01 = 1` — the far end of the colour walk. The whole widening band would have been born the deepest
blue right beside a white core. So the edge marks freshness with **the value a mark made now would have
decayed to by then** (`FoamBuffer.AgeMark`); because the freshness update is a MAX, that is a no-op
inside the churn band and correct outside it. At the shipped envelope the rim is 12.71 m astern = 3.09 s
old, so it is born at **age01 0.414** instead of 1.000 — it walks the blues instead of jumping to their
end. Across the dispersal the mark takes **64 distinct codes of 256**, so the walk is a walk and not a
staircase.

**Pre-check 1 — does the buffer's clock outlive a visible widening?** It outlives it and then some, and
the answer is a finding rather than a knob. See §35.8.

### 35.8 🔴 FINDING: the buffer is 8-bit, and that bounds two very different things

The foam buffer is `RenderTextureFormat.RG16` — **8 bits per channel**. The pass multiplies the previous
value by a decay factor, adds this frame's deposits and writes the result back into those 8 bits, so
**a per-frame change below half a code (1/510 ≈ 0.00196) rounds back to where it started and is lost.**

**(a) What that does to the DECAY — a shipped defect, not PR 11b's, reported here with its numbers.**
The decay is a multiply, so its per-frame change is largest at full white:

| channel | half-life | 30 fps | 60 fps | 120 fps | 144 fps |
|---|---|---|---|---|---|
| coverage R | 6 s | 0.980 codes/frame at white — decays above stored 0.51 | **0.491 — under the floor at every stored value** | 0.245 — never | 0.204 — never |
| freshness G | 4 s | 1.469 — decays above 0.34 | 0.735 — **stalls at stored 0.680** | 0.368 — never | 0.307 — never |

At the PC-first 60 fps baseline **the coverage channel does not decay at all**, and the freshness clock
stops a third of the way down. The wake leaves the 96 m window and the compose's lace tears at it,
but nothing in the buffer fades — and the better the machine, the more permanent the foam. The owner's
sentence names two things: *"it doesnt widen over time"* is this PR's, and ***"and fade away"* is this
table.** It was deliberately **not fixed in PR 11b**, because that charter's acceptance requires the
spread dial at 0 to reproduce 11a's trail bit for bit and every candidate fix changes every stored
value. ✅ **It is register row 28, and §36 below is how it was fixed.**

**(b) What it does to THIS term — guarded, because it is ours.** It is the reason the stamp lays the
envelope once at the rim instead of re-stamping the profile. Both arms, at the band's visible rim
(5.15 m), in codes written per frame:

| | 30 fps | 60 fps | 120 fps | 144 fps |
|---|---|---|---|---|
| the edge, laid once at the rim | 5.11 | **2.55** | 1.28 | 1.06 |
| the same foam re-stamped over the deposit's life | 0.36 | 0.18 | 0.09 | 0.07 |
| the rounding floor | 0.5 | 0.5 | 0.5 | 0.5 |

The re-stamped form — the version the charter's formula describes most directly — is **below the floor
at every frame rate**: it is quantized away and draws nothing. `FoamBufferQuantizationTests` shoots both
arms in one run. **This is also what bounds the envelope dial**, and it is why that dial's tooltip cites
this section rather than taste.

### 35.9 What it measures

Cape Islander (2.4 m half-beam), 8 kn, 60 fps, the shipped dials (spread **0.8** of Kelvin, envelope
**2.5** half-beams). Every arm below is computed in the same run; the sabotage arm is the calibration
(`a-guard-with-an-absolute-bar-rots-on-a-good-change`).

**Conservation, per age bin, at injection** — foam laid per metre of track:

| | shipped (11a) | area-preserving (11b) | naive skirt (sabotage) |
|---|---|---|---|
| age 0–1 s | 6.3205 | 5.0716 | 17.4702 |
| age 1–2 s | 0.0000 | 1.0261 | 15.5218 |
| age 2–3 s | 0.0000 | 0.2434 | 19.8940 |
| age 3–4 s | 0.0000 | 0.0006 | 2.2299 |
| **total** | **6.3205** | **6.3416 (1.003×)** | **55.1159 (8.72×)** |

The shipped row reproduces `ShippedFoamPerMetre` to 0.00 %, which is what makes the comparison a
measurement rather than a coincidence. Note the shape of it: the shipped stamp is **done** with a parcel
inside its own radius, and the dispersal is still working on that same water two seconds later. That is
the widening, as arithmetic.

**The band's drawn half-width against age** (the compose's own 0.12 threshold):

| age astern | shipped (11a) | dispersing (11b) | ratio |
|---|---|---|---|
| 0.25 s (1.0 m) | 2.06 m | 2.69 m | 1.30× |
| 0.50 s (2.1 m) | 2.06 m | 3.06 m | 1.48× |
| 1.00 s (4.1 m) | 2.06 m | 3.56 m | 1.73× |
| 1.50 s (6.2 m) | 2.06 m | 4.19 m | 2.03× |
| 2.00 s (8.2 m) | 2.06 m | 4.69 m | 2.27× |
| 3.00 s (12.3 m) | 1.94 m | 5.06 m | 2.61× |
| 6.00 s (24.7 m) | 1.94 m | 4.94 m | 2.55× |

The shipped column is the defect: **the same width at every age**. The dispersing column widens over the
first 12 m astern — the reach — and then holds what it reached, which is also what a real wake does once
the churn has spread as far as the hull's disturbance can push it.

**And it does not depend on how fast she is going:** laid/shipped is 1.002× at 3 kn, 1.003× at 8 kn,
1.005× at 14 kn (the residual is the harness's own cell/step discretisation, and it shrinks with dt).

⚠️ The 6 s row is **one cell narrower** than the 3 s row, and that is the trail FADING: the edge lays
out to the envelope and stops, after which the band can only decay. Note where it fades, though — the
harness decays in double precision, and the shipped 8-bit buffer's coverage does not decay at 60 fps
at all (§35.8 (a) / register row 28). The widening lands in this PR; the fading is still owed.

### 35.10 The dials, and what is deliberately not one

Both live on `FoamInjector`, beside every other injection tunable. ⚠️ Not on `WakeConfig`, which the
charter named: that struct belongs to `BoatWakeEmitter`'s **sprite** trail — a different system with a
different lifetime — and hanging the buffer's keys off it would cross a seam for the sake of a name.

| key | shipped | what it is |
|---|---|---|
| `_spreadKelvinFraction` | **0.8** | how fast the churn spreads abeam, as a fraction of the Kelvin slope. **0 is the passthrough — 11a's trail, bit for bit.** |
| `_spreadEnvelopeHalfBeams` | **2.5** | how wide it gets, in multiples of the band's own half-width (so a dory and a tanker disperse alike). 1 is also a passthrough. |

Derived and therefore NOT dials: the dispersing share β (§35.5), the edge's soft width δ (§35.6), the
envelope's shape and its integral (§35.4), the age mark (§35.7).

### 35.11 Limits, stated

- The trail's **track** is sampled at six nodes at equal arc length. Five sub-segments hold a 90°-over-
  the-reach turn to about 10 cm; three would hold it to 27 cm, and a single straight extension astern of
  the transom misses the track by over a metre. Under a harder turn than that the edge cuts the corner.
- Intermediate nodes take the age mark as `tailMark^u`, which is exact at a steady speed and a small
  **phase error in the colour walk** — never in the geometry — while she is accelerating.
- ⚠️ The ring is gated **astern of the transom**, and that gate is load-bearing rather than tidy: a
  polyline projection CLAMPS, so without it every texel forward of her lands on node 0 and the
  `u = 0` ring closes into a full circle around the boat, laying on water she has not reached yet.
  Measured: **1.65× what the edge is entitled to, +30 % of the whole stamp.** The TAIL needs no such
  gate, because the envelope is exactly 0 at its own outer edge — a property of the family, not a
  special case.
- A wake still being born has a short track, so the envelope is cut down to what her available track can
  reach and β, the envelope integral and the gain are all computed from *that*. Conservation therefore
  holds while the wake is growing, not only once it is full length.
- ⚠️ **The edge is fed the WAKE channel alone.** Its premise is that the rim sweeps past a parcel once,
  and the rim only moves because she does — with no way on it stands still and paints the same ring into
  the same water every frame until it saturates, which is a burnt-in circle round a moored boat. So the
  dispersing share is taken out of only the part of the stamp she makes by MAKING WAY; a hull slapping at
  anchor churns in place exactly as she does today, and the two halves stay conserved against each other
  at any mix of the two channels.
- The reach is a distance, so **the widening stops at the envelope** and the rest of the visible trail
  holds the width it reached. Extending it further is bounded by §35.8 (b), not by this term.
- Everything here is presentation state: it reads the sim, feeds no sim, and enters no save
  (rule 5 / ADR 0008).
## 36. The wake FADES — sixteen bits, because eight could not hold a decay (register row 28)

**The owner, 2026-09-04 and again 2026-09-06:** *"foam fades behind boat … and fade away"*;
*"it doesnt widen over time **and fade away**."* §35 was the widening. This is the fading, and it was
never a look problem: §35.8 (a) measured it, and the answer was the render target.

### 36.1 What was actually wrong

The advect pass computes at full float precision and then **writes into a render target**. The target
was `RenderTextureFormat.RG16` — 8 bits a channel — and the decay is a MULTIPLY, so the change it makes
in one frame is proportional to the value stored. At the PC-first 60 fps baseline the largest change the
coverage channel can make, the one at full white, is **0.491 of a code**. Round-to-nearest sends that
straight back where it came from. The channel did not decay **at any stored value**; the freshness clock
stalled at stored **0.680**.

Three things follow, and they are why this hid for two months rather than two days:

- **It is frame-rate dependent in the worst direction.** The change scales with `dt`, so a *better*
  machine gets *more* permanent foam. At 30 fps the coverage channel does move (above stored 0.51) and
  the freshness clock walks most of its ramp; at 120 fps and above neither moves at all.
- **Something else was doing the fading.** The trail still left the 96 m window, and the compose's lace
  still tore at it. Every "fade" anyone had seen was the WINDOW, not the decay.
- **Every shipped guard was green through it.** `FoamBufferTests.DecayFactor_HalvesAtTheHalfLife_AndComposes`
  and `HalfLife_SetsAVisibleLifetime_NotAnInstantPop` measure the FACTOR, in float, and the factor was
  always correct. Nothing asked what the BUFFER did with it. A term is not running until something
  measures it **through the thing that stores it** — which is what `FoamBuffer.Store` now is, and what
  every arm of `FoamBufferFadeTests` goes through.

### 36.2 The fix, and the format the policy prefers

`FoamBuffer.FormatPreference` is the list, best first, and `FoamBuffer.SelectFormat` takes the widest one
the device will actually render to (`SystemInfo.SupportsRenderTextureFormat` in production, an injected
predicate in the guards — `SystemInfo` on a null graphics device answers for no device at all).
`IsoFacetHullFeature` asks it every allocation; **no format literal is typed at the descriptor any more**,
and a source tripwire keeps it that way, because a constant typed there is the exact shape this defect
shipped in.

| rung | format | codes | the decay at 60 fps | why it sits here |
|---|---|---|---|---|
| 1 | `RG32` (R16G16_UNORM) | 65 535 | 126.06 codes/frame at white; stalls only below stored **0.004** | uniform codes are the right grid for a quantity that lives in [0,1] |
| 2 | `RGHalf` (R16G16_SFLOAT) | — | never stalls, but **biased**: a texel at 1.0 reads 0.5073 after one 6 s half-life at 60 fps and 0.5347 at 144 fps, against `RG32`'s 0.50001 | GLES3 makes RG16_UNorm optional as a colour target and RG16F core — this is the mobile rung (rule 7) |
| 3 | `RG16` | 255 | **0.491 codes/frame — under the floor at every stored value** | the shipped stall. A device with neither 16-bit format still gets foam rather than none, and it is NAMED rather than silently reintroduced |

The half float's bias is not a tuning accident: its mantissa grid is **constant across an octave** while
the decay's change is **proportional to the value**, so round-to-nearest over-steps at the top of each
octave and under-steps at the bottom, and the residue depends on `dt`. A UNORM's grid is uniform, so the
same multiply lands within half a code everywhere. `FoamBuffer.Store` models all three exactly — the
binary16 rung by snapping to the IEEE grid rather than calling `Mathf.FloatToHalf`, which is a native
ECall this class must not depend on if its arithmetic is to run with no editor under it.

**Budget (rule 7).** At the shipped 96 m window the buffer is 768² texels; the ping-pong pair goes from
**2.25 MB to 4.50 MB per camera** (+2.25 MB), against the seabed bake's 1.0 MB and an ARGBHalf reflection
target at camera resolution. `TheBudget_DoublesTheBuffer_AndIsStatedInBytes` prints it and holds it under
a stated 8 MB, past which the WINDOW dial — not the format — is what needs the conversation.

### 36.3 What it buys, measured

| | shipped `RG16` | fixed `RG32` |
|---|---|---|
| a texel at 1.0, coverage, reaches ≤ 0.5 within one half-life ±1 frame | **never**, at 30/60/120/144 fps | 181 / 360 / 720 / 865 frames — always |
| the same for freshness | **never** | 121 / 241 / 481 / 577 frames — always |
| where the coverage decay comes to rest at 60 fps | **1.000** (it does not move) | 0.00395 — far below the compose's 0.12 |
| the freshness clock at 60 fps | rests at 0.678 → `age01` 0.322 → ramp **0.305**, so #724's SHALLOW blue (0.5) is never reached | rests at 0.0026 → `age01` 0.997 → ramp **1.000**, the whole walk |
| distinct stored values along that walk | 83 | 2016 |
| what the buffer HOLDS 3 / 6 / 12 s after a cape's pass, as a fraction of what she laid | 1.0000 / 1.0000 / **1.0000** | 0.7071 / 0.5001 / 0.2502, against the decay's 0.7071 / 0.5000 / 0.2500 |

⚠️ **Nothing of PR 11b's was re-based, and that is the point.**
`WakeDispersalStampTests.ConservationPerAgeBin_...` states its conservation **at injection** and walks its
parcel of sea in `double`, so the render target cannot touch its numbers — which is exactly why a guard on
the stamp could never have caught this. The statement this PR owes is the last row of the table above:
what the buffer HOLDS at age t against what was laid at birth times the decay over t, with every cell
going through `FoamBuffer.Store`
(`WhatTheBufferHolds_FallsOnItsOwnHalfLife_WhereTheShippedFormatHoldsItsBirthValue`).

### 36.4 🔴 The alternative that was measured and not shipped

Fix (b) in the charter was to keep 8 bits and DITHER the decay, so that its expectation over many frames
equals the analytic one. It was modelled, in the same run as everything above
(`TheDitherAlternative_GetsTheMeanRight_AndLosesTheDyingRimToNoise_Measured`), because "we chose the
other one" is not a reason.

- **A TEMPORAL dither** (a hash of the world cell and the frame index — world-locked, never `_Time`,
  rule 5) **does** fix the mean: 0.5000 against an analytic 0.5000 at one half-life, 0.0631 against
  0.0625 at four. But its error is a **random walk**, and identically-laid texels drift apart:
  **50 / 46 / 28 codes** peak-to-peak at one / two / four half-lives. The compose's entire visible fade
  is the **46 codes** between `_WakeFoamThreshold` 0.12 and 0.30 — and the walk is at its widest
  (46 codes, mean 0.2503) exactly as the trail passes through that band. The dying rim, which is the only
  place a fade is visible at all, would read as noise rather than as foam.
- **An ORDERED dither** (a fixed per-cell offset, no frame index) does not random-walk — and does not
  decay either. It only moves each texel's stall value, so the patch freezes: after four half-lives it
  still averages **0.7565** against an analytic 0.0625, split between texels stuck at 1 and at 0. That is
  a fixed-pattern dissolve, not a fade.
- **An exact temporal error diffusion** — one that neither walks nor freezes — has to STORE its residual,
  one byte per channel. That is **precisely the two bytes a texel the wider format costs**. The honest
  dither buys nothing over the honest format and pays for it in noise.

Its running cost, for the record, was never the objection: one 4-operation integer hash per texel per
frame is 590 k hashes at the shipped 768² window, which is nothing beside the advect pass's eight-slot
injection loop. It was rejected on what it does to the picture, not on what it costs.

### 36.5 ⚠️ What is now the owner's, and was not reachable before

`IsoFacetHullFeature._foamHalfLifeSeconds` has **never done anything at 60 fps**, so its 6 s is not a
tuned value — it is an untested one. With the decay running, white crosses the compose's 0.12 threshold
after `halfLife · log2(1/0.12)` = **3.06 half-lives**, and the visible trail astern is that time times
the hull's speed:

| half-life | 3 kn | 5 kn | 8 kn | 14 kn |
|---|---|---|---|---|
| **6 s (shipped)** | 28.3 m | 47.2 m | **75.5 m** | 132.2 m |
| 4 s | 18.9 m | 31.5 m | 50.4 m | 88.1 m |
| 3 s | 14.2 m | 23.6 m | 37.8 m | 66.1 m |

The buffer window reaches **48 m astern of the camera**. So at the shipped 6 s a wake now fades to
nothing inside the window up to about **5 kn** — the dory's and the punt's whole range — while at 8 kn
and above the trail still reaches the window edge with coverage on it, and it is the HALF-LIFE, not the
format, that decides. Widening the window instead is the worse trade: 192 m would cost 18 MB a camera.
**No dial was moved here.** The table is the proposal; the value is the owner's.

### 36.6 Fences

The format is the whole change. The injection maths (§35's stamp), the V arms, the bow wave, the hull
clamp, the cell law's integer scroll and the compose all read exactly as they did — the advect shader is
untouched by this section, because the rounding it was losing the decay to was never in the shader.

## 37. "The waves move across the screen too fast" — a measurement (register row 30)

**The owner, 2026-09-06 evening:** *"waves seem to move across the screen too fast, should be realistic
to actual waves and windspeed/conditions."*

Nothing was changed for this section. It is the numbers his ranking needs, and the arithmetic that says
his sentence contains two asks that pull against each other.

### 37.1 The standing hypothesis, refuted twice

The charter proposed that the drawn wavelength is scaled while the phase advance is not, so a drawn crest
would run at 2.8× the speed a wave of its drawn length could have.

1. **There is no scale.** `_OceanSwellScale` ships at **0.025** and the shader normalises by that same
   0.025 (`WAVE_LEGACY_SCALE_REF`), so the visual frequency scale is **exactly 1**: the drawn wavelength
   is the modelled wavelength and the drawn speed is the modelled speed. Water PR 6 moved this dial from
   0.07 to 0.025 in September for exactly this reason and it stayed closed.
2. **And the old error's SIGN was the other way.** Scaling `k` by `fs` shortens the drawn wave to `λ/fs`,
   which a wave of that length could carry at `c/√fs` — but the advance, being `k·c` divided by the
   *larger* drawn `k`, only reaches `c/fs`. The ratio is therefore **`1/√fs`**, which is *below* 1 for
   `fs > 1`. At the old 0.07 that is **0.60×**: the pre-PR-6 sea drew waves too **slow** for their size.

### 37.2 What is actually wrong: the wind coupling is linear where the sea is quadratic

`WaveMath.TrainsFrom` derives the peak from `DominantWavelengthBase + DominantWavelengthPerWindSpeed · U`,
capped — shipped, **`λ_p = 6 + 1.5·U`, cap 40 m**. A fully-developed sea's peak follows
Pierson–Moskowitz, **`λ_p = 2πU²/(0.877²g) ≈ 0.833·U²`**. A line and an upward parabola cross exactly
once, at **U = 3.74 m/s**, so the shipped sea is too long below that and too short above it.

⚠️ `SpectrumBlend` (0.65 on the shipped `GameConfig`) does **not** move this: `SpectrumTrainsFrom` is
handed the same `dominantWavelength` and spreads its slots around it, so the peak law is the peak law on
both paths.

| U m/s | shipped λ | PM λ | ratio | shipped c | PM c | crest every | PM | ratio |
|---|---|---|---|---|---|---|---|---|
| 0.50 | 6.8 | 0.2 | 32.4 | 3.25 | 0.57 | 2.08 | 0.37 | 5.69 |
| 1.62 (light) | 8.4 | 2.2 | 3.86 | 3.63 | 1.85 | 2.32 | 1.18 | 1.96 |
| 3.00 | 10.5 | 7.5 | 1.40 | 4.05 | 3.42 | 2.59 | 2.19 | 1.18 |
| 5.70 (blow) | 14.6 | 27.1 | **0.54** | 4.77 | 6.50 | 3.05 | 4.16 | **0.73** |
| 8.00 | 18.0 | 53.3 | 0.34 | 5.30 | 9.12 | 3.40 | 5.84 | 0.58 |
| 12.95 (gale) | 25.4 | 139.7 | **0.18** | 6.30 | 14.77 | 4.04 | 9.46 | **0.43** |
| 20.00 | 36.0 | 333.1 | 0.11 | 7.50 | 22.81 | 4.80 | 14.61 | 0.33 |

**The last column is the finding.** Because `T = √(2πλ/g)`, a sea that is short for its wind has crests
that arrive too often: **1.4× too often at a blow, 2.3× at a gale.** That number depends on nothing but
the wavelength — no zoom, aspect or framing enters it — so it is the reading of "too fast" that no camera
change could ever fix.

### 37.3 The screen, which is what "across the screen" actually means

The camera's world height is the active hull's `CameraWorldHeightMeters`, so this is a **per-boat**
number. At the owner's own window aspect (his screenshots render 1902×879):

| boat | frame | light | blow | gale |
|---|---|---|---|---|
| dory | 14 m high = 30.3 m wide | 8.3 s / 3.6 λ | 6.4 s / 2.1 λ | **4.8 s** / 1.2 λ |
| cape | 24 m high = 51.9 m wide | 14.3 s | 10.9 s | 8.2 s / 2.0 λ |
| coastal packet | 90 m high = 194.7 m wide | 53.7 s | 40.9 s | 30.9 s |

The same sea already reads about **1.7× faster on a dory than on a cape**, purely from the framing.

### 37.4 🔴 The conflict, and why this is a row and not a fix

`c ∝ √λ`, so **a longer wave is a faster wave.** Making the sea realistic for its wind lengthens it,
which *speeds each crest across the frame* even as it *slows the rate at which crests arrive*. The
owner's two asks therefore oppose each other at this framing. At a blow, on the cape, in his window:

| lever | λ | c | crosses 51.9 m in | crest every |
|---|---|---|---|---|
| **shipped** | 14.6 m | 4.77 m/s | 10.9 s | 3.05 s |
| (i) realistic for this wind (PM) | 27.1 m | 6.50 m/s | **8.0 s** — faster | **4.16 s** — better |
| (ii) half the wavelength | 7.3 m | 3.37 m/s | 15.4 s — slower | 2.16 s — worse |
| (iii) zoom out to 32 m | 14.6 m | 4.77 m/s | 14.5 s | 3.05 s — unchanged |
| (iii) zoom out to 48 m | 14.6 m | 4.77 m/s | 21.8 s | 3.05 s — unchanged |

**(iii) is the only lever that slows the screen without touching the physics** — and it is a camera call
with its own costs (it shrinks the boat, and the framing is per hull today).

⚠️ **If (i) is chosen it is a SIM change, not a look one.** The hull ride samples the same field
(ADR 0018's one-sea rule), so a longer swell moves the seakeeping with it — and register row 6's
ride≠drawn question closes at the same time. That is a Tier B change and wants its own charter.

## 38. The wake band is drawn OFF the boat's track — MEASURED, cause NOT named (register row 38)

**The owner, twice.** 2026-09-06 — which became row 29 and #768 — and again **2026-09-11**, after that
work landed: *"the wake still is not centered behind the boat, the foam is off centre."*

**Status: MEASURED, cause NOT named. Structural → the owner rules. Nothing shipped, no look changed.**
The measurement is the photograph fixture `Assets/Tests/PlayMode/WakeCentrePhotographPlayTests.cs`
and its plates, **merged in #835** (`90a4d3db`); the raw numbers and the working notes stay in
`docs/art/spikes/wake-photograph/` and are not restated here beyond the table.

**The headline: the displacement belongs to ONE family, points in ONE FIXED WORLD DIRECTION (≈NE), and
GROWS with age.** The obvious mechanism — the foam buffer's own wind/current drift — is **REFUTED**.

### 38.1 What was measured

Lateral offset of each foam family's drawn centroid from the transom's swept track, in **world metres**,
`+` = to PORT. NineMileCreek, hour 11.0, open water, 6.0 m under her; plate 3662×1600, noise floor
0.0100 luma.

| hull | heading | ALL | A | B | C | B / band half-width |
|---|---|---|---|---|---|---|
| cape | 000 | −0.135 | none | **−0.558** | +0.053 | −0.23 |
| cape | 090 | +0.493 | none | **+0.704** | +0.393 | 0.29 |
| cape | turn 000→088 | −0.168 | none | **−0.329** | −0.082 | −0.14 |
| dory | 000 | −0.163 | none | **−0.310** | −0.115 | −0.36 |
| dory | 090 | +0.283 | none | **+0.614** | +0.153 | **0.72 ← worst** |
| dory | turn 000→088 | −0.226 | none | **−0.242** | −0.219 | −0.29 |

Cape: stern offset 6.400 m at 40.0°, band half-width 2.400 m. Dory: stern offset 2.250 m at 40.0°,
band half-width 0.850 m.

### 38.2 The four findings

1. **B — the `BoatWakeEmitter` sprite deposits — is what displaces the band.** C (the crests) brackets
   the track near-symmetrically at every heading.
2. **On the two straight legs the displacement resolves to ONE WORLD DIRECTION.**
   Heading 000 (course +y): B 0.558 m to **starboard** = world **+x**. Heading 090 (course +x):
   B 0.704 m to **port** = world **+y**. Cape ≈ (+0.56, +0.70) m — about **0.90 m toward world NE**;
   dory ≈ (+0.31, +0.61) m, about 0.69 m. *A fixed world direction is exactly what "sometimes left,
   sometimes right" looks like from the helm* — which is why two reports a week apart read as one defect.
3. **It GROWS with distance astern.** At the transom the deposits straddle the track; twenty metres
   astern they are clear of it, same side, on both straight headings.
4. **Through the turn the sheet's injector root path separates markedly from the swept track.** This
   does not reach the player today (A draws nothing in either measured configuration), but it is a
   disagreement #768 was meant to close.

### 38.3 🔴 REFUTED — do not re-spend on it

The foam buffer's wind/current drift (`FoamBuffer.AdvectCells` along the shared `FoamDriftDir()`,
`FoamBuffer.DrawOrigin`) produces **exactly** the signature in finding 3, and **cannot** be the
mechanism: that drift moves the **buffer**, which is family **A**. Family B is sprite deposits, and
`BoatWakeEmitter.cs` carries **no drift term at all** — its deposits are never advected once laid.

### 38.4 ⚠ OPEN, and it gates the rest: the "A = none" rows are not evidence

The A isolation is **INERT**, and the rows must not be read as "the sheet is missing". The sheet is
composited **inside** `HiddenHarboursWater.shader` (`WakeFoamCoverage`, gated on the material's
`_WakeFoamStrength`, which is 0.85 in `Water.mat` and in all eight `WaterPresets`) — not by a render
feature the fixture can switch. Toggling `FoamInjector` stops **new injection only**, so the sheet is
identical in every arm including the bare one, and cancels exactly: `armA − bare` is **bit-identical**,
peak 0.0000 over 1.3–4.5 million px. The control holds — ALL drawn = B + C to the exact pixel on all
six shots.

**So whether A reaches the picture at all is unanswered**, and both configurations that reported it as
nothing had a **RenderTexture attached** — per-camera foam state keys on (camera entity id, resolution).

### 38.5 Four candidates — and all four await the owner

None of these is a look change chosen by a lane (rule 6):

| | candidate | size |
|---|---|---|
| 1 | Confirm A reaches the picture on an **unmodified camera**, no RenderTexture | small |
| 2 | Find what displaces B toward a fixed world direction **with age** | medium, a spike |
| 3 | **Rule whether B should displace at all.** Leeway is real; the boat does not share it, and that is the part that reads as a defect | a ruling |
| 4 | The turn-only root-path divergence, finding 4 | small |

**Not this row:** *"i do want the wake to lift the water and create visual waves"* (owner, same message)
— that is **register row 27**, built as water PR F and written up in §46. No displacement was built here,
and PR F does not move the band: the lift reads the transom root the wake already publishes, so a band
drawn off the track will be **lifted off the track too** until row 38 is ruled.

## 39. "Make it realistic" — and the reference that makes it realistic is FETCH, not Pierson–Moskowitz

**Owner, 2026-09-06, ruling on row 30 after seeing that halving λ is only 0.71× the speed:**
*"make it realistic."*

The obvious reading is Pierson–Moskowitz, the fully-developed law. **Measured, PM is the wrong reference
for this setting**, and the charter's own question — *does fetch limit it at the shipped fetches?* — is
what turns the answer around.

### 39.1 A fully-developed sea needs an ocean this island does not have

PM describes a sea the wind has finished building. That takes `gX/U² ≈ 17 400` of fetch:

| wind | needs |
|---|---|
| 1.6 m/s (light) | 5 km |
| 5.7 m/s (blow) | **58 km** |
| 12.9 m/s (gale) | **298 km** |

An inshore island has neither at the top end. Shipping bare PM would put a **139.7 m** wave on the cape's
52 m frame at a gale — **0.37 of a wavelength on screen**, crossing it in **3.5 s against today's 8.2 s**.
That is *faster*, which is the owner's original complaint, on a sea with no visible waves in it, at a
third of a real sea's steepness. Realism applied with the wrong reference produces something less real.

### 39.2 The law that shipped: JONSWAP growth, capped at PM

`WaveMath.PeakWavelengthMeters` derives the peak from `WaveFieldSettings.SeaFetchKilometres`:

1. **JONSWAP fetch-limited growth** — `f_p·U/g = 3.5·(gX/U²)^−0.33`, then `λ = g/(2π f_p²)`.
2. **Capped at Pierson–Moskowitz** — JONSWAP's growth has no ceiling of its own and would lengthen
   forever with fetch. **PM is the infinite-fetch limit of this function, not a rival to it**, and the
   guard proves the convergence.

`SeaFetchKilometres = 0` is the legacy linear law **bit for bit** — which is what `Default` ships, so all
129 `TrainsFrom` call sites are unmoved, and what a pre-ruling asset (whose missing key deserializes to
zero) keeps drawing. `GameConfig.asset` ships **25 km**: an inshore strait.

### 39.3 🔴 The finding: the legacy line was already a fetch-limited sea

| sea | U m/s | legacy λ | derived @ 25 km | ratio | legacy T | derived T |
|---|---|---|---|---|---|---|
| light | 1.63 | 8.4 m | **2.2 m** | **0.26×** | 2.32 s | 1.19 s |
| blow | 5.70 | 14.6 m | 15.6 m | **1.07×** | 3.05 s | 3.16 s |
| gale | 12.95 | 25.4 m | 27.3 m | **1.07×** | 4.04 s | 4.18 s |

**`λ = 6 + 1.5·U` is, across the working band, a very good straight-line fit to a fetch-limited sea at
about 25 km.** Whoever tuned it tuned it to something real. The derived law changes blow and gale by 7 %
and corrects the light-airs end, where the line was **nearly four times too long** — at 1.6 m/s the sea is
fully developed after 5 km, so a light breeze should make 2 m ripples, not 8 m swell.

### 39.4 What this does and does not answer

- **It does not make the sea slower across the screen.** At a blow the crossing goes 10.9 → 10.5 s; at a
  gale 8.2 → 8.0 s. The realism ruling and the original "too fast" complaint are still the two ends of
  §37.4's conflict, and only the camera lever moves the screen without touching the physics.
- **The fetch is now a setting about the PLACE**, not a look dial: 25 km is a strait, 100 km a wide gulf,
  ∞ the open ocean. If regions ever want their own exposure, this is the field that carries it.
- ⚠️ **Amplitude is untouched and is now the visible gap.** A real sea at a gale carries `Hs ≈ 0.21U²/g`
  = **3.6 m** against the shipped 1.5 m, so the sea's steepness is about 0.05 where a real one is 0.13.
  Longer waves at the same height read *flatter*. That is its own row, and it is a feel change for the
  hull as much as a look one.

### 39.5 The two questions the charter asked, answered outright

**"Does fetch limit it via `WaveFetch.Envelope01`?"** No — and that is why a second, separate constant
exists. `WaveFetch` is the LOCAL shelter fetch, marched off the height map over tens of metres, and its
own header says it in capitals: *"Fetch modulates AMPLITUDE ONLY — never wavelength, never speed."* It
makes the water behind a headland calmer; it has never had anything to say about how long the waves are.
`SeaFetchKilometres` is the SYNOPTIC fetch — how far the wind has crossed open water before it arrives —
and it is the quantity that sets development. The two are unrelated and both are wanted: the synoptic one
picks the wavelength, the local one flattens the lee.

**"Re-derive or remove the 40 m cap."** Kept, and demoted to a safety rail with its reasoning stated. It
never binds: at the shipped 25 km the derived peak reaches 27.3 m at a gale and about 33 m at the 20 m/s
a dev override can force, both under 40. It now guards only against a mis-typed fetch producing an
absurd sea, which is what a rail is for. Raising the fetch to ocean values WOULD push the peak past it —
so anyone setting `SeaFetchKilometres` above ~60 km must raise the cap with it or the sea will silently
flat-top. That is the one coupling between the two numbers, and it is stated here rather than discovered.

### 39.6 The owner's dial, kept and shipped at its passthrough

`DominantWavelengthScale` (1 = the derived sea) is the single number that shortens the whole sea if he
still wants it slower after playing this. ⚠️ Speed and period go as its **square root** — 0.5 is 0.71× the
speed, a true half-speed is 0.25 — and a shorter sea is a *less* realistic one, so it trades directly
against the ruling above. Zero is read as 1 (a pre-2026-09-06 asset would otherwise derive a 0.010 m
ocean; measured with the floor removed).

The dial is applied AFTER the peak law, so it is **clamped a second time against the same 40 m rail** — a
value above 1 would otherwise walk straight through the ceiling the rail exists to be, and a rail one knob
can step over is not a rail. Below 1, which is all the dial is for, the second clamp is a no-op.
`NoDialStepsOverTheWavelengthRail` is the guard.

### 39.7 ⚠️ Still a SIM change

ADR 0018's one-sea rule: the hull rides this field. A helm-feel verdict is owed — the precedent is the
owner's own *"the cape has weight"* verdict on #739.

## 40. Three foam publishers become ONE wake (register row 29)

**Owner, 2026-09-06, in play:** *"the foam seemed off-centred with three different sections leaving the
boat."* Three foam families leave a hull, and they disagreed about three different things at once.

### 40.1 What they disagreed about

| | the buffer's sheet (`FoamInjector`) | the sprite families (`BoatWakeEmitter`) |
|---|---|---|
| **root** | rig-lofted `WakeSternOffsetMeters` — **6.40 m** on the cape | `BoatHullDef.LengthMeters`/2 + a nudge — **6.60 m** |
| **projection** | elevation clamped to [1, 90] | 1 at or below 0 |
| **width** | `WatertightHalfBeamMeters` — **2.4 m** | `length × 0.14` — **1.81 m** (0.75×) |
| **track** | transom → transom | `Lerp(travel, sternSwept, 0.25)` — mostly the ORIGIN's arc |

⚠️ **Foreshortening was the obvious suspect and it is innocent** — every family resolves the same
`ElevationDeg` through the presenter seam. That is measured and refuted in the lane's memory; do not spend
a day there.

### 40.2 One root, in Core

`WakeRootMath` (Core) is now the only place a wake springs from: one `ForeshortenY`, one
`ProjectAlongHeading`, one `SternWorld`. `FoamBuffer.SternWorld` and `WakeGrading.ForeshortenY` /
`ProjectAlongHeading` / `SternAnchor` are **delegations, not second copies** — they kept their names so
PR 11a/11b's guards read unchanged. It lives in Core because the callers are in two modules
(`HiddenHarbours.Art` and `HiddenHarbours.Boats`) and rule 4 says cross-module agreement goes through Core.

The rig facts reach the emitter the way the bake elevation already did — through
`IBoatHullPresenter`, which gains `WakeSternOffsetMeters` and `WatertightHalfBeamMeters`. A mesh hull
answers from her def; a hull drawn by a sprite compass answers **0**, and `WakeRootMath` reads that as
"no rig" and falls back to half her length and the legacy width fraction. **So the mesh fleet gains the one
measured number and the hand-drawn fleet is unchanged** — that is what makes this a fix rather than a
re-tune of everything afloat. All **34** hull defs carry a lofted offset.

### 40.3 🔴 The track was ALREADY one track — the charter and I both misread it

The charter's third ask was "one track", on the reading that the deposits ride
`Lerp(travel, sternSwept, 0.25)` while the buffer's capsule does not. **That is not a positional
disagreement, and there was nothing to fix.** The deposits are laid at
`PointOnTrack(prevStern, stern, t)` — the transom's own swept path, which is exactly the segment the
buffer's capsule lays on. Measured through a four-second turn, at every swing fraction, the worst
distance between a deposit and the capsule at the same point of the segment is **0.0000000 m**.

What `SternSwingFraction` governs is `trackDir`: the **lateral axis** the shoulders and arms are placed
along. Row 29 set it to 1 on the charter's steer, and that **broke an existing guard** —
`WakeDispersalTests.ShippedSwingFraction_PullsTheTrackBackOntoTheCourse_ButKeepsSomeKick`, which pins a
deliberate decision: a stern anchor's swept segment is dominated by its swing about the boat's centre,
so laying the ARMS along it fans the wake around amidships. Its failure message says in as many words:
*retune this guard, don't delete it.*

**It was right and this row confirmed it.** The fraction is back at the shipped 0.25, and the
measurement that suggested otherwise was mine: I measured the ANGLE between two direction vectors and
reported it as "0.489 of her beam of lateral gap 10 m astern". An angle is not a lateral gap, and no
foam was ever laid 2.35 m off. The corrected guard measures metres, where the deposits actually land.

### 40.4 One width

Both families now derive from the hull's beam through `WakeRootMath.WakeHalfWidthMeters`; the length
fraction survives only as the no-rig fallback. The cape's lobes go **1.81 → 2.40 m**, matching her sheet.
The churn strip keeps its **shape** — its share of the shoulders is the ratio the two shipped fractions
already expressed (0.10/0.14 = 0.714) — so only the SCALE moved from her length onto her beam.

### 40.5 Not fixed here, and why

`WakeParticleSystem.SternEmitPoint` / `ArmEmitPoint` / `SternFillPoint` root a V apex at a flat 0.5 m,
hull-independent and unprojected. It looks exactly like this defect. It is referenced **11 times in tests
and zero times in production** — a defended code path nothing runs. **Left in place and named**: deleting
it is a separate cleanup with its own test churn, and "fixing" it would change nothing the owner sees.

## 41. One law under two symptoms — the comb and the wall are a VERTICAL quantum divided by the SEABED SLOPE (register rows 9 + 10)

The owner reported two things about the shore. *"The wet edge is a comb"* — 1–3 m teeth along the
dry/wet boundary. *"The deep/shallow boundary is a wall"* — pale shallows meeting black deep water at
a hard edge. They were filed as separate rows with separate candidate knobs. **They are the same
defect wearing two hats, and neither knob was the one on the charter's list.**

### The realisation that made it cheap

The wet edge is not a picture. It is one line of the fragment:

```hlsl
float elevation = SeabedElevation(worldXY + warp);      // lerp(_HeightMin, _HeightMax, tex.r)
float depth     = _WaterLevel - elevation;
clip(depth + edgeSwash + 1e-4);
```

Every term in it is a number. So **where the drawn waterline sits relative to the sim's true contour
is arithmetic** — no camera, no palette, no noise floor, and, decisively, **no `_Time`**. The first
attempt at these rows was a rendered knob sweep that cost an editor slot and returned nothing: its
arms were confounded because the sea animated between shots (mean |dRGB| against baseline was
monotonic in shot order, 2.7 → 8.1 — the sweep photographed its own clock). Arithmetic has no clock.

`SeabedBakeMath` (Core) is that chain, and `WaterSurface`'s encode **calls it**, so what the fixture
measures is the shipped line rather than a transcription of it. The one modelled part is the bilinear
sampler, which is exactly specified and stated as modelled where it lives.

### The law

> **Every quantum in this chain is a quantum of ELEVATION. What the player sees is a distance along
> the GROUND. The exchange rate between them is the seabed's slope — and Nine Mile Creek's slope
> varies by more than an order of magnitude across one tide.**

The beach falls 7 m in 24 m (slope 0.32–0.44). The shelf that spring low bares falls 1.6 m in 60 m
(**slope 0.035**). Half an 8-bit code is 2.35 cm of elevation either way; on the beach that is 7 cm of
ground and on the shelf it is **67 cm**.

### Row 9, measured

Walking the true contour and finding the drawn crossing perpendicular to it, at Nine Mile Creek's own
constants (760 × 560 m, height range −6…+6 m, tide 0 ± 2.2 m):

| tide | waterline | slope | 256 grid, R8 | 256 grid, exact values |
|---|---|---|---|---|
| spring HIGH | 12.7 m offshore | 0.436 | 2.1 cm RMS | 0.7 cm |
| mean | 18.3 m | 0.317 | 4.9 cm | 3.8 cm |
| **spring LOW** | **64.4 m** | **0.035** | **28.7 cm** | **1.2 cm** |

**The 8-bit value quantum is 96 % of the raggedness at the tide the symptom was seen at**, and R16
recovers essentially all of it (28.7 cm → 1.2 cm, landing on the exact-valued bake).

⚠ **The charter's suspect was right and its mechanism was wrong.** The hypothesis was 8-bit *texel
runs* — plateaus 3.91 cm apart, a whole run crossing the contour at once. There are no plateaus: the
map is `FilterMode.Bilinear`, which interpolates BETWEEN codes, so the reconstructed field is
continuous. What 8 bits does is jog each texel NODE by up to half a code, and a flat seabed turns
that into two thirds of a metre of edge. `_ShoreNoise` is exonerated for the clipped edge entirely —
it perturbs a cosmetic `depthC` and never reaches `clip()`.

⚠ **And the seabed-resolution clamp (row 31) is not the fix.** At the 1520 texels the region asks for,
R8 still leaves 13.5 cm standing. Row 31 had retired the 16-bit map in writing, reasoning that it
*"refines a quantum that is already sub-texel"* — sub-texel in ELEVATION, which is not the units the
player sees. That row's own note had computed the lateral figure and dismissed it by assuming a steep
shore.

### Row 10, measured — the same law

The shipped material posterizes transmission into six bands (`_Turbidity 0.25`, `_AbsorptionBands 6`,
`_UseSeabedTex 1`), and a posterized ramp has no soft edge: **every band boundary is a hard step by
construction.** So row 10's question is not what makes the edge hard but *where the six steps land*.
Through `WaterAbsorption`, the shader's own C# twin — the band DEPTHS never move (0.58 / 1.08 / 1.75 /
2.77 / 4.97 m, fixed by sigma); what moves is how much ground they occupy:

| tide | band 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| spring HIGH | 14.0 m | 15.2 m | 17.0 m | 20.4 m | 87.2 m |
| gap | — | **1.2 m** | **1.7 m** | **3.4 m** | 66.9 m |
| spring LOW | 87.3 m | 90.9 m | 94.3 m | 99.2 m | (past the region) |
| gap | — | 3.6 m | 3.5 m | 4.9 m | — |

**Four hard steps inside six metres of ground at high water, then nothing for 67 m.** That is *"pale
shallows meet black deep water at a hard edge"*: the ramp does not fade, it terraces, and the terraces
crowd where the seabed is steep — the same slope division, pointing the other way. Row 9 gets worse
where the ground is FLAT (a fixed elevation error spreads out); row 10 gets worse where it is STEEP
(fixed elevation steps crowd together). One law, two symptoms, opposite ends of the same tide.

### The dead controls, and what they caught

Three, and two of them fired.

1. **The instrument's own control** (`ShoreCombMathTests`): a smooth wandering edge must report NO
   tooth. It reported a **400 m** one — the metric counted runs between adjacent samples, and a slow
   wander never breaks a run, so "moves slowly" read as "does not move". A comb is a sequence of
   STEPS; with none there is no comb.
2. **The fixture's floor**: a 4096 grid with exact values must draw the contour it was given. It read
   **176 mm off** — because the drawn edge was being measured against a *ray-placement estimate* of the
   true contour rather than against the true contour itself, and the shore's curvature leaked in as a
   smooth bias. Finding BOTH crossings on the same ray cancels it: 176 mm → **0.15 mm**.
3. ⚠ **The one that would have shipped a wrong answer.** An early version asserted *the 8-bit quantum
   is NOT what combs the edge* — and passed, because it ran at mean tide only, where the beach is
   steep, the value quantum is worth 7 cm and the grid's 3.8 cm looks comparable. "Widening the format
   buys nothing" was one commit from the register.

> **A knob sweep run at ONE state of the world measures that state, not the knob.** `_Time` taught it
> to the rendered sweep; the TIDE taught it to the arithmetic one. The state a symptom was REPORTED at
> is an arm, not a setting.

### The fix that shipped

`R16`. `SeabedBakeMath.FormatPreference` is R16 → R8 with the last rung always answering — the same
shape as `FoamBuffer.FormatPreference`, which widened one row earlier because eight bits could not
hold a *decay* and cannot hold a *contour*. `WaterSurface.HeightFormat()` probes once per graphics
device (a driver query must not ride a region hop), the write is `SetPixelData<ushort>` and the CPU
readback follows the format.

| tide | slope | R8 | **R16** | exact values |
|---|---|---|---|---|
| spring HIGH | 0.436 | 2.1 cm | **0.7 cm** | 0.7 cm |
| mean | 0.317 | 4.9 cm | **3.8 cm** | 3.8 cm |
| spring LOW | 0.035 | 28.7 cm | **1.2 cm** | 1.2 cm |

**R16 lands ON the exact-valued bake at every tide** — it removes the whole value quantum and claims
nothing more. The 3.8 cm left at mean tide is the SPATIAL error of the 2.97 m pitch, which is row
31's ground and is deliberately not touched here. Rule 7: 256² goes **64 KB → 128 KB** per sea, and
the rejected alternative was more texels (1520 at R8 still leaves 13.5 cm, at 24× the memory).

Two traps worth keeping:

- **`SetPixels32` would have silently undone it.** A `Color32` write round-trips 16-bit codes through
  eight bits and hands back exactly the quantization the format exists to remove — a green fixture on
  a texture that never widened.
- **The CPU readback's element type must follow the format.** Reading R16 as bytes returns half a
  code. A readback that silently disagrees with the shader is worse than none, because every guard
  built on it goes green on a lie.

⚠ **Not covered: the PAINTED path** (ADR 0014, St Peters). It hands the shader an imported 8-bit PNG
whose bytes the sim's own `PaintedTidalTerrain` decodes — render == sim by construction, which is the
point of it. Same defect, different source; **register row 32**.

Two things about that row were written wrong here and are corrected before this PR merged. **The
decoder needs nothing** — `PaintedHeightField.DecodeElevation(float r01, min, max)` takes a
*normalized float* and `GetPixels()` returns floats whatever the bit depth, so the sim and the paint
tool already read any width; what is 8-bit is the **write**, `new Texture2D(..., TextureFormat.R8, ...)`
at two sites in `TerrainPaintTool`. And **it is not live** — which two earlier
versions of this paragraph got wrong in the other direction. `StPetersSeabed_HeightTex.png` and
`NineMileCreekSeabed_HeightTex.png` *are* committed (the check that missed them grepped for *painted*
in the filename; they are named by region). But neither is wired into a scene: both region scenes
carry `_depthSource: 0` with `_paintedHeightTex: {fileID: 0}`, and their sims are the analytic
`MainlandTidalTerrain` / `TidalTerrain` — no `PaintedTidalTerrain` in either, checked by script GUID.
**Both regions render through the baked path, so the R16 fix above does reach them both.**

What keeps row 32 a row is that `TerrainPaintTool.AdoptOnOpenScene` is a shipped workflow and the
owner is using the paint tool. **The day a painted seabed is adopted, St Peters silently drops from
sixteen bits back to eight** — a good change quietly undoing a fix, which is this repo's most
expensive shape of defect. It is a trap to close before it springs, not a symptom on screen.

⚠ The guard that row will need: the texture **importer** can silently down-convert the PNG back to R8
with every test still green — the same shape as the `SetPixels32` trap above, one layer further out.
Its acceptance must assert the format Unity **loads**, not the one the tool wrote.

### What this does not carry

The clipped edge only. Not `_ShoreNoise`'s cosmetic fringe, not the swash's edge shift, not the chop
warp, and the bilinear filter is modelled rather than run on a GPU. It can confirm a mechanism and
size it, and it can show a knob makes no difference; it cannot prove no other layer also combs. The
tooth PERIOD is the weakest number here — on the smooth synthetic shore it reads 11–15 m at the
shipped grid, and the period depends on the coast's obliquity to the grid, which a synthetic shore
only guesses at. **The amplitude is the finding; the period wants the real authored coastline.**

## 42. The shallows wear a lattice because the untile knob KEEPS one (register row 8)

The owner: *"the shallows wear a patchwork of 4 m rounded squares."* The register had it down as the
caustic slot's tile grid surviving the untiler. The untiler is not failing. **It is being asked for
64 % of its opinion, and the other 36 % is the tile grid, drawn verbatim.**

### The last line of the function

`UntileSampleW` does two careful things — a domain warp, then a four-corner hash-untile whose weights
are a partition of unity so no slot can be brightened or darkened. Then it returns:

```hlsl
return lerp(raw, untiled, s);          // s = _UntileStrength = 0.644
```

`raw` is the tile on Repeat wrap: perfectly periodic at `1/scale` metres. Keeping `1 - s` of it keeps
that proportion of the grid on screen **whatever the untiler did**. No amount of cleverness upstream
of that line can survive it.

### Measured, on the shipped tiles

The real committed PNGs (`Caustics.png`, `SurfaceRipple.png`) through the shipped arithmetic —
`Hash22`, `Pixelize`, `PaintUV` and the corner weights all reproduced — at **five instants each**, so
no single `_Time` decides anything. The metric is the drawn field's autocorrelation at the cell lag:
1.0 is "the grid, undisturbed", 0 is "no grid left".

`_SurfaceTex` at `_PaintScale` — a 4 m cell:

| `_UntileStrength` | repeat autocorrelation | field contrast |
|---|---|---|
| 0.000 | 1.0000 | 0.1305 |
| 0.500 | 0.7110 | 0.0802 |
| **0.644 — superseded** | **0.4706** | **0.0770** ← the contrast FLOOR |
| 0.750 | 0.3171 | 0.0793 |
| **1.000 — SHIPPED** | **0.1927** | **0.0979** |

`_CausticTex` (2 m cell, two counter-scrolling samples multiplied) behaves the same way: 0.438 at the
shipped strength, 0.154 at 1.0.

### And mid-range is the worst place to stand

`raw` and `untiled` are **decorrelated**. The variance of their mix is therefore
`(1−s)²σ²ᵣₐw + s²σ²ᵤₙₜᵢₗₑd` — a parabola whose floor is *inside* the interval. So a strength chosen
to "soften" the grid also flattens the layer, and **0.644 sat at that floor**: it kept a third of
the lattice *and* cost 41 % of the contrast against leaving the untiler off entirely.

**1.0 is strictly better on both axes than 0.644** — 59 % less repeat, 27 % more contrast — and it is
free: a slot already pays all five fetches at any strength above zero, so the raw tap at `s = 1` is
computed and discarded rather than saved.

### ✅ Ruled and shipped

`_UntileStrength` is a tunable, on all nine water materials, and therefore the owner's. It was proposed
with the table above under rule 6 and **ruled on 2026-09-08** — *"give the go ahead to continue on
water fidelity i approve their decision."* **0.644 → 1.0 on all nine.** No shader line changed; the
whole fix was in the number.

`EveryWaterMaterial_CarriesTheRuledUntileStrength` pins it on the assets, and that guard exists for a
specific reason: **`Apply water preset` is a wholesale copy** (register row 3). A preset left at 0.644
would stamp it back over the live material the next time the owner changed the sea's mood, and nothing
else would have noticed.

Why it was 0.644 rather than 1: before #443 the blend used two variants and jumped at every cell
boundary, so dialing the strength back was the only way to hide that seam. #443 removed the seam
structurally. **The number outlived the thing it was compensating for** — the same shape as the
register's own "a number stops being true when you edit what it measured". ⚠️ The guard that records
this is written about the OLD value against the NEW one on purpose: phrased the obvious way it would
compare 1.0 against itself and redden on its own fix.

### Two of my hypotheses died here, recorded so nobody re-runs them

1. **"A partition of unity conserves the mean and destroys the variance."** True as arithmetic —
   `Σw²` is 1.0 at a cell corner and 0.25 at a cell centre, so a blend of four *decorrelated* crops
   should lose half its contrast at every cell centre, which would be a lattice of soft patches. It is
   **small in practice**: the four crops are crops of one 64 px tile and are nowhere near decorrelated.
   Measured centre/corner contrast 0.642 shipped against 0.689 with the untiler off — a real effect,
   not the defect.
2. **"A translated periodic function has the same period, so no strength can help."** **False.** At
   `s = 1` the repeat falls to 0.19: per-cell phase randomisation plus the blend does decorrelate the
   field at the cell scale. A per-cell **mirror** variant — the standard remedy when translation fails
   — was measured too and buys almost nothing (0.193 → 0.118), so it is not proposed.

### One correction to the register's own note, and one thing the plate must settle

The row said the caustics run at `_PaintScale 0.25` = 4 m cells. They do not: the call site passes
`_PaintScale * 2.0`, a **2 m** cell. The **4 m** slots are `_SurfaceTex` and `_FoamTex`.

Which means the offline half cannot say whether the owner's *"~4 m"* patches are `_SurfaceTex` /
`_FoamTex` drawing their 4 m cell, or the caustics' two 2 m lattices beating against each other at
different scroll phases. Both are present over sand at low water, and both are cured by the same knob.
**That is the one question left for the plate**, and it gates nothing: both are cured by the same
knob, and the owner judges the shallows in play.

## 43. Three tables for the owner — the band count, the height, and what #762 did to the helm

Three things were owed to the owner as proposals. All three are measured here and **none of them is
moved**: rule 6 says tunables are his, and two of the three turned out to point the opposite way from
how they were written down.

### 43.1 Row 10 — the absorption band count

The band **depths** are fixed by sigma; the **count** decides how many there are and therefore how far
apart they land on the ground. Measured at spring high, where the waterline is on the steep beach and
the bands crowd — which is the state that reads as *"a wall"*:

| `_AbsorptionBands` | steps in the first 30 m | tightest pair | first step at |
|---|---|---|---|
| 0 (continuous) | — the ramp fades instead of terracing | — | — |
| 4 | 2 | 2.7 m | 14.9 m |
| **6 — shipped** | **4** | **1.2 m** | **14.0 m** |
| 8 | 6 | 0.8 m | 13.6 m |
| 12 | 9 | 0.5 m | 13.3 m |
| 16 | 12 | 0.3 m | 13.1 m |

**Fewer bands means wider terraces, each one a harder edge. More bands means a smoother fall and less
of the posterised pixel-art read.** At 16 the tightest pair is 0.3 m — about seven pixels at the
plate's scale — which is continuous in all but name. There is no "correct" answer here, which is
exactly why it is the owner's: six is an art choice, not a bug.

### 43.2 The height did not follow the length — and it goes DOWN, not up

The register carried "amplitude" as an owed row on this comparison: the sea draws about 1.5 m where a
real gale runs ~3.6 m, so the waves read flat. **Both halves of that are wrong, in the same direction.**

1. **A "gale" here is 11–14 m/s.** `WeatherModel.SeaBandEdges` is `{0, 0.5, 2, 4, 6, 8, 11, 14}` m/s
   and Storm begins at 14. A real Beaufort 9 gale is 20–24 m/s. The wind that would justify a 3.6 m
   sea is never blown.
2. **3.6 m is the FULLY DEVELOPED height** — Pierson–Moskowitz, which needs unlimited fetch. §39
   already refused PM for the *wavelength* because this setting has 25 km and PM wants 58–298. Taking
   PM's *height* onto a JONSWAP *wavelength* is that same refusal, ignored.

Measured against the sea its own fetch law describes:

| state | U m/s | peak λ | drawn Hs | fetch Hs (25 km) | PM Hs | drawn steep | real steep |
|---|---|---|---|---|---|---|---|
| blow | 7.0 | 17.9 m | 1.43 m | 0.57 m | 1.21 m | 0.080 | 0.032 |
| near gale | 9.5 | 22.1 m | 1.88 m | 0.77 m | 2.22 m | 0.085 | 0.035 |
| **GALE** | **12.5** | **26.6 m** | **2.36 m** | **1.01 m** | 3.84 m | **0.089** | **0.038** |
| storm | 14.0 | 28.7 m | 2.60 m | 1.13 m | 4.82 m | 0.091 | 0.039 |

**The drawn sea is already 2.3× taller than 25 km of fetch can raise, and 2.3× too steep.** "Raise the
amplitude" would take it further from its own law, not closer. If anything moves it is the other way.

### 43.3 The helm-feel verdict on #762 — and it found something

#762 changed the **wavelength** and left the **height** alone. Where the wavelength barely moved,
nothing at the wheel changed. Where it moved a lot, the same water is now folded into a quarter of the
length:

| state | U m/s | λ before | after | × | period before | after | steepness before | after |
|---|---|---|---|---|---|---|---|---|
| **light airs** | 1.63 | 8.4 m | **2.2 m** | **0.26** | 2.33 s | **1.19 s** | 0.048 | **0.182** |
| breeze | 3.00 | 10.5 m | 7.5 m | 0.71 | 2.59 s | 2.19 s | 0.062 | 0.087 |
| blow | 5.70 | 14.6 m | 15.6 m | 1.07 | 3.05 s | 3.16 s | 0.080 | 0.074 |
| near gale | 9.50 | 20.3 m | 22.1 m | 1.09 | 3.60 s | 3.76 s | 0.093 | 0.085 |
| GALE | 12.95 | 25.4 m | 27.3 m | 1.07 | 4.04 s | 4.18 s | 0.096 | 0.089 |

**The verdict, in two halves.**

*From a blow upward: he should feel nothing different.* The peak moved 1.07× and the steepness moved
by less than a hundredth. If the helm feels different in a blow after #762, it is something else and
worth reporting as such.

*In light airs it changed a lot, and not for the better.* The peak fell to a quarter, crests now
arrive roughly twice as often (2.33 s → 1.19 s), and because the height did not follow, **the
steepness went from 0.048 — a textbook wind sea — to 0.182, which is past the ~0.14 limit where waves
break.** A sea that steep cannot stand. The hull rides the same field the shader draws (ADR 0018), so
this is not a look question: on a calm day the boat is now being asked to ride a chop steeper than the
sea can physically hold.

⚠️ **That was shipped by #762 without being proposed, and this lane shipped #762.** The wavelength
half was measured and argued; the height half was never asked, and it is the half that broke. It is
the strongest argument for **deriving the height from the fetch the way the length now is**, so the
two halves of one sea cannot drift apart again — which is what §43.2's row proposes.

### What none of this does

Moves a number. `_AbsorptionBands`, `PrimaryAmplitude` and `SeaStateAmplitudeExponent` are all
tunables and all the owner's. These are three tables and a verdict; the choices are his.

## 44. Two from the beach — the sea vibrates when its mood changes, and it only reads as layers at noon

Two owner observations from Nine Mile Creek on 2026-09-08, both named offline before anything moves.

### 44.1 The vibration is one multiplication — `ω(now) · t`

> *"the water starts oscillating very quickly when it changes states from light to calm to moderate
> etc, its like its speed resynches and it vibrates and its very noticable"*

`WaveMath.Sample` forms the phase as:

```csharp
travel = d·x - PhaseSpeed * timeSeconds;
phase  = waveNumber * travel + PhaseOffset;
```

which is `φ = k·x − ω·t`, with `ω = k·c = √(2πg/λ)`. **`λ` is a function of the wind.** So when the
sea state changes, ω changes, and the phase at a fixed world point and a fixed instant moves by
`Δω · t`. The drawn rate through a transition is

```
    dφ/dt  =  ω  +  t · dω/dt
              ^^     ^^^^^^^^
             the     the defect: an error proportional to how long the world has been running
             wave
```

Measured through one light→blow change (U 1.63 → 5.70 m/s over 4 s), at one world point, 60 fps —
the wave itself runs at **0.316 Hz**:

| game time | drawn rate | × the real wave |
|---|---|---|
| 1 min | 30.3 Hz | 96× |
| 10 min | 310.6 Hz | 982× |
| 1 hour | 1 867 Hz | 5 903× |
| 3 hours | 5 604 Hz | 17 715× |
| 1 day | 44 839 Hz | 141 739× |

**It is not a constant defect — it gets worse the longer you play.** That growth is the signature: a
wave, a blend curve and a frame-rate artefact none of them care how long the session has been running.

**The dead control matters as much as the table.** With the wind *held still* the shipped law is exact
at every game time — 0.316 Hz at one minute and at ten days. So the sea is not drawn wrong; **only the
change is wrong**, which is precisely what the owner reported and why it reads as a glitch rather than
as weather.

⚠️ **Rule 5 is not to blame and must not be "fixed" by adding an accumulator.** The field being a pure
function of (seed, gameTime) is right. The defect is that the function is `ω(now)·t` — a frequency
that is *current* multiplied by a time that is *total*. A sea does not re-phase its whole history when
the wind freshens.

**The proposal: hold the frequencies fixed and let the sea state move only the amplitudes.** That is
what a growing sea physically does — it puts energy into frequencies that were always there, it does
not slide existing waves up the scale. The field is already an 8-train JONSWAP-shaped spectrum
(`WaveTrains.MaxTrains`), so the bins to hold fixed already exist. Measured on the same transition at
three hours in: **5 604 Hz → 0.316 Hz, which is the wave's own rate exactly**, at every game time and
through any transition. The vibration is not reduced, it is *absent*, because the term that made it no
longer exists. Still a pure function of (seed, gameTime); still no accumulator; still nothing saved.

### 44.2 "It feels like layers" is a NOON reading, and the gate that changes is zero at solar noon

> *13:12* — *"the vertical white water details vs the horizontal from nw to se water details, they dont
> seem to work with one another… it just still doesnt feel like one coherent surface, it feels like
> layers"*
>
> *15:51, same beach, sun low* — *"it actually looks really good in the evening, its making me rethink
> what i just said."*

Same water, same place, two readings. What changed between them is computable.

The swell's only two shading terms — `_SwellFaceShade` (a value) and `_SunSideStrength` (a colour) —
are both multiplied by `swellReadGate`, and the sun side by an elevation gate as well:

```hlsl
float e        = _SunElevation;
float elevGate = smoothstep(0.0, 0.12, e) * (1 - e*e) * (1 - e*e);
amt = faceSigned * _SunSideStrength * elevGate * swellReadGate;
```

`(1 − e²)²` is **exactly 0 at solar noon**, which is PR 9's deliberate design (row 11: *a high sun has
no side*). Sunrise 06:00 / sunset 20:00 puts solar noon at **13:00**:

| time | sun elevation | `elevGate` | vs 15:51 |
|---|---|---|---|
| 12:00 | 0.975 | 0.00245 | 0.019× |
| **13:12 — his complaint** | 0.999 | **0.00000** | **0.000×** |
| 13:24 | 0.996 | 0.00006 | 0.001× |
| 14:30 | 0.944 | 0.01190 | 0.094× |
| **15:51 — his compliment** | 0.802 | **0.12688** | 1.000× |
| 17:00 | 0.623 | 0.37364 | 2.945× |

*(The transcription is validated against row 11's independently measured points: 0.374 at 17:00 and
0.0025 at 12:00.)*

**The owner was twelve minutes from the one moment in the day when the swell's colour shading is
switched off.** And in light-to-moderate airs `swellReadGate` is low as well (row 25: the calm gate is
`smoothstep(0.28, 0.45, _Chop)`), so *both* of the swell's shading terms were near zero at once.

**That reframes the row.** At midday the swell is drawn as a nearly flat colour field, and every white
layer — drift lines, caps, foam — is composited over it. Of course it reads as layers: there is
nothing underneath for them to be layers *of*. **The defect at noon is the ABSENCE of a surface cue,
not the presence of a bad one** — the same family as rows 6 and 25, and the reason the evening looks
right is that PR 9's sun side is finally doing the work.

⚠️ **What this does not settle, and I will not pretend otherwise.** I cannot see the screenshots. The
seat describes "dense vertical white streaks, screen-aligned"; the owner's own words are "the vertical
white water details vs the **horizontal** from nw to se water details", which reads at least as
plausibly as *upright* versus *lying flat* — a 2D-sprite-ish white element over in-plane surface
detail — and he says as much (*"almost appearing as a 2d sprite in behaviour"*). Those are different
defects with different fixes. The white candidates that are live at his sea state are
**`_DriftLineStrength 0.35`** (near-white 0.92/0.96/0.98, stretched 5×, alive only between sea state
0.05 and 0.6 — his exact band — and running along `_FlowDir`, which is the hard-coded constant
**(1, 0)**, a *different* direction from the swell's NW→SE) and the **`_WhitecapTex` stamp sheet**
(register row 7's painted mark, which would read as a sprite by construction).

⚠️ Note also that **`_DriftLineFoamDrift` is absent from all nine water materials** — so it stamps 0,
and the lines run on the raw current while the foam they are made of runs on the shared blend. The
shader's own comment already calls that out: *"until now the lines and the foam they are MADE of read
two different directions."*

**Which of these the owner is seeing is a plate question**, and it is the plate the slot is already
queued for. The gate table above narrows it usefully but does not close it, and §44.2 must not be
built on until it does.

### The prediction that can falsify 44.2

The elevation gate is **symmetric about solar noon** — it knows nothing about morning or evening.
10:09 and 15:51 gate identically at 0.127. So: **if the sea reads as coherent at 15:51 but NOT at
10:09, the sun side is not the whole story** and the difference is in the warm *tint*, not in the
gate. That is one cheap question to answer on the same slot, and it is worth more than another table.

## 45. Row 35 IS row 25 — the swell-read onset, and the glass calm that cannot happen

The owner's 2026-09-08 playtest gave the register two readings of the same water: *"it feels like
layers"* at 13:12 and *"it actually looks really good in the evening"* at 15:51. §44.2 attributed the
first to the sun-side elevation gate, which is exactly 0 at solar noon. **That was wrong, and this
section corrects it with the weather measured at his own clock.**

### What was actually true at his two moments

Measured in a real editor, seed 12345, and afterwards reproduced offline by a port of
`WeatherModel.SampleWind` that matches all four readings to the printed digit:

| hour | wind | sea state | visibility | `RainEmitter` gate |
|---|---|---|---|---|
| 11:02 (his save) | 2.10 m/s | 0.293 | 0.761 | CLOSED |
| **13:12 (his complaint)** | **0.90 m/s** | **0.181** | 0.806 | CLOSED |
| 13:24 | 1.28 m/s | 0.217 | 0.823 | CLOSED |
| **15:51 (his compliment)** | **2.77 m/s** | **0.341** | 1.000 | CLOSED |

**It was not raining at any of them** — rain needs sea > 0.30 *and* visibility < 0.65, and neither was
close. The precipitation reading this lane floated is dead.

**What changed between his complaint and his compliment is the WIND**, 0.90 → 2.77 m/s, and it carries
the sea state across a gate. `swellReadGate = smoothstep(0.28, 0.45, seaState)` multiplies **both** of
the swell's shading terms — `_SwellFaceShade` and `_SunSideStrength`:

```
  13:12  sea 0.181  ->  swellReadGate 0.000
  13:24  sea 0.217  ->  swellReadGate 0.000
  15:51  sea 0.341  ->  swellReadGate 0.294
```

⚠️ **So the solar-noon gate was REDUNDANT.** It is 0 at 13:12, but `swellReadGate` was *already*
exactly 0 and it multiplies the sun side too — the swell had no shading at all whatever the sun was
doing. Lowering the solar gate would not have helped him. **Lowering the swell-read onset would.**

Which makes this **register row 25, seen in play.** Row 25 already says it in writing: *"the modelled
swell's calm gate is `smoothstep(_SwellReadSeaStateLo 0.28, _SwellReadSeaStateHi 0.45, _Chop)` … which
means `_SwellReadStrength`, `_SwellFaceShade` and now `_SunSideStrength` are all 0 at glass and at
light airs."* Row 35 is that row with a playtest attached. **They are folded together.**

### The onset table (rule 6 — nothing moved)

`swellReadGate = smoothstep(onset, 0.45, seaState)`:

| onset | glass 0.05 | near-glass 0.10 | his 13:12 (0.181) | his 13:24 (0.217) | his 15:51 (0.341) |
|---|---|---|---|---|---|
| **0.28 — shipped** | 0.000 | 0.000 | **0.000** | 0.000 | 0.294 |
| 0.20 | 0.000 | 0.000 | 0.000 | 0.013 | 0.595 |
| 0.15 | 0.000 | 0.000 | 0.030 | 0.127 | 0.700 |
| 0.10 | 0.000 | 0.000 | 0.136 | 0.261 | 0.769 |
| 0.05 | 0.000 | 0.043 | 0.252 | 0.377 | 0.818 |

And what he would actually *live with* — a whole day at seed 12345. **Nine Mile Creek and St Peters
carry an identical `WindProfile`** (both scenes serialize the CoddleCove values), so one table is both
regions. Across that day the sea state runs min 0.163, median 0.318, max 0.498:

| onset | hours/day with ANY shading | with half or more | median gate |
|---|---|---|---|
| **0.28 — shipped** | **15.2 h** | 3.4 h | 0.130 |
| 0.20 | 22.5 h | 10.8 h | 0.461 |
| 0.15 | 23.8 h | 14.1 h | 0.592 |
| 0.10 | 24.0 h | 16.7 h | 0.682 |
| 0.05 | 24.0 h | 19.1 h | 0.747 |

### ⭐ The trade, and the fact that settles it: a glass calm cannot happen

Row 5 calls a glass calm sacred, and the obvious fear is that a lower onset paints face shading onto a
mirror. **It cannot, because the wind law never makes one.** Wind strength is
`3 + strN·1.3 + gustN·1.2` with both noises bottoming at −1, so:

> **The wind can never fall below 0.50 m/s, and the sea state can never fall below 0.143.**
> A "glass calm" of 0.05 is **unreachable** under the shipped profile. (Measured over a whole day the
> minimum was 0.163 — a little above even that floor.)

So the question row 5 really asks is not *what happens at 0.05* but *what happens at 0.143*:

| onset | gate at the calmest sea the game can produce (0.143) | verdict |
|---|---|---|
| 0.28 | 0.000 | glass untouched |
| 0.20 | 0.000 | glass untouched |
| **0.15** | **0.000** | **glass untouched — the lowest onset that is still safe** |
| 0.10 | 0.041 | a faint read appears on the calmest water |
| 0.05 | 0.137 | a clear read on the calmest water |

**0.15 is the boundary.** It is the lowest onset that leaves the calmest reachable sea completely
unshaded, and it takes his complaint from a gate of 0.000 to 0.030 at 13:12 and 0.127 at 13:24, with
23.8 hours a day carrying some shading instead of 15.2.

⚠️ **But be honest about what 0.030 buys**: at his exact moment it is a very faint read. If he wants
the midday sea to have a *legible* face, 0.10 does it (0.136) at the cost of a 0.041 read on the
calmest water the game ever draws — which is a real change to row 5's mirror, and therefore his call
and not this lane's.

### ✅ RULED AND SHIPPED — 0.10, on 2026-09-09

The owner ruled **"go with 0.10"**. Shipped in **water PR A** the same day: `_SwellReadSeaStateLo`
0.28 → **0.10** on the shader default, and serialized explicitly on all nine water materials — which
none of them did before, so until now they all rode the shader default. (Explicit for the same reason
row 8's `_UntileStrength` is: **"Apply water preset" is a wholesale `CopyPropertiesFromMaterial`**, so a
preset that does not carry the key is exactly how the superseded onset would come back the next time he
changed the sea's mood.) `_SwellReadSeaStateHi` stays **0.45**.

**The 15:51 evening picture is the acceptance for this row.** The midday one is owed a plate when an
editor slot opens — the prediction to check it against is a gate of 0.136 where he saw 0.000.

⚠️ **The ruling moved the SHORE too, and that is by design.** `SwashSeaStateGate()` deliberately
reuses this same threshold pair for the swash's calm fade (§ the shader's `SwashSeaStateGate`, twin
`WaterSurface.SwashSeaStateGate`) — one axis, one place to tune. At the shipped `_SwashCalmGate` 0.7 the
swash gate on the calmest reachable sea goes **0.300 → 0.329**, and at his 13:12 sea **0.300 → 0.395**:
a slightly livelier calm shore, bought along with the legible midday swell. The knob for the shore alone
is `_SwashCalmGate`; moving the onset back would undo row 25.

Guard: `Assets/Tests/EditMode/WaterSwellReadOnsetTests.cs`. It pins the onset table above through the
shader's own arithmetic (including the superseded 0.28's exact 0.000 at his 13:12, kept as the record of
why the knob moved), reads the nine materials **both** as bytes **and** as what `AssetDatabase`
deserializes — a hand-added YAML key that lands outside the mapping reads the shader default while the
file still plainly shows the number — and asserts the 0.041 cost rather than merely tolerating it, so
nobody "fixes" the mirror back without a new ruling.

**Nothing in the tables above is moved.** They are the arithmetic the ruling was chosen from.

### Method note

The wind port used for the day sweep is not a second implementation to be trusted on faith: it
reproduces the four editor-measured readings (2.10 / 0.90 / 1.28 / 2.77 m/s and 0.293 / 0.181 / 0.217
/ 0.341) to the digit, and the script refuses to print a single table row unless it does.

## 46. The wake LIFTS the water — the hull's own wave train, drawn (register row 27, water PR F)

**The owner, 2026-09-11:** *"i do want the wake to lift the water and create visual waves."*

Row 27 had sat as an ask since 2026-09-09; this is it, built. Until now a wake was a **mark on** the
sea: the advected foam buffer (§28), the ageing sheet (§29, §36), the dispersing stamp (§35), the one
publisher (§40). Every one of them changes the sea's **colour**. None of them changes its **height**.
Now the hull carries a wave train, and the water stands up in it.

### 46.1 🔴 What it is, and what it is NOT

**It is a DRAWN displacement.** The train is added inside `vertDisplaced`, to the same `lift` the swell
displaces, in the same frame, faded by the same `ShoreFade01` — and it reaches **nothing else**.

**It is NOT the ride.** It does not touch `DisplacedSea`, `DisplacedSeaState`, `ShoreFadeMath`, or any
seam `BoatWaveMotion`, `MeshHullDriver` or a deck rider reads. **No hull rides another hull's wash.**
That is a simulation change under **ADR 0018** (one sea, one force path) and needs its own PR and the
owner's word; it is not smuggled in behind a look change. The fence is machine-checked, not merely
stated: `WakeLiftMathTests.TheLift_IsDrawnOnly_AndNothingInCoreKnowsItsName` walks every `.cs` under
`Assets/_Project/Code/Core/` and fails if any of them so much as names `WakeLift`.

**ADR 0027 tier: A** — drawn-only, no new render target, no entry into the shared wave field. It moves
vertices rather than only `col.rgb`, so it is the geometric edge of Tier A; it is explicitly **not
Tier B**, because Tier B is defined by the hull riding the field, and this field no hull can read.

### 46.2 The train: stationary phase, not a look

The train is the **Kelvin wake**, and its numbers are derivations rather than dials. A wave keeps
station with a hull at speed *V* when its phase speed matches the hull's component along the crest
normal, `k(θ) = k₀/cos²θ` with `k₀ = g/V²`. Two members fall out:

| member | crest normal | wavenumber | what it draws |
|---|---|---|---|
| transverse | θ = 0 | `k₀` | the combs straight across the track, λ = 2πV²/g |
| divergent | θ_c = acos√(2/3) = **35.264390°** | `k₀ × 3/2` **exactly** | the arms along the wedge |

θ_c is the angle that maximises the wedge half-angle `β(θ) = atan(sinθcosθ/(1+sin²θ))`, whose maximum
**19.471221°** is the Kelvin half-angle — and this project already ships its tangent as
`FoamBuffer.KelvinSlope` (`tan 19.5° = 0.3541186`). **So the lift's wedge and the foam's wedge are the
same wedge, by derivation**, to 0.16%; the guard allows 0.5% and would catch the two parting company.

The transverse wavelength is the **sea's own dispersion relation read backwards**:
`WakeLiftMath.TransverseWavelength(V)` and `WaterDispersion.DeepPhaseSpeed(λ)` are exact inverses, and
a test asserts the round trip at seven speeds. A wake that drifted off that relation would have stopped
being the same water as the swell.

Inside the wedge the train is windowed by `FoamBuffer.Profile` — the same falloff curve the foam
disperses with — and ramped in over the hull's own half-beam so there is no step at the transom line.
Astern it decays exponentially at the dialled e-folding length. `MemberShare = 0.5` is what makes the
amplitude dial mean **crest height at the transom** rather than half of it.

### 46.3 The publish path — extended, not duplicated

Nothing new is marched or stored. Every number the lift needs was already computed each frame in
`FoamInjector.LateUpdate`:

| the lift needs | it already existed as |
|---|---|
| the transom, in world metres | `FoamBuffer.SternWorld()` — the root `WakeRootMath` has owned since #768 |
| her speed through the water | `horizontalSpeed`, the same one that gates the foam |
| her churned half-beam | `RadiusMeters` |
| **0 at rest** | `wake01`, the wake-channel gate that is already exactly 0 at rest |

Two new global uniform arrays carry it — `_HHWakeLiftRoot[i]` (xy = transom, zw = unit forward) and
`_HHWakeLiftShape[i]` (x = gate, y = wavelength, z = half-beam) — **globals**, outside the per-material
CBUFFER, for the same reason `_HHFoamBufferWorld` is: the displaced chunk renderers receive only a
**copy** of the flat renderer's MaterialPropertyBlock (§22), so per-hull data has to be global to reach
them. One slot per hull, and every writer uploads the whole buffer, so the last writer's upload carries
every writer's frame — the `GrassFootstep` pattern, no ordering assumed.

`HH_WAKE_LIFT_MAX` is a **compile-time** `#define` pinned to `FoamBuffer.MaxInjectors`, because an
`[unroll]` over a runtime bound is a named magenta trap in this shader.

### 46.4 The dials, and the passthrough that is structural

Two, on the water material (rule 6, both labelled):

| dial | range | ships at | 0 means |
|---|---|---|---|
| `_WakeLiftMetres` | 0 … 1.5 m | **0.25** | OFF |
| `_WakeLiftDecayMetres` | 0 … 80 m | **20** | OFF |

**Dial 0 is a bit-exact passthrough, by construction rather than by arithmetic luck.**
`WakeLiftHeight` returns `0.0` from its first line when either dial is ≤ 0 — before a single slot is
read — and the swell's own expression is untouched operation for operation. There are four such exact
zeros: the amplitude at 0, the decay at 0, a hull **at rest** (no wavelength), and a hull with no beam.
A moored boat draws nothing, and a plate shot at dial 0 is identical to one shot with the feature absent.

**Why the material and not `GameConfig`:** the obvious homes — `DisplacedWater` / `DisplacedSeaState` —
are precisely what the **ride** reads. Putting the lift there would have put it one field access from
the force path. A material property is the strongest available fence: no Core type carries one.

### 46.5 ⚠ The perceptual trap, named on purpose

A Kelvin pattern is **quasi-steady in the hull's frame**: the crests keep station with her, so they are
hull-locked, not world-locked. That is physically right, and it sits uncomfortably close to the owner's
2026-07-23 complaint that *wakes are static lines*. Three things hold it apart: it exists **only while
making way**, it **decays astern**, and families A/B/C still carry the world-anchored cue on top of it.
If it still reads as locked, the alternative is a **world-anchored shed-crest** train — crests laid down
at the transom and left in the water to decay in place, off the `FoamDispersal` six-node transom track
that already exists. That is a different feature with a different cost, and it is the owner's to rank.

### 46.6 The twin, and why it is scraped rather than trusted

The law exists **twice** — `Assets/_Project/Code/Art/WakeLiftMath.cs` and the HLSL in
`HiddenHarboursWater.shader` — because the shader draws it and the tests compute it. This repo has
already paid for *a twin-parity test that pinned a twin against itself rather than against the thing
that actually draws*, so `WakeLiftMathTests` reads **both source files**, extracts the six function
bodies by brace matching, and compares them after nothing but a declared language mapping. The six
HLSL functions are written line-for-line against the C#, **down to the local names**, to make that
possible.

And because a name mapping could otherwise launder a changed number, **every mapped constant's value is
pinned separately** by parsing the shader's own `#define` literal against the C# it mirrors. A rename
cannot hide a changed number, and a changed number cannot hide behind a rename.

### 46.7 The acceptance instrument

`Assets/Tests/PlayMode/WakeCentrePhotographPlayTests.cs` (§38's fixture, merged in #835) gains the
lift arms: a **surface-elevation profile across the track, in world metres, lift arm vs dial-0 arm, per
hull, at speed and at rest**. At rest the arms must be identical — the at-rest zero is an equality, not
a tolerance. Every plate is hashed before any result is claimed; N identical hashes across a swept
property means the property never reached the drawing renderer, which is a finding about the instrument
and not about the sea. A **sabotage arm** is required and present: a wrong-signed lift (the train ahead
of the boat), an unrooted one (the raw crests everywhere, with no wedge and no ramp), and one that never
decays must each redden the guard, and do.

⚠ A forced-**sprite** hull carries no `FoamInjector` at all — only mesh hulls get one, via
`IsoFacetHullPresentationService.Install` — so she publishes no slot and draws no lift. The dory must be
photographed as her default **mesh** variant.

⚠ **Row 38 is not fixed by this, and is not made worse by it.** The lift reads the transom root the wake
already publishes, so while the band is drawn off the track (§38) the lift stands off the track with it.
That is one cause with two symptoms, and the cause is row 38's ruling to make.

## 47. The wake fades into the water it rides on (W4-1, design 3A, owner ruling 2026-10-10)

**The owner's 2026-10-09 finding 3:** an old wake faded into a fixed light marine blue, not into the
water under it. Ruled 2026-10-10 (design 3A of the water-four lane's Phase A report): the wake walks from
the sea's foam into **the water it rides on**.

### 47.1 The walk, before and after

**Before:** foam → `_PaletteShallow` → `_PaletteMid`, three fixed anchors (§29.2, §33). On any water darker
than the mid anchor the dying wake sat on the sea as a pale stripe. In the Phase A report's frame (display
sRGB at noon, graded, the band's core at full coverage), the base mood at 4 m: water #1e355b, the wake
#357fb3 at 3.45 s astern (ΔE76 31.6, ×5.1 luma) and still #214780 at 10.95 s (ΔE76 13.6).

**After:** foam → lift(body) → body, where the body is the water this pixel is:

```hlsl
// 3A saved the body here: float3 foamBody = col.rgb; after the seabed, before the swell tint.
// C2 (§47.6) replaced it with col.rgb at each layer's own composite, after every light layer.
float3 WakeBodyLift(float3 body, float3 foam, float lift, float whiten)
{
    return lerp(min(body * max(lift, 1.0), foam), foam, saturate(whiten));
}
```

The knots keep their meaning: `WhiteHold` holds white, `BlueReach` is where the walk reaches the lifted
water (≈ 3.45 s astern on the band), `DeepReach` is where it becomes the water (≈ 10.95 s). The lift has two
guards: never below ×1 (the mid stop is never darker than its water) and capped at the foam per channel
(never brighter than its white). Together they keep the walk's luma monotone, which
`Luminance_NeverRises_AsFoamAges` still proves.

### 47.2 The two dials

| dial | ships | means |
|---|---|---|
| `_WakeBodyLift` | 2 | the mid stop is its water this many times brighter (linear, per channel, capped at the foam) |
| `_WakeBodyWhiten` | 0.05 | …then whitened this far toward the sea's foam |

Both are serialized on `Water.mat` and all eight presets (`WaterPresetMenu` copies every property on apply,
so a dial on `Water.mat` alone would be lost) and are the shader's defaults. Both are in
`WaterSurface.MoodFloatNames`: a look per mood, so the weather eases them. They are deliberately **not** in
`FoamRealnessTests`' list of wake keys that must agree across presets.

At the shipped arm the base mood reads #8ab1b0 at 1 m (ΔE76 19.4, ×2.2 luma) and #3b4d6d at 4 m (ΔE76 11.5,
×2.0) at 3.45 s, and is the water exactly (ΔE 0) at 10.95 s, in all nine moods at every depth. On dark
water the whiten dominates (at 4 m, ΔE76 11.5 against 4.1 with no whiten). The Phase C plates pick the arm.

### 47.3 The caps and the surf follow, each through its own strength

There is one walk (§33), so the whitecaps (`_CapAgeStrength`) and the surf and its lip (`_SurfAgeStrength`)
also die into the water under them (`col.rgb` at their own composite since C2, §47.6). Each strength at 0
is still its layer's legacy white, bit-exact. W4-1 changes
neither strength. `PaletteGrade` and the envelope bands still read the four ADR 0015 anchors: 3A moves the
foam only.

### 47.4 The sprites speak the same language

`BoatWakeEmitter` gives each foam puff, droplet, bubble and wave crest its own water, from
`BoatCrossing.DepthAt` at its position, through `SeaPaletteState.BodyAt`. `WaterSurface` publishes what the
CPU needs: the depth ramp's sampled row and the deep-blue dials, as a `SeaWaterBody`. `DepthRamp.png`
imports readable for this (256×8 RGBA, 8 KB of CPU memory, read once per texture, no GPU readback). Two
known gaps: the sprites' water has no seabed composite (the bed only ever darkens, so a sprite over a
visible bed ends a little lighter than the band); and the plume and bow spray stay at `ShadeFresh`, age 0,
which is the foam anchor in both walks. A ramp that cannot be read publishes no water, and the sprites
fall back to the mid anchor, with one console warning. Since C2 the band ends on the LIT water and the
sprites still on this pre-light water: see §47.6.

### 47.5 What is tested

- `WakeFoamAgeingMeasurementTests.TheWake_EndsAsTheWaterItRidesOn_InEveryMood`: ΔE 0 at age 1, the nine
  materials at 1, 2.5 and 4 m, against the test's own transcription of the shader's depth block from the
  materials' YAML and the ramp's pixels; it also checks the water the CPU hands a sprite.
- `…TheWakesMidStop_KeepsTheWatersHue`: the mid stop within 10° of its water's hue (display sRGB), half the
  20° gap the Phase A report measured as the defect; the shallow anchor fails the same bar.
- `…WakeBodyDials_OnAllNineMaterials_AndInMoodFloatNames`.
- `WakeFoamAgeingShaderTests.FoamAgedColor_EndsOnTheLitWaterUnderEachLayer_NotAnAnchor` (C2; it was
  `FoamAgedColor_ReadsTheSavedBody_NotAnAnchor`): all four aged foam layers end the walk on the `col.rgb`
  their own compose lerps from, after the sky and object reflections; `foamBody` does not come back.
- The ramp and the lift are compared line for line with their C# twins (`Ramp3`, `BodyLift`).

### 47.6 C2: the walk ends on the LIT water (owner ruling 2026-10-11)

The Phase C plates found the end of the walk darker than its water at noon. Cape Islander, 4 m, 10.95 s
astern: ΔE76 15.2 at 0.42 of the water's luma in the base mood, 16.7 at 0.41 in GlassyCalm. 3A saved the
body before the light layers, and at noon the sky reflection and the rest lift the sea well above it
(with `_SkyReflectionStrength` 0 the same station read ΔE 5.8 at 0.70). The owner ruled it a stripe, to
be fixed before the arm ships.

**The fix:** each aged layer hands the walk `col.rgb` at its own composite, and its compose lerps from
that same `col.rgb`:

```hlsl
col.rgb = lerp(col.rgb, WakeFoamAgedColor(wakeFresh, col.rgb), saturate(wakeFoam) * _FoamColor.a);
```

At the end of the walk the compose is `lerp(col, col, w)`. The layer leaves the pixel exactly as it found
it, lit, at every hour and in every mood, over whatever lies under it: an old wake over a cap ends as the
cap, the surf's whitewater ends on the water its barrel shaded. The `foamBody` save is gone.

**Why not the other way** (compositing the foam before the light layers): the fresh foam would then take
the reflection, the spec and the caustics on top of its white. That changes the young foam's look, and
the plates pinned on it, to fix only its end. It would also move three blocks of code across some 500
lines of light layers.

**What it moves:** the mid stop is now the LIT water ×`_WakeBodyLift` (capped at the foam), so at noon
the wake at 3.45 s is lighter than under 3A. The twins are unchanged in both copies (`WakeFoamRamp3` and
`Ramp3`, `WakeBodyLift` and `BodyLift`, `FoamAgedColor` and `Shade`); only the shader's argument moved.

**The sprites cannot follow.** The CPU has no sky, reflection or spec to light its water with, so a
sprite's walk still ends on `SeaPaletteState.BodyAt`, the water before the light layers. Each sprite's
alpha reaches 0 at the end of its life (`LifeFade`), so at noon its last frames sit a shade under the lit
sea at the bottom of that fade. Named, not fixed.

**Q8, in the same change:** each sprite reads its depth once, for its ride and its body
(`BoatWakeEmitter.DepthUnder`). 3A read it twice, at about 0.65 µs a read over some 160 live sprites.

## 48. The sea on the art grid (owner ruling 2026-11-26, "no mixels")

One pixel size on screen for everything: the sea now changes colour only on art-pixel edges, the same
32 px a metre every sprite, tile and the shallows floor are drawn at.

- **The grid.** `_PixelsPerUnit` is **32** on `Water.mat` and all eight presets (it was 24, so every
  water cell was 1.33 art pixels and its edges fell mid art pixel). It is still THE quantization grid for
  every band (`Pixelize`, `BayerWorld`), and the presets still must agree with the live material
  (`WaterBandRegularityTests`). The fetch march and the foam buffer keep their own fixed grids, as before.
- **The shade point.** `_ArtGridSnap` (default 1) shades every fragment at the centre of its art cell
  (`(floor(worldXY * ppu) + 0.5) / ppu`), so the drawn shore edge, the wet film, the foam and the swell
  step on art-pixel edges. Texture reads that took an implicit mip read level 0 (height, seabed, foam
  buffer, depth ramp, curl hand-off) or explicit gradients from the UNSNAPPED position (the painted
  untile reads, the shallows floor). The gradient pair lives in `Include/CausticPattern.hlsl`, so the
  caustic veins' painted reads, the sea's and the hull's alike, take the same gradients and keep the sea's
  arithmetic (`HullCausticLightingTests`); the hull sets them from its unsnapped caustic point. The object reflection reads its screen texel from the snapped cell's
  centre. 0 = the older per-screen-pixel read.
- **The shore foam's tones: snapped strokes, never dither.** The shore line and the wash residue keep
  their lace shape, extent and motion, read at the art cell's
  centre, and are drawn in flat tones chosen by a HARD threshold (`ShoreToneHard`): `_ShoreFoamTones` 2
  = a full core at or above `_ShoreFoamCut` (0.5 of its ceiling) and one softer edge tone
  `_ShoreFoamEdgeTone` (0.5) at or above `_ShoreFoamEdgeCut` (0.2); 1 = the core only; 0 = the smooth
  coverage. A first cut dithered these tones on the world Bayer cell and the lace broke into confetti
  (the owner had rejected a "screen door" wash before), so dither is kept for the depth colour only.
- **The see-through sheets.** The wet film and the foam left on the sand never take the full-white core: the
  core cut drew the calm high-water shore's left foam as a solid pale strip that hid the pebbles (rejected).
  Each is ONE flat translucent tone, `_ShoreWetFilmTone` (0.5, about the smooth film's mean opacity), inside
  a hard cut at `_ShoreWetFilmCut` (0.2) on the art cell (`ShoreSheetFlat`); past the film the water stays
  whole. No dither, no gradient.
- **The shore lace over the cell's corners.** `_ShoreLaceCellMax` (default 1): on the art grid the shore's
  lace (`FoamSheetShoreLace`) is read as the max over the art cell's four corners, not its centre, so a vein
  thinner than a cell lights every cell it crosses. It can only keep foam the centre read lost (a higher
  lace tears less). Measured on the plates it helps a little; the breaks that remain come from the shore
  line's own band being thinner than a cell, not from the lace.
- **The depth colour.** `_DepthBands` **5** (was 0) with `_DepthBandDitherWin` 0.5: the depth ramp is
  read in five steps whose edges are dithered on the world Bayer cell, so there are no hard contour
  rings. The seabed composite (absorption, `_AbsorptionBands`) is untouched, so the see-through shallows
  stay as clear as they were.
- **The calm mirror's axis.** The flip mirrors about the base pixel's lower edge (`2 * basePx - 1`), not
  its centre; about the centre, the two screen rows of one art pixel came from two different art pixels at
  every even camera scale.
