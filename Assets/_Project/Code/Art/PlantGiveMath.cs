using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>Where a piece of a plant stands against somebody.</summary>
    public enum PlantSide { Behind = 0, InFront = 1, Beneath = 2 }

    /// <summary>One person, animal or machine as the plants see it. World units; the ground is foreshortened up
    /// the screen by <see cref="IsoGround.GroundDepthScale"/>.</summary>
    public struct PlantBody
    {
        /// <summary>The feet, or the middle of the machine's footprint on the ground.</summary>
        public Vector2 Foot;
        /// <summary>The world Y this mover's picture sorts at.</summary>
        public float SortY;
        /// <summary>Heading, unit length on the unforeshortened ground.</summary>
        public Vector2 Nose;
        public float HalfWidth;
        /// <summary>0 for somebody on foot: then <see cref="HalfWidth"/> is the trodden radius.</summary>
        public float HalfLength;
        /// <summary>How far left and right of <see cref="Foot"/> the picture reaches.</summary>
        public float HalfPicture;
        /// <summary>How far below <see cref="Foot"/> the footprint's nearest point is.</summary>
        public float Near;
        /// <summary>The highest above <see cref="Foot"/> on the screen that a nearer plant may cover.</summary>
        public float Cover;
    }

    /// <summary>
    /// The sums of PlantGive.hlsl in C#, for the tests and for the parts done on the CPU. Change one, change the
    /// other in the same commit.
    /// </summary>
    public static class PlantGiveMath
    {
        /// <summary>Movers worked on at once: MOVERS_N in PlantGive.hlsl.</summary>
        public const int MaxMovers = 8;
        /// <summary>Points kept of each one's way: WAY_N in PlantGive.hlsl.</summary>
        public const int WayPoints = 24;
        /// <summary>The widest half patch, and the deepest patch, in world units (SITE_HALF, SITE_DEPTH).</summary>
        public const float SiteHalfWidth = 2f, SiteDepth = 0.8f;
        /// <summary>One rung of the decor band and a little: roots this much behind the sorting line may still
        /// be drawn over it (SITE_RUNG).</summary>
        public const float SiteRung = 0.3f;
        /// <summary>cos 40 degrees: how far up the screen one metre of height goes (HEIGHT_UP).</summary>
        public const float HeightUp = 0.76604444f;

        /// <summary>Whether a plant rooted here may stand on both sides of this mover, so it is drawn in two parts.
        /// Further off it is wholly behind or wholly in front, and its own sorting order is right.</summary>
        public static bool Shares(in PlantBody b, Vector2 root) =>
            Mathf.Abs(root.x - b.Foot.x) < b.HalfPicture + SiteHalfWidth &&
            root.y < b.SortY + SiteRung && root.y > b.Foot.y - b.Near - SiteDepth;

        /// <summary>Which side of a mover the stalk growing at <paramref name="ground"/> stands.</summary>
        public static PlantSide SideOf(in PlantBody b, Vector2 ground)
        {
            Vector2 d = ground - b.Foot;
            d.y /= IsoGround.GroundDepthScale;
            if (b.HalfLength <= 0f)
            {
                if (d.sqrMagnitude < b.HalfWidth * b.HalfWidth) return PlantSide.Beneath;
                return d.y < 0f ? PlantSide.InFront : PlantSide.Behind;
            }
            // Go straight up the screen from the stalk: if the footprint is met, the stalk is nearer than she is.
            Vector2 right = new Vector2(b.Nose.y, -b.Nose.x);
            float across = Vector2.Dot(d, right), along = Vector2.Dot(d, b.Nose);
            Slab(across, right.y, b.HalfWidth, out float a0, out float a1);
            Slab(along, b.Nose.y, b.HalfLength, out float l0, out float l1);
            float enter = Mathf.Max(a0, l0), leave = Mathf.Min(a1, l1);
            if (enter <= leave)
            {
                if (enter > 0f) return PlantSide.InFront;
                return leave >= 0f ? PlantSide.Beneath : PlantSide.Behind;
            }
            return d.y < 0f ? PlantSide.InFront : PlantSide.Behind;
        }

        static void Slab(float at, float step, float half, out float enter, out float leave)
        {
            if (Mathf.Abs(step) < 1e-4f)
            {
                bool inside = Mathf.Abs(at) < half;
                enter = inside ? -1e5f : 1e5f; leave = -enter;
                return;
            }
            float p = (-half - at) / step, q = (half - at) / step;
            enter = Mathf.Min(p, q); leave = Mathf.Max(p, q);
        }

        /// <summary>How much higher than <see cref="PlantBody.Cover"/> a plant covers somebody once he is out of its
        /// far side: all of it just before the plant stops being shared.</summary>
        public static float CoverRise(in PlantBody b, float rootY, float height) =>
            Mathf.SmoothStep(0f, height, Mathf.Clamp01(((b.Foot.y - b.Near - rootY) / SiteDepth - 0.75f) / 0.25f));

        /// <summary>1 well inside an oval footprint, 0 a fringe outside it, and even between.</summary>
        public static float Inside(Vector2 from, Vector2 half, float fringe)
        {
            float x = from.x / (half.x + fringe), y = from.y / (half.y + fringe);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sqrt(x * x + y * y) - 0.6f) / 0.4f));
        }

        /// <summary>How hard a mover throws the plants, 0 at a standstill, 1 a heavy one at full speed.</summary>
        public static float Throw(float speed, float weight, float fullSpeed, float curve) =>
            weight * Mathf.Pow(Mathf.Clamp01(speed / Mathf.Max(fullSpeed, 0.1f)), curve);

        /// <summary>How much of it reaches a plant this far (m, along the ground) from the line trodden.</summary>
        public static float Near(float distance, float halfWidth, float reach) =>
            1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distance - halfWidth) / Mathf.Max(reach, 1e-3f)));

        /// <summary>The swing <paramref name="age"/> seconds after somebody passed: thrown forward at once, back
        /// past upright, and settled.</summary>
        public static float Swing(float age, float period, float settle)
        {
            age = Mathf.Max(0f, age);
            return Mathf.Exp(-age / Mathf.Max(settle, 1e-3f)) * Mathf.Cos(2f * Mathf.PI * age / Mathf.Max(period, 1e-3f));
        }

        /// <summary>How pressed growth still is: wholly for the first quarter, then it rises slowly.</summary>
        public static float Pressed(float age, float seconds) =>
            1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age / Mathf.Max(seconds, 1e-3f) - 0.25f) / 0.75f));
    }
}
