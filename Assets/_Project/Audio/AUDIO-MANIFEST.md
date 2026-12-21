# Audio asset manifest — adaptive audio scaffold (VS-27/28)

The `AudioDirector` (self-installing, `Code/Audio/AudioDirector.cs`) plays everything below. Every slot
still has a **procedural** placeholder generated at boot (`ProceduralAudio.cs`), and that is what plays
whenever the slot is empty — so the adaptive mix stays audible and testable end-to-end even with nothing
recorded.

**To swap in a real clip (no code — rule 2):** drop the file in `Ambient/` or `SFX/`, assign it to its
slot on **`Resources/AudioClipSet.asset`** (`AudioClipSetDef`, one `AudioClip` field per row below), and
add its row to **`LICENSES.md`**. Each player loads that asset in `Awake` and copies every non-null slot
over its own field *before* it builds its sources; a null slot keeps its placeholder. Nothing here is a
serialized reference on a component any more, so slotting a sound never touches a scene. A checkout with
the owner's **private sound pack** installed lays a second set over this one (see
[The private sound pack](#the-private-sound-pack)); every other checkout plays this set as it is.

> Authoring standard (match the art lock spirit): **mono, 44,100 Hz**. `.ogg` (Vorbis ~q6) where it
> saves real bytes, 16-bit PCM `.wav` where a loop needs a sample-exact join (see `LICENSES.md`).
> Loops seamless — the step across the wrap no bigger than the median step inside the loop, and that is
> a *test*, not a hope. Peaks: **−12 dBFS** for beds, **−3 dBFS** for one-shots. Keep beds quiet — they
> sit *under* gameplay, and loudness is mixed at runtime.
>
> **Sources must be dry, even and eventless.** No baked reverb or stereo width, no gust inside a wind
> bed, no rev inside an engine loop, no ritardando inside a tick loop: the mix rides gain and pitch, and
> a clip that performs those moves itself fights it.

## Buses (independent player volumes)

| Bus | Director field | Notes |
|---|---|---|
| Ambience | `_ambienceVolume` | calm bed, moderate/rough sea layers, gulls, the oars on the stroke (one-shots), the aboard outboard bed (engine boats), wind tell, distant foghorn, the rain beds, the tavern's hearth |
| SFX | `_sfxVolume` | one-shot cues (sting, warmth); the talk ticks and the footsteps |
| Music | `_musicVolume` | the clip set's **songs**, one after another (`MusicCycle`, below); the public set ships none, so the bus is silent without the private sound pack |

Cues **duck** the ambience/music beds under them; the calm bed also **thins** as the wind tell rises.

### The music bus: a song cycle

The bus plays the clip set's **`Songs`** in order: each song plays through once, then
**`SongGapSeconds`** of silence (a tunable on the set, rule 6; 4 s on `AudioClipSet.asset`), then the
next, wrapping after the last. No shuffle. `MusicCycle` decides and the director plays, on unscaled time,
so a pause never stretches the gap; a song counts as ended only once it has been heard playing. The bus
still ducks under cues. `_catchSting` (filled, A major) and `_homeWarmth` (still held) play on the SFX bus.

The public set ships **no songs**, so a fresh clone, CI and every lane box hear the bus silent, exactly as
before it was wired. Songs arrive with the private sound pack, which imports them as **streaming Vorbis**
(rule 7): minutes of stereo never sit decoded in memory.

### The score: one tune at a time
`AudioDirector.TickRegionThemes` picks ONE lead each frame: the **title** loop on the title screen, else a
**place** tune (Ginny's cottage, the light station, the general store: areas in metres on each
`ScoreThemeDef` under `Resources/ScoreMusic/`), else the **sea** (aboard past the 40 m under-way rule, or
in an open-water region), else the **village** theme. Everything runs on the one 76-to-the-minute playhead
(`dspTime × 48000 mod loop`). A change of lead starts the incoming tune on its own next bar line; through a
doorway it enters at full and the outgoing one holds to that bar and releases over 0.15 s, so the village's
indoor 0.35 level never sounds under a place tune. The sea's three mixes cross over `BlendSeconds` with
gains that sum to 1, the band chosen with hysteresis from `EnvironmentSample.SeaState01` (thresholds on the
def). The tavern's band loop now plays only in the band's hours (21:30 to 23:00, on `TavernWaltz.asset`).
Stingers (`Resources/ScoreMusic/Stingers.asset`) play once on their own source on the music fader: sleep
(`SleepFlowChanged` → Asleep), new day (`SleepReachedMorning`), home (stepping ashore in St Peters after a
trip long and far enough, once per trip, in place of the warmth below), big catch (`FishCaught` near the top
of the species' weight range, in place of the catch sting) and the weather turning (the sea worsening a band,
with a cool-down), and done (`QuestStepCompleted`: a task in the notebook ticked, under the same gap). The
general store turns to its quiet mix (`store_quiet.wav`) on its next bar line while a conversation is up
(`DialogueOpened` / `DialogueClosed`; `MixRule` `AlternateWhileTalking` on `GeneralStore.asset`) and back
when it closes, with the def's bar-line crossfade.

### "Made it home" warmth is **earned** (P5)
The ashore exhale (`_homeWarmth` on coming ashore) fires **only when the sea had become a worry that
trip** — the rising-wind tell must have peaked past `AudioDirectorLogic.HomeWarmthTellThreshold` (a small
0..1 value) while aboard. A flat-calm hop to the next beach ends **quietly**; coming in from a building
blow lands the warmth ("the sea warned me → I made it"). The peak tell is tracked aboard from the 4 Hz
wind poll and reset each time you board, so the gate is **per-trip**. (Charter guardrail: "warmth is
earned, not constant"; bible §8.3 "the home exhale".) A **sale** (`CatchSold`) still warms
unconditionally — see the flag below.

### Road engines

The public Motoring block holds `Ambient/truck_idle.ogg` and `Ambient/truck_depart.ogg` (licence rows 81–82). Each running truck loops the first and triggers the second once as it leaves rest. Both use the ducked ambience bus at the outboard idle gain and fall away with distance. The decoded cuts measure -31.3 and -31.8 LUFS, together -28.7 LUFS against the outboard at -27.6 LUFS. The two play clips add 150,336 bytes. The MP3 source previews stay outside Unity import in Sources~.

The six additional clips in rows 83–85 use mono 44.1 kHz Vorbis (quality 5, 230,577 bytes in total). They retain the complete start and stop cues and the crossfaded loops. The stereo Ford shutdown is averaged to mono to preserve its level. Motoring.CutGain brings them down to the game mix. The truck shut-off overlaps idle for 340 ms. Cargo vans use the matching Kia start, idle and stop recordings. The sedan and SUV use the Peugeot pull-away and tyre loop on asphalt. Crossing onto pavement at speed brings in the loop without replaying the launch.

PavedRoads reads the region’s road kit network at load. Nine Mile Creek uses the named asphalt segments and the default paved carriageways, including corner flares and the asphalt forecourt. Road noise stays off without an authored map. Distances use the same listener as the other outdoor beds.

### The oars on the stroke, and the engine bed
A rowed boat has **no looping bed**. Its oars are heard **on the stroke**: the oar splash publishes the Core
`OarBladeWater` on the frame a ROWING blade goes in (catch) or comes out (release), the same frame the splash
and the drawn blade show it, and the director (`OarStrokePlayer` / `OarStrokeVoicing`) plays one catch sound
a stroke per boat (the second oar of the same stroke is merged, `MinGapSeconds`) and a light release drip,
for the player's boat and any rower within `EarshotMetres`. Nothing plays while nobody rows (drifting, under
motor, oars shipped). Each stroke gets a small pitch and level variation from a hash of the boat's stroke
count (no global randomness). The two sounds are **cut** from the `_hullRow` clip at boot (the catch from
0 s, the drips from 1.0 s, both tunable); while that slot is empty the clip is the procedural placeholder
`ProceduralAudio.HullRow`, so the voice is the old bed's. Tunables: the `OarStrokes` block on
`AudioClipSet.asset`. (The old bed looped every 2.6 s on a clock of its own, out of step with the oars.)

An engine boat plays the looping outboard bed (`_outboardEngine`), faded in on boarding
(`AudioDirectorLogic.BoatLayerCrossfadePerSec`). The engine is **speed-reactive**: its volume and pitch
ride the active boat's speed over ground, read through the Core `IActiveBoatService` seam (ADR 0007), so it
idles when moored and revs underway.

> **Flag (lead-architect / gameplay-systems):** the director picks oars-vs-engine from the active hull's
> stable **id** (`ActiveBoatChanged.BoatId`; the dory rows, every other hull runs an engine), because that
> signal carries the id but **not** a `PropulsionType` — and `PropulsionType` lives in the Boats module, which
> the Audio lane must not reference (asmdef is Core-only). The robust fix is a small **Core propulsion field on
> `ActiveBoatChanged`** (or on the `IActiveBoatService` snapshot), populated by the Boats/Player publisher.
> That's a Boats/Player + Core change, out of the audio lane — flagged here rather than reaching across lanes.

## Clips needed (placeholder → real)

| Director field | Committed clip | Loop? | Bus | Role / trigger | Now playing |
|---|---|---|---|---|---|
| `_calmBed`    | `Ambient/calm_sea_bed.ogg`  | yes | Ambience | always-on calm-sea wash | **real** — LICENSES.md row 1 |
| `_moderateSeaBed` | `Ambient/moderate_sea_bed.ogg` | yes | Ambience | fades in on continuous `EnvironmentSample.SeaState01` from 0.18 to 0.55, fades out by 0.82 | **real** — LICENSES.md row 21 |
| `_roughSeaBed` | `Ambient/rough_sea_bed.ogg` | yes | Ambience | fades in on continuous `SeaState01` from 0.52 to 0.92, taking over the moderate texture | **real** — LICENSES.md row 22 |
| `_gulls`      | `Ambient/gulls.ogg`         | yes | Ambience | sparse gull calls over the bed | **real** — LICENSES.md row 2 |
| `GullCalls` (clip set) | `Ambient/Gulls/gull_call_1.ogg` … `gull_call_6.ogg` | no | Ambience | **the gulls' calls, one by one**: played instead of the bed above, in groups 12–40 s apart (seeded), never the same call twice running, each panned to its bird; the bed above stays as the source they were cut from and the fallback for a set without calls | **real** — cut from row 2 |
| `_hullRow`    | — | cut | Ambience | oar stroke: the catch and release one-shots are **cut** from it and played on the stroke (`OarBladeWater`), any rower in earshot | `ProceduralAudio.HullRow` — **slot held**: no CC0 rowing recording found, owner shopping list in LICENSES.md |
| `_outboardEngine` | `Ambient/outboard_engine.wav` | yes | Ambience | looping outboard-engine bed — **aboard an engine boat (the punt and up)**; pitch + volume rise with speed over ground | **real** — LICENSES.md row 3 |
| `_windTell`   | `Ambient/wind_tell.wav`     | yes | Ambience | **the SACRED rising-wind tell** — loudness driven by wind strength, audible *before* trouble (P1) | **real** — LICENSES.md row 4 |
| `_foghorn`   | `SFX/foghorn.wav` | no | Ambience | one distant horn on each 90-second **game-clock** boundary while `EnvironmentSample.Visibility < 0.35` (0 = thick fog); no wall-time or RNG | **real** — LICENSES.md row 23 |
| `_catchSting` | `SFX/catch_sting.wav` | no  | SFX | warm plucked strum on `FishCaught` ("a catch entered a hold"): at sea that is the landing frame, with `_landingHit` and `_landedFlourish`; on foot the fish lands in the hand and the sting waits until it goes into the bucket; a clam on the pail path, and every trap/pot haul. Played at `CatchStingGain` (0.7) of the bus, at most once per `CatchStingMinGapSeconds` (0.25 s) so a haul gets one sting | **real** — LICENSES.md row 24 (original, the owner's pick of five) |
| `_homeWarmth` | — | no  | SFX | "made it home" warmth on `CatchSold` / coming ashore | `ProceduralAudio.HomeWarmth` — **slot held**, as above |
| `_landingHit` | `SFX/landing_hit.wav` | no  | SFX | **the landing frame** — `JuiceMomentCue(Landing)`, the frame the fish leaves the water (with the hit-stop and the splash; juice charter §4.1/§4.5) | **real** — LICENSES.md row 18. A low thump under `_landedFlourish`, which fires on the same frame: two registers, one hit |
| `_saleChime`  | `SFX/sale_chime.wav`  | no  | SFX | **the sale's reward beat** on `CatchSold` (with the coins flying in the notebook; §4.2) | **real** — LICENSES.md row 19. Coins changing hands: **foley**, not a musical sting, so it does not pre-empt the score's key the way `_catchSting` would |
| `_digStrike`  | `SFX/dig_strike.wav`  | no  | SFX | **the shovel's strike** — `JuiceMomentCue(DigImpact)`, the blade entering the ground (`timing.dig` `ImpactDelaySeconds` after the press), with the sand chunks (§4.3) | **real** — LICENSES.md row 20 |
| `_castEntry`  | — | no  | SFX | **the line touches down** — `JuiceMomentCue(CastEntry)`, with the rings (§4.3) | **slot held — already voiced**, not unsourced: `FishingAudio` plays `_splashDown` on the same frame from the same call, so a clip here would double it. Waits on flag (a), the shared bus, so it can sit *under*. See LICENSES.md |
| `_talkTick`   | `SFX/talk_tick.wav`   | no  | SFX | **talk as the bubble fills** — `DialogueTypewriterTick`, thinned to about every third letter, pitched per villager by a stable hash of the speaker id (the clip set's `TalkTicks`: 1.0–1.5, ±5 % per tick); overheard lines at 0.35 of the level, the player's thoughts silent (`InnerVoiceGain` 0); never from a bubble off the screen | **real** — LICENSES.md row 25 (Freesound preview copy; the full original replaces it under the same name). No placeholder: a null slot is silent |
| `_rainOnGround` | `Ambient/rain_on_ground.ogg` | yes | Ambience | **rain on the ground** — follows the rain DRAWN on screen (Core `VisibleRain`, reported by the falling rain each tick), eased over `Rain.FollowSeconds`; shares the level with rain on water by how much water is around the listener; muffled and lowered under a roof, moving under it over its own eased `Rain.RoofSeconds` (the other beds keep their quick indoor blend); gives way to the wind tell from its first stretch (`Rain.UnderTellFloor`, `Rain.UnderTellKnee`) | **real** — LICENSES.md row 35 (Freesound preview copy). No placeholder: a null slot is silent |
| `_rainOnWater` | `Ambient/rain_on_water.ogg` | yes | Ambience | **rain on open water** — as above; aboard it carries `Rain.AtSeaWaterShare` of the rain, ashore the share of a ring of points around the listener that lie under the water line | **real** — LICENSES.md row 34 (Freesound preview copy). Null = silent |
| `_tavernHearth` | `Ambient/tavern_hearth.ogg` | yes | Ambience | **the tavern's hearth** — inside the barroom only, while the venue's evening is on (`IMusicVenue.MusicWanted`, the lamps and the hearth light lit), louder at the stone (`Hearth.OffsetMetres` from the venue) and fading across the room, dipping under talk as the band does; the roar is cut and the crackle lifted, so the fire is heard between the band's phrases | **real** — LICENSES.md row 36 (Freesound preview copy). Null = silent |
| `_shoreSand` | `Ambient/shore_sand.ogg` | yes | Ambience | **small waves on a soft shore** (sand, silt, mud: any shore whose ground either side of the waterline is not one of `Outdoor.RockZones`) — a **place loop**: heard from the nearest stretch of its kind around the listener (a 4 Hz survey of rays over `Outdoor.RingMetres` through Core's terrain and tide, ground zones, standable decks and still water), full within its `FullMetres`, gone by its `EarshotMetres`; **at most two place loops at once** (`Outdoor.MaxPlaceLoops`), each easing in and out over `Outdoor.PlaceEaseSeconds` and a third taking a voice only once one has eased to silence; under a roof they come through the walls as the sea beds do (Outdoor.Sea.IndoorGain, the same low-pass at IndoorCutoffHz, stepped over RoofSeconds); they give way to the rising-wind tell (`Outdoor.UnderTellFloor`); aboard, none; follows the sea state the player sees (`LocalWeather.Shade`): a flat calm leaves `CalmLevel` of it, full by `FullAtSeaState`, giving way by `RoughGiveWay` as the existing rough-sea bed comes in, so the rough sea leads in a blow | **real** — LICENSES.md row 69 (Freesound preview copy). No placeholder: a null slot is silent |
| `_shoreRocks` | `Ambient/shore_rocks.ogg` | yes | Ambience | **water on rocks, close** (a shore whose ground is one of `Outdoor.RockZones`: ledge, talus, shingle, rockweed...) — a **place loop**: heard from the nearest stretch of its kind around the listener (a 4 Hz survey of rays over `Outdoor.RingMetres` through Core's terrain and tide, ground zones, standable decks and still water), full within its `FullMetres`, gone by its `EarshotMetres`; **at most two place loops at once** (`Outdoor.MaxPlaceLoops`), each easing in and out over `Outdoor.PlaceEaseSeconds` and a third taking a voice only once one has eased to silence; under a roof they come through the walls as the sea beds do (Outdoor.Sea.IndoorGain, the same low-pass at IndoorCutoffHz, stepped over RoofSeconds); they give way to the rising-wind tell (`Outdoor.UnderTellFloor`); aboard, none; follows the sea state the player sees (`LocalWeather.Shade`): a flat calm leaves `CalmLevel` of it, full by `FullAtSeaState`, giving way by `RoughGiveWay` as the existing rough-sea bed comes in, so the rough sea leads in a blow | **real** — LICENSES.md row 70 (Freesound preview copy). No placeholder: a null slot is silent |
| `_surfFar` | `Ambient/surf_far.ogg` | yes | Ambience | **the surf from back off the shore**: the nearest shore of either kind heard from 18–75 m, handing over to the wash below 6 m (`CloseOutMetres`/`CloseInMetres`) — a **place loop**: heard from the nearest stretch of its kind around the listener (a 4 Hz survey of rays over `Outdoor.RingMetres` through Core's terrain and tide, ground zones, standable decks and still water), full within its `FullMetres`, gone by its `EarshotMetres`; **at most two place loops at once** (`Outdoor.MaxPlaceLoops`), each easing in and out over `Outdoor.PlaceEaseSeconds` and a third taking a voice only once one has eased to silence; under a roof they come through the walls as the sea beds do (Outdoor.Sea.IndoorGain, the same low-pass at IndoorCutoffHz, stepped over RoofSeconds); they give way to the rising-wind tell (`Outdoor.UnderTellFloor`); aboard, none; follows the sea state the player sees (`LocalWeather.Shade`): a flat calm leaves `CalmLevel` of it, full by `FullAtSeaState`, giving way by `RoughGiveWay` as the existing rough-sea bed comes in, so the rough sea leads in a blow | **real** — LICENSES.md row 71 (Freesound preview copy). No placeholder: a null slot is silent |
| `_dockLapping` | `Ambient/dock_lapping.ogg` | yes | Ambience | **water lapping under a wharf**: the nearest point where a standable deck stands over the sea — a **place loop**: heard from the nearest stretch of its kind around the listener (a 4 Hz survey of rays over `Outdoor.RingMetres` through Core's terrain and tide, ground zones, standable decks and still water), full within its `FullMetres`, gone by its `EarshotMetres`; **at most two place loops at once** (`Outdoor.MaxPlaceLoops`), each easing in and out over `Outdoor.PlaceEaseSeconds` and a third taking a voice only once one has eased to silence; under a roof they come through the walls as the sea beds do (Outdoor.Sea.IndoorGain, the same low-pass at IndoorCutoffHz, stepped over RoofSeconds); they give way to the rising-wind tell (`Outdoor.UnderTellFloor`); aboard, none; follows the sea only partly (`SeaFollow` 0.6) | **real** — LICENSES.md row 72 (Freesound preview copy). No placeholder: a null slot is silent |
| `_creek` | `Ambient/creek.ogg` | yes | Ambience | **a brook running**: the nearest point where still water stands over the ground, at or above the tide, and its surface falls (`Outdoor.CreekMinSlope`; a pond lies flat and is silent) — a **place loop**: heard from the nearest stretch of its kind around the listener (a 4 Hz survey of rays over `Outdoor.RingMetres` through Core's terrain and tide, ground zones, standable decks and still water), full within its `FullMetres`, gone by its `EarshotMetres`; **at most two place loops at once** (`Outdoor.MaxPlaceLoops`), each easing in and out over `Outdoor.PlaceEaseSeconds` and a third taking a voice only once one has eased to silence; under a roof they come through the walls as the sea beds do (Outdoor.Sea.IndoorGain, the same low-pass at IndoorCutoffHz, stepped over RoofSeconds); they give way to the rising-wind tell (`Outdoor.UnderTellFloor`); aboard, none; not the sea's | **real** — LICENSES.md row 73 (Freesound preview copy). No placeholder: a null slot is silent |
| `_hens` | `Ambient/hens.ogg` | yes | Ambience | **hens in a run**: the nearest registered run (Core `HenYards`, which the World's `HenRun` joins) with hens out in it, by the share out; silent once they roost (20:30 to 06:00 by their schedule) — a **place loop**: heard from the nearest stretch of its kind around the listener (a 4 Hz survey of rays over `Outdoor.RingMetres` through Core's terrain and tide, ground zones, standable decks and still water), full within its `FullMetres`, gone by its `EarshotMetres`; **at most two place loops at once** (`Outdoor.MaxPlaceLoops`), each easing in and out over `Outdoor.PlaceEaseSeconds` and a third taking a voice only once one has eased to silence; under a roof they come through the walls as the sea beds do (Outdoor.Sea.IndoorGain, the same low-pass at IndoorCutoffHz, stepped over RoofSeconds); they give way to the rising-wind tell (`Outdoor.UnderTellFloor`); aboard, none; not the sea's | **real** — LICENSES.md row 75 (Freesound preview copy). No placeholder: a null slot is silent |
| `_meadowWind` | `Ambient/meadow_wind.ogg` | yes | Ambience | **the wind in long grass**: on the meadow zones (`Outdoor.Meadow.Zones`: grass, marram, sedge; a mown lawn is not one), by the share of the listener's own point and a ring of `Outdoor.Meadow.Points` points `RingMetres` out that lie on them (a 4 Hz sample through Core's ground zones), so a field's edge fades; silent in still air and full by a fresh breeze (`WindFromMs` to `WindFullMs`, the sim's wind); it gives way to the rising-wind tell (`UnderTellFloor`, `UnderTellKnee`; the warning is never masked); eases over `FollowSeconds`; aboard, none; under a roof it comes through the walls as the sea beds do; not a place loop, so it never takes one of the two place voices | **real** — LICENSES.md row 80 (Freesound preview copy). No placeholder: a null slot is silent |
| `Outdoor.Songbirds.Phrases` (takes, not a slot) | `Ambient/Songbirds/songbird_1.ogg` … `songbird_8.ogg` | yes | Ambience | **songbirds**: eight separate phrases, played **one at a time** on one voice, by day (from `Outdoor.Songbirds.FullAfterSunriseHours` after sunrise to `GoesBeforeSunsetHours` before sunset, `DaylightHours`), in fair weather (quiet as the drawn rain or the wind rises), on land away from open water (`SilentNearWaterMetres` / `FullFromWaterMetres`, silent aboard), giving way to the gulls near the view (`GullGiveWay`) and to the wind tell. The waits from one phrase's start to the next are a seeded pattern of `PatternLength` (64) waits played round and round: each between `GapMinSeconds` and `GapMaxSeconds` (6–30 s), leaning short (`GapSkew` 3), never under the longest phrase plus `MinSilenceSeconds` (1.5 s), and **never within `NeighbourApart` (25%) of the wait before**, so the song never settles into a beat; a phrase about every 13 s on a fair morning, with a long rest now and then, its take seeded and **never the same take twice running**, all from the world seed (no global randomness). Each take plays once, from the start; on the outdoor bus, through the walls like the sea beds under a roof | **real** — LICENSES.md row 74 (Freesound preview copy). No placeholder: no phrases, no song |
| `Footsteps` (block, not a slot) | `SFX/Footsteps/step_<ground>_<n>.wav` | no | SFX | **a step on the frame a drawn foot comes down** (Core `FootPlanted`, from the walk/run clip's own plant frames): the ground from a deck, the water's depth, the building the player is in, then the painted terrain zone through `Footsteps.Zones` (the beach zones sand, ripple and foreshore sound as `sand`; water at `Footsteps.WadeDepthMetres` or deeper is a wade, the `wading` set, below it the ankle splash); the player clearly but softly, villagers quieter, distance-faded, on screen only, spaced and capped; every take levelled on 200 Hz–5 kHz so each ground is as noticeable over the beds; the two feet differ in pitch and level, and each step starts up to `Footsteps.TimingJitterSeconds` after its plant | **real** — LICENSES.md rows 26–33, 77–78 (Freesound preview copies) |
| `OneShots` (block, not a slot) | `SFX/Indoor/<take>.ogg` | no | SFX | **one-shots on moments that already happen**, one player and per-cue data (gain, pitch and level spread, spacing, reach, the room it stops at): the tavern door coming to rest shut (`DoorLeafSwung`, near and far takes), a knock on a keeper's door (`InteractPerformed`), the store bell as the player walks into the store, the till and coins on a sale there (after the sale chime, which stays), mugs set down, a toast and the keeper's pour on the drawn clip's contact frame inside the tavern (`FigureClipContact`), a chair scraped as a villager sits down or stands up there (the `sitDown` and `standUp` clips, one room-wide gap), the clothes cupboard (`WardrobeRequested`), a cabin light switch, the stove lit and the board chopped (`FoodCookStarted`), and flat: the notebook opening, closing and turning a page (`NotebookShown`, `NotebookPageTurned`), Ned's letter unfolded (`DialogueOpened`), the pencil when a task line is written (`QuestStepCompleted`, after the Done stinger) and the camera shutter (`PhotoTaken`). World cues fade with distance and share a cap of 3 voices; the six mug cues share one room-wide gap (5–8 s, seeded) | **real** — LICENSES.md rows 37–68, 79 (Freesound preview copies) |

## Rod-fight sound layer (Rod Fishing v2 — `FishingAudio`)

A second self-installing player, **`FishingAudio`** (`Code/Audio/FishingAudio.cs`), voices the whole
rod-fishing arc **diegetically** (design `rod-fishing-v2-brainstorm.md` §2–3, §7 — the rod is the
instrument, no HUD). It consumes ONLY the Core `FishingStateChanged` snapshot (rule 4) and all its
decisions are the pure, EditMode-tested `FishingAudioLogic`. As above, every clip has a procedural
placeholder and takes its real recording from the shared `AudioClipSet.asset` — same swap flow, no code
changes.

**How the owner tunes it (no code):** select the `[FishingAudio]` object at runtime (or a slotted
prefab later) — every layer has a tooltip'd 0..1 level (`_fishingVolume` master, `_creakLevel`,
`_payoutLevel`, `_strainLevel`, `_reelLevel`, `_thrashLevel`, `_cueLevel`).

| Director field | Committed clip | Loop? | Role / trigger | Now playing |
|---|---|---|---|---|
| `_rodCreakLoop` | `SFX/rod_creak.ogg` | yes | wind-back draw (`WindBack`) — deepens as the rod loads (`RodBend01`) | **real** — LICENSES.md row 5 |
| `_castWhoosh` | `SFX/cast_whoosh.wav` | no | the flick released (enter `Cast`) — whip + line whistle | **real** — LICENSES.md row 10 |
| `_splashDown` | `SFX/splash_down.wav` | no | the line lands (exit `Cast`) — pairs with the art lane's `SplashBurst` | **real** — LICENSES.md row 11 |
| `_payoutTickLoop` | `SFX/payout_tick.ogg` | yes | the depth drop (`Sinking`) — its **pitch slows** as `Depth01` → 1 (the no-gauge depth read, §2.3) | **real** — LICENSES.md row 6 |
| `_bottomSettle` | `SFX/bottom_settle.wav` | no | the slack **bottom tell** opens pre-bite — "you felt bottom" | **real** — LICENSES.md row 14 |
| `_bobberPlop` | `SFX/bobber_plop.wav` | no | the **cast-path** bite tell (`Bite` with `Depth01 = 0`) | **real** — LICENSES.md row 12 |
| `_rodKnock` | `SFX/rod_knock.wav` | no | the **depth-path** bite tell (`Bite` with `Depth01 > 0`) — the deep rod-tip knock, in the rod, not the UI | **real** — LICENSES.md row 13 |
| `_strainGroanLoop` | `SFX/strain_groan.wav` | yes | the line-strain creaks — gain rides `Tension01^1.6` (the "ease off!" voice), pitch tightens with tension; services the **legacy `Fighting`** phase too | **real, re-sourced** — LICENSES.md row 7. Four distinct wood-under-load squeaks per loop replace the even drone. |
| `_reelClickLoop` | `SFX/reel_clicks.ogg` | yes | reel clicks **only while gaining** (`Landing01` rising) | **real** — LICENSES.md row 8 |
| `_slackRelease` | `SFX/slack_release.wav` | no | the mid-fight slack window opens — the diegetic "PULL now" (§3) | **real** — LICENSES.md row 15 |
| `_surfaceThrashLoop` | `SFX/surface_thrash.ogg` | yes | she's up (`FightSurface`) — swells with `RodBend01` + her dart speed, **pans on her offset** | **real** — LICENSES.md row 9 |
| `_snapSting` | `SFX/snap_sting.wav` | no | threw the hook (`Snapped`) — a **cozy** sting, never a punishment sound (§7) | **real** — LICENSES.md row 16 |
| `_landedFlourish` | `SFX/landed_flourish.wav` | no | landed (`Landed`) — warm flourish + the wet slap on the boards; layers under the `AudioDirector`'s musical `_catchSting` (diegetic vs reward) | **real** — LICENSES.md row 17 |

> **Flags:** (a) `FishingAudio` keeps its own master level rather than reaching into the
> `AudioDirector`'s private bus fields — folding both players onto shared buses (an AudioMixer) is a
> small in-lane follow-up. (b) Fishing cues do not yet duck the ambient beds; wire that when the
> shared bus lands.

## The private sound pack

Some sounds the owner picked are licensed to the owner alone and may not sit in this public repository.
They live outside it, in the owner's sound pack folder, and reach the game through a second clip set:

- **Hidden Harbours ▸ Audio ▸ Install Private Sound Pack** copies the pack into the gitignored
  `Assets/_Project/Audio/Private/` and points `Private/Resources/AudioClipSetPrivate.asset` at the copies.
- At boot both players read `AudioClipSets.Effective()`: a slot the private set fills overrides the public
  clip; a null private slot keeps the public one (or its placeholder). Private songs, when there are any,
  replace the public ones; the gap stays the public set's. The merged set is built in memory with
  `HideFlags.DontSave`, so the public asset is never written.
- Without the folder nothing changes: the public set loads as it is and the music bus stays silent.
- **Remove Private Sound Pack** deletes the folder.

The public set and `LICENSES.md` never name a private clip. `AudioClipSetsTests` fails if the public set
points into the private folder or if the folder's ignore lines go missing. How-to:
[`docs/audio/private-sound-pack.md`](../../../docs/audio/private-sound-pack.md).

## Missing Core signals (flagged for a follow-up — NOT added this round)
The Audio lane subscribes to **existing** Core signals only (`FishCaught`, `CatchSold`,
`ControlModeChanged`, `ActiveBoatChanged`) and polls the deterministic `IEnvironmentService` /
`IActiveBoatService`. Two cues would read truer with signals Core does not yet carry — flagged here for
the owning lanes rather than reached across:

- **A "reached safe harbour" signal** (world-content / Core). The home-exhale wants to fire on **arriving
  at the wharf/safe harbour**, but Core has **no harbour/wharf/safe-zone concept** and no such event. As a
  faithful v1 we proxy it: coming ashore (`ControlModeChanged` on-boat→OnFoot; Build 5 split "on the
  boat" into OnDeck + Aboard-at-the-helm, and a helm⇄deck hop is neither boarding nor coming ashore —
  see `AudioDirectorLogic.IsOnBoat`) **after the sea had become a
  worry** (peak wind tell past threshold). The robust fix is a small Core signal like
  `EnteredSafeHarbour` (or a "safe zone" flag on the disembark) published by world-content when the player
  docks at a harbour — then the warmth keys off *actually being home*, not a wind proxy.
- **A `PropulsionType` on `ActiveBoatChanged`** (Boats/Player + Core). The aboard boat bed picks oars-vs-
  engine from the hull **id** because the signal carries no propulsion type and the Audio asmdef is
  Core-only (see the boat-bed flag above). A Core propulsion field would remove the id heuristic.
- **A precipitation/rain amount** (gameplay-systems / Core). `EnvironmentSample` has wind, sea state,
  and visibility but no precipitation signal; a rain bed cannot honestly follow it yet. The Audio lane
  does not derive rain from fog or wind. Add the signal in the owning lane before sourcing rain audio.
- **RESOLVED (juice PR 3) — a distinct `CatchSold` reward cue.** `_saleChime` is the sale's slot and now
  carries a real recording (`SFX/sale_chime.wav`, LICENSES.md row 19). It is **foley** — coins changing
  hands — which is why it could ship while `_catchSting` and `_homeWarmth` stay held: a coin sound has no
  key to clash with the score's, and a sting does. The home-warmth stays the rarer, earned arrival cue.
  `_landingHit` and `_digStrike` are filled too (rows 18 and 20). `_castEntry` stays null on purpose:
  `_splashDown` already voices that exact frame, so the fix there is a level, not a file.

- **RESOLVED — a "conversation open" signal.** Core's `DialogueOpened` / `DialogueClosed`, published by the
  dialogue presenter (World) on the edges; the general store's quiet mix follows them.
- **RESOLVED — a "task done" signal.** Core's `QuestStepCompleted`, published by the notebook (World) when a
  quest step in the book goes from not done to done (never on a load or a new game); the "done" stinger
  plays on it. The player's own ticked lines in her notebook do not raise it.
- **A building or home identity** (Core). Places are matched by area and `PlayerStorey.Indoors`; a bought
  home or the camper gets no home tune until Core can say "the player's home".

## The sea beds follow how near the sea is

The calm, moderate and rough sea beds (`_calmBed`, `_moderateSeaBed`, `_roughSeaBed`) are scaled by one nearness value, 0..1, from the open water's distance: the outdoor survey reads the tidal terrain under the tide at 4 Hz (so it follows the tide; a pond or a brook is not the sea), and the value eases over `Outdoor.Sea.FollowSeconds`. Full within `FullMetres` (the waterline, a wharf over the water) and always aboard; half at `FullMetres + HalfMetresCalm` in a calm, further in a rough sea (`HalfMetresRough`); near silent by 40-50 m. With no terrain or tide to ask (a scene without shore data) the beds keep their old level. Under a roof they take their own step (`RoofSeconds`, about 0.8 s) to `IndoorGain` through a `IndoorCutoffHz` low-pass, which combines with distance: a house on the shore keeps a soft murmur, one inland practically nothing. At the water's edge the shore loops carry the beach and the calm bed gives way by `BedGiveWayAtFullShore` so the two together sit where the bed alone did. The gulls are already placed (each call at its bird), the wind tell, the foghorn, the engine and the oars are unchanged.

## Wishlist (future, not wired this round)
- **Thunder** (two approved recordings, far and close, held out of the build): the weather has no thunderstorm and no lightning yet, so there is no moment to put them on. They go in when the weather has one, and never over the rising-wind tell.
- A light **music** stem for the harbour / title that the public set could ship (the Music bus plays the
  set's `Songs`; today only the private sound pack fills them).
- More per-sea-state regional variants after the moderate/rough layers are tuned by the owner's ears.
- A distinct **grounding** alarm on `BoatGrounded` (P5) — a follow-up once the warning palette exists.
