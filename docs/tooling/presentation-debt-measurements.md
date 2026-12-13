# Presentation debt: selection, discovery and sprite lifetime

This follow-up to PR 1640 D03/D04/D05/D19 reads production at `bd571ba5c7015086c3518cf911f310ff08f8986f`. It adds optional diagnostic fixtures and this report. It changes no runtime code, source art, scene, tuning, save schema or saved state. The earlier source audit, existing deterministic schedule tests and calibrated `ManagedAllocationProbe` are reused.

## Reproducing the census

`PresentationDebtMeasurements` is an opt-in EditMode fixture. Each method is explicit because these are characterizations of current costs, not requirements to keep an allocation or cache leak forever. The ordinary logic and appearance assertions remain intact. Run the four fully qualified method names explicitly, or use the batch entry point `HiddenHarbours.Tests.EditMode.PresentationDebtMeasurements.RunCensus` with `-batchmode -force-d3d11 -projectPath <worktree> -executeMethod <entry-point>`. The editor is the pinned version; use the editor lease mechanism before launching it.

The batch entry point records one named receipt per case and exits nonzero for any failure. Require **four executed cases and four passed receipts**, plus all four CSV outputs newer than the launch, before reporting a complete census. Expected data-row counts are 18 fidget, 24 headlamp, three creator and seven fish-cache rows. A compile failure, skipped execute method, absent/stale CSV or zero matched tests is not a passing measurement. Generated instrumentation, receipts and CSVs stay under `Evidence~/gpt-debt/presentation-measurements/`; none is an authored asset.

## D03: repeated selection within one slot

The fidget diagnostic copies the actual moment/schedule source into a different namespace outside Assets. It changes exactly the two `AvailableFor` call sites to counting wrappers that call the real method. The copied schedule retains its hashes, recursion bound and arithmetic; there is no replacement schedule or product instrumentation. Every sampled output is compared against the original production method: active flag, Def identity, slot, start and local time.

The synthetic matrices are library sizes 3/6/12, populations 1/8/32, and 30/60 invocations per simulated second. All entries are equal-weight three-second gaze fidgets, with the same 4–11 second gap range and two-second settle. Each figure samples one second within slot 50 at its own deterministic start. This isolates the unchanged-slot cost; these are controlled populations, **not a census of a shipped village**. Additional parity controls cover a backwards seek, unsettled idle, a disabled library, weight edits and a skin that cannot draw the gaze.

Source bound: a call scans all L non-null entries, makes up to five raw weighted draws and up to four redraws. It therefore makes at most `10L` availability calls; the actual count depends on the key, slot, draw position and excluded entry. Population and invocation cadence multiply the cost. Changing cadence would change visible sampling and is not proposed. Future caching must retain slot/hash choices and invalidate on eligibility, library/skin edits and idle interruptions; the existing clock tests still own backwards-time and action rules.

A separate host-only run compiled the actual schedule and seed methods with scalar stand-ins for these all-eligible synthetic gaze records. It compared original and counted outputs **11,070 times**, all equal, with the following counts per simulated second. This is source-linked arithmetic evidence, not native Unity or real-skin discovery proof:

| Library size | 1 figure, 30 / 60 Hz | 8 figures, 30 / 60 Hz | 32 figures, 30 / 60 Hz |
|---|---:|---:|---:|
| 3 | 390 / 780 | 3,330 / 6,660 | 14,010 / 28,020 |
| 6 | 630 / 1,260 | 5,700 / 11,400 | 23,310 / 46,620 |
| 12 | 1,110 / 2,220 | 10,020 / 20,040 | 42,450 / 84,900 |

## D04: stable hierarchy discovery

The headlamp diagnostic invokes the actual `SynchronizeMount` method over native disposable hierarchies with 1/8/32 child figures, 0/8 worn figures and 30/60 calls. It covers both the no-eligible-figure fallback and a synthetic eligible last child. Clearing the observer list before each call demonstrates that the same unchanged hierarchy is searched again. Clearing the filter list after the first successful mount demonstrates that the stable figure does **not** repeat the mesh-filter search. Visibility loss and restoration retain the mount contract.

