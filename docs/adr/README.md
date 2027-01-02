# Architecture Decision Records — index

One file per decision, numbered and append-only. **Status** is the line inside each ADR; this
table mirrors it and was reconciled on 2026-09-01 (four ADRs that had shipped and been acted on
for weeks still read "Proposed" — flipped with a dated note inside each; one superseded).
When you add an ADR, add its row here in the same PR.

| # | Title (short) | Status |
|---|---|---|
| 0001 | Game engine: Unity (pinned at 6000.5.0f1 — see amendment) | Accepted |
| 0002 | Procedural vs handcrafted world | Accepted |
| 0003 | Data-driven content via ScriptableObjects | Accepted |
| 0004 | Perspective & scene strategy | Accepted |
| 0005 | Platform target: PC-first, mobile as a later port | Accepted |
| 0006 | Boat art pipeline: pre-rendered 3D → sprite sheets | **Superseded** by 0021 / 0022 |
| 0007 | Active-boat heading seam (`IActiveBoatService`) | Accepted |
| 0008 | Save schema v1 & versioning | Accepted |
| 0009 | Tidal exposure + region display-name seams | Accepted |
| 0010 | Water rendering: layered height-map-driven shader | Accepted |
| 0011 | Committed, hand-authored scenes (the hybrid) | Accepted |
| 0012 | Shoreline rendering | Accepted |
| 0013 | Deterministic 24-hour dynamic lighting | Accepted |
| 0014 | Painted seabed-height authoring | Accepted |
| 0015 | Water palette guard-rail | Accepted |
| 0016 | Additive 2D lights (+ 2026-08 amendments: beam relief, the lamp array) | Accepted |
| 0017 | Weather-driven water palette | Accepted |
| 0018 | One shared deterministic wave field (C#/HLSL twins) | Accepted (flipped 2026-09-01; shipped #147/#152/#313, owner feel verdict 2026-07-31) |
| 0019 | Hand-authored scenes are the source of truth: CREATE once, REFRESH | Accepted (flipped 2026-09-01; every committed scene is built this way) |
| 0020 | World-placed object persistence (`PlacedTraps`) | Accepted (flipped 2026-09-01; merged 2026-07-06, schema v2→3) |
| 0021 | Bake the art director's rigs in-engine (embedded V8) | Accepted |
| 0022 | Large boat hulls become real-time 3D meshes | Accepted |
| 0023 | The water becomes a displaced surface | Accepted |
| 0024 | Fishing characters draw as facet meshes | Ratified (scope extended by the owner) |
| 0025 | Diegetic UI rigs: runtime rendering | Accepted |
| 0026 | Rig pivot conventions | Accepted |
| 0027 | The water realness pass (ten techniques) | Accepted |
| 0028 | Splat-shaded ground | Accepted |
| 0029 | Character colour is runtime, structure is baked | Accepted |
| 0030 | Per-hull instrument ownership | Accepted |
| 0031 | The keyline retires | Accepted |
| 0032 | Y-sort band re-based to the region | Accepted |
| 0033 | One depth unit: the hull frame's y→z shear | Implemented |
| 0034 | A facing is a ground bearing | Accepted |
| 0035 | A `Vehicles` module | Accepted |
| 0036 | A second storey is a second interior layer | Accepted (amended 2026-08-23) |
| 0037 | The save carries a rest anchor | Accepted |
| 0038 | Boat interiors: a cabin is a level that rides | Accepted (rendering half retiring under 0041) |
| 0039 | The quiet HUD | Accepted |
| 0040 | Waves that break: lip, barrel, pocket, whitewater | Accepted (flipped 2026-09-01; #675/#680/#682 merged, two owner rulings 2026-08-28) |
| 0041 | Full mesh interiors: the room becomes geometry | Accepted — rolling out |
| 0042 | The squash is an art fact: the world plane vs the bake projection | Accepted (ruled 2026-08-29; the station kit migrated in the same PR) |
| 0043 | Input: intents in Core, bindings as data | Accepted (rulings 2026-09-02; PR 0 seams the walk — rolling out: helm/verbs PR 1, gamepad PR 2) |
| 0044 | Characters are meshes in every state; sheets retire per state at parity | **Proposed** (owner overruled the spike 2026-09-09; amends 0024's scope AND its numbers — seat to ratify) |
| 0050 | The helm's footprint: one Core seam for what the helm covers at the bottom of the screen | **Proposed** (H1 of the helm dash band, 2026-09-28; `lead-architect`'s Core contract, Accepted on merge; the band and the camera's half of it ruled by the owner 2026-09-28) |
| 0046 | Still water above the tide: water = max(tide, still), one map for sim and render, a 16-bit height map | Accepted (terrain pass 9 PR 4; decisions 6, 7 and 11 ruled 2026-09-25; the seam's contract and the 8-bit committed maps accepted 2026-09-26; answers 0014's R8/R16 question) |
| 0047 | Derived art is imported, not committed | Accepted (owner approved the array plan 2026-09-27; implementation awaiting validation) |
| 0048 | The boats switch: each hull's rig carries its room, its cut and its walk | **Proposed** (the owner accepts it by merging; ghost or gate, drops 15 and 16, and the sloops' place open; each batch's intake extends its rollout record) |
| 0051 | Building a person without JS: the ten baked bodies, recoloured from the rig's own tables | **Proposed** (character PR 2b, 2026-10-07, on rig 10.3; the owner accepts it by merging; presets only, ruled 2026-10-01) |
| 0052 | A failing event handler cannot cut its publisher short | **Proposed** (option A RULED 2026-10-08; ADR awaits owner approval in its PR) |
| 0053 | Held props are facet meshes on the figure's sockets | **Proposed** (D1–D10 ruled by the owner 2026-10-08; lands with held props PR 2, the bake; the owner approves it in its PR) |
| 0054 | [Bathymetric wave data](0054-bathymetric-wave-data.md) | **Proposed** (Stage D: W4-6a imported bake; W4-6b runtime consumers) |
| 0055 | [Goods are carried](0055-goods-are-carried.md) | **Proposed** (manual delivery, persistent goods and phased carrier design; no runtime change) |
| 0056 | [The facet-id space is a budget: lazy fore blocks and a reserved player figure](0056-facet-id-space-is-a-budget.md) | Accepted (owner ruled "Yes, fix it" on PR 877, 2026-11-12; implemented in its PR; supersedes the PR 877 note) |
| 0057 | [One world frame: the whole wall is a door, and doors do not teleport](0057-shared-world-frame-edge-crossings.md) | **Proposed** (owner ruling 2026-11-15; layout in `docs/architecture/world-frame.md`) |
| 0059 | [Hulls sort among the scenery by where they lie](0059-hulls-sort-among-the-scenery.md) | Accepted (owner took all three recommendations 2026-11-17: option A, covered weed under the sea, the waterline pivot; rollout in `docs/architecture/hull-vs-decor-sorting.md` §7) |
| 0061 | [The player is always the mesh: no sprite-sheet fallback](0061-the-player-is-always-the-mesh.md) | **Proposed** (owner ask 2026-11-19; one GameConfig switch, shipped off) |
| 0062 | [The first week is closed by weather: St Peters alone until the island gate](0062-the-first-week-is-closed-by-weather.md) | **Proposed** (owner rulings 2026-11-23; canon amended in the same PR; the owner accepts it by merging) |
| 0063 | [Co-op in the demo: the host decides what is counted, the sea is recomputed, players may be apart](0063-coop-demo-authority-and-sync.md) | **Proposed** (owner rulings and answers 2026-11-13 and 2026-11-25; plan in `docs/design/coop-in-the-demo.md`; no code in its PR) |
| 0064 | [Save v27: clothes, the clothing rack's sales, skills and fitted rod parts](0064-save-v27.md) | **Proposed** (owner 2026-11-25 "Yes, plan v27"; he sees `docs/design/save-v27-field-list.md` before it merges and accepts it by merging) |
| 0067 | [Save v29: relationships grow and are saved](0067-save-v29-relationships.md) | **Proposed** (owner 2026-12-04 "yes build relationships properly, save change is fine"; he accepts it by merging) |
| 0068 | [Load aboard: one Core seam for what a boat carries](0068-load-aboard-seam.md) | **Proposed** (draft with the boat-load slice; `lead-architect` accepts it on merge) |
| 0069 | [Save v32: the player's pot stacks](0069-save-v32-player-pot-stacks.md) | **Proposed** (save step granted 2026-12-10; accepted by merging) |
| 0070 | [Save v33: parked road vehicles and pallet support](0070-save-v33-road-pallets.md) | **Accepted** (director approval 2026-12-20) |
| 0071 | [Save v35: things set down ashore](0071-save-v35-things-set-down-ashore.md) | **Accepted** (owner 2026-12-25) |
| 0072 | [Save v36: where the player's boats lie](0072-save-v36-where-the-boats-lie.md) | **Proposed** |
| 0073 | [Save v37: grounds the player lays out](0073-save-v37-grounds-the-player-lays-out.md) | **Proposed** (the lot's part before the demo; accepted by merging) |

**Conventions.** `Proposed` = awaiting the named decider; `Accepted` = ratified (by the owner where
the ADR says so, otherwise by `lead-architect` on merge); `Implemented` = accepted and the code
landed in the same PR; `Superseded` = kept for the record, points at its successor. An ADR whose
PR merged and whose rulings were taken is Accepted in fact — flip the line, date it, keep the
original wording underneath so the history reads.
