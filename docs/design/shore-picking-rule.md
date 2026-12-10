# Shore picking at low water

This slice supplies the rules and content for picking blue mussels and American oysters by hand on St Peters. It adds no scene interaction or presentation. A later interaction adapter can call the rule without copying the tide, stock or licence decision.

Hand-picking is the slow way to gather shellfish: one hand action takes one shellfish, followed by carrying and stowing it by hand. Faster gathering, industrial processes and commercial farming elsewhere are later work, with no dates promised. This slice does not add those methods or establish an animation duration.

`PickingBedDef` describes one bed: stable id, region, position in region coordinates, species, capacity, regrowth days, exposure height and reach. `PickingBedSession` is a plain class. Its caller supplies the Core environment service for the active region and the configured seconds per game day. The caller must keep one instance per bed for the whole world session, shared by all two to four players, including region exits, and discard it when starting or loading a different world. It must never construct one bed session per player or client: constructing another instance resets that bed to full.

The world authority dispatches attempts in its accepted order on the game thread, using its game time. This follows the existing hands and EventBus contracts; this class is not a networking or worker-thread API. Both `Check` and `TryPick` take the requesting player's `ILicenseService`; `TryPick` also takes that player's `ICatchHands`. No global player wallet or hands are consulted. The licence catalog is shared content, while licence ownership and hand delivery remain per player. Transport, authenticated player-to-service binding and per-client presentation of the existing release/voice signals belong to a later interaction adapter; they are not installed here.

## Taking one shellfish

`Check` reads the water level at the requested game time through `IEnvironmentService.WaterLevelAt`. Water must be strictly below the bed's exposure height. The player must be in that region, within the authored reach, with some stock left. The result includes a plain reason. Missing tide or licence services fail closed. A time before the last kept pick is refused; forecasts do not move the session clock or change its state.

An unlicensed player can still make the picking attempt. The preview distinguishes `CanPick` from `CanKeep`; `TryPick` calls the existing `UnlicensedCatch.ReleaseAndSay` rule. It produces the same release signal and species-naming line as the clam dig, with no catch record or hand delivery. The shellfish goes straight back into this bed, so it causes no removal. This differs from a dug clam hole being spent: the bed tracks animals taken, rather than holes disturbed.

A licensed pick offers exactly one fresh `CatchItem` to the requesting player's `ICatchHands`. If those hands cannot take it, stock is unchanged and another player can take it. The hands publish `CatchLanded`; the picking rule never publishes `FishCaught` or transfers anything into a container. Putting the shellfish into a pail remains a separate hand action. A callback during tide checks, licence checks or delivery cannot start a second pick on the same session. A preview reserves nothing: if two players see the last shellfish, the first successful attempt gets it and the second finds the bed empty. A refused hand delivery or unlicensed release leaves it for the next picker.

## Depletion and regrowth

Beds begin at their authored capacity. Every kept shellfish subtracts one until its own removal time plus `RegrowDays * secondsPerDay`. Regrowth is derived on demand, including after a sleep or large clock jump. Midnight and the next flood do not reset a bed. There is no random stock roll: the capacity is guaranteed, and all players' removals reduce the same count. A regrown shellfish is available to any picker, not reserved for the player who took it before. Catch weights use the existing stable hash and weight resolver, keyed by world seed, bed identity, action time and the number currently removed. Reading more often consumes no randomness and changes no outcome.

Only outstanding removal timestamps need to remain in memory. Successful picks prune completed regrowth, so retained history never exceeds the bed's capacity. `SnapshotAt` exposes a detached, read-only list of outstanding removals, bed identity, world seed, observation time, last pick time and remaining stock. It is a session inspection type, with no save integration.

## Initial content

| Bed | Existing location | Capacity | Regrowth | Uncovered below |
| --- | --- | ---: | ---: | ---: |
| `pickingbed.st_peters_mussels` | St Peters bar-head beach, north flat toe: (-108, 3.5) | 24 | 2 game days | 0.11 m |
| `pickingbed.st_peters_oysters` | Same beach, low south flat toe: (-108, -5) | 12 | 4 game days | -0.44 m |

The coordinates come from `StPetersBarHead` flat transects 1 and 3. The thresholds match the existing species and beach-activity data. Both use a 1.25 m reach and the existing `license.clam` coverage. Capacity and regrowth are initial balance values authored only on these new beds. No terrain height, art, existing configuration or species value changes. The content tests pin this provenance; they do not establish visual placement or walkability in the rendered scene.

## Host and placement

`PickingBedHost` (Fishing) is one scene object that lists bed Defs. On wake it stands one `PickingBedSite` per valid, distinct bed at the bed's `Position` in the host's local frame, with the bed's own art: the full, part-picked and bare pictures named on the Def (`FullSprite`, `PartPickedSprite`, `BareSprite`, from `Art/Sprites/Shore/ShellfishBeds/`), drawn at their own pixel size with the bottom-centre pivot on `Position`, and a sorting order for covered and bare. A bed without its own art falls back to the stand-in marker, an existing shore-plant wrack sprite (`MarkerSprite` at `MarkerScale`).