`Art/Headlamp.cs:277–306` contains one unconditional carrier search after the carrier/light gates, a child scan ending at the first eligible figure, a worn-registry scan only when no child qualified, and a filter search only on a changed live figure. Search-call and candidate-visit totals in the CSV are **derived from these sites and verified fixture populations**, not profiler native-marker measurements. The repeated list contents and mount state are observed. This distinction matters: this is not a CPU-time or managed-array measurement, and it cannot estimate the engine's cost of traversing non-figure descendants. The successful last-child fixture visits N children and zero worn figures each call; the fallback visits N children and the entire live worn registry. Filter discovery is paid once per new mounted figure.

No frame-rate knob is justified by this census. A future discovery cache needs invalidation for reparenting, boarding, appearance replacement, enable/visibility changes and worn-registry membership. It must still sample the drawn head every frame.

For one lamp and a successful last-child mount (or fallback), the source-derived totals per simulated second are:

| Child figures | Carrier searches at 30 / 60 Hz | Child candidates at 30 / 60 Hz |
|---|---:|---:|
| 1 | 30 / 60 | 30 / 60 |
| 8 | 30 / 60 | 240 / 480 |
| 32 | 30 / 60 | 960 / 1,920 |

The fallback additionally visits every worn-registry entry: eight entries add 240 / 480 visits at 30 / 60 Hz. A successful child mount adds zero worn visits. The CSV records any pre-existing registry population separately. Across the measured stable mounted calls, the filter-list observer must remain empty after clearing; the initial mount populated it once.

## D05: creator discovery while the root is missing

The diagnostic supplies a real open `CharacterCreatorModel`, a valid player and camera, and 1/8/32 native components with initially null presentation roots. It calls the actual panel `LateUpdate` through a prebound delegate after warmup. Every measured scope uses the existing calibrated current-thread GC event probe: retained positive allocation and empty controls must both pass. Events are not bytes.

For 60 calls without a root, the expected current branch is one returned `MonoBehaviour[]` each call. A root then appears on the last component; the panel must discover that exact component, and 60 subsequent calls must bypass the allocating discovery. Removing its root resumes discovery, and another root must be found. This exercises recovery of the discovery seam; it deliberately stops at the absent character/visual guard. It does **not** claim a fully rendered creator, layout recovery or a byte count for a populated UI. No preview, appearance commit, root rotation, renderer-layer change or save write is performed.

The fixture's exact event checks describe this diagnostic snapshot. An authorized product fix should migrate or retire that characterization and retain root-recovery assertions; it must not be blocked by a requirement to keep allocating. No product fix is made here.

The expected allocation-event totals are identical for 1, 8 and 32 candidate components: **60** during 60 missing-root calls, **zero** during 60 cached-root calls, and **one** when the root is lost. Candidate count changes array length and scan work; event count alone does not measure either cost.

## D19: cache retention and safe invalidation design

`Player/FishWaterlineCut.cs:33–35,64–87` retains a pair by **source Sprite object identity plus effective cut row**, and two reverse mappings from the halves to the source. Scene and species IDs are not keys. An interior miss creates two native Sprites sharing the source texture; a warm hit creates neither. Invalid/boundary rows add no entry. With S distinct source Sprite objects and C distinct valid rows per source, the first-use path retains `S*C` pairs and `2*S*C` halves/mappings. For height H, at most H−1 rows per source are valid. The bound is per source object, not per species name or region: reloaded art objects can add new keys, while revisiting the same objects reuses them.

There is no scene-unload, subsystem-registration or reset hook in the cache class. `SurfacedFishDrawer.Hide` disables the renderers; it does not evict cache entries or relinquish their sprite assignments. Closing a region alone is therefore not a safe release signal. Player and NPC callers share the drawer and cache.

