using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// How a sea breaks on what stands or floats in it, and how high it is thrown. Presentation only: read by the
    /// spray (Art's <c>GaleSpray</c>), never by the sea, the tide or a boat. Editable in GameConfig.
    /// </summary>
    [Serializable]
    public struct SplashSettings
    {
        [Tooltip("How high a sea is thrown up a sheer wall for every metre its crest stands above the still level there, as drawn.")]
        [Min(0f)] public float ThrowPerCrest;
        [Tooltip("And for how fast the surface came up under it: this many times that speed's own head, v x v / g. A steep sea " +
                 "is thrown high, a slow old swell of the same height only laps.")]
        [Min(0f)] public float ThrowPerQuick;
        [Tooltip("The highest anything is ever thrown, in metres.")]
        [Min(0f)] public float HighestThrow;

        [Header("What each kind throws, as a share of a sheer wall")]
        [Range(0f, 1f)] public float OffAPost;
        [Range(0f, 1f)] public float OffAShore;
        [Range(0f, 1f)] public float OffARock;
        [Range(0f, 1f)] public float OffABuoy;
        [Range(0f, 1f)] public float OffAHull;
        [Tooltip("A hull's near side throws no higher than this share of her beam, so her deck is never hidden.")]
        [Range(0f, 1f)] public float HullNearSidePerBeam;
        [Tooltip("At her bow, how many times higher than that: there it comes up over the rail and blows aft.")]
        [Min(1f)] public float BowTimesSide;
        [Tooltip("The highest a buoy throws, in metres.")]
        [Min(0f)] public float HighestOffABuoy;

        [Tooltip("How long what comes over an edge lies on the planks, in seconds.")]
        [Min(0f)] public float LiesOnDeckSeconds;
        [Tooltip("How much of the gale spray's own faint light in the dark (GaleLook, WetInTheDark) a splash keeps: at night it " +
                 "is no brighter than the water it came out of. 1 = as much as the driven spray.")]
        [Range(0f, 1f)] public float InTheDark;
        [Tooltip("The brightest it is ever seen under a lamp at night, as a share of what it is by day. More, and it reads as sparks.")]
        [Range(0f, 1f)] public float BrightestByALamp;
        [Tooltip("Its lightest colour where no sea tells its own. In the game it is always the foam of the sea that is drawn.")]
        public Color Foam;

        [Tooltip("The decks that stand on piles, and where their piles are, measured from their own pictures.")]
        public PileRow[] Piles;
        [Tooltip("Things in the water known by the start of their object's name, for what no other source tells of.")]
        public string[] ThingNames;

        /// <summary>The defaults, made once: what is read each frame while no config is there.</summary>
        public static readonly SplashSettings Usual = Default;

        public static SplashSettings Default => new SplashSettings
        {
            ThrowPerCrest = 1f, ThrowPerQuick = 3.6f, HighestThrow = 7f,
            OffAPost = 1f, OffAShore = 0.3f, OffARock = 1f, OffABuoy = 0.5f, OffAHull = 0.8f,
            HullNearSidePerBeam = 0.45f, HighestOffABuoy = 1.4f,
            LiesOnDeckSeconds = 1.8f, InTheDark = 0.35f, BrightestByALamp = 0.55f,
            Foam = new Color(0.92f, 0.97f, 1f, 1f), BowTimesSide = 2.6f,
            Piles = new[]
            {
                new PileRow { SurfaceId = "wharf.st_peters", FirstX = 0f, PitchX = 3.05f, PitchY = 1.96f, Radius = 0.16f },
                new PileRow { SurfaceId = "structure.nmc_yard_pier_w.walk", FirstX = 0.42f, PitchX = 1.78f, PitchY = 1.96f, Radius = 0.14f },
                new PileRow { SurfaceId = "structure.nmc_yard_pier_e.walk", FirstX = 0.42f, PitchX = 1.78f, PitchY = 1.96f, Radius = 0.14f },
                new PileRow { SurfaceId = "dock.cmb_main_pier", FirstX = 0.35f, PitchX = 2.3f, PitchY = 3.1f, Radius = 0.16f },
            },
            ThingNames = new[] { "Rock", "CmbShore_SwimBuoy", "prop.nmc_bar_stake" },
        };

        /// <summary>The pile row of a deck, or the usual one where a deck is on piles and none was measured.</summary>
        public PileRow PilesOf(string surfaceId)
        {
            if (Piles != null)
                for (int i = 0; i < Piles.Length; i++) if (Piles[i].SurfaceId == surfaceId) return Piles[i];
            return new PileRow { SurfaceId = surfaceId, FirstX = 0.2f, PitchX = 3.05f, PitchY = 1.96f, Radius = 0.16f };
        }

        public bool HasPiles(string surfaceId)
        {
            if (Piles != null)
                for (int i = 0; i < Piles.Length; i++) if (Piles[i].SurfaceId == surfaceId) return true;
            return false;
        }
    }

    /// <summary>Where the piles under one deck stand, from its footprint's west and south edges.</summary>
    [Serializable]
    public struct PileRow
    {
        public string SurfaceId;
        [Tooltip("The first pile east of the deck's west edge, in metres.")] public float FirstX;
        [Tooltip("From one pile to the next, going east.")] [Min(0.2f)] public float PitchX;
        [Tooltip("From one pile to the next, going north, as drawn.")] [Min(0.2f)] public float PitchY;
        [Tooltip("Half a pile's width.")] [Min(0.02f)] public float Radius;

        /// <summary>The pile nearest to a place on a deck's edge: along the edge it lies on, never off its ends.</summary>
        public Vector2 Nearest(Rect deck, Vector2 edge, Vector2 inward)
        {
            if (Mathf.Abs(inward.y) >= Mathf.Abs(inward.x))
                return new Vector2(On(edge.x, deck.xMin + FirstX, PitchX, deck.xMax), edge.y);
            return new Vector2(edge.x, On(edge.y, deck.yMin, PitchY, deck.yMax));
        }

        private static float On(float at, float first, float pitch, float last)
        {
            float step = Mathf.Max(0.2f, pitch);
            int most = Mathf.Max(0, Mathf.FloorToInt((last - first) / step + 0.001f));
            return first + step * Mathf.Clamp(Mathf.RoundToInt((at - first) / step), 0, most);
        }
    }

    /// <summary>The rule of a sea thrown up something: pure, so the whole tide can be walked in a test.</summary>
    public static class SplashMath
    {
        private const float Gravity = 9.81f;

        /// <summary>How high above the water a sea is thrown, in metres, from that sea alone: how high its crest stands there
        /// and how fast the surface came up (metres a second), both as drawn; times what the thing struck makes of it.
        /// No wave, no throw, whatever the wind.</summary>
        public static float Throw(in SplashSettings s, float crestMetres, float quick, float share)
        {
            float up = s.ThrowPerCrest * Mathf.Max(0f, crestMetres) + s.ThrowPerQuick * Mathf.Max(0f, quick) * Mathf.Max(0f, quick) / Gravity;
            return Mathf.Min(s.HighestThrow, up * Mathf.Max(0f, share));
        }

        /// <summary>How far the edge stands above the water: by its height, or by its picture where that is drawn
        /// taller. What is thrown no higher than this never comes over.</summary>
        public static float Freeboard(float deckElevation, float level, float drawnLipY, float drawnWaterY) =>
            Mathf.Max(Mathf.Max(0f, deckElevation - level), (drawnLipY - drawnWaterY) / IsoGround.HeightScale);   // of three at once it makes an array
    }

    /// <summary>
    /// What a deck a sea can break on tells of itself: whether the sea runs under it, and where its edge and the water
    /// below that edge are DRAWN. Presentation only; walking never asks.
    /// </summary>
    public interface IStruckDeck
    {
        string Id { get; }
        /// <summary>The world rectangle it lies in.</summary>
        Rect Extent { get; }
        /// <summary>It stands on piles and the sea runs under it. A crib, a quay and a float do not.</summary>
        bool OnPiles { get; }
        /// <summary>The world Y its edge is drawn at, at a plan point of that edge.</summary>
        float DrawnEdgeY(Vector2 edge);
        /// <summary>The world Y the water is drawn at below that point of the edge.</summary>
        float DrawnWaterY(Vector2 edge, float level);
    }

    /// <summary>Something round afloat that a sea can break on (a buoy), at its own waterline as drawn.</summary>
    public interface IStruckFloat
    {
        /// <summary>False while it is off the water, sunk or hidden.</summary>
        bool TryGetWaterline(out Vector2 drawnAt, out float radius, out float sortY);
    }

    /// <summary>What floats and can be struck. The floats sign on and off themselves.</summary>
    public static class StruckFloats
    {
        private static readonly System.Collections.Generic.List<IStruckFloat> All = new System.Collections.Generic.List<IStruckFloat>(32);
        public static int Count => All.Count;
        public static IStruckFloat At(int i) => All[i];
        public static void Register(IStruckFloat f) { if (f != null && !All.Contains(f)) All.Add(f); }
        public static void Unregister(IStruckFloat f) => All.Remove(f);
        public static void Clear() => All.Clear();
    }
}