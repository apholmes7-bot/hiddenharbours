using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Audio
{
    /// <summary>
    /// How a venue's hearth is heard (rule 6), owner-editable on the clip set (block <c>Hearth</c>). A quiet
    /// fire loop at the hearth, heard only inside the venue's room, louder near the stone and fading across the
    /// floor, under the band and the talk. It burns exactly while the venue's evening is on: the venue's own
    /// <see cref="IMusicVenue.MusicWanted"/>, which for the St Peters tavern is its lamps being lit, and the
    /// hearth's light is one of those lamps (the content test holds both).
    ///
    /// <para>Attached through the venue contract (Core's <see cref="MusicVenues"/>), so the venue's prefab is
    /// not touched: where the hearth stands is this offset from the venue's position, which a content test
    /// checks against the hearth light in the prefab.</para>
    /// </summary>
    [Serializable]
    public sealed class HearthAudioTuning
    {
        [Tooltip("The venue whose hearth this is (an IMusicVenue's VenueId).")]
        public string VenueId = "tavern.st_peters";

        [Tooltip("Where the hearth stands, metres from the venue's position (the tavern's root): the hearth " +
                 "light's own place in the barroom.")]
        public Vector2 OffsetMetres = new Vector2(-4.95f, 1.2f);

        [Header("Level (on the ambience bus; the cue duck applies)")]
        [Tooltip("The fire at the stone. The loop is cut to about -26 LUFS (the listening desk's balance put it 4.5 dB " +
                 "over its first cut, in the file, as this gain could not go past 1) with its roar taken out and its " +
                 "crackle lifted, so the crackle is heard between the band's phrases.")]
        [Range(0f, 1f)] public float Gain = 0.9f;

        [Tooltip("Full level within this many metres of the hearth...")]
        [Min(0f)] public float FullMetres = 2.5f;

        [Tooltip("...falling to FarGain by this many (the room's far end).")]
        [Min(0f)] public float FarMetres = 10f;

        [Tooltip("The fire's level across the room, as a share of its level at the stone.")]
        [Range(0f, 1f)] public float FarGain = 0.3f;

        [Tooltip("The widest pan (0..1) toward the hearth's side of the room.")]
        [Range(0f, 1f)] public float PanWidth = 0.4f;

        [Tooltip("Pan narrows to centre within this many metres of the hearth.")]
        [Min(0f)] public float PanNearMetres = 2f;

        [Header("Fades")]
        [Tooltip("Seconds to come up as the evening begins (the lamps and the fire lit).")]
        [Min(0f)] public float FadeInSeconds = 3f;

        [Tooltip("Seconds to die away when the evening ends.")]
        [Min(0f)] public float FadeOutSeconds = 4f;

        [Tooltip("Seconds to blend as the player steps in or out of the room (the band's own blend).")]
        [Min(0f)] public float InsideBlendSeconds = 0.6f;

        [Tooltip("Dip (dB) while a conversation is open on screen, as the band dips.")]
        public float TalkDuckDb = -6f;

        [Min(0f)] public float TalkDuckAttackSeconds = 0.3f;
        [Min(0f)] public float TalkDuckReleaseSeconds = 1f;

        public static HearthAudioTuning Default => new HearthAudioTuning();
    }

    /// <summary>The hearth's decisions, pure so they are tested headless.</summary>
    public static class HearthAudioLogic
    {
        /// <summary>Where the hearth stands for a venue at <paramref name="venue"/>.</summary>
        public static Vector2 HearthAt(Vector2 venue, HearthAudioTuning t) => venue + t.OffsetMetres;

        /// <summary>The fire's placement in the room: 1 at the stone, <c>FarGain</c> across the room.</summary>
        public static float Placement(float distance, HearthAudioTuning t)
            => Mathf.Lerp(Mathf.Clamp01(t.FarGain), 1f, VenueMusicLogic.DistanceFalloff(distance, t.FullMetres, Mathf.Max(t.FullMetres, t.FarMetres)));

        /// <summary>The source's volume: bus x gain x lit fade x inside blend x placement x talk dip.</summary>
        public static float Volume(float bus, float fade01, float inside01, float placement, float talk01, HearthAudioTuning t)
            => Mathf.Clamp01(bus) * Mathf.Clamp01(t.Gain) * Mathf.Clamp01(fade01) * Mathf.Clamp01(inside01)
               * Mathf.Clamp01(placement) * VenueMusicLogic.TalkGain(talk01, t.TalkDuckDb);
    }

    /// <summary>
    /// <b>The hearth's fire.</b> One looping source made once by the <see cref="AudioDirector"/>: started when
    /// the venue's evening begins and the player is in the room, stopped once it has faded away.
    /// </summary>
    public sealed class HearthPlayer
    {
        private readonly HearthAudioTuning _t;
        private readonly AudioSource _src;
        private float _fade01, _inside01, _talk01;

        public HearthPlayer(HearthAudioTuning tuning, AudioSource source)
        {
            _t = tuning ?? new HearthAudioTuning();
            _src = source;
        }

        public HearthAudioTuning Tuning => _t;

        /// <summary>The lit fade, 0..1 (tests and captures).</summary>
        public float Fade => _fade01;

        /// <summary>The inside blend, 0..1.</summary>
        public float Inside => _inside01;

        /// <summary>True while the loop is playing.</summary>
        public bool Playing => _src != null && _src.isPlaying;

        /// <summary>One frame. <paramref name="venue"/> may be null (its region is not loaded).</summary>
        public void Tick(IMusicVenue venue, Vector2 listener, float deltaSeconds, float bus, bool talking)
        {
            if (_src == null || _src.clip == null) return;
            bool lit = venue != null && venue.MusicWanted;
            bool inside = venue != null && venue.ListenerInside;
            _fade01 = VenueMusicLogic.StepFade(_fade01, lit, deltaSeconds, _t.FadeInSeconds, _t.FadeOutSeconds);
            _inside01 = VenueMusicLogic.StepInside(_inside01, inside, deltaSeconds, _t.InsideBlendSeconds);
            _talk01 = VenueMusicLogic.StepTalk(_talk01, talking, deltaSeconds, _t.TalkDuckAttackSeconds, _t.TalkDuckReleaseSeconds);

            Vector2 hearth = venue != null ? HearthAudioLogic.HearthAt(venue.Position, _t) : listener;
            float placement = HearthAudioLogic.Placement(Vector2.Distance(listener, hearth), _t);
            float v = HearthAudioLogic.Volume(bus, _fade01, _inside01, placement, _talk01, _t);
            _src.volume = v;
            _src.panStereo = VenueMusicLogic.Pan(listener, hearth, 0f, _t.PanWidth, _t.PanNearMetres);
            if (v > 0f && !_src.isPlaying) _src.Play();
            else if (v <= 0f && _src.isPlaying) _src.Stop();
        }
    }
}
