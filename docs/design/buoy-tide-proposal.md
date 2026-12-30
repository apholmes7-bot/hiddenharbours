# Proposal: give floating marks the shared tide height

PROPOSAL, nobody has accepted this.

Audited at `bd571ba5c7015086c3518cf911f310ff08f8986f`. This change contains tests and
design only. No buoy component, scene, prefab, asset, tuning value or save field changes.
The proposed GameConfig switch is **not implemented**: that file is owned by open PRs
1025, 1104 and 1180. Integration is parked until that ownership is released and the
authored height inputs below have been agreed. Save format remains v28.

## What is missing

`BuoyWaveVisual.LateUpdate` reads the environment at line 442, but passes only
`wave.Height` and the wave amplitude to `ApplyHeight` at line 457. `Apply` restores
the cached local pose and adds only the wave bob at lines 493–499. That placement
never applies the mean water level. The shared `GameServices.FetchAt` path does read
`WaterLevelAt` to determine wave shelter and sea reach; reading the tide for that
envelope does not translate the buoy vertically with the tide.

This affects both the east cardinal and pot floats. `NavBuoyVisual.Apply` delegates
to the same `BuoyWaveVisual` at lines 232–249. The east cardinal's existing definition
is `buoy.cardinal_east`, using the island's `s12` rung; the audit test loads that
definition through the same `NavMarkPlacer.LoadDefsByMarkType` seam as the existing
cardinal tests. The pot-float arm calls the existing `ConfigureRide` seam. Neither
test changes an asset or loads a region scene.

The failing case is a held hour, position and wave field, with the mean water level
changed from -1 m to +3 m. The existing live tick draws **zero** extra vertical rise.
The shared tide projection requires about **3.0641778 world units** of rise for this
4 m flood. This is a synthetic diagnostic range, not a proposed tuning change.

`BuoyTideAuditTests.Acceptance_FourMetresOfFloodMustLiftTheBuoy` contains both failing
acceptance cases. They are explicit because this proposal leaves the shipped defect
in place; run them by their full method name to reproduce it. The two normally run
`ShippedTick_DoesNotLiftTheBuoy_WhenTheTideChanges` cases witness the omission through
the actual private live tick: four environment samples (sea and fetch wind on each
tick), and both tide levels observed by fetch, while the picture does not rise.
The probe holds the hour, uses a glass sea and removes inherited terrain/climate inputs,
restoring all replaced service references afterward. When integration lands, migrate
those witnesses and make acceptance automatic;
do not retain a test that requires the defect forever.

## Reuse the existing rule

Boats already read `IEnvironmentService.WaterLevelAt(clock.TotalSeconds)` in
`HullTideRide.WaterLevelNow` (line 163). `FloatingPlatform.WaterLevelNow` does the
same (line 197). Both use Core's `TidalRide.Waterline` and `TidalRide.ScreenRise`:

```
supported waterline = max(water level - draught, bed elevation) + draught
tide screen rise = (supported waterline - authored waterline) * IsoGround.HeightScale
visual offset = existing wave offset + tide screen rise
```

Use the hour clock (`TotalSeconds`), not the running-motion clock (`FlowSeconds`):
holding the hour holds the tide even while waves continue to move. Recompute the
offset from the authored pose every time; never integrate a tide delta into the last
transform. Do not multiply it by wave exaggeration, cap it with `_maxBob`, feed it
into the wave-relative waterline/vanish calculation, or move the physics/mooring root.

`BuoyTideProposalTests` is an executable, test-assembly-only sketch of that composition.
It covers the disabled branch bit for bit, flood and ebb, a nonzero authored datum,
ground support, unknown bed, clock-seek reconstruction, different draughts, a tide
larger than the wave bob cap, and switching back off. There is no production caller.

## Smallest proposed integration, after the gates are resolved

1. Add `public bool EnableBuoyTideRide = false;` to GameConfig. Do not edit the shipped
   config asset or existing tuned values. A missing config must also mean off. Add a
   content check that the shipped asset resolves the new field to false.
2. Behind that flag, read the Core water-level service once at the hour clock and
   compose the shared tide rise with the existing bob. The disabled branch must
   return the original pose directly, without sampling the tide or adding zero.
3. Leave every scene, prefab, input route and HUD unwired in the proposal. No automatic
   scene scanner, runtime initializer or default-on fallback is part of this design.
4. Before activation, have the art-owning lane verify the buoy body, waterline arc,
   foam, reflected body, lantern origin and sorting at low, mean and high water. Keep
   every existing plate expectation. The unmodified runtime/content trees are this
   draft's proof of no shipped visual change; no new look has been accepted.

## Decisions still needed

| Input or boundary | Required answer before integration |
|---|---|
| GameConfig ownership | Which owning PR lands/releases the switch's insertion point? |
| Authored waterline | What chart-datum elevation did each placed mark's plan line represent? Do not capture the tide on Awake. |
| Draught and bed | Which existing authored hydrostatic value and terrain sample govern each mark and pot float? A sprite fraction alone does not establish physical draught. |
| Grounded floats | Which float geometry is approved when the ebb reaches the bed? The existing Core support rule is the proposed arithmetic, not approval of an unauthored pose. |
| Presentation followers | Confirm that lantern, foam and reflection follow the same displaced picture without moving the mooring or double-applying the rise. |

No save migration is needed: water level and the pose are recomputed from the existing
clock, environment and authored geometry. The candidate adds no random input, new
content identity, price, goods movement or future-phase system.
