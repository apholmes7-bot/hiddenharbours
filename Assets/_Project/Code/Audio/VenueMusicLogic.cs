using UnityEngine;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// The venue music's decisions, pure so they are tested headless: how present it is from where the
    /// listener stands, how far the walls muffle it, how the fades move, and how far the song bus yields.
    /// <see cref="VenueMusicPlayer"/> only plays what this decides.
    /// </summary>
    public static class VenueMusicLogic
    {
        /// <summary>True when <paramref name="hour"/> lies in [from, until), over midnight when until is
        /// earlier. Equal ends are an empty window.</summary>
        public static bool InHours(float hour, float fromHour, float untilHour)
        {
            float h = RegionThemeLogic.WrapHour(hour);
            float from = RegionThemeLogic.WrapHour(fromHour), until = RegionThemeLogic.WrapHour(untilHour);
            return from <= until ? h >= from && h < until : h >= from || h < until;
        }

        /// <summary>True when the def lets its loop play at <paramref name="hour"/>: always for a def with no
        /// hours, and always when the hour is unknown (NaN: no clock), as before the hours existed.</summary>
        public static bool PlaysAt(VenueMusicDef def, float hour)
            => def != null && (!def.PlaysOnlyInHours || float.IsNaN(hour)
                               || InHours(hour, def.PlaysFromHour, def.PlaysUntilHour));

        /// <summary>1 out to <paramref name="fullMetres"/>, 0 from <paramref name="audibleMetres"/>, smooth
        /// between. With the two equal (or crossed) it is a hard edge at <paramref name="fullMetres"/>.</summary>
        public static float DistanceFalloff(float distance, float fullMetres, float audibleMetres)
        {
            if (distance <= fullMetres) return 1f;
            if (distance >= audibleMetres) return 0f;
            float t = (distance - fullMetres) / (audibleMetres - fullMetres);
            return 1f - Mathf.SmoothStep(0f, 1f, t);
        }

        /// <summary>A level in decibels as a linear gain (0 dB is 1).</summary>
        public static float DbToGain(float db) => Mathf.Pow(10f, db / 20f);

        /// <summary>The loop's gain in the room, as a fraction of the def's <see cref="VenueMusicDef.Volume"/>:
        /// its <see cref="VenueMusicDef.InsideTrimDb"/>, never above 1.</summary>
        public static float RoomGain(VenueMusicDef def) => def == null ? 0f : Mathf.Min(1f, DbToGain(def.InsideTrimDb));

        /// <summary>How present the loop is where the listener stands, 0..1: <paramref name="inside01"/> 1 is in
        /// the room (full), 0 is outside (the def's outside gain over distance), blended between as the player
        /// crosses the threshold. The song bus yields by this; the room's own trim is <see cref="RoomTrim"/>.</summary>
        public static float Placement(float inside01, float distance, VenueMusicDef def)
        {
            if (def == null) return 0f;
            float outside = def.OutsideGain * DistanceFalloff(distance, def.OutsideFullMetres, def.AudibleRadiusMetres);
            return Mathf.Lerp(outside, 1f, Mathf.Clamp01(inside01));
        }

        /// <summary>The room's trim on the source's level: 1 outside, <see cref="RoomGain"/> in the room, blended
        /// by <paramref name="inside01"/>. Outside the level is the def's OutsideGain of its Volume, untouched.</summary>
        public static float RoomTrim(float inside01, VenueMusicDef def)
            => def == null ? 1f : Mathf.Lerp(1f, RoomGain(def), Mathf.Clamp01(inside01));

        /// <summary>The low-pass cutoff for <paramref name="inside01"/>, blended in log frequency so the
        /// walls open evenly to the ear (a straight blend in Hz sounds like a jump at the end).</summary>
        public static float CutoffHz(float inside01, float outsideHz, float insideHz)
        {
            float lo = Mathf.Log(Mathf.Max(10f, outsideHz));
            float hi = Mathf.Log(Mathf.Max(10f, insideHz));
            return Mathf.Exp(Mathf.Lerp(lo, hi, Mathf.Clamp01(inside01)));
        }

        /// <summary>The stereo pan that places the loop at the venue when heard from outside, -1 (left) .. 1
        /// (right): the venue's side of the listener (<paramref name="venue"/> minus <paramref name="listener"/>
        /// across the screen) over the distance, never nearer than <paramref name="nearMetres"/> so it narrows to
        /// centre close by; scaled by <paramref name="width"/>, and centred as <paramref name="inside01"/> reaches 1.</summary>
        public static float Pan(Vector2 listener, Vector2 venue, float inside01, float width, float nearMetres)
        {
            float dx = venue.x - listener.x;
            float dist = Vector2.Distance(listener, venue);
            if (float.IsNaN(dx) || float.IsInfinity(dist)) return 0f;
            float side = dx / Mathf.Max(dist, Mathf.Max(nearMetres, 1e-3f));
            return Mathf.Clamp(side * Mathf.Clamp01(width) * (1f - Mathf.Clamp01(inside01)), -1f, 1f);
        }

        /// <summary>One step of the conversation dip toward 1 (a conversation is open) over
        /// <paramref name="attackSeconds"/>, or back toward 0 over <paramref name="releaseSeconds"/>.</summary>
        public static float StepTalk(float talk01, bool talking, float deltaSeconds, float attackSeconds, float releaseSeconds)
            => StepFade(talk01, talking, deltaSeconds, attackSeconds, releaseSeconds);

        /// <summary>The level multiplier of the conversation dip: 1 with none, the def's dip at full.</summary>
        public static float TalkGain(float talk01, float duckDb) => Mathf.Lerp(1f, Mathf.Min(1f, DbToGain(duckDb)), Mathf.Clamp01(talk01));

        /// <summary>One step of the start/stop fade: up toward 1 over <paramref name="fadeInSeconds"/> while
        /// the music is wanted, down toward 0 over <paramref name="fadeOutSeconds"/> while it is not.</summary>
        public static float StepFade(float level, bool wanted, float deltaSeconds, float fadeInSeconds, float fadeOutSeconds)
        {
            float seconds = wanted ? fadeInSeconds : fadeOutSeconds;
            float rate = seconds > 0f ? deltaSeconds / seconds : 1f;
            return Mathf.MoveTowards(level, wanted ? 1f : 0f, Mathf.Max(0f, rate));
        }

        /// <summary>One step of the inside blend toward 1 (in the room) or 0 (outside). Also the blend the
        /// exterior ambience ducks by under a roof.</summary>
        public static float StepInside(float inside01, bool inside, float deltaSeconds, float blendSeconds)
        {
            float rate = blendSeconds > 0f ? deltaSeconds / blendSeconds : 1f;
            return Mathf.MoveTowards(inside01, inside ? 1f : 0f, Mathf.Max(0f, rate));
        }

        /// <summary>The venue's presence: its start/stop fade times where the listener stands, 0..1.</summary>
        public static float Presence(float fade01, float placement01) => Mathf.Clamp01(fade01) * Mathf.Clamp01(placement01);

        /// <summary>The source's volume: the music bus, its cue duck, the def's level and the presence.</summary>
        public static float SourceVolume(float musicBus, float presence01, float defVolume)
            => Mathf.Clamp01(musicBus) * Mathf.Clamp01(defVolume) * Mathf.Clamp01(presence01);

        /// <summary>What the song bus is multiplied by while the venue is heard: it yields by
        /// <paramref name="yield"/> at full presence, less as the venue fades.</summary>
        public static float SongBusGain(float presence01, float yield)
            => 1f - Mathf.Clamp01(presence01) * Mathf.Clamp01(yield);

        /// <summary>True when the loop should be started now: wanted and not yet playing.</summary>
        public static bool ShouldStart(bool wanted, bool playing) => wanted && !playing;

        /// <summary>True when the loop should be stopped now: not wanted and faded all the way out.</summary>
        public static bool ShouldStop(bool wanted, bool playing, float fade01) => !wanted && playing && fade01 <= 0f;
    }
}
