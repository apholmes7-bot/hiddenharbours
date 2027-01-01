using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>The outdoor sounds that belong to a PLACE: each is heard from the nearest stretch of its kind
    /// and fades with distance. The order is the clip set's slot order and the tuning's <c>Places</c> order.</summary>
    public enum PlaceLoop
    {
        SandWash = 0,      // small waves on a soft shore (sand, silt, mud...)
        RockWash = 1,      // water on rocks, close (ledge, talus, shingle...)
        FarSurf = 2,       // the sea's surf heard from back off the shore
        DockLapping = 3,   // water lapping under a wharf or walkway
        Creek = 4,         // a brook running (still water that falls)
        Hens = 5,          // a placed run with hens out in it
    }

    /// <summary>How one place loop is heard (rule 6): its level, its reach, and how it follows the sea.</summary>
    [Serializable]
    public sealed class PlaceLoopTuning
    {
        [Tooltip("Which place this row tunes (the rows are read by this, not by their order).")]
        public PlaceLoop Kind;

        [Tooltip("Level at full presence, on the ambience bus (as the sea beds).")]
        [Range(0f, 1f)] public float Gain = 0.4f;

        [Tooltip("Full level within this many metres of the nearest stretch of its kind.")]
        [Min(0f)] public float FullMetres = 4f;

        [Tooltip("Silent beyond this many metres; eased between.")]
        [Min(0f)] public float EarshotMetres = 20f;

        [Tooltip("Gone again closer than this (the far surf hands over to the wash at the water). 0 = never.")]
        [Min(0f)] public float CloseOutMetres;

        [Tooltip("...and back to full beyond this, eased between.")]
        [Min(0f)] public float CloseInMetres;

        [Tooltip("How much it follows the sea state the player sees: 0 not at all (a creek, hens), 1 fully (waves).")]
        [Range(0f, 1f)] public float SeaFollow;

        [Tooltip("Its level in a flat calm (sea state 0), as a share of full: a glassy sea barely breaks.")]
        [Range(0f, 1f)] public float CalmLevel = 0.12f;

        [Tooltip("The sea state (0..1) at which it reaches full; eased from calm.")]
        [Range(0.01f, 1f)] public float FullAtSeaState = 0.45f;

        [Tooltip("How far it gives way as the existing rough-sea bed comes in (so the rough sea leads in a blow).")]
        [Range(0f, 1f)] public float RoughGiveWay = 0.7f;
    }

    /// <summary>How the songbirds are heard (rule 6): by day, on land, in fair weather, away from the open water,
    /// in phrases with uneven stretches of silence between, seeded from the world and the clock.</summary>
    [Serializable]
    public sealed class SongbirdTuning
    {
        [Tooltip("Level at full song, on the ambience bus.")]
        [Range(0f, 1f)] public float Gain = 0.3f;

        [Header("By day")]
        [Tooltip("Hours after sunrise the song is full.")]
        [Min(0f)] public float FullAfterSunriseHours = 0.5f;

        [Tooltip("Hours before sunset the song starts to go.")]
        [Min(0f)] public float GoesBeforeSunsetHours = 0.5f;

        [Tooltip("Hours over which the song comes up at dawn and goes at dusk.")]
        [Min(0.01f)] public float RampHours = 0.75f;

        [Header("Fair weather only")]
        [Tooltip("The drawn rain (0..1) at which the birds start to fall quiet...")]
        [Range(0f, 1f)] public float RainQuietFrom = 0.03f;

        [Tooltip("...and the drawn rain at which they are silent.")]
        [Range(0f, 1f)] public float RainSilentAt = 0.25f;

        [Tooltip("Wind (m/s) at which they start to fall quiet...")]
        [Min(0f)] public float WindQuietFromMs = 6f;

        [Tooltip("...and the wind at which they are silent (the rising-wind tell starts at 8 m/s).")]
        [Min(0f)] public float WindSilentMs = 10f;

        [Header("On land, away from open water")]
        [Tooltip("Silent within this many metres of open water (and aboard).")]
        [Min(0f)] public float SilentNearWaterMetres = 12f;

        [Tooltip("Full beyond this many metres from open water.")]
        [Min(0f)] public float FullFromWaterMetres = 35f;

        [Tooltip("How far they give way while gulls are near the view (the gulls' own calls lead there).")]
        [Range(0f, 1f)] public float GullGiveWay = 0.8f;

        [Tooltip("Gulls near the view at which the give-way is full.")]
        [Min(1f)] public float GullKnee = 3f;

        [Header("Phrases and silences (seeded from the world seed and the clock)")]
        [Tooltip("The phrases, one recording each, played one at a time and never the same one twice running.")]
        public AudioClip[] Phrases = new AudioClip[0];

        [Tooltip("The shortest wait from one phrase's start to the next's, clock seconds.")]
        [Min(1f)] public float GapMinSeconds = 6f;

        [Tooltip("The longest such wait, clock seconds.")]
        [Min(1f)] public float GapMaxSeconds = 30f;

        [Tooltip("How the waits lean to the short end: each is min + (max - min) x u^this. 3 with 6-30 s gives a " +
                 "phrase about every 13 s on average, most waits 6-15 s and a long rest now and then.")]
        [Range(1f, 6f)] public float GapSkew = 3f;

        [Tooltip("Two waits in a row are never this close (as a share of the longer): 0.25 means one is at least 25% " +
                 "longer than the other, so the song never settles into a beat.")]
        [Range(0f, 0.6f)] public float NeighbourApart = 0.25f;

        [Tooltip("The shortest silence after a phrase, clock seconds (a wait is never shorter than the longest " +
                 "phrase plus this).")]
        [Min(0f)] public float MinSilenceSeconds = 1.5f;

        [Tooltip("The waits are drawn as a seeded pattern of this many, played round and round; long enough that " +
                 "nobody hears it come back (64 is about 14 minutes).")]
        [Range(8, 256)] public int PatternLength = 64;

        [Tooltip("Seconds for the song to fall silent when the day, the weather or the place stops it mid-phrase.")]
        [Min(0.01f)] public float FadeSeconds = 0.9f;

        [Tooltip("Seconds for the day, weather and place to move the song from none to full.")]
        [Min(0.01f)] public float FollowSeconds = 3f;

        [Tooltip("Seeds the phrases, with the world seed.")]
        public int Seed = 41;
    }

    /// <summary>How the wind is heard in the grass (rule 6): on the meadow zones (the island's grass fields, the
    /// marram on the dunes, the sedge), as the sim's wind rises from still to a fresh breeze, giving way to the
    /// rising-wind tell. Not aboard; through the walls as the other outdoor beds.</summary>
    [Serializable]
    public sealed class MeadowWindTuning
    {
        [Tooltip("Level at full presence (standing in the grass in a fresh breeze), on the ambience bus.")]
        [Range(0f, 1f)] public float Gain = 0.2f;

        [Tooltip("The terrain zones that are long grass the wind moves (a mown lawn is not: it barely rustles).")]
        public string[] Zones = { "grass", "marram", "sedge" };

        [Tooltip("Metres around the listener the grass is looked for: the share of these points (and his own) on a " +
                 "meadow zone is how much meadow is heard, so its edge fades instead of switching.")]
        [Min(0f)] public float RingMetres = 6f;

        [Tooltip("Points on that ring.")]
        [Range(4, 16)] public int Points = 8;

        [Tooltip("The wind (m/s) below which the grass is still: silent.")]
        [Min(0f)] public float WindFromMs = 1f;

        [Tooltip("The wind (m/s) at which the grass is full; eased between.")]
        [Min(0f)] public float WindFullMs = 6f;

        [Tooltip("Its level once the rising-wind tell is up, as a share (the tell is never masked).")]
        [Range(0f, 1f)] public float UnderTellFloor = 0.2f;

        [Tooltip("How far up the tell (0..1) it has given way all the way to the floor.")]
        [Range(0.01f, 1f)] public float UnderTellKnee = 0.3f;

        [Tooltip("Seconds for the grass to come up from silence to full, and to go: walking into a field is never a switch.")]
        [Min(0.01f)] public float FollowSeconds = 4f;
    }

    /// <summary>Whether the ground at a point is meadow: the director answers it from Core's painted zones.</summary>
    public interface IMeadowGround
    {
        bool Meadow(Vector2 p);
    }

    /// <summary>How the three sea beds (calm, moderate, rough) follow how near the sea is and how they come through
    /// walls (rule 6). The distance is the open water's, read from the tidal terrain under the tide at the
    /// director's 4 Hz, so it follows the tide; still water (a pond, a brook) is not the sea.</summary>
    [Serializable]
    public sealed class SeaNearnessTuning
    {
        [Tooltip("The three sea beds' level at full nearness, as a share of the ambience bus.")]
        [Range(0f, 1f)] public float Gain = 0.794f;   // -2 dB

        [Tooltip("Full within this many metres of open water (and on a wharf over it, and aboard).")]
        [Min(0f)] public float FullMetres = 2f;

        [Tooltip("Metres beyond the full distance at which the beds are at half, in a flat calm.")]
        [Min(0.1f)] public float HalfMetresCalm = 12f;

        [Tooltip("...and in the roughest sea (a rough sea carries further); eased between by the sea state seen.")]
        [Min(0.1f)] public float HalfMetresRough = 26f;

        [Tooltip("How steeply it falls past the half (higher: a sharper edge). 3 leaves about 3% at 40 m in a calm.")]
        [Range(1f, 6f)] public float Steepness = 3f;

        [Tooltip("Seconds for the nearness to move from none to full: walking never pumps the sea.")]
        [Min(0.01f)] public float FollowSeconds = 2f;

        [Header("Through walls")]
        [Tooltip("The sea beds' level under a roof, as a share (the other outdoor beds keep IndoorsAmbienceGain).")]
        [Range(0f, 1f)] public float IndoorGain = 0.18f;

        [Tooltip("The low-pass on the sea beds under a roof, Hz: the walls take the hiss, a murmur is left.")]
        [Min(100f)] public float IndoorCutoffHz = 650f;

        [Tooltip("Seconds to move under a roof and back.")]
        [Min(0.01f)] public float RoofSeconds = 0.8f;

        [Header("In a bank of fog")]
        [Tooltip("What is left of the sea beds and the gulls when the fog has closed right in, as a share. The wind's " +
                 "warning and the boat's own sounds are never touched by it.")]
        [Range(0f, 1f)] public float FogGain = 0.45f;

        [Tooltip("The low-pass on the sea beds then, Hz.")]
        [Min(100f)] public float FogCutoffHz = 900f;

        [Header("The beach: the shore loops carry it")]
        [Tooltip("How far the calm bed gives way at the water's edge when a shore loop (sand, rocks, far surf, " +
                 "wharf) is at its full level, so the two together sit where the bed alone did. 0.11 is the power " +
                 "the loudest wash adds (about 6.7 dB under the bed at the shipped levels).")]
        [Range(0f, 1f)] public float BedGiveWayAtFullShore = 0.11f;
    }

    /// <summary>
    /// The outdoor sounds (rule 6), owner-editable on the clip set (block <c>Outdoor</c>): the shore, the wharf,
    /// the creek and the hens as PLACE loops, at most two at once, easing in and out; and the songbirds.
    /// Nothing here is simulation: these numbers only shape what is heard.
    /// </summary>
    [Serializable]
    public sealed class OutdoorAudioTuning
    {
        [Header("Where the shore is (sampled at the director's 4 Hz)")]
        [Tooltip("Rings around the listener, metres, nearest first: each ray walks out over them and the first " +
                 "change between dry ground and the sea is the shore on that side.")]
        public float[] RingMetres = { 2f, 4f, 7f, 11f, 16f, 22f, 30f, 40f, 55f, 70f };

        [Tooltip("Rays around the listener.")]
        [Range(4, 32)] public int Rays = 16;

        [Tooltip("Terrain zones that make a shore ROCKY (water on rocks). Every other zone is a soft shore " +
                 "(small waves). A shore is rocky when the ground on either side of the waterline is.")]
        public string[] RockZones = { "shingle", "shelf", "talus", "ledge", "rockweed", "musselbed", "oysterreef", "irishmoss" };

        [Header("The creek (fresh still water that falls)")]
        [Tooltip("Rings for the creek, metres (0 is the listener's own point).")]
        public float[] CreekRingMetres = { 0f, 2f, 4f, 7f, 11f, 16f, 22f };

        [Tooltip("Rays for the creek.")]
        [Range(4, 16)] public int CreekRays = 8;

        [Tooltip("Still water must stand at least this deep over the ground to count.")]
        [Min(0f)] public float CreekMinDepthMetres = 0.02f;

        [Tooltip("Metres either side over which the still surface's fall is read.")]
        [Min(0.1f)] public float CreekSlopeStepMetres = 2f;

        [Tooltip("The fall (metres per metre) that makes still water a running brook. A pond lies flat.")]
        [Min(0f)] public float CreekMinSlope = 0.004f;

        [Header("Place loops")]
        [Tooltip("The most place loops heard at once.")]
        [Range(1, PlaceLoopMixer.Slots)] public int MaxPlaceLoops = 2;

        [Tooltip("Seconds for a place loop to come up to its level, and to leave from whatever level it had (leaving the creek is a long " +
                 "fade): walking the beach is never a hard switch.")]
        [Min(0.01f)] public float PlaceEaseSeconds = 5f;

        [Tooltip("A loop already heard ranks this much above its level when the two loudest are picked, so two " +
                 "close places do not swap back and forth.")]
        [Min(1f)] public float HoldBias = 1.25f;

        [Tooltip("The place loops' level once the rising-wind tell is up, as a share (the tell is never masked).")]
        [Range(0f, 1f)] public float UnderTellFloor = 0.4f;

        [Tooltip("How far up the tell (0..1) they have given way all the way to the floor.")]
        [Range(0.01f, 1f)] public float UnderTellKnee = 0.3f;

        [Tooltip("One row per place loop.")]
        public PlaceLoopTuning[] Places =
        {
            new PlaceLoopTuning { Kind = PlaceLoop.SandWash, Gain = 0.284f, FullMetres = 5f, EarshotMetres = 28f, SeaFollow = 1f,
                                  CalmLevel = 0.12f, FullAtSeaState = 0.45f, RoughGiveWay = 0.7f },
            new PlaceLoopTuning { Kind = PlaceLoop.RockWash, Gain = 0.252f, FullMetres = 4f, EarshotMetres = 24f, SeaFollow = 1f,
                                  CalmLevel = 0.12f, FullAtSeaState = 0.45f, RoughGiveWay = 0.7f },
            new PlaceLoopTuning { Kind = PlaceLoop.FarSurf, Gain = 0.221f, FullMetres = 30f, EarshotMetres = 75f,
                                  CloseOutMetres = 6f, CloseInMetres = 18f, SeaFollow = 1f, CalmLevel = 0.06f,
                                  FullAtSeaState = 0.55f, RoughGiveWay = 0.6f },
            new PlaceLoopTuning { Kind = PlaceLoop.DockLapping, Gain = 0.158f, FullMetres = 3f, EarshotMetres = 16f, SeaFollow = 0.6f,
                                  CalmLevel = 0.45f, FullAtSeaState = 0.4f, RoughGiveWay = 0.5f },
            new PlaceLoopTuning { Kind = PlaceLoop.Creek, Gain = 0.221f, FullMetres = 3f, EarshotMetres = 18f, SeaFollow = 0f },
            new PlaceLoopTuning { Kind = PlaceLoop.Hens, Gain = 0.3f, FullMetres = 4f, EarshotMetres = 26f, SeaFollow = 0f },
        };

        [Header("Songbirds")]
        public SongbirdTuning Songbirds = new SongbirdTuning();

        [Header("The wind in the grass")]
        public MeadowWindTuning Meadow = new MeadowWindTuning();

        [Header("The sea beds: how near the sea is, and through walls")]
        public SeaNearnessTuning Sea = new SeaNearnessTuning();

        /// <summary>The row for <paramref name="kind"/>, or null.</summary>
        public PlaceLoopTuning For(PlaceLoop kind)
        {
            if (Places == null) return null;
            for (int i = 0; i < Places.Length; i++)
                if (Places[i] != null && Places[i].Kind == kind) return Places[i];
            return null;
        }

        public static OutdoorAudioTuning Default => new OutdoorAudioTuning();
    }

    /// <summary>What the world under and around a point is, for the shore survey. The director answers it from
    /// Core's terrain, tide, zones, standable surfaces and still water; tests answer it from a drawn strip.</summary>
    public interface IShoreGround
    {
        /// <summary>The sea stands over the ground here (the tide, not still water).</summary>
        bool Wet(Vector2 p);

        /// <summary>A wharf or walkway deck stands here.</summary>
        bool Decked(Vector2 p);

        /// <summary>The ground here is one of the rocky zones.</summary>
        bool Rocky(Vector2 p);

        /// <summary>A brook runs here: fresh still water, standing, that falls.</summary>
        bool Running(Vector2 p);
    }

    /// <summary>The nearest stretch of each kind around the listener, metres (+infinity: none in reach).</summary>
    public struct ShoreReading
    {
        public float Sand, Rock, Dock, Creek;
        /// <summary>The nearest open water (0 when the listener is on it).</summary>
        public float Water;

        /// <summary>The nearest shore of either kind (the far surf's distance).</summary>
        public float Shore => Mathf.Min(Sand, Rock);

        public static ShoreReading None => new ShoreReading
        {
            Sand = float.PositiveInfinity, Rock = float.PositiveInfinity, Dock = float.PositiveInfinity,
            Creek = float.PositiveInfinity, Water = float.PositiveInfinity,
        };
    }

    /// <summary>The outdoor sounds' decisions, pure so they are tested headless.</summary>
    public static class OutdoorAudioLogic
    {
        /// <summary>How many place loops there are (the <see cref="PlaceLoop"/> values).</summary>
        public const int PlaceCount = 6;

        /// <summary>Eased 0..1 (smoothstep).</summary>
        public static float Ease01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        /// <summary>
        /// Walk <paramref name="rays"/> rays out over <paramref name="rings"/> from <paramref name="at"/>. On each
        /// ray the first change between dry ground and the sea is the shore on that side, at the middle of the
        /// step; it is rocky when the ground either side of it is. The first deck over the sea is the wharf, and
        /// the first wet point the open water. The creek is the nearest running point on its own rings.
        /// </summary>
        public static ShoreReading Survey(IShoreGround g, Vector2 at, float[] rings, int rays, float[] creekRings, int creekRays)
        {
            ShoreReading r = ShoreReading.None;
            if (g == null) return r;
            bool here = g.Wet(at);
            if (here) r.Water = 0f;
            if (here && g.Decked(at)) r.Dock = 0f;
            int n = rings != null ? rings.Length : 0;
            for (int k = 0; k < rays && n > 0; k++)
            {
                float a = k * (Mathf.PI * 2f / rays);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                bool prevWet = here;
                Vector2 prev = at;
                float prevR = 0f;
                bool shore = false, dock = here && r.Dock == 0f, water = here;
                for (int i = 0; i < n && !(shore && dock && water); i++)
                {
                    float radius = rings[i];
                    Vector2 p = at + dir * radius;
                    bool wet = g.Wet(p);
                    if (wet && !water) { water = true; if (radius < r.Water) r.Water = radius; }
                    if (wet && !dock && g.Decked(p)) { dock = true; if (radius < r.Dock) r.Dock = radius; }
                    if (!shore && wet != prevWet)
                    {
                        shore = true;
                        float d = 0.5f * (prevR + radius);
                        bool rocky = g.Rocky(wet ? prev : p) || g.Rocky(wet ? p : prev);
                        if (rocky) { if (d < r.Rock) r.Rock = d; }
                        else if (d < r.Sand) r.Sand = d;
                    }
                    prevWet = wet;
                    prev = p;
                    prevR = radius;
                }
            }
            int m = creekRings != null ? creekRings.Length : 0;
            for (int i = 0; i < m; i++)
            {
                float radius = creekRings[i];
                if (radius >= r.Creek) break;
                int count = radius <= 0f ? 1 : creekRays;
                for (int k = 0; k < count; k++)
                {
                    float a = k * (Mathf.PI * 2f / Mathf.Max(1, creekRays));
                    Vector2 p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                    if (g.Running(p)) { r.Creek = radius; break; }
                }
            }
            return r;
        }

        /// <summary>
        /// Whether still water at a point is a running brook: it stands at least <paramref name="minDepth"/> over the
        /// ground, at or above the tide (fresh), and its surface falls by at least <paramref name="minSlope"/> per
        /// metre across the point (either axis). A pond is flat; a dry point or a point under the tide is not a brook.
        /// The four neighbours are still levels <paramref name="step"/> metres either side (or
        /// <see cref="StillWaterLevels.None"/>).
        /// </summary>
        public static bool Running(float still, float ground, float tide, float east, float west, float north, float south,
                                   float step, float minDepth, float minSlope)
        {
            if (!(still > ground + minDepth) || !(still >= tide)) return false;
            float fall = 0f;
            if (east > float.NegativeInfinity && west > float.NegativeInfinity) fall = Mathf.Max(fall, Mathf.Abs(east - west));
            if (north > float.NegativeInfinity && south > float.NegativeInfinity) fall = Mathf.Max(fall, Mathf.Abs(north - south));
            // One side off the water (a narrow brook): read the fall from the point itself to the other side.
            if (fall <= 0f)
            {
                if (east > float.NegativeInfinity) fall = Mathf.Max(fall, 2f * Mathf.Abs(east - still));
                if (west > float.NegativeInfinity) fall = Mathf.Max(fall, 2f * Mathf.Abs(west - still));
                if (north > float.NegativeInfinity) fall = Mathf.Max(fall, 2f * Mathf.Abs(north - still));
                if (south > float.NegativeInfinity) fall = Mathf.Max(fall, 2f * Mathf.Abs(south - still));
            }
            return fall / Mathf.Max(1e-3f, 2f * step) >= minSlope;
        }

        /// <summary>Full within <paramref name="full"/>, silent beyond <paramref name="earshot"/>, eased between.</summary>
        public static float Reach(float distance, float full, float earshot)
        {
            if (float.IsNaN(distance) || float.IsPositiveInfinity(distance)) return 0f;
            if (distance <= full) return 1f;
            if (distance >= earshot) return 0f;
            return 1f - Ease01((distance - full) / Mathf.Max(1e-3f, earshot - full));
        }

        /// <summary>How the loop follows the sea the player sees: its calm level in a flat calm, full by its sea
        /// state, giving way as the rough-sea bed comes in; blended by how much it follows the sea at all.</summary>
        public static float SeaFactor(PlaceLoopTuning p, float seaState01)
        {
            if (p == null || p.SeaFollow <= 0f) return 1f;
            float calm = Mathf.Lerp(p.CalmLevel, 1f, Ease01(seaState01 / Mathf.Max(0.01f, p.FullAtSeaState)));
            float rough = 1f - p.RoughGiveWay * AudioDirectorLogic.RoughSeaGain(seaState01);
            return Mathf.Lerp(1f, calm * rough, p.SeaFollow);
        }

        /// <summary>The place loops' give-way to the rising-wind tell: 1 with no tell, down to the floor by the knee.</summary>
        public static float UnderTell(float tell01, OutdoorAudioTuning t)
            => Mathf.Lerp(1f, Mathf.Clamp01(t.UnderTellFloor), Mathf.Clamp01(tell01 / Mathf.Max(0.01f, t.UnderTellKnee)));

        /// <summary>The level a place loop wants: its gain, its reach to the nearest stretch, the sea, the tell and
        /// <paramref name="share"/> (the hens: the share out in the run).</summary>
        public static float PlaceTarget(PlaceLoopTuning p, float distance, float seaState01, float tell01,
                                        OutdoorAudioTuning t, float share = 1f)
        {
            if (p == null) return 0f;
            float level = p.Gain * Reach(distance, p.FullMetres, p.EarshotMetres);
            if (level <= 0f) return 0f;
            if (p.CloseOutMetres > 0f)
                level *= Ease01((distance - p.CloseOutMetres) / Mathf.Max(0.01f, p.CloseInMetres - p.CloseOutMetres));
            return level * SeaFactor(p, seaState01) * UnderTell(tell01, t) * Mathf.Clamp01(share);
        }

        /// <summary>The distance each place loop is heard from, out of the survey and the nearest hens.</summary>
        public static float DistanceFor(PlaceLoop kind, in ShoreReading r, float hens)
        {
            switch (kind)
            {
                case PlaceLoop.SandWash: return r.Sand;
                case PlaceLoop.RockWash: return r.Rock;
                case PlaceLoop.FarSurf: return r.Shore;
                case PlaceLoop.DockLapping: return r.Dock;
                case PlaceLoop.Creek: return r.Creek;
                case PlaceLoop.Hens: return hens;
                default: return float.PositiveInfinity;
            }
        }

        // ---- the wind in the grass ----------------------------------------------------------------------

        /// <summary>The share (0..1) of the listener's own point and <c>Points</c> points on a ring of <c>RingMetres</c>
        /// around him that lie on a meadow zone. No allocation.</summary>
        public static float MeadowShare(IMeadowGround g, Vector2 at, MeadowWindTuning t)
        {
            if (g == null || t == null) return 0f;
            int n = Mathf.Max(1, t.Points), hits = g.Meadow(at) ? 1 : 0;
            for (int k = 0; k < n; k++)
            {
                float a = k * (Mathf.PI * 2f / n);
                if (g.Meadow(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * t.RingMetres)) hits++;
            }
            return hits / (float)(n + 1);
        }

        /// <summary>The level the wind in the grass wants: its gain, the meadow around the listener, the wind from
        /// still to full, giving way to the tell; nothing aboard.</summary>
        public static float MeadowTarget(MeadowWindTuning t, float share01, float windMs, float tell01, bool aboard)
        {
            if (t == null || aboard) return 0f;
            float wind = Ease01((windMs - t.WindFromMs) / Mathf.Max(0.01f, t.WindFullMs - t.WindFromMs));
            float tell = Mathf.Lerp(1f, Mathf.Clamp01(t.UnderTellFloor), Mathf.Clamp01(tell01 / Mathf.Max(0.01f, t.UnderTellKnee)));
            return t.Gain * Mathf.Clamp01(share01) * wind * tell;
        }

        // ---- the sea beds' nearness ---------------------------------------------------------------------

        /// <summary>
        /// How near the sea is, 0..1, from the open water's distance: 1 within <c>FullMetres</c>, half at
        /// <c>FullMetres + HalfMetres</c> (calm to rough by <paramref name="seaState01"/>), then falling as a power of
        /// <c>Steepness</c>; 0 when no open water is in reach (+infinity). NaN (no answer) is 1: today's level.
        /// </summary>
        public static float SeaNearness(float waterMetres, float seaState01, SeaNearnessTuning t)
        {
            if (float.IsNaN(waterMetres)) return 1f;
            if (float.IsPositiveInfinity(waterMetres)) return 0f;
            float beyond = Mathf.Max(0f, waterMetres - t.FullMetres);
            if (beyond <= 0f) return 1f;
            float half = Mathf.Lerp(t.HalfMetresCalm, t.HalfMetresRough, Mathf.Clamp01(seaState01));
            return 1f / (1f + Mathf.Pow(beyond / Mathf.Max(0.1f, half), t.Steepness));
        }

        /// <summary>The target the director eases toward: aboard, full (unchanged at sea); with no terrain or tide to
        /// ask (<paramref name="answered"/> false), full: today's level, never silence; otherwise by distance.</summary>
        public static float SeaNearnessTarget(bool aboard, bool answered, float waterMetres, float seaState01, SeaNearnessTuning t)
            => aboard || !answered ? 1f : SeaNearness(waterMetres, seaState01, t);

        /// <summary>The sea beds' gain under a roof (0 outdoors .. 1 inside), and the low-pass cutoff with it.</summary>
        public static float SeaRoofGain(float roof01, SeaNearnessTuning t) => Mathf.Lerp(1f, t.IndoorGain, Mathf.Clamp01(roof01));

        public static float SeaRoofCutoff(float roof01, SeaNearnessTuning t)
            => Mathf.Lerp(22000f, t.IndoorCutoffHz, Mathf.Clamp01(roof01));

        /// <summary>The calm bed's give-way to the shore loops: the share the loudest wash is up (0..1).</summary>
        public static float BedUnderShore(float shoreShare01, SeaNearnessTuning t)
            => 1f - t.BedGiveWayAtFullShore * Mathf.Clamp01(shoreShare01);

        /// <summary>How far the wash loops are up, 0..1 (each place's level over its own gain, the largest).</summary>
        public static float ShoreShare(PlaceLoopMixer m, OutdoorAudioTuning t)
        {
            float s = 0f;
            for (int k = 0; k <= (int)PlaceLoop.DockLapping; k++)
            {
                PlaceLoopTuning p = t.For((PlaceLoop)k);
                if (p == null || p.Gain <= 0f) continue;
                s = Mathf.Max(s, m.LevelFor((PlaceLoop)k) / p.Gain);
            }
            return Mathf.Clamp01(s);
        }

        // ---- songbirds -------------------------------------------------------------------------------

        /// <summary>0 at night .. 1 by day: up over the ramp to full by its hours after sunrise, and down over the ramp
        /// from its hours before sunset.</summary>
        public static float Day01(float hour, float sunrise, float sunset, SongbirdTuning t)
        {
            float up = Ease01((hour - (sunrise + t.FullAfterSunriseHours - t.RampHours)) / Mathf.Max(0.01f, t.RampHours));
            float down = 1f - Ease01((hour - (sunset - t.GoesBeforeSunsetHours)) / Mathf.Max(0.01f, t.RampHours));
            return Mathf.Clamp01(Mathf.Min(up, down));
        }

        /// <summary>1 in fair weather, down to 0 in rain or a strong wind.</summary>
        public static float Fair01(float rain01, float windMs, SongbirdTuning t)
        {
            float rain = 1f - Ease01((rain01 - t.RainQuietFrom) / Mathf.Max(0.001f, t.RainSilentAt - t.RainQuietFrom));
            float wind = 1f - Ease01((windMs - t.WindQuietFromMs) / Mathf.Max(0.01f, t.WindSilentMs - t.WindQuietFromMs));
            return Mathf.Clamp01(Mathf.Min(rain, wind));
        }

        /// <summary>1 on land away from the water, 0 aboard or near it.</summary>
        public static float Land01(bool aboard, float waterMetres, SongbirdTuning t)
        {
            if (aboard) return 0f;
            if (float.IsPositiveInfinity(waterMetres)) return 1f;
            return Ease01((waterMetres - t.SilentNearWaterMetres) / Mathf.Max(0.01f, t.FullFromWaterMetres - t.SilentNearWaterMetres));
        }

        /// <summary>How far the songbirds give way to the gulls near the view.</summary>
        public static float UnderGulls(int gullsNear, SongbirdTuning t)
            => 1f - t.GullGiveWay * Mathf.Clamp01(gullsNear / Mathf.Max(1f, t.GullKnee));

        /// <summary>A stable hash to 0..1 of (seed, stream, index): no global randomness.</summary>
        public static float Hash01(int seed, int stream, long index)
        {
            unchecked
            {
                ulong h = 1469598103934665603UL;
                h = (h ^ (uint)seed) * 1099511628211UL;
                h = (h ^ (uint)stream) * 1099511628211UL;
                h = (h ^ (ulong)index) * 1099511628211UL;
                h ^= h >> 33; h *= 0xff51afd7ed558ccdUL; h ^= h >> 33; h *= 0xc4ceb9fe1a85ec53UL; h ^= h >> 33;
                return (h >> 40) / (float)(1UL << 24);
            }
        }

        /// <summary>
        /// The <paramref name="i"/>-th wait (start to start, seconds) of the seeded pattern, given the one before it
        /// (<paramref name="previous"/>, or NaN) and, for the pattern's last, its first (<paramref name="next"/>, or NaN):
        /// drawn between the tuning's shortest and longest, leaning short, and never within NeighbourApart of either
        /// neighbour. <paramref name="floor"/> is the longest phrase plus the shortest silence.
        /// </summary>
        public static double PatternGap(int seed, SongbirdTuning t, int i, double previous, double next, double floor)
        {
            double lo = Math.Max(Math.Max(1.0, t.GapMinSeconds), floor);
            double hi = Math.Max(lo, t.GapMaxSeconds);
            double apart = Mathf.Clamp(t.NeighbourApart, 0f, 0.6f);
            double g = lo;
            for (int k = 0; k < 24; k++)
            {
                double u = Hash01(seed, 4, (long)i * 32 + k);
                g = lo + (hi - lo) * Math.Pow(u, Math.Max(1.0, t.GapSkew));
                if (FarEnough(g, previous, apart) && FarEnough(g, next, apart)) return g;
            }
            // Every draw fell beside a neighbour: step away from the one before, inside the range.
            double up = previous / (1.0 - apart) * 1.01, down = previous * (1.0 - apart) * 0.99;
            return double.IsNaN(previous) ? g : up <= hi ? up : Math.Max(lo, down);
        }

        private static bool FarEnough(double a, double b, double apart)
            => double.IsNaN(b) || Math.Min(a, b) <= Math.Max(a, b) * (1.0 - apart);

        /// <summary>
        /// The phrase schedule at clock second <paramref name="seconds"/>. The waits from one phrase's start to the
        /// next are a seeded pattern of PatternLength waits, played round and round from the clock's zero: each
        /// between GapMinSeconds and GapMaxSeconds, leaning short, and never within NeighbourApart of the wait before
        /// (the pattern's last checks its first too, where it comes round). Each phrase is a take by its seeded pick,
        /// never the same take as the phrase before. Returns whether a phrase is sounding, and its index
        /// (<paramref name="slot"/>, counted from the clock's zero), take and start (clock seconds).
        /// <paramref name="lengths"/> are the takes' lengths in seconds. Pure and allocation-free.
        /// </summary>
        public static bool PhraseAt(double seconds, int worldSeed, SongbirdTuning t, float[] lengths,
                                    out long slot, out int take, out double start)
        {
            slot = 0;
            take = -1;
            start = 0d;
            int n = lengths != null ? lengths.Length : 0;
            if (n == 0) return false;
            int seed = unchecked(worldSeed * 31 + t.Seed);
            float longest = 0f;
            for (int i = 0; i < n; i++) longest = Mathf.Max(longest, lengths[i]);
            double floor = longest + Math.Max(0f, t.MinSilenceSeconds);
            int m = Mathf.Clamp(t.PatternLength, 8, 256);

            // The pattern's length (its waits added up), then where the clock sits in it.
            double first = PatternGap(seed, t, 0, double.NaN, double.NaN, floor);
            double period = first, prev = first;
            for (int i = 1; i < m; i++)
            {
                prev = PatternGap(seed, t, i, prev, i == m - 1 ? first : double.NaN, floor);
                period += prev;
            }
            double offset = Hash01(seed, 5, 0) * first;   // the first phrase is not on the clock's zero
            double since = seconds - offset;
            long round = (long)Math.Floor(since / period);
            double within = since - round * period;
            int at = 0;
            double startIn = 0d, gap = first;
            prev = first;
            while (at < m - 1 && startIn + gap <= within)
            {
                startIn += gap;
                at++;
                gap = PatternGap(seed, t, at, prev, at == m - 1 ? first : double.NaN, floor);
                prev = gap;
            }
            slot = round * m + at;
            start = offset + round * period + startIn;

            // Walk forward from a few phrases back, so "never the same twice running" holds without recursion.
            int last = -1;
            for (long k = slot - 8; k <= slot; k++)
            {
                int pick = Mathf.Min(n - 1, (int)(Hash01(seed, 2, k) * n));
                if (pick == last && n > 1) pick = (pick + 1) % n;
                last = pick;
            }
            take = last;
            float length = Mathf.Max(0f, lengths[take]);
            return seconds >= start && seconds < start + length;
        }
    }

    /// <summary>
    /// <b>At most two place loops at once.</b> Two slots; each holds a place and a level. Every frame the two
    /// loudest wanted places (a place already held ranks a little higher) keep or take a slot and ease toward
    /// their level; any other place eases out, and only once it is silent does its slot take another place. So
    /// no more than two are ever heard and nothing switches hard. Pure: the player applies it to two sources.
    /// </summary>
    public sealed class PlaceLoopMixer
    {
        /// <summary>The slots (the most place loops ever heard at once).</summary>
        public const int Slots = 2;

        /// <summary>A level below this is silence.</summary>
        public const float Silent = 1e-4f;

        private readonly int[] _kind = { -1, -1 };
        private readonly float[] _level = new float[Slots];
        private readonly float[] _leaveFrom = new float[Slots];

        /// <summary>The place a slot holds (-1: free).</summary>
        public int KindOf(int slot) => _kind[slot];

        /// <summary>A slot's level now (0..1, gain included).</summary>
        public float LevelOf(int slot) => _level[slot];

        /// <summary>How many slots are sounding.</summary>
        public int Sounding => (_kind[0] >= 0 && _level[0] > Silent ? 1 : 0) + (_kind[1] >= 0 && _level[1] > Silent ? 1 : 0);

        /// <summary>The level <paramref name="kind"/> is heard at now (0 when no slot holds it).</summary>
        public float LevelFor(PlaceLoop kind)
        {
            for (int s = 0; s < Slots; s++) if (_kind[s] == (int)kind) return _level[s];
            return 0f;
        }

        private bool Held(int kind) => _kind[0] == kind || _kind[1] == kind;

        /// <summary>One frame toward <paramref name="targets"/> (by place). A place arrives at its level, and leaves
        /// from wherever it was, over <paramref name="easeSeconds"/> whatever that level is; a level that follows a
        /// moving target moves at the same pace for its size.</summary>
        public void Step(float[] targets, int maxLoops, float deltaSeconds, float easeSeconds, float holdBias)
        {
            int want0 = -1, want1 = -1;
            float best0 = Silent, best1 = Silent;
            int n = targets != null ? targets.Length : 0;
            for (int k = 0; k < n; k++)
            {
                float score = targets[k] * (Held(k) ? Mathf.Max(1f, holdBias) : 1f);
                if (targets[k] <= Silent) continue;
                if (score > best0) { want1 = want0; best1 = best0; want0 = k; best0 = score; }
                else if (score > best1) { want1 = k; best1 = score; }
            }
            if (maxLoops < 2) want1 = -1;
            float rate = easeSeconds > 0f ? deltaSeconds / easeSeconds : 1f;
            for (int s = 0; s < Slots; s++)
            {
                int k = _kind[s];
                if (k < 0) continue;
                bool wanted = k == want0 || k == want1;
                if (wanted)
                {
                    float to = Mathf.Clamp01(targets[k]);
                    _leaveFrom[s] = 0f;
                    _level[s] = Mathf.MoveTowards(_level[s], to, rate * Mathf.Max(Mathf.Max(_level[s], to), Silent));
                }
                else
                {
                    if (_leaveFrom[s] <= 0f) _leaveFrom[s] = Mathf.Max(_level[s], Silent);
                    _level[s] = Mathf.MoveTowards(_level[s], 0f, rate * _leaveFrom[s]);
                }
                if (!wanted && _level[s] <= Silent) { _kind[s] = -1; _level[s] = 0f; _leaveFrom[s] = 0f; }
            }
            Take(want0, targets, rate);
            Take(want1, targets, rate);
        }

        private void Take(int kind, float[] targets, float rate)
        {
            if (kind < 0 || Held(kind)) return;
            for (int s = 0; s < Slots; s++)
            {
                if (_kind[s] >= 0) continue;
                _kind[s] = kind;
                _leaveFrom[s] = 0f;
                float to = Mathf.Clamp01(targets[kind]);
                _level[s] = Mathf.MoveTowards(0f, to, rate * to);
                return;
            }
        }
    }

    /// <summary>
    /// <b>The place loops.</b> Two looping sources made once by the <see cref="AudioDirector"/>; the
    /// <see cref="PlaceLoopMixer"/> says which place each carries and how loud. A source starts when its slot takes
    /// a place and stops when the slot is free, so a quiet inland walk runs none.
    /// </summary>
    public sealed class PlaceLoopPlayer
    {
        private readonly AudioSource[] _voices;
        private readonly AudioClip[] _clips;
        private readonly int[] _carrying = { -1, -1 };

        /// <summary>The mixer (tests and captures read it).</summary>
        public PlaceLoopMixer Mixer { get; } = new PlaceLoopMixer();

        /// <summary>The wanted level per place at the last sample (tests and captures).</summary>
        public float[] Targets { get; } = new float[OutdoorAudioLogic.PlaceCount];

        /// <summary>The last survey (tests and captures).</summary>
        public ShoreReading Reading { get; set; } = ShoreReading.None;

        /// <summary>The bus level at the last frame.</summary>
        public float Bus { get; private set; }

        /// <summary>The voice names: <c>PlaceLoop 0</c>, <c>PlaceLoop 1</c>.</summary>
        public static string VoiceName(int i) => "PlaceLoop " + i;

        /// <param name="clips">One per <see cref="PlaceLoop"/>, by its value (null: that place is silent).</param>
        public PlaceLoopPlayer(AudioSource[] voices, AudioClip[] clips)
        {
            _voices = voices;
            _clips = clips ?? new AudioClip[OutdoorAudioLogic.PlaceCount];
        }

        /// <summary>The clip for a place (null: none).</summary>
        public AudioClip ClipFor(PlaceLoop kind) => (int)kind < _clips.Length ? _clips[(int)kind] : null;

        /// <summary>One frame: ease the mixer, then drive the two sources at <paramref name="bus"/>.</summary>
        public void Tick(OutdoorAudioTuning t, float deltaSeconds, float bus)
        {
            for (int k = 0; k < Targets.Length; k++)
                if (ClipFor((PlaceLoop)k) == null) Targets[k] = 0f;
            Mixer.Step(Targets, t.MaxPlaceLoops, deltaSeconds, t.PlaceEaseSeconds, t.HoldBias);
            Bus = bus;
            for (int s = 0; s < PlaceLoopMixer.Slots && _voices != null && s < _voices.Length; s++)
            {
                AudioSource src = _voices[s];
                if (src == null) continue;
                int kind = Mixer.KindOf(s);
                if (kind != _carrying[s])
                {
                    if (src.isPlaying) src.Stop();
                    src.clip = kind >= 0 ? _clips[kind] : null;
                    _carrying[s] = kind;
                }
                float volume = kind >= 0 ? Mathf.Clamp01(Mixer.LevelOf(s) * bus) : 0f;
                src.volume = volume;
                if (kind >= 0 && src.clip != null && !src.isPlaying) src.Play();
                else if (kind < 0 && src.isPlaying) src.Stop();
            }
        }
    }

    /// <summary>
    /// <b>The songbirds.</b> One voice, heard in phrases: the clock's seeded schedule
    /// (<see cref="OutdoorAudioLogic.PhraseAt"/>) says when a phrase is due and which take; the take plays once, from
    /// where the schedule is in it, under the day, the weather and the place. Stopped while silent.
    /// </summary>
    public sealed class SongbirdPlayer
    {
        private readonly AudioSource _src;
        private readonly AudioClip[] _takes;
        private readonly float[] _lengths;
        private float _conditions;   // day x weather x place x gulls, followed
        private float _gate;         // falls when the conditions stop a phrase
        private long _slot = long.MinValue;

        /// <summary>The followed conditions, 0..1 (tests and captures).</summary>
        public float Conditions => _conditions;

        /// <summary>1 while a phrase may sound, falling to 0 over <c>FadeSeconds</c> when it is stopped.</summary>
        public float Gate => _gate;

        /// <summary>The level heard now, before the bus (gain x conditions x gate) while a phrase plays, else 0.</summary>
        public float Level { get; private set; }

        /// <summary>Phrases started since boot, and the last take started (tests).</summary>
        public int PhrasesStarted { get; private set; }
        public int LastTake { get; private set; } = -1;

        /// <summary>The takes' lengths in seconds, by take (the schedule reads them).</summary>
        public float[] Lengths => _lengths;

        public SongbirdPlayer(AudioSource source, AudioClip[] takes)
        {
            _src = source;
            int n = 0;
            if (takes != null) foreach (AudioClip c in takes) if (c != null) n++;
            _takes = new AudioClip[n];
            _lengths = new float[n];
            n = 0;
            if (takes != null)
                foreach (AudioClip c in takes)
                    if (c != null) { _takes[n] = c; _lengths[n] = c.length; n++; }
            if (_src != null) _src.loop = false;
        }

        /// <summary>One frame. <paramref name="conditions"/> is the target day x weather x place x gulls; the
        /// schedule now is <paramref name="inPhrase"/>, its <paramref name="slot"/>, <paramref name="take"/> and how far
        /// into it the clock is (<paramref name="into"/> seconds).</summary>
        public void Tick(SongbirdTuning t, float conditions, bool inPhrase, long slot, int take, float into,
                         float deltaSeconds, float bus)
        {
            _conditions = Mathf.MoveTowards(_conditions, Mathf.Clamp01(conditions), deltaSeconds / Mathf.Max(0.01f, t.FollowSeconds));
            bool open = _conditions > PlaceLoopMixer.Silent;
            _gate = Mathf.MoveTowards(_gate, open ? 1f : 0f, deltaSeconds / Mathf.Max(0.01f, t.FadeSeconds));
            // A due phrase starts once (late by a frame or a seek: from where the schedule is in it).
            if (inPhrase && open && slot != _slot && take >= 0 && take < _takes.Length && _src != null)
            {
                _slot = slot;
                AudioClip c = _takes[take];
                _src.clip = c;
                _src.timeSamples = Mathf.Clamp((int)(into * c.frequency), 0, Mathf.Max(0, c.samples - 1));
                _src.Play();
                PhrasesStarted++;
                LastTake = take;
            }
            bool playing = _src != null && _src.isPlaying;
            Level = playing ? t.Gain * _conditions * _gate : 0f;
            if (_src == null) return;
            _src.volume = Mathf.Clamp01(Level * bus);
            if (_gate <= 0f && playing) _src.Stop();
        }
    }
}
