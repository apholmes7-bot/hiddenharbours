# Audio licence ledger

**Every file listed here is redistributed.** This repository is public, so each byte of audio we commit
is handed to everyone who clones it. That is only lawful if the source licence permits redistributing
the raw file, and only honest if we can say where it came from. This ledger is that record: **one row
per committed clip**. A clip without a row does not merge, and an EditMode test enforces it.

**Licence policy.** CC0 first; CC-BY second with the attribution recorded here. **No NC** (this is a
commercial game) and **no SA** (a share-alike sample would reach into the whole project). No
"royalty-free" library whose terms forbid redistributing the raw files — which rules out the Sonniss GDC
bundles, BBC RemArc, and the Pixabay-style content licence, however good those recordings are.
Rows 1–20 and 22–23 are **CC0 1.0**; row 21 is **CC BY 3.0**, credited and linked below. We record
the CC0 authors too, even though attribution is not legally required.

Sources are on [OpenGameArt.org](https://opengameart.org) and [Wikimedia Commons](https://commons.wikimedia.org).
Rows 7 and 21–23 were rechecked on their own item pages. The wood bundle was opened as a ZIP archive;
no executable from a source pack was run.

## What "changed" means

Nothing here is a raw download. Every clip was processed to meet the source contract in
`docs/audio/foley-production-guide.md` §2 — dry, mono, even, with headroom. Two recipes, referenced by
key in the table:

- **L (loop)** — fold to mono · zero-phase FFT high-pass at 70 Hz (removes rumble and DC without
  smearing the transients a minimum-phase filter would) · band-limited FFT resample to 44,100 Hz · cut
  the stated window · **equal-power 60 ms crossfade loop**, the loop point searched over the last 30 ms
  for the smoothest sample pair · peak normalise to **−12 dBFS**.
- **S (one-shot)** — fold to mono · 70 Hz high-pass · resample to 44,100 Hz · trim silence below
  −46 dBFS with an 8 ms pad · peak normalise to **−3 dBFS**.
- **Edge fade** — used only where the window is cut out of *continuous* room tone rather than out of
  silence: a raised-cosine fade at each cut edge, lengths stated in the row, so the cut itself is not a
  click. One clip needs it (row 19). It is a fade at the edges, not an envelope — nothing inside the
  window is touched.

**No compression, no limiting, no reverb, no stereo widening and no pitch shift** was applied to any
file. The dynamics you hear are the dynamics that were recorded. The mix rides gain and pitch at
runtime, and baking either into a clip would take that control away from it.

## The ledger

| # | File | Slot | Source item | Original file | Author | Licence | Fetched | Changed |
|---|---|---|---|---|---|---|---|---|
| 1 | `Ambient/calm_sea_bed.ogg` | `_calmBed` | [Sea and river wave sounds](https://opengameart.org/content/sea-and-river-wave-sounds) | `Vistula.mp3` | RandomMind | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **L**, window t=3900.0 s, 20.06 s — chosen for being the most eventless stretch in a 78-minute recording |
| 2 | `Ambient/gulls.ogg` | `_gulls` | [Solo Seagull Sound Effects](https://opengameart.org/content/solo-seagull-sound-effects) | `gull_amb_1.wav` … `gull_amb_7.wav` | Rango Mango | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **S** per call, then **arranged**: the seven calls placed at fixed times over 24 s of true digital silence, so the layer adds birds without adding a second sea under the bed |
| 3 | `Ambient/outboard_engine.wav` | `_outboardEngine` | [Steam boiler sound loop](https://opengameart.org/content/steam-boiler-sound-loop) | `generator_loop.wav` | bart | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **L**, window t=1.50 s, 8.06 s — one steady rev with no acceleration in it, because the director pitches it by speed over ground |
| 4 | `Ambient/wind_tell.wav` | `_windTell` | [wind whoosh loop](https://opengameart.org/content/wind-whoosh-loop) | `wind woosh loop.ogg` | SketchMan3 | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **L**, window 0–5.90 s — chosen for being **gustless**, so the loudness ramp is the only thing the player hears change |
| 5 | `SFX/rod_creak.ogg` | `_rodCreakLoop` | [Tree Creaking](https://opengameart.org/content/tree-creaking) | `tree_creak.flac` | AntumDeluge (Jordan Irwin) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **L**, window t=0.50 s, 3.06 s |
| 6 | `SFX/payout_tick.ogg` | `_payoutTickLoop` | [Fisheefects](https://opengameart.org/content/fisheefects) | `fish_reel.wav` | You're Perfect Studio | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) — the item is multi-licensed CC-BY 4.0 / OGA-BY 3.0 / CC0; **taken under CC0** | 2026-09-09 | **L**, window t=1.00 s, 2.06 s — a steady tick rate with no ritardando, because the runtime slows the pitch as the rig sinks |
| 7 | `SFX/strain_groan.wav` | `_strainGroanLoop` | [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) | `wood_squeak_01.ogg`, `wood_squeak_02.ogg` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-13 | Mono fold, zero-phase 70 Hz high-pass, 48→44.1 kHz band-limited resample; arrange the two dry wood-under-load squeaks at 0.22, 0.86, 1.55, 2.34 s in a 3.00 s loop, with gains 1.0, 0.8, 0.9, 0.75; peak −12 dBFS; 16-bit PCM WAV. True-silence margins give a zero-step wrap. Replaces the low drone. |
| 8 | `SFX/reel_clicks.ogg` | `_reelClickLoop` | [Fisheefects](https://opengameart.org/content/fisheefects) | `fish_reel.wav` | You're Perfect Studio | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) — multi-licensed as row 6, **taken under CC0** | 2026-09-09 | **L**, window t=5.50 s, 2.06 s |
| 9 | `SFX/surface_thrash.ogg` | `_surfaceThrashLoop` | [40 CC0 water / splash / slime SFX](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) | `watersplash/loop_water_02.ogg` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **L**, window 0–6.96 s |
| 10 | `SFX/cast_whoosh.wav` | `_castWhoosh` | [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) | `swishes/swish-5.wav` | artisticdude | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **S** |
| 11 | `SFX/splash_down.wav` | `_splashDown` | [40 CC0 water / splash / slime SFX](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) | `watersplash/splash_04.ogg` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **S** |
| 12 | `SFX/bobber_plop.wav` | `_bobberPlop` | [40 CC0 water / splash / slime SFX](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) | `watersplash/bubble_02.ogg` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **S** |
| 13 | `SFX/rod_knock.wav` | `_rodKnock` | [Thwack Sounds](https://opengameart.org/content/thwack-sounds) | `PCM/thwack-03.wav` | AntumDeluge (Jordan Irwin) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) — also stated in the pack's own `LICENSE.txt` | 2026-09-09 | **S** |
| 14 | `SFX/bottom_settle.wav` | `_bottomSettle` | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) | `sfx100/sfx100v2_footstep_wet_02.ogg` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **S** |
| 15 | `SFX/slack_release.wav` | `_slackRelease` | [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) | `swishes/swish-11.wav` | artisticdude | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **S** |
| 16 | `SFX/snap_sting.wav` | `_snapSting` | [Thwack Sounds](https://opengameart.org/content/thwack-sounds) | `PCM/thwack-05.wav` | AntumDeluge (Jordan Irwin) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) — pack `LICENSE.txt` | 2026-09-09 | **S** |
| 17 | `SFX/landed_flourish.wav` | `_landedFlourish` | [40 CC0 water / splash / slime SFX](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) | `watersplash/slime_09.ogg` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **S** |
| 18 | `SFX/landing_hit.wav` | `_landingHit` | [Thwack Sounds](https://opengameart.org/content/thwack-sounds) | `PCM/thwack-02.wav` | AntumDeluge (Jordan Irwin) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) — pack `LICENSE.txt` | 2026-09-09 | **S**. Picked for its register: 63 % of its energy sits at 250–500 Hz where row 17's wet slap sits at 1–2 kHz, so the two read as one hit in layers rather than as the same hit twice |
| 19 | `SFX/sale_chime.wav` | `_saleChime` | [coin sounds](https://opengameart.org/content/coin-sounds) | `coinsounds011015.wav` | syncopika | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | **S** on the window t=12.155 s, 0.380 s, **plus edge fades** (5 ms in, 15 ms out): that window is cut out of continuous room tone, and without the fades the cut clicks. The window was chosen by measurement — only 3.2 % of its energy is below 125 Hz, against 89.7 % and 22.3 % for the two other coin hits in the take |
| 20 | `SFX/dig_strike.wav` | `_digStrike` | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) | `sfx100/sfx100v2_stones_01.ogg` **and** `sfx100/sfx100v2_footstep_wet_03.ogg` | rubberduck | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-09 | Each layer **S**, then **arranged** the way the gull bed is: the wet give placed 15 ms behind the grit bite and normalised 6 dB under it, so the bite stays the transient and the wet is what the flat gives back. No shovel-in-sand recording exists on OGA under an acceptable licence; this is the nearest honest build of one |
| 21 | `Ambient/moderate_sea_bed.ogg` | `_moderateSeaBed` | [Oceanwavescrushing](https://commons.wikimedia.org/wiki/File:Oceanwavescrushing.ogg) | `Oceanwavescrushing.ogg` | Luftrum | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) — credit Luftrum; adapted by Codex: mono, high-pass, trimmed, seamless loop, level, Vorbis encode | 2026-09-13 | **L**, window t=50.00–68.11 s (18.05 s plus 60 ms overlap), mono fold, zero-phase 70 Hz high-pass, 60 ms wrap crossfade, peak −12 dBFS, Vorbis q6. Original medium surf recording, no added reverb/width. |
| 22 | `Ambient/rough_sea_bed.ogg` | `_roughSeaBed` | [underwater or space engine rumble](https://opengameart.org/content/underwater-or-space-engine-rumble) | `underwater_or_space_engine.ogg` | gmason | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-13 | **L**, window t=10.00–28.11 s (18.05 s plus 60 ms overlap), mono fold, zero-phase 70 Hz high-pass, 96→44.1 kHz band-limited resample, 60 ms wrap crossfade, peak −12 dBFS, Vorbis q6. The item says it is a wild, windy ocean recording already low-passed at 100/200 Hz; this is the heavy water body beneath the wind tell. |
| 23 | `SFX/foghorn.wav` | `_foghorn` | [Original foghorn at East Brother Island Lighthouse](https://commons.wikimedia.org/wiki/File:Original_foghorn_at_East_Brother_Island_Lighthouse.ogg) | `Original_foghorn_at_East_Brother_Island_Lighthouse.ogg` | Elwood P. Dowd | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-09-13 | **S**, window t=0.35–3.15 s, mono, zero-phase 70 Hz high-pass, 32→44.1 kHz band-limited resample, 30 ms raised-sine fade in and 220 ms fade out, peak −3 dBFS, 16-bit PCM WAV. A real lighthouse's horn, no synthetic reverb or stereo width. |
| 24 | `SFX/catch_sting.wav` | `_catchSting` | **Original, made in-house.** Generated from scratch by a numpy script (candidate 3, "warm pluck", of five the owner auditioned): an A major strum (A3, E4, A4, C#5, 22 ms apart) on Karplus-Strong strings, E5 on top at 0.36 s, 8 % noise-convolution room with a fixed seed. No sample, recording, preset or download is in it. | `achievement-3-warm_pluck.wav` (48 kHz, 24-bit, peak −1 dBFS) | the project | Original work of the project; no third-party licence applies | 2026-12-02 | −2 dB to the **S** peak of −3 dBFS · soxr resample 48→44.1 kHz · TPDF dither to 16-bit. No trim (its tail decays to the end of the file), no filter. Played at `CatchStingGain` 0.7 of the SFX bus: a sustained strum over short foley |
| 25 | `SFX/talk_tick.wav` | `_talkTick` (clip set `TalkTick`) | [QuietThud](https://freesound.org/people/NoisyRedFox/sounds/759826/) (Freesound 759826) | **Freesound's preview copy** `759826.mp3` (0.091 s, SHA-256 `dbd36087…d820152a`), **not the full original upload**: the full file should replace it under the **same file name** `SFX/talk_tick.wav`, re-cut by the same recipe | NoisyRedFox | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 2026-12-16 | Decoded mono 44,100 Hz; trimmed to the onset (first sample above 8 % of peak, 60-sample pad: t=0.0069 s), the next 0.12 s kept (the preview ends at 0.0837 s), linear fade 1 ms in and 30 ms out, peak normalised to **−3 dBFS** (RMS −13.1 dBFS), 16-bit PCM, 7,424 bytes. No high-pass: the cut is the one auditioned and chosen ("Soft ticks"). The game pitches it 1.0–1.5 per villager at runtime |

**Committed audio: 3,008,867 bytes = 2.869 MiB across 25 files** (content gate ceiling 6 MiB).
Row 24 adds 127,934 bytes; row 25 adds 7,424 bytes. All audio is Git LFS-tracked.

### Reproducible processing for rows 7 and 21–23

The source files were downloaded from the **item URLs in the rows**, using their original-file links.
A temporary Python 3 script (NumPy, SciPy, SoundFile) decoded each input as float64, averaged stereo
channels to mono, applied `scipy.signal.sosfiltfilt(butter(4, 70, btype="highpass",
fs=source_rate, output="sos"), samples)`, and, where needed, `scipy.signal.resample_poly(samples,
44100, source_rate)`. Those are the zero-phase high-pass and band-limited resampling in each row.

For rows 21–22 it took the stated 18.11-second source windows and used the first 18.05 seconds with
a 60 ms overhang crossfaded onto the head: `head = head*k + overhang*(1-k)`, where
`k = arange(2646)/2646`. After peak-normalising to `10**(-12/20)` and writing 44.1 kHz mono PCM16
`temp_pcm.wav`, it ran these commands, once per bed:

```sh
ffmpeg -hide_banner -loglevel error -y -i temp_pcm.wav -c:a libvorbis -q:a 6 Ambient/moderate_sea_bed.ogg
ffmpeg -hide_banner -loglevel error -y -i temp_pcm.wav -c:a libvorbis -q:a 6 Ambient/rough_sea_bed.ogg
```

The decoded OGG joins measured 0.0001304 vs a 0.0017237 median interior step (moderate), and
0.0000695 vs 0.0007759 (rough). Row 7 used the first 0.47/0.38 seconds of the two ZIP entries
after the same preparation, placed them at the times/gains in its row over 3.00 seconds of true
silence, normalised to `10**(-12/20)`, and wrote `SFX/strain_groan.wav` as 44.1 kHz mono PCM16.
Its wrap step is zero. Row 23 used its stated window, multiplied the first 30 ms by a raised-sine
fade and the last 220 ms by a raised-cosine fade, normalised to `10**(-3/20)`, and wrote
`SFX/foghorn.wav` as 44.1 kHz mono PCM16. WAVs were written with SoundFile. No compressor,
limiter, pitch shift, reverb, or widening was applied.

## Why some clips are `.ogg` and some are `.wav`

A loop is seamless only if the sample step across the wrap is no bigger than the steps inside it, which
is checked numerically by `AudioClipSetContentTests.LoopSlots_WrapWithoutAStep`. Vorbis coding noise is
uncorrelated between a clip's first and last sample, so on a **quiet, smooth** loop — one whose median
step between neighbouring samples is below the codec's own noise floor — no choice of loop point can
meet that bar in a lossy format. `outboard_engine` and `wind_tell` are in that position and ship as
exact 16-bit PCM. The new strain loop is also PCM because its quiet gaps should remain true silence
between creaks. The other loops ship as Vorbis (~q6); the new sea layers clear the seam bar with
more than 10× margin.

For the same reason the importers are set to **PCM** (`compressionFormat: 0`) with `normalize: 0`: the
clip Unity hands the game is byte-for-byte the file in this folder, so the seam we measured is the seam
that plays, and the −12 / −3 dBFS peaks survive import. Repo cost is 2.862 MiB; decoded at 16-bit,
the 24 clips total about 9.98 MiB of audio data. Moving the beds to Vorbis or streaming later is an
**importer setting**, not a re-export.

## Venue music (not a clip-set slot)

A venue's own loop lives on a `VenueMusicDef` under `Resources/VenueMusic/`, not in the clip set, so the
clip-set byte ceiling above does not count it. It is listed here because it is redistributed all the same.

| # | File | Def | Source | Original file | Author | Licence | Received | Changed |
|---|---|---|---|---|---|---|---|---|
| M1 | `Music/TavernWaltz/tavern_waltz_loop.wav` | `music.tavern_waltz` (`Resources/VenueMusic/TavernWaltz.asset`) | **Original, made for the project**: the tavern waltz, music pack 01, final delivery. D major, 66 bpm, 3/4, a 16-bar game loop (48 beats) with its instrument releases and room already wrapped into the head. Rendered from Ableton Live stock library instruments and samples only (all 63 samples are stock library sounds; no third-party packs), stated 2026-12-13. **Stand-in**: a band arrangement with the same notes and the same length replaces it later (swap the clip on the Def). | `Game-loop.wav` (stereo, 48 kHz, 24-bit PCM, 2,094,545 frames = 43.636354 s, peak about −2.9 dBFS) | the project | Original composition made for this project. Rendered mixes of stock library content may be distributed as part of a musical work. | 2026-12-12 | **None.** Byte-for-byte the delivered file (12,567,314 bytes, 11.99 MiB). Imported Streaming, Vorbis quality 0.7, sample rate preserved; the whole clip loops with no crossfade. |
| M2 | `Music/TavernWaltz/tavern_waltz_band_loop.wav` | `music.tavern_waltz` (`Resources/VenueMusic/TavernWaltz.asset`), **the clip the game plays** | **Original, made for the project**: the tavern waltz, band version for the in-game tavern, music pack 01. Same tune, notes and length as M1, voiced for the five players seen on the tavern stage (Rose's fiddle, Eileen's tin whistle, Basil's accordion, Junior's guitar, Aunt Ginny's bodhran; the whistle part was off the stage from 2026-12-14 and is back from 2026-12-15) over M1's unmodified upright-bass stem, in a shared wooden room. D major, 66 bpm, 3/4, a 16-bar loop (48 beats); frame 0 is the first downbeat (source bar 21, A2), loop bar 9 (source bar 13, B) starts at frame 1,047,273. Instrument models synthesized locally for this piece; the bass stem is M1's. M1 stays in the project as the score for the recorded video. | `Band-loop.wav` (stereo, 48 kHz, 24-bit PCM, 2,094,545 frames = 43.636354 s, −17.17 LUFS, −2.81 dBTP) | the project | Original composition made for this project. | 2026-12-13 | **None.** Byte-for-byte the delivered file (12,567,314 bytes, SHA-256 `8748a188…763a8049`). Imported exactly as M1: Streaming, Vorbis quality 0.7, sample rate preserved, not forced to mono; the whole clip loops with no crossfade. |

**Size.** Each loop is 11.99 MiB of 24-bit stereo PCM, about twice the clip set's per-PR 6 MiB ceiling on
its own. Each is committed as delivered so its frame count is exact; Unity ships it Vorbis-compressed and
streamed, so the build carries far less than the repository does.

## Region themes (not a clip-set slot)

A region's outdoor theme lives on a `RegionThemeDef` under `Resources/RegionMusic/`: four mixes of one piece
on one timeline, played in the mix that fits the hour. Like the venue music, the clip-set byte ceiling does not
count them.

| # | File | Def | Source | Original file | Author | Licence | Received | Changed |
|---|---|---|---|---|---|---|---|---|
| R1 | `Music/RegionThemes/StPetersVillage/st_peters_village_dawn.wav` | `music.st_peters_village` (`Resources/RegionMusic/StPetersVillage.asset`), dawn | **Original, made for the project**: the St Peters village theme, music pack 02, village master. D major, 76 bpm, 4/4, a 40-bar loop; frame 0 is the first downbeat. Dawn mix: bed + melody. Rendered from Ableton Live 12 Core Library instruments and samples only; no third-party samples or loops (stated in the delivery's readme). | `Mixes/dawn.wav` (stereo, 48 kHz, 24-bit PCM, 6,063,158 frames = 126.315792 s, −21.38 LUFS, −9.83 dBTP) | the project | Original composition made for this project. | 2026-12-13 | **None.** Byte-for-byte the delivered file (36,378,992 bytes, SHA-256 `22dfe366…88e45fc6` as listed in the delivery's SHA256SUMS). Imported Streaming, Vorbis quality 0.7, sample rate preserved, not forced to mono, not normalised; the whole clip loops with no crossfade. |
| R2 | `Music/RegionThemes/StPetersVillage/st_peters_village_day.wav` | as R1, day | As R1. Day mix: bed + harmony + melody + pulse + light (the only mix with the upright bass and hand drum). | `Mixes/day.wav` (as R1, −19.83 LUFS, −5.98 dBTP) | the project | As R1. | 2026-12-13 | **None.** Byte-for-byte (SHA-256 `39722424…95230143`). Imported as R1. |
| R3 | `Music/RegionThemes/StPetersVillage/st_peters_village_dusk.wav` | as R1, dusk | As R1. Dusk mix: bed + harmony + melody. | `Mixes/dusk.wav` (as R1, −20.01 LUFS, −6.43 dBTP) | the project | As R1. | 2026-12-13 | **None.** Byte-for-byte (SHA-256 `0317686c…bf17d9a14`). Imported as R1. |
| R4 | `Music/RegionThemes/StPetersVillage/st_peters_village_night.wav` | as R1, night | As R1. Night mix: bed + the sparse night guitar. | `Mixes/night.wav` (as R1, −23.83 LUFS, −11.47 dBTP) | the project | As R1. | 2026-12-13 | **None.** Byte-for-byte (SHA-256 `704ddbc3…793e2f56`). Imported as R1. |

`st_peters_village.cue-points.json` beside the mixes is the delivery's `Cue-points.json`, unchanged: the bar-line
frames on the def come from it (`Hidden Harbours/Audio/Rebuild St Peters village theme def`).

**Size.** Each mix is 34.69 MiB of 24-bit stereo PCM (138.8 MiB for the four), committed as delivered so the
frame count is exact. The game streams one mix at a time (two for a moment at a bar-line change).

## The rest of the score (not a clip-set slot)

Music pack 02, briefs B to G: the sea theme, the title theme, six stingers and three place tunes. Each piece's
mixes live on a `ScoreThemeDef` (the stingers on the `StingerSetDef`) under `Resources/ScoreMusic/`. Like the
region themes, the clip-set byte ceiling does not count them. All rows: **original, made for the project**,
rendered from Ableton Live 12 Core Library instruments and samples and the approved St Peters village master
only; no third-party samples or loops (stated in each piece's delivery readme). Author: the project. Licence:
original composition made for this project. Received 2026-12-14. Every file is **byte-for-byte the delivered
mix** (`<piece>/Delivery/Final/Mixes/<name>.wav`; the SHA-256 below was checked against the delivered file after the copy),
stereo, 48 kHz, 24-bit PCM, renamed only to carry the piece in the name. Loops start at frame 0 and repeat
whole with no crossfade. Imported Vorbis quality 0.7, sample rate preserved, not forced to mono, not
normalised: Streaming for the loops, compressed in memory and preloaded for the stingers.

| # | File | Def | Piece and mix | Frames | SHA-256 |
|---|---|---|---|---|---|
| S1 | `Music/Score/Sea/sea_calm.wav` | `music.sea` (`Resources/ScoreMusic/Sea.asset`), calm | B Soundings, 6/8 at dotted quarter 76, 32 bars. Calm: bed + flute call. | 2,425,263 | `360dd24e…42fb328f` |
| S2 | `Music/Score/Sea/sea_breeze.wav` | as S1, breeze | As S1. Breeze: calm + motion + second melody. | 2,425,263 | `76bd7027…7cd72da2` |
| S3 | `Music/Score/Sea/sea_rough.wav` | as S1, rough | As S1. Rough: bed + motion + low + edge, no tune lines. | 2,425,263 | `a0e7e960…018ecbef` |
| S4 | `Music/Score/Title/title_loop.wav` | `music.title` (`Resources/ScoreMusic/Title.asset`) | C First Light, 4/4 at 76, the 24-bar loop. | 3,637,895 | `607b7195…d1bc0d2a` |
| S5 | `Music/Score/Title/title_full.wav` | none (for video; not played) | C First Light, the full piece with its ending. | 3,873,095 | `0b8b0967…5ba366b7` |
| S6 | `Music/Score/Stingers/sting_new_day.wav` | `music.stingers` (`Resources/ScoreMusic/Stingers.asset`), new day | D Small Hours, D major. | 224,640 | `efa4bff7…83343bd8` |
| S7 | `Music/Score/Stingers/sting_sleep.wav` | as S6, sleep | As S6, D major. | 236,160 | `316ce788…9e388980` |
| S8 | `Music/Score/Stingers/sting_home.wav` | as S6, home | As S6, D major. | 144,000 | `d7ced6c2…ed6fd5cd` |
| S9 | `Music/Score/Stingers/sting_big_catch.wav` | as S6, big catch | As S6, D major. | 144,000 | `313fa04b…9b187fbe` |
| S10 | `Music/Score/Stingers/sting_weather_turns.wav` | as S6, weather turns | As S6, B minor. | 184,320 | `27704d73…87ce2e1e` |
| S11 | `Music/Score/Stingers/sting_done.wav` | as S6, done (`QuestStepCompleted`: a task in the notebook done) | As S6, D major. | 88,320 | `c9b2790f…5fa39913` |
| S12 | `Music/Score/Home/home_evening.wav` | `music.home` (`Resources/ScoreMusic/Home.asset`), evening | E The Other Cup, 4/4 at 76, 16 bars. Evening: bed + piano + guitar. | 2,425,263 | `cc2639f1…4285715e` |
| S13 | `Music/Score/Home/home_night.wav` | as S12, night | As S12. Night: bed + piano. | 2,425,263 | `07e4e6cb…8b3f4412` |
| S14 | `Music/Score/LightStation/light_station_day.wav` | `music.light_station` (`Resources/ScoreMusic/LightStation.asset`), day | F Twelve Turns, 4/4 at 76, 24 bars. Day: bed + lamp + melody + light. | 3,637,895 | `f5dbc448…f725eb7a` |
| S15 | `Music/Score/LightStation/light_station_night.wav` | as S14, night | As S14. Night: no melody. | 3,637,895 | `8ab4aad5…ef1415d9` |
| S16 | `Music/Score/Store/store_open.wav` | `music.general_store` (`Resources/ScoreMusic/GeneralStore.asset`) | G Penny Change, 4/4 at 76, 16 bars. Open: rhythm + melody + answer. | 2,425,263 | `e1562c83…4cdfae7f` |
| S17 | `Music/Score/Store/store_quiet.wav` | as S16, quiet (while a conversation is up: `DialogueOpened` / `DialogueClosed`) | As S16. Quiet: rhythm + half melody. | 2,425,263 | `fafbaf5f…7830a182` |

Each piece's folder also holds the delivery's `Cue-points.json`, unchanged, renamed `<piece>.cue-points.json`:
the defs' bar-line frames come from it (`Hidden Harbours/Audio/Rebuild score defs`).

**Size.** 196,711,114 bytes (187.6 MiB) of PCM for the seventeen files. The game streams one loop at a time
(two around a bar-line change or a hand-over, up to two of the sea's three while its mixes cross), and holds the
six stingers compressed in memory.
## Slots deliberately left empty

An empty slot is honest; a wrong licence is not. The first two keep the procedural placeholder from
`ProceduralAudio.cs` that has been covering them all along, and the game is complete without them.
Three of the four moment slots (charter §4.5) are filled by rows 18–20 above. The fourth is held for a
different reason from every other row in this table: it is not unsourced, it is **already voiced**.

| Slot | Why it is empty | What would fill it |
|---|---|---|
| `_hullRow` | No CC0 recording of **oars working in water** was found on OpenGameArt or Wikimedia Commons. Every rowing recording located was NC, SA, or from a pack whose terms forbid redistributing the raw files. | **Owner shopping list.** Freesound requires an account, and this lane does not create accounts. Search Freesound for `rowing oar boat`, filter to **CC0**, and confirm the licence on the item page rather than the search chip; drop what you like into `_inbox/` and this lane will process and slot it. |
| `_homeWarmth` | Musical, not foley. `docs/audio/foley-production-guide.md` §9 held both stings until there is a score for them to sit inside; the catch sting has since been filled by the owner's pick (row 24, A major), so a warmth recorded later should sit in that key. The earned made-it-home exhale is the warmest moment in the game. | Kenney's [Music Jingles](https://kenney.nl/assets/music-jingles) (CC0) is a ready placeholder if the owner wants one now — an inspector edit and a row here, no code. |
| `_castEntry` | **Already voiced.** `FishingController.BeginWaiting` publishes `JuiceMomentCue(CastEntry)` in the same call that emits `Cast → Waiting`, and `FishingAudioLogic` turns that transition into `_splashDown` (row 11) — a real recording, same frame, same rig position. A second clip at full level on top of it is a doubled hit, not a layer. | **A level, before a file.** Follow-up (a) in `AUDIO-MANIFEST.md` — folding both players onto shared buses — is what makes a quiet under-layer possible; a small line-entry plip at roughly −9 dB belongs here once a cue can be laid *under* another. Until then the honest state is null. |

## Adding a clip later

1. Drop the file in `Ambient/` or `SFX/` — `.gitattributes` already routes it through Git LFS.
2. Assign it to its slot on `Assets/_Project/Audio/Resources/AudioClipSet.asset` in the inspector.
3. **Add its row here.** `AudioClipSetContentTests.EveryFilledSlot_HasALicenceRow` goes red without one.

No C# at any step — the clip set is data (rule 2).
