using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// The thirty-one manifest slots as DATA (rule 2) — one serialized <see cref="AudioClip"/> per slot in
    /// <c>Assets/_Project/Audio/AUDIO-MANIFEST.md</c>, eighteen for <see cref="AudioDirector"/> and thirteen
    /// for <see cref="FishingAudio"/>. The footsteps are takes per ground, held in <see cref="Footsteps"/>.
    ///
    /// <para><b>Why this exists.</b> Both players already generate a procedural placeholder for every
    /// slot they find empty. Slotting a real recording used to mean touching the player, which makes a
    /// new sound a CODE change. It is content, so it is an asset: the single instance lives at
    /// <c>Assets/_Project/Audio/Resources/AudioClipSet.asset</c>, each player loads it before it builds
    /// its sources, and a clip that is present replaces that slot's placeholder. Adding, swapping or
    /// removing a sound after this is an inspector edit and a licence row — no C#.</para>
    ///
    /// <para><b>A null slot is not a bug.</b> It is the honest state for a sound we have no
    /// correctly-licensed source for yet; the procedural placeholder keeps playing and the slot stays on
    /// the owner's shopping list in <c>Assets/_Project/Audio/LICENSES.md</c>. Every field is null by
    /// default for exactly that reason.</para>
    ///
    /// <para><b>Every clip here is redistributed.</b> The repository is public, so a file in one of these
    /// slots must carry a licence that permits it — CC0, or CC-BY with the attribution recorded. The
    /// ledger in <c>LICENSES.md</c> has one row per file and is part of the definition of done.</para>
    ///
    /// <para><b>The music bus is not a slot.</b> <see cref="Songs"/> is the song cycle the director plays
    /// one after another, <see cref="SongGapSeconds"/> apart (<see cref="MusicCycle"/>). Songs run minutes
    /// and are stereo, so they sit outside the slots' mono, length and byte bars. The public set carries
    /// none and its bus stays silent; the owner's private sound pack fills its own set's list
    /// (<see cref="AudioClipSets"/>).</para>
    /// </summary>
    [CreateAssetMenu(fileName = "AudioClipSet", menuName = "Hidden Harbours/Audio/Clip Set")]
    public sealed class AudioClipSetDef : ScriptableObject
    {
        [Tooltip("Stable, append-only id (rule 2). There is exactly one of these assets.")]
        public string Id = "audio.clip_set";

        // ---- AudioDirector: ambience and cues -----------------------------------------------

        [Header("Director — ambience beds")]
        [Tooltip("The always-on calm-sea bed. Even, eventless, no gulls and no breaking waves in it.")]
        public AudioClip CalmBed;

        [Tooltip("Sparse gull calls over true silence — the coast's voice, layered onto the bed.")]
        public AudioClip Gulls;

        [Tooltip("The gulls' calls one by one, each its own short file over silence. When there are any, the calls " +
                 "are these (a different one each time) and the Gulls slot is not played. A set that fills the Gulls " +
                 "slot without calls of its own plays its own recording instead.")]
        public AudioClip[] GullCalls = new AudioClip[0];

        [Tooltip("Oar stroke, aboard a rowed boat. Not looped any more: the catch and the release drip are " +
                 "CUT from it (OarStrokes below says where) and played on the frame the blades go in and come out.")]
        public AudioClip HullRow;

        [Tooltip("Looping outboard-engine bed. PITCHED at runtime by speed over ground, so the source " +
                 "must hold one steady rev with no acceleration baked into it.")]
        public AudioClip OutboardEngine;

        [System.Serializable]
        public sealed class RoadSounds
        {
            public AudioClip Idle, PullAway, TruckStop;
            public AudioClip VanStart, VanIdle, VanStop;
            public AudioClip PetrolStart, Road;
            [Range(0, 1)] public float CutGain;
            [Min(0.01f)] public float BlendSeconds;
            [Min(0)] public float FullMetres;
            [Min(0)] public float EarshotMetres;
        }
        public RoadSounds Motoring;

        [Tooltip("The SACRED rising-wind tell (P1/P5). Faded up as the wind strengthens, ahead of danger, " +
                 "so the source must be an even wind with no gusts and no events of its own.")]
        public AudioClip WindTell;

        [Header("Director — one-shot cues")]
        [Tooltip("The catch sting. Musical: it must sit in the same tonal world as the eventual score.")]
        public AudioClip CatchSting;

        [Tooltip("How loud the catch sting plays, as a fraction of the SFX bus. It is a sustained musical " +
                 "strum, so at full bus level it sits well over the short landing foley that can start on " +
                 "the same frame. The public set's value is the one played, with or without the private pack.")]
        [Range(0f, 1f)] public float CatchStingGain = 0.7f;

        [Tooltip("A haul that lands several animals at once (a trap, a pot squared away) raises one " +
                 "FishCaught per animal on the same frame. Within this many seconds of the last sting the " +
                 "next one is not played again, so the haul gets one sting instead of a stack that clips.")]
        [Min(0f)] public float CatchStingMinGapSeconds = 0.25f;

        [Tooltip("The earned made-it-home warmth. Musical, and it only fires when the trip was a worry.")]
        public AudioClip HomeWarmth;

        [Header("Director — the three moments (juice charter §4.5; no placeholder, a null slot is SILENT)")]
        [Tooltip("The landing frame: JuiceMomentCue(Landing), the frame the fish leaves the water, with the hit-stop and the splash.")]
        public AudioClip LandingHit;

        [Tooltip("The sale's reward beat on CatchSold, with the coins flying in the notebook. While null the director plays HomeWarmth in its place.")]
        public AudioClip SaleChime;

        [Tooltip("The shovel's strike: JuiceMomentCue(DigImpact), the blade entering the ground, with the sand chunks.")]
        public AudioClip DigStrike;

        [Tooltip("The line touching down: JuiceMomentCue(CastEntry), with the rings.")]
        public AudioClip CastEntry;

        [Header("Director — talk (no placeholder, a null slot is SILENT)")]
        [Tooltip("The soft tick played as a speech bubble fills, about every third letter, pitched per " +
                 "villager by TalkTicks below. One short, dry, mono hit.")]
        public AudioClip TalkTick;

        // ---- FishingAudio: the rod fight ----------------------------------------------------

        [Header("Fishing — loops (gain- and pitch-ridden by the fight)")]
        [Tooltip("Rod creak under the wind-back draw.")]
        public AudioClip RodCreakLoop;

        [Tooltip("Line pay-out ticks while the rig sinks. A steady tick rate — no ritardando.")]
        public AudioClip PayoutTickLoop;

        [Tooltip("The fight's tension voice: a low strain groan whose gain follows the strain.")]
        public AudioClip StrainGroanLoop;

        [Tooltip("Reel clicks while gaining line. Steady, like the pay-out ticks.")]
        public AudioClip ReelClickLoop;

        [Tooltip("Surface thrash and churn once she is up.")]
        public AudioClip SurfaceThrashLoop;

        [Header("Fishing — one-shots")]
        [Tooltip("The cast whoosh.")]
        public AudioClip CastWhoosh;

        [Tooltip("The rig hitting the water.")]
        public AudioClip SplashDown;

        [Tooltip("The bobber settling — a small, close plop.")]
        public AudioClip BobberPlop;

        [Tooltip("A knock through the rod: the bite tell.")]
        public AudioClip RodKnock;

        [Tooltip("The weight finding the bottom.")]
        public AudioClip BottomSettle;

        [Tooltip("Line going slack — she is off, or she turned.")]
        public AudioClip SlackRelease;

        [Tooltip("The line parting. The trip's worst sound; it must read as a break, not a thump.")]
        public AudioClip SnapSting;

        [Tooltip("Landed. Short, and not musical — the sting carries the music.")]
        public AudioClip LandedFlourish;

        [Header("Director — sea state and visibility")]
        [Tooltip("Moderate-water wash, faded in from the continuous sea-state sample.")]
        public AudioClip ModerateSeaBed;

        [Tooltip("Heavy surf, faded in as the sea reaches its rough band.")]
        public AudioClip RoughSeaBed;

        [Tooltip("A distant fog signal, sounded on the deterministic game-clock schedule in thick fog.")]
        public AudioClip Foghorn;

        [Header("Director — rain and the hearth (no placeholder, a null slot is SILENT)")]
        [Tooltip("Rain falling on the ground: a seamless mono loop, even, no thunder, no traffic. Rain below says how it is heard.")]
        public AudioClip RainOnGround;

        [Tooltip("Rain falling on open water: a seamless mono loop, even. Heard at sea and by the shore.")]
        public AudioClip RainOnWater;

        [Tooltip("A quiet indoor fire: a seamless mono loop, crackle and hiss, no clatter. Hearth below says where and how.")]
        public AudioClip TavernHearth;

        [Header("Director — outdoor places (no placeholder, a null slot is SILENT; Outdoor below says where)")]
        [Tooltip("Small waves on a soft shore (sand, silt, mud): a seamless mono loop, no big splashes.")]
        public AudioClip ShoreSand;

        [Tooltip("Water on rocks, close: a seamless mono loop, the sharp ticks rounded.")]
        public AudioClip ShoreRocks;

        [Tooltip("The surf heard from back off the shore: a seamless mono loop, no gusts.")]
        public AudioClip SurfFar;

        [Tooltip("Water lapping under a wharf: a seamless mono loop, no birds.")]
        public AudioClip DockLapping;

        [Tooltip("A small brook running: a seamless mono loop, even.")]
        public AudioClip Creek;

        [Tooltip("Hens in a run: a seamless mono loop, clucks only, no rooster.")]
        public AudioClip Hens;

        [Tooltip("The wind in long grass: a seamless mono loop, airy, no birds or insects. Outdoor.Meadow says where and when.")]
        public AudioClip MeadowWind;

        // ---- AudioDirector: the music bus (not a slot) --------------------------------------

        [Header("Director — music")]
        [Tooltip("The song cycle: each song plays through once, then the gap, then the next, wrapping after " +
                 "the last. Empty here, so the bus is silent; the private sound pack's set fills its own list.")]
        public AudioClip[] Songs = new AudioClip[0];

        [Tooltip("Seconds of silence between one song's end and the next song's start. The public set's " +
                 "value is the one played, with or without the private pack.")]
        [Min(0f)] public float SongGapSeconds = 4f;

        [Tooltip("Where the music sits: the songs outdoors and indoors, a venue's band, and the ease back under " +
                 "a conversation. Scales the music bus the players get; the player's music slider is not touched. " +
                 "The public set's values are the ones played, with or without the private pack.")]
        public MusicMixTuning MusicMix = new MusicMixTuning();

        // ---- AudioDirector: the oars on the stroke (tunables, not a slot) ---------------------

        [Header("Director — oar strokes (played on the stroke, cut from HullRow)")]
        [Tooltip("How the oars are heard: levels, per-stroke variation, earshot and where the two sounds " +
                 "are cut from the oar-stroke clip. The public set's values are the ones played, with or " +
                 "without the private pack.")]
        public OarStrokeAudioTuning OarStrokes = new OarStrokeAudioTuning();

        // ---- AudioDirector: the outdoor beds under a roof (tunables, not a slot) ---------------

        [Header("Director — under a roof (the outdoor beds duck indoors)")]
        [Tooltip("The outdoor beds' level (calm sea, moderate and rough sea, gulls) while the player is inside a " +
                 "building (Core's PlayerStorey.Indoors), as a fraction of their level outdoors. 1 = no duck. The " +
                 "rising-wind tell, the foghorn, the oars and the engine are not ducked. The public set's value is " +
                 "the one played, with or without the private pack.")]
        [Range(0f, 1f)] public float IndoorsAmbienceGain = 0.35f;

        [Tooltip("Seconds for the outdoor beds to duck as the player steps in, and to come back as he steps out.")]
        [Min(0.01f)] public float IndoorsAmbienceBlendSeconds = 0.35f;

        // ---- AudioDirector: talk as the bubble fills (tunables, not a slot) --------------------

        [Header("Director — talk ticks (played as a speech bubble fills)")]
        [Tooltip("How talk is heard: levels for the conversation, overheard lines and thoughts, each " +
                 "villager's pitch range, jitter and spacing. The public set's values are the ones played, " +
                 "with or without the private pack.")]
        public TalkTickTuning TalkTicks = new TalkTickTuning();

        // ---- AudioDirector: footsteps, rain and the hearth (tunables and the steps) -------------

        [Header("Director — footsteps (played on the frame a drawn foot comes down)")]
        [Tooltip("The steps for each ground, which ground each terrain zone sounds as, and how the player's and " +
                 "villagers' feet are heard. The steps live here, not in slots: a ground has several takes. The " +
                 "public set's block is the one played, with or without the private pack.")]
        public FootstepTuning Footsteps = new FootstepTuning();

        [Header("Director — rain (follows the rain drawn on screen)")]
        [Tooltip("How the two rain beds are heard. The public set's values are the ones played.")]
        public RainAudioTuning Rain = new RainAudioTuning();

        [Header("Director — thunder (after the lightning, by its distance)")]
        [Tooltip("The thunder's takes and how it is heard. No takes: silent. The public set's values are the ones played.")]
        public ThunderAudioTuning Thunder = new ThunderAudioTuning();

        [Header("Director — the hearth (a venue's fire, inside only, while the evening is on)")]
        [Tooltip("Where the fire is and how it is heard. The public set's values are the ones played.")]
        public HearthAudioTuning Hearth = new HearthAudioTuning();

        [Header("Director — outdoor places and the songbirds")]
        [Tooltip("Where the shore, the wharf, the brook and the hens are heard, and when the songbirds sing. The " +
                 "public set's values are the ones played.")]
        public OutdoorAudioTuning Outdoor = new OutdoorAudioTuning();

        // ---- AudioDirector: one-shot cues on the moments that exist (tunables and the takes) -------

        [Header("Director — one-shot cues (doors, the tavern, the store, home, the notebook, the camera)")]
        [Tooltip("Each cue: the moment that fires it, its takes, its level, and where it is heard. The takes live " +
                 "here, not in slots: a cue may have several. The public set's block is the one played, with or " +
                 "without the private pack.")]
        public OneShotTuning OneShots = new OneShotTuning();
    }
}