A streamed census of `Assets/_Project/Resources/FishArtLibrary.asset` finds **10 species, 30 rungs, 960 unique thrash Sprite references and 720 unique dart references**, with no reference overlap between those two sets. The authored `Data/Config/GameConfig.asset:549–551` enables thrash cuts, disables dart cuts and uses zero rows above the pivot. For one loaded object per shared-table reference, one valid effective cut per frame and no partial recreation, visiting every thrash frame therefore permits up to **960 pairs and 1,920 generated halves**. Enabling cuts on both existing sets would permit up to 1,680 pairs and 3,360 halves under the same assumptions; no setting is changed here. These are content-derived ceilings, not observed residency or a whole-game bound: invalid cuts, unvisited frames and readability rung selection can reduce use, while inline scene overrides, new loaded object identities, extra cut rows and stale generations can increase it. The texture is shared, so a half count must not be multiplied by the full source texture's byte size.

The native diagnostic owns two synthetic source Sprites and two valid rows each. It checks four pairs/eight reverse mappings/eight live halves; a warm revisit and closing one disposable scene should retain those quantities. A renderer in another scene holds one half throughout. Destroying its partner forces the production cache to recreate both halves: four current pairs, **ten reverse mappings and nine live halves** are then expected. The old surviving half can remain assigned to the renderer and still resolves to its source, even though it is no longer one of the current pair's values. A new source object with the same name adds a distinct pair, giving five pairs/twelve mappings/eleven live halves. Destroying a source does not remove its dictionary keys or reverse entries. These are source-derived expectations until the native receipts establish observations; they are not a native-memory exhaustion claim. Repeated partial recreation can keep adding reverse entries even when the current pair count stays fixed.

Safe invalidation needs explicit ownership before it can destroy anything:

1. Give each pair generation a handle that a drawer acquires before assigning either half and releases only after both renderer assignments are cleared or replaced. Preserve the source and reverse mappings for every live generation, including a superseded pair with a surviving drawn half.
2. On source/content invalidation or scene unload, mark candidates stale. Reject new acquisitions of stale generations, but defer destruction while any consumer holds either half. A scene-local counter alone is insufficient when another scene draws the same source.
3. Sweep only zero-owner generations at a safe frame boundary. Remove both reverse mappings and the pair entry if it still points to that generation, then destroy its owned halves. Do not destroy the borrowed source texture or source Sprite.
4. Account separately for domain-reload-disabled sessions and teardown. Unity destroyed-object null checks do not erase dictionary keys. A global clear or count cap without ownership would risk a visible missing half. If a memory cap becomes necessary, the owning policy belongs in FishFeel; no capacity or cadence value is selected here.
5. Prove handoff with two drawers in different scenes, source reload under the same species name, cut-row changes while the old pair remains assigned, partial destruction/recreation, hide/show, and final release. Preserve `SourceOf` until the last consumer releases; verify native counts return to baseline afterward and require unchanged plates for a future product implementation.

The diagnostic uses two disposable editor preview scenes so it needs no authored scene or unsaved-scene save. One scene is closed while a renderer in the other retains its assigned half. This covers cache retention across that native scene closure, not full gameplay region streaming or a rendered plate. The diagnostic removes only its own entries and objects in `finally`; it never clears a pre-existing cache. This cleanup is test isolation, not a proposed production eviction algorithm.

## Execution status

**The native census is incomplete; the three measurement backlog items are parked.** The native attempt executed all four named cases and reported zero passed receipts. Its headlamp and creator assertions completed and emitted 24 and three CSV data rows respectively, then failed at an NUnit-context output writer unavailable to the manual runner. Those provisional observations include the creator totals of 60 missing-root allocation events, zero cached-root events and one root-loss event at each of 1/8/32 components. They do not constitute passing final-fixture receipts.

The native fidget attempt failed dynamic compilation because its reference set omitted Unity's CoreModule. The fish attempt failed before measurements because ordinary additive scene creation refused an unsaved Untitled scene. The harness now supplies the missing reference, uses `Debug.Log`, and uses disposable preview scenes. The corrected fixture compiles against the installed Unity/project/NUnit references, with one AssemblyBuilder obsolescence warning. A rerun was requested through the keeper but remained queued after the permitted 90-minute wait; no new editor was launched. The revised native paths are therefore unverified. The host fidget results and streamed content census above remain valid independent evidence.

Completion still requires four fresh passed receipts and all expected CSV rows. No native fidget/cache count, rendered-pixel equality, full creator layout recovery, performance improvement or full-suite pass is claimed. Production source and authored assets remain unchanged, and the launched editors closed with the save unchanged.
