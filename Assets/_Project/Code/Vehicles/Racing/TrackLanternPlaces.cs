using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>Where a track has lanterns while it is raced on.</summary>
    [Serializable]
    public struct TrackLanternLook
    {
        [Tooltip("Off: none are ever put out.")]
        public bool Out;
        [Tooltip("How far outside the edge each one stands.")]
        [Min(0f)] public float OffMetres;
        [Tooltip("A mound this high has one on each side of its top. Lower ones next to each other are a row, with a pair at each end.")]
        [Min(0f)] public float RampHeightMetres;
        [Tooltip("Mounds no further apart than this are one row.")]
        [Min(0f)] public float RowMetres;
        [Tooltip("A bend tighter than this has them along its outside.")]
        [Min(0f)] public float BendBelowRadiusMetres;
        [Tooltip("And no further apart than this.")]
        [Min(1f)] public float BendStepMetres;
        [Tooltip("None stands closer than this to another, or to the sign, which has its own.")]
        [Min(0f)] public float ApartMetres;
    }

    /// <summary>Works out a track's lanterns from its mounds and bends, so that they move when it does.</summary>
    public static class TrackLanternPlaces
    {
        private const float LookMetres = 0.5f;

        public static List<Vector2> Of(DirtLoopDef loop, DirtTrack track, TrackWalls walls)
        {
            TrackLanternLook look = loop.Lanterns;
            var places = new List<Vector2>();
            void Stand(float along, float side)
            {
                DirtTrack.Place place = track.At(along);
                Vector2 at = place.Middle + place.Left * (side * (walls.EdgeAt(in place, side) + look.OffMetres));
                DirtTrack.Place nearest = track.Near(at);
                if (Mathf.Abs(nearest.Across) < nearest.HalfWidth + look.OffMetres) return;      // the inside of a hairpin is another part of the track
                if ((loop.SignPlace - at).magnitude < look.ApartMetres) return;
                foreach (Vector2 other in places) if ((other - at).magnitude < look.ApartMetres) return;
                places.Add(at);
            }
            void Pair(float along) { Stand(along, 1f); Stand(along, -1f); }

            for (int i = 0; i < loop.Mounds.Length; i++)
            {
                if (loop.Mounds[i].HeightMetres >= look.RampHeightMetres) { Pair(loop.Mounds[i].AtMetres); continue; }
                int last = i;
                while (last + 1 < loop.Mounds.Length && loop.Mounds[last + 1].HeightMetres < look.RampHeightMetres
                    && loop.Mounds[last + 1].AtMetres - loop.Mounds[last].AtMetres <= look.RowMetres) last++;
                Pair(loop.Mounds[i].AtMetres);
                if (last > i) Pair(loop.Mounds[last].AtMetres);
                i = last;
            }

            // Bends, from a place that is not in one.
            int steps = Mathf.FloorToInt(track.LengthMetres / LookMetres), first = 0;
            float Tight(int step) => track.At(Mathf.Repeat(step * LookMetres, track.LengthMetres)).Bend * look.BendBelowRadiusMetres;
            while (first < steps && Mathf.Abs(Tight(first)) > 1f) first++;
            for (int i = first; i < first + steps; i++)
            {
                float bend = Tight(i);
                if (Mathf.Abs(bend) <= 1f) continue;
                int from = i;
                while (i + 1 < first + steps && Tight(i + 1) * Mathf.Sign(bend) > 1f) i++;
                float length = (i - from) * LookMetres;
                int count = Mathf.Max(1, Mathf.CeilToInt(length / look.BendStepMetres));
                for (int k = 0; k < count; k++) Stand(from * LookMetres + length * (k + 0.5f) / count, -Mathf.Sign(bend));
            }
            return places;
        }
    }
}