`PickingBedSite` is the interactable. It offers "Pick" on the one interact verb only while the bed is bare (Core `WaterLevelAt` below `UncoveredBelowMetres`), has stock, and he has a hand free for a catch; that gate is what lets it sit on the tool-target rung without hiding "put it down". A press runs `TryPick` with his `ICatchHands`, so the shellfish lands in his hand exactly like a dug clam and goes in the bucket with the carry verb. With no hands published it falls back to `GameServices.PlayerHold`, as the clam dig does. Refusals say the session's reason on the `DevNotice` channel.

`PickingBedRegistry` keeps the one session per bed for the world session, so walking the bar and back finds the beds as he left them. It starts again (every bed full) on a new environment service, a different world seed or day length, a clock that went backwards, and on `GameLoaded` (the host calls it).

The host reaches St Peters through the named layer-refresh step `PickingBeds` (`StPetersLayerRefresh.PickingBeds.cs`): one root `StPetersPickingBeds` with the host listing every St Peters bed Def that carries a marker, in id order. The first-slice bar-head beds carry no marker and stay unplaced. Dry run: `-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.DryRunPickingBedsBatch`; apply: `ApplyPickingBedsBatch`, or the two menu items.

| Placed bed | Position | Capacity | Regrowth | Uncovered below | Marker |
| --- | --- | ---: | ---: | ---: | --- |
| `pickingbed.st_peters_west_trail_mussels` | (-12, -66) | 16 | 2 days | -0.65 m | knotted wrack |
| `pickingbed.st_peters_west_ledge_mussels` | (-5.8, -74.6) | 16 | 2 days | -0.6 m | knotted wrack |
| `pickingbed.st_peters_ledge_bench_mussels` | (-8, -65.5) | 16 | 2 days | -0.45 m | knotted wrack |
| `pickingbed.st_peters_west_trail_oysters` | (-10.5, -70) | 8 | 4 days | -0.8 m | bladderwrack |

The positions are on the south-west ledge run, reached by the west trail (its foot is near (25, -81)), read from the painted height map: each sits at or just below its uncovered height, so it bares on every low tide including neaps (neap low water is about -0.99 m). Each sits on weedy rock, not sand (checked in pictures of the scene at low and high water, midday and night); three first positions on bare sand were moved onto the nearest rock, and the ids were kept, so "west_trail" in an id names the route, not the spot. They are at least 55 m from the nearest clam hole. The straight walk from the trail foot to each bed crosses no solid collider and stays dry at a neap low water (`PickingBedPlatePlayTests` records it). The player was placed at each bed in the test, not walked there by hand.

## Saving (save v30)

Bed depletion is saved in save version 30 (`SaveData.PickingBeds`), in the same bump as the held and deck-set-down items. One `PickingBedRow` per bed with picks still regrowing, once per world and not per player: the stable bed id, the bed's region id, the outstanding removal times (`TakenAtSeconds`) and the last accepted pick time (`LastPickSeconds`). A bed with no row is full. World seed and game time already belong to the world save; the tide and the remaining stock are recomputed, never saved. The v29 to v30 step gives an empty list, so an older game loads with every bed full.

`PickingBedRegistry` is the save link. A load (`LoadFrom`, from the host on `GameLoaded`, or on waking for a shore loaded later) forgets the live beds and holds the rows; each bed takes its row back on its first ask, so a bed on a shore that is not loaded yet keeps its row until it is. The rows are written on every kept pick and on the save's snapshot edge, in bed id order. The refill rules still win: a first ask under a different world seed drops every held row, and a row whose last pick is later than the game time of the first ask (a clock gone backwards) is dropped, so that bed is full; a changed day length mid-session still refills. A row for a bed id that no longer exists is dropped once a host has listed its shore's beds without it; the region id in the row is what tells such a row from one whose shore simply is not loaded yet.

The load repair (`PickingBedRows.Heal`) drops null rows, rows with no bed id, repeated bed ids (the first wins) and non-finite last picks, drops pick times that are not finite, and drops a row left with no picks. `Restore` ignores a pick time later than the last pick. Changed bed tuning: `Restore` keeps only the latest picks up to the bed's current capacity, so stock never goes negative, and old removals regrow on the bed's current `RegrowDays`. After a restore `RemainingAt` and the next pick's weight roll are exactly what an unbroken session gives (`PickingBedSaveTests`).

## Verification

`PickingBedTests` covers the real tide model through Core over seven days for each shipped bed, strict exposure and inclusive reach boundaries, exhaustion, separate regrowth deadlines, sleep jumps, day-length conversion, deterministic replay, rejected hand delivery, detached snapshots, bounded history and invalid inputs. It also checks two pickers previewing the last shellfish in both attempt orders, two to four players sharing depletion and regrowth, independent wallets despite a conflicting global wallet, refusal leaving the last shellfish to another player, and reentrant or throwing tide, licence and hand callbacks. Existing `UnlicensedCatchReleaseTests` exercises both species with and without their shipped licence, including release events and subsequent licence acquisition. Existing `ShellfishSpeciesContentTests` checks both bed assets, their references, ids and location provenance. The frozen identity ledger is unchanged; the new type and two assets have individual addition registrations.

No editor or tests were run locally for this slice. Compilation, EditMode execution, content validation and identity discovery are delegated to the normal CI run. Live interaction, rendered placement and balance feel remain unverified.
