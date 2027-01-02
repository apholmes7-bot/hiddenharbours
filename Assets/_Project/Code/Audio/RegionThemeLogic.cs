using System;
using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// The region theme's decisions, pure so they are tested headless: which mix fits the hour, where the one
    /// playhead is, which bar line the next change lands on, the crossfade, and when the theme is wanted.
    /// <see cref="RegionThemePlayer"/> only plays what this decides.
    ///
    /// <para><b>The playhead is a function of the audio clock</b>: frame = floor(dspSeconds x sampleRate)
    /// wrapped into the loop. It keeps advancing while the theme is silent or stopped, so walking back out of
    /// the tavern lands on the running position, and it needs nothing saved. Presentation only (rule 5): no
    /// simulation reads it.</para>
    /// </summary>
    public static class RegionThemeLogic
    {
        private const float HoursPerDay = 24f;
        private const float MinutesPerHour = 60f;

        // ---- which mix --------------------------------------------------------------------------------

        /// <summary><paramref name="hour"/> wrapped into 0..24.</summary>
        public static float WrapHour(float hour)
        {
            float h = hour % HoursPerDay;
            return h < 0f ? h + HoursPerDay : h;
        }

        /// <summary>The clock hour <paramref name="offsetMinutes"/> after <paramref name="anchorHour"/>, 0..24.</summary>
        public static float StartHour(float anchorHour, float offsetMinutes) => WrapHour(anchorHour + offsetMinutes / MinutesPerHour);

        /// <summary>The mix for <paramref name="hour"/> given the four start hours (each 0..24, in the day's
        /// cyclic order). The state whose start was most recent wins; at a start hour exactly, that state has
        /// begun. Night runs over midnight into dawn.</summary>
        public static ThemeState StateAt(float hour, float dawnStart, float dayStart, float duskStart, float nightStart)
        {
            float h = WrapHour(hour);
            ThemeState best = ThemeState.Night;
            float bestAgo = float.MaxValue;
            Consider(h, dawnStart, ThemeState.Dawn, ref best, ref bestAgo);
            Consider(h, dayStart, ThemeState.Day, ref best, ref bestAgo);
            Consider(h, duskStart, ThemeState.Dusk, ref best, ref bestAgo);
            Consider(h, nightStart, ThemeState.Night, ref best, ref bestAgo);
            return best;
        }

        private static void Consider(float hour, float start, ThemeState state, ref ThemeState best, ref float bestAgo)
        {
            float ago = WrapHour(hour - WrapHour(start));
            if (ago < bestAgo) { bestAgo = ago; best = state; }
        }

        /// <summary>The mix for <paramref name="hour"/> from the sky's sunrise and sunset hours and the def's
        /// offsets (the same hours the lighting reads, <c>DaylightHours</c>).</summary>
        public static ThemeState StateAt(float hour, float sunriseHour, float sunsetHour, RegionThemeDef def)
        {
            if (def == null) return ThemeState.Day;
            return StateAt(hour,
                StartHour(sunriseHour, def.DawnFromSunriseMinutes),
                StartHour(sunriseHour, def.DayFromSunriseMinutes),
                StartHour(sunsetHour, def.DuskFromSunsetMinutes),
                StartHour(sunsetHour, def.NightFromSunsetMinutes));
        }

        // ---- the one playhead ---------------------------------------------------------------------------

        // A thousandth of a frame: absorbs the rounding of frame / rate * rate (about 1e-6 of a frame after
        // ten hours of audio clock), so the time of a frame reads back as that same frame. A numeric
        // tolerance, not a tunable.
        private const double FrameRoundingTolerance = 1e-3;

        /// <summary>Frames of the theme's timeline since the audio clock's zero.
        /// <c>AbsoluteFrame(DspAtFrame(n)) == n</c> for every frame.</summary>
        public static long AbsoluteFrame(double dspSeconds, int sampleRate)
            => sampleRate > 0 ? (long)Math.Floor(dspSeconds * sampleRate + FrameRoundingTolerance) : 0L;

        /// <summary>The audio-clock time at which <paramref name="absoluteFrame"/> plays.</summary>
        public static double DspAtFrame(long absoluteFrame, int sampleRate)
            => sampleRate > 0 ? absoluteFrame / (double)sampleRate : 0.0;

        /// <summary><paramref name="absoluteFrame"/> wrapped into the loop, 0..loopFrames-1.</summary>
        public static long LoopFrame(long absoluteFrame, long loopFrames)
        {
            if (loopFrames <= 0) return 0L;
            long m = absoluteFrame % loopFrames;
            return m < 0 ? m + loopFrames : m;
        }

        /// <summary>
        /// Frames from <paramref name="loopFrame"/> to the nearest bar line at least
        /// <paramref name="leadFrames"/> ahead, wrapping past the loop's end to bar 1 of the next pass.
        /// <paramref name="barIndex"/> is that bar line's index in <paramref name="bars"/>. With no bars the
        /// loop's top is the only bar line. A bar line exactly at <paramref name="loopFrame"/> counts when the
        /// lead is zero.
        /// </summary>
        public static long FramesToNextBar(long loopFrame, int[] bars, long loopFrames, long leadFrames, out int barIndex)
        {
            barIndex = 0;
            if (loopFrames <= 0) return 0L;
            long lead = Math.Max(0L, Math.Min(leadFrames, loopFrames - 1));
            long f = LoopFrame(loopFrame, loopFrames);
            if (bars == null || bars.Length == 0)
            {
                long d0 = LoopFrame(-f, loopFrames);
                return d0 < lead ? d0 + loopFrames : d0;
            }
            long best = long.MaxValue;
            for (int i = 0; i < bars.Length; i++)
            {
                long d = LoopFrame(bars[i] - f, loopFrames);
                if (d < lead) d += loopFrames;
                if (d < best) { best = d; barIndex = i; }
            }
            return best;
        }

        /// <summary>The absolute frame of the next bar line at least <paramref name="leadFrames"/> after
        /// <paramref name="absoluteFrame"/>: where a change of mix lands.</summary>
        public static long NextBarAbsolute(long absoluteFrame, int[] bars, long loopFrames, long leadFrames, out int barIndex)
            => absoluteFrame + FramesToNextBar(LoopFrame(absoluteFrame, loopFrames), bars, loopFrames, leadFrames, out barIndex);

        // ---- did a scheduled start sound in time --------------------------------------------------------

        // In device buffers, numeric tolerances and not tunables. The audio clock and a source's position both move a
        // buffer at a time; on a slow machine the position has been read two buffers behind with the sound in time.
        private const double BuffersApart = 1.5;
        private const double BuffersApartAtMost = 4.0;

        /// <summary>
        /// How a scheduled start went. <paramref name="due"/> is the seconds since its time, <paramref name="behind"/>
        /// how far the position is behind the clock (+) or ahead (-), <paramref name="moved"/> whether it has left the
        /// first sample. <paramref name="handedOver"/>: the frame that scheduled it ended before its time, so it cannot
        /// have been missed and a position read a little behind is only the reading; what is left is a clip still
        /// loading. Without it the frame outran the lead, and the same reading is a miss.
        /// </summary>
        public static VoiceStart JudgeStart(double due, bool playing, bool moved, double behind, bool handedOver, double bufferSeconds)
        {
            if (due <= 0d) return VoiceStart.Waiting;
            double slack = (handedOver ? BuffersApartAtMost : BuffersApart) * bufferSeconds;
            if ((playing ? behind : due) > slack) return VoiceStart.Late;
            return playing && moved && behind >= -slack ? VoiceStart.OnTime : VoiceStart.Waiting;
        }

        // ---- the change of mix --------------------------------------------------------------------------

        /// <summary>0 before the bar line, rising to 1 over the crossfade after it. With no crossfade it is a
        /// cut: 0 before, 1 from the bar line on.</summary>
        public static float SwitchProgress(double dspNow, double switchDsp, float crossfadeSeconds)
        {
            if (dspNow < switchDsp) return 0f;
            if (crossfadeSeconds <= 0f) return 1f;
            return Mathf.Clamp01((float)((dspNow - switchDsp) / crossfadeSeconds));
        }

        /// <summary>The incoming mix's equal-power gain at crossfade progress <paramref name="x"/>.</summary>
        public static float EqualPowerIn(float x) => Mathf.Sin(Mathf.Clamp01(x) * Mathf.PI * 0.5f);

        /// <summary>The outgoing mix's equal-power gain at crossfade progress <paramref name="x"/>.</summary>
        public static float EqualPowerOut(float x) => Mathf.Cos(Mathf.Clamp01(x) * Mathf.PI * 0.5f);

        // ---- when it is heard ---------------------------------------------------------------------------

        /// <summary>True while the theme should be playing: the player is in its region, and not aboard and
        /// <paramref name="underWayMetres"/> or more from where he stepped aboard.</summary>
        public static bool Wanted(string currentRegionId, string themeRegionId, bool onBoat,
                                  float metresFromBoarding, float underWayMetres)
        {
            if (string.IsNullOrEmpty(themeRegionId) || currentRegionId != themeRegionId) return false;
            return !(onBoat && metresFromBoarding >= underWayMetres);
        }

        /// <summary>The level where the player stands: 1 outdoors, the def's indoor gain under a roof,
        /// blended by <paramref name="indoors01"/>.</summary>
        public static float Placement(float indoors01, float indoorsGain)
            => Mathf.Lerp(1f, Mathf.Clamp01(indoorsGain), Mathf.Clamp01(indoors01));

        /// <summary>How much of the theme is heard, 0..1: its fade, where the player stands, and what is left
        /// after a venue's own music takes over (<paramref name="venueYield"/> 1 = the venue has it all).</summary>
        public static float Audible(float fade01, float placement01, float venueYield)
            => Mathf.Clamp01(fade01) * Mathf.Clamp01(placement01) * (1f - Mathf.Clamp01(venueYield));

        /// <summary>True when the voices should be started now: wanted, not playing, and not wholly given
        /// way to a venue.</summary>
        public static bool ShouldStart(bool wanted, bool playing, float venueYield)
            => wanted && !playing && venueYield < 1f;

        /// <summary>True when the voices should be stopped now: faded all the way out while unwanted, or a
        /// venue's music has taken over completely. The playhead runs on regardless.</summary>
        public static bool ShouldStop(bool wanted, bool playing, float fade01, float venueYield)
            => playing && ((!wanted && fade01 <= 0f) || venueYield >= 1f);

        /// <summary>True while an unwanted theme is still held at its level because the tune taking over has
        /// not reached its bar line yet (<paramref name="holdUntilDsp"/>, the audio-clock time it does).</summary>
        public static bool Held(bool wanted, double dspNow, double holdUntilDsp) => !wanted && dspNow < holdUntilDsp;

        /// <summary>A voice's volume: the music bus, the def's level, how much is heard, and its crossfade gain.</summary>
        public static float VoiceVolume(float musicBus, float defVolume, float audible01, float crossfadeGain)
            => Mathf.Clamp01(musicBus) * Mathf.Clamp01(defVolume) * Mathf.Clamp01(audible01) * Mathf.Clamp01(crossfadeGain);
    }
}
