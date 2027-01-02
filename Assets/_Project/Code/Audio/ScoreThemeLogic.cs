using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>Which tune leads (one tune at a time).</summary>
    public enum MusicLead
    {
        None = 0,
        Title = 1,
        Place = 2,
        Sea = 3,
        Village = 4,
    }

    /// <summary>
    /// The rest of the score's decisions, pure so they are tested headless: where a place tune is heard and in
    /// which mix, when the sea theme is heard and in which sea state, which tune leads and how one hands over
    /// to the next, and when a stinger fires. Presentation only (rule 5): no simulation reads any of it, and
    /// nothing here is saved or random.
    /// </summary>
    public static class ScoreThemeLogic
    {
        // ---- places ---------------------------------------------------------------------------------------

        /// <summary>True if <paramref name="position"/> lies in any of <paramref name="areas"/> (edges included).</summary>
        public static bool InAreas(Rect[] areas, Vector2 position)
        {
            if (areas == null) return false;
            for (int i = 0; i < areas.Length; i++)
            {
                Rect r = areas[i];
                if (position.x >= r.xMin && position.x <= r.xMax && position.y >= r.yMin && position.y <= r.yMax) return true;
            }
            return false;
        }

        /// <summary>True while a place tune should lead: the player is ashore in the place's region, inside its
        /// areas, and (for an indoor place) under a roof.</summary>
        public static bool PlaceWanted(string currentRegionId, string placeRegionId, Rect[] areas, bool indoorsOnly,
                                       bool onBoat, bool indoors, Vector2 position)
        {
            if (string.IsNullOrEmpty(placeRegionId) || currentRegionId != placeRegionId || onBoat) return false;
            if (indoorsOnly && !indoors) return false;
            return InAreas(areas, position);
        }

        /// <summary>The place tune's mix: 0 the main mix, 1 the alternate. With
        /// <see cref="PlaceMixRule.AlternateAtNight"/> the alternate runs from the sunset offset to the sunrise
        /// offset, over midnight; with <see cref="PlaceMixRule.AlternateWhileTalking"/> it runs while
        /// <paramref name="talking"/> (a conversation is up on screen).</summary>
        public static int PlaceState(PlaceMixRule rule, float hour, float sunriseHour, float sunsetHour,
                                     float alternateFromSunsetMinutes, float alternateUntilSunriseMinutes,
                                     bool talking)
        {
            if (rule == PlaceMixRule.AlternateWhileTalking) return talking ? 1 : 0;
            return PlaceState(rule, hour, sunriseHour, sunsetHour, alternateFromSunsetMinutes,
                              alternateUntilSunriseMinutes);
        }

        /// <summary>The place tune's mix by the clock alone (no conversation up).</summary>
        public static int PlaceState(PlaceMixRule rule, float hour, float sunriseHour, float sunsetHour,
                                     float alternateFromSunsetMinutes, float alternateUntilSunriseMinutes)
        {
            if (rule != PlaceMixRule.AlternateAtNight) return 0;
            float from = RegionThemeLogic.StartHour(sunsetHour, alternateFromSunsetMinutes);
            float until = RegionThemeLogic.StartHour(sunriseHour, alternateUntilSunriseMinutes);
            float h = RegionThemeLogic.WrapHour(hour);
            bool night = from <= until ? h >= from && h < until : h >= from || h < until;
            return night ? 1 : 0;
        }

        /// <summary><see cref="PlaceState(PlaceMixRule,float,float,float,float,float,bool)"/> from a def.</summary>
        public static int PlaceState(ScoreThemeDef def, float hour, float sunriseHour, float sunsetHour, bool talking)
        {
            if (def == null) return 0;
            int s = PlaceState(def.MixRule, hour, sunriseHour, sunsetHour, def.AlternateFromSunsetMinutes,
                               def.AlternateUntilSunriseMinutes, talking);
            return def.ClipFor(s) != null ? s : 0;   // no alternate mix: the main one throughout
        }

        /// <summary><see cref="PlaceState(ScoreThemeDef,float,float,float,bool)"/> with no conversation up.</summary>
        public static int PlaceState(ScoreThemeDef def, float hour, float sunriseHour, float sunsetHour)
            => PlaceState(def, hour, sunriseHour, sunsetHour, talking: false);

        /// <summary>How many conversations are up after one opens or closes; one or more is "talking". Never
        /// below zero: a close with no open is ignored.</summary>
        public static int ConversationCount(int count, bool opened)
            => opened ? count + 1 : (count > 0 ? count - 1 : 0);

        // ---- the sea --------------------------------------------------------------------------------------

        /// <summary>The sea theme's mixes: calm, breeze, rough.</summary>
        public const int Calm = 0, Breeze = 1, Rough = 2;

        /// <summary>True while the sea theme should lead: aboard and under way (at least
        /// <paramref name="underWayMetres"/> from where he stepped aboard), or anywhere in an open-water region.</summary>
        public static bool AtSea(bool onBoat, float metresFromBoarding, float underWayMetres,
                                 string currentRegionId, string[] openWaterRegionIds)
        {
            if (onBoat && metresFromBoarding >= underWayMetres) return true;
            if (string.IsNullOrEmpty(currentRegionId) || openWaterRegionIds == null) return false;
            for (int i = 0; i < openWaterRegionIds.Length; i++)
                if (openWaterRegionIds[i] == currentRegionId) return true;
            return false;
        }

        /// <summary>
        /// The sea state's band (calm, breeze, rough) with hysteresis: a band is entered at its rising threshold
        /// and left only below its falling one, so a sea hovering at a threshold does not flicker the mix.
        /// <paramref name="current"/> below zero is "no band yet" (the first reading).
        /// </summary>
        public static int SeaBand(float seaState01, int current, float breezeFrom, float calmBelow,
                                  float roughFrom, float breezeBelow)
        {
            float s = Mathf.Clamp01(seaState01);
            switch (current)
            {
                case Calm:
                    return s >= roughFrom ? Rough : s >= breezeFrom ? Breeze : Calm;
                case Breeze:
                    return s >= roughFrom ? Rough : s < calmBelow ? Calm : Breeze;
                case Rough:
                    return s < calmBelow ? Calm : s < breezeBelow ? Breeze : Rough;
                default:
                    return s >= roughFrom ? Rough : s >= breezeFrom ? Breeze : Calm;
            }
        }

        /// <summary><see cref="SeaBand(float,int,float,float,float,float)"/> with a def's thresholds.</summary>
        public static int SeaBand(float seaState01, int current, ScoreThemeDef def)
            => def == null ? Calm : SeaBand(seaState01, current, def.BreezeFromSeaState, def.CalmBelowSeaState,
                                             def.RoughFromSeaState, def.BreezeBelowSeaState);

        /// <summary>
        /// Moves the mixes' gains one step toward <paramref name="target"/>: its gain rises by
        /// <paramref name="deltaSeconds"/> / <paramref name="blendSeconds"/>, and the others share what is left in
        /// their current proportions, so the gains always sum to 1 (the mixes share material: complementary
        /// gains keep it at one level). In place, allocation-free.
        /// </summary>
        public static void StepGains(float[] gains, int target, float deltaSeconds, float blendSeconds)
        {
            if (gains == null || gains.Length == 0 || target < 0 || target >= gains.Length) return;
            float step = blendSeconds > 0f ? Mathf.Max(0f, deltaSeconds) / blendSeconds : 1f;
            float t = Mathf.Clamp01(gains[target] + step);
            float others = 0f;
            for (int i = 0; i < gains.Length; i++) if (i != target) others += Mathf.Max(0f, gains[i]);
            float rest = 1f - t;
            for (int i = 0; i < gains.Length; i++)
            {
                if (i == target) continue;
                gains[i] = others > 0f ? Mathf.Max(0f, gains[i]) / others * rest : 0f;
            }
            gains[target] = others > 0f ? t : 1f;   // nothing else sounding: the target carries it all
        }

        /// <summary>One gain at 1 and the rest at 0.</summary>
        public static void SetGains(float[] gains, int target)
        {
            if (gains == null) return;
            for (int i = 0; i < gains.Length; i++) gains[i] = i == target ? 1f : 0f;
        }

        // ---- which tune leads, and how one hands over ------------------------------------------------------

        /// <summary>One tune at a time: the title on the title screen; else a place the player is in; else the
        /// sea; else the village.</summary>
        public static MusicLead PickLead(bool atTitle, bool hasTitle, bool inPlace, bool atSea, bool villageWanted)
        {
            if (atTitle) return hasTitle ? MusicLead.Title : MusicLead.None;
            if (inPlace) return MusicLead.Place;
            if (atSea) return MusicLead.Sea;
            return villageWanted ? MusicLead.Village : MusicLead.None;
        }

        /// <summary>True when the hand-over from <paramref name="from"/> to <paramref name="to"/> happens on a bar
        /// line: between two playing pieces of the score (they share the village's pulse). The title is never
        /// handed over on a bar: it fades out cleanly and the world's music starts on its own. The caller asks
        /// only when the lead has changed (two places side by side are both <see cref="MusicLead.Place"/>).</summary>
        public static bool OnBar(MusicLead from, MusicLead to)
            => from != MusicLead.None && to != MusicLead.None
               && from != MusicLead.Title && to != MusicLead.Title;

        /// <summary>True when the incoming tune enters at full level on its bar line with a short release of
        /// the outgoing one (a doorway: either side is a place). Village and sea hand over with their own
        /// fades from the bar line.</summary>
        public static bool AtFull(MusicLead from, MusicLead to)
            => OnBar(from, to) && (from == MusicLead.Place || to == MusicLead.Place);

        /// <summary>The audio-clock time the tunes giving way hold to, after the incoming tune's frame: its bar line
        /// (<paramref name="entryDsp"/>) once it is scheduled, and the later one if that was missed and scheduled
        /// again, so there is no gap. 0 is no hold.</summary>
        public static double HandOverHold(double holdUntilDsp, bool pending, bool wasPlaying, bool nowPlaying, double entryDsp)
        {
            if (!nowPlaying) return holdUntilDsp;
            if (!wasPlaying) return pending ? entryDsp : holdUntilDsp;
            return holdUntilDsp > 0d && entryDsp > holdUntilDsp ? entryDsp : holdUntilDsp;
        }

        // ---- stingers -------------------------------------------------------------------------------------

        /// <summary>True when a stinger may play: none within <paramref name="minGapSeconds"/>.</summary>
        public static bool StingerDue(double now, double last, float minGapSeconds) => now - last >= minGapSeconds;

        /// <summary>True for a big fish: its weight at least <paramref name="fromFraction"/> of the way up its
        /// species' range. A species with no range is never big.</summary>
        public static bool BigCatch(float weightKg, float minKg, float maxKg, float fromFraction)
        {
            if (!(maxKg > minKg)) return false;
            return (weightKg - minKg) / (maxKg - minKg) >= fromFraction;
        }

        /// <summary>True when stepping ashore earns the home stinger: in the home region, after a trip at least
        /// <paramref name="minTripGameMinutes"/> long that went at least the minimum distance out.</summary>
        public static bool HomeDue(string currentRegionId, string homeRegionId, double tripGameSeconds,
                                   float minTripGameMinutes, bool wentOut)
            => !string.IsNullOrEmpty(homeRegionId) && currentRegionId == homeRegionId && wentOut
               && tripGameSeconds >= minTripGameMinutes * SecondsPerMinute;

        private const double SecondsPerMinute = 60.0;   // a unit, not a tunable

        /// <summary>True when the sea worsened a band (not on the first reading).</summary>
        public static bool WeatherTurned(int before, int after) => before >= 0 && after > before;
    }
}
