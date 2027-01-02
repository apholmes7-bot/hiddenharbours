using System;
using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>Where somebody put ashore stands</b>: her own landing when it is free, else the nearest free spot on the
    /// same quay. Dry planks or ground at the landing's height, nobody and nothing on it, and not a ladder's top.
    /// </summary>
    public static class QuaySpot
    {
        private const float StepMetres = 0.6f;       // ring to ring, a little more than a person is wide
        private const int Directions = 16;
        private const float RoomMetres = 0.3f;       // half a person's width
        private const float HeightMetres = 0.6f;     // further up or down is another level: the beach below, a roof
        private const float LadderMetres = 0.5f;

        private static readonly List<Collider2D> Hits = new List<Collider2D>();

        /// <summary>The nearest good spot to <paramref name="landing"/>, itself first. False leaves
        /// <paramref name="spot"/> on the landing: her own planks are still better than her deck or the water.</summary>
        public static bool TryFind(Vector2 landing, float searchMetres, Func<Vector2, bool> good, out Vector2 spot)
        {
            spot = landing;
            if (good(landing)) return true;
            for (float r = StepMetres; r <= searchMetres; r += StepMetres)
                for (int i = 0; i < Directions; i++)
                {
                    float a = i * 2f * Mathf.PI / Directions;
                    Vector2 at = landing + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    if (!good(at)) continue;
                    spot = at;
                    return true;
                }
            return false;
        }

        /// <summary>Good in the live world for <paramref name="who"/>.</summary>
        public static bool IsGood(Vector2 at, Vector2 landing, Transform who)
        {
            if (StandableSurfaces.OnFootDepthNow(at) > 0f) return false;
            if (Mathf.Abs(Height(at) - Height(landing)) > HeightMetres) return false;
            if (at != landing)
                foreach (IBoardingLadder ladder in BoardingLadders.Active)
                    if ((ladder.WorldPosition - at).sqrMagnitude < LadderMetres * LadderMetres) return false;
            return IsFree(at, who);
        }

        private static bool IsFree(Vector2 at, Transform who)
        {
            Physics2D.OverlapCircle(at, RoomMetres, new ContactFilter2D { useTriggers = false }, Hits);
            for (int i = 0; i < Hits.Count; i++)
                if (Hits[i] != null && (who == null || !Hits[i].transform.IsChildOf(who))) return false;
            IReadOnlyList<IInteractable> all = Interactables.Active;   // people to talk to and things lying about
            for (int i = 0; i < all.Count; i++)
                if (all[i] is Component c && c != null && (who == null || !c.transform.IsChildOf(who)) &&
                    (all[i] is ICarriable || all[i] is World.Interactable) &&
                    ((Vector2)c.transform.position - at).sqrMagnitude < 4f * RoomMetres * RoomMetres) return false;
            return true;
        }

        private static float Height(Vector2 at)
            => GameServices.TidalTerrain is { } terrain ? StandableSurfaces.StandingElevationNow(terrain.ElevationAt(at), at) : 0f;
    }
}
