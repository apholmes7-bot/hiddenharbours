using System;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>Earth heaped on a track. It climbs, may run level, and falls away again.</summary>
    [Serializable]
    public struct DirtMound
    {
        public string Name;
        [Tooltip("Where it begins to climb, metres along the track from the start.")]
        [Min(0f)] public float AtMetres;
        [Min(0.1f)] public float UpMetres;
        [Min(0f)] public float TopMetres;
        [Min(0.1f)] public float DownMetres;
        [Min(0f)] public float HeightMetres;
        [Tooltip("On: it ends in a lip that throws a machine up. Off: a round bump.")]
        public bool Lip;

        public float LengthMetres => UpMetres + TopMetres + DownMetres;

        private const float Foot = 0.4f;   // the share of a ramp that eases into its slope

        /// <summary>Height at <paramref name="into"/> metres past where it begins, in the middle of the track.</summary>
        public float HeightAt(float into)
        {
            if (into <= 0f || into >= LengthMetres) return 0f;
            if (into < UpMetres)
            {
                float t = into / UpMetres;
                if (!Lip) return HeightMetres * 0.5f * (1f - Mathf.Cos(t * Mathf.PI));
                float slope = 1f / (1f - Foot * 0.5f);
                return HeightMetres * (t < Foot ? slope * t * t / (2f * Foot) : slope * (t - Foot * 0.5f));
            }
            into -= UpMetres;
            if (into <= TopMetres) return HeightMetres;
            return HeightMetres * 0.5f * (1f + Mathf.Cos((into - TopMetres) / DownMetres * Mathf.PI));
        }
    }

    /// <summary>Ground that stands higher than the flat world says, for the machines that can leave it. Everybody else walks and
    /// drives across as if it were level.</summary>
    public interface IMoundGround
    {
        float HeightAt(Vector2 point);
    }

    /// <summary>The mounds of the region being stood in; none = level ground everywhere.</summary>
    public static class MoundGround
    {
        public static IMoundGround Current { get; private set; }
        public static void Set(IMoundGround ground) => Current = ground;
        public static void Clear(IMoundGround ground) { if (ReferenceEquals(Current, ground)) Current = null; }
        public static float HeightAt(Vector2 point) => Current != null ? Current.HeightAt(point) : 0f;
    }

    /// <summary>A loop's mounds, laid along its track.</summary>
    public sealed class DirtMounds : IMoundGround
    {
        private const float FlankMetres = 0.7f;   // how wide the sides are that run down to the level ground
        private readonly DirtTrack _track;
        private readonly DirtMound[] _mounds;

        public DirtMounds(DirtTrack track, DirtMound[] mounds) { _track = track; _mounds = mounds ?? Array.Empty<DirtMound>(); }

        public float HeightAt(Vector2 point) => _mounds.Length == 0 ? 0f : HeightAt(_track.Near(point));

        public float HeightAt(in DirtTrack.Place place)
        {
            float high = 0f;
            for (int i = 0; i < _mounds.Length; i++)
                high = Mathf.Max(high, _mounds[i].HeightAt(Mathf.Repeat(place.Along - _mounds[i].AtMetres, _track.LengthMetres)));
            if (high <= 0f) return 0f;
            return high * Mathf.SmoothStep(0f, 1f, (place.HalfWidth - Mathf.Abs(place.Across)) / FlankMetres);
        }
    }
}
