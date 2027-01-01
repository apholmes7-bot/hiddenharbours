using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>What a wall does to a machine that is being driven into it.</b> She may go wherever her
    /// <see cref="VehicleFootprint"/> stays clear of everything a person on foot cannot walk through: nose on
    /// she stops, at a slant she slides along, and she can always back out.
    ///
    /// <para><b>She LOOKS for walls; she does not push on them.</b> A physics collider on her body would have
    /// been the short way and it is the wrong one here. The world has one physics layer, so a solid machine is
    /// solid to everybody: a parked quad would bar the walker from the store door, a ridden one would shove a
    /// moored dory along the slip, and a solver correcting a body whose velocity is written afresh every tick
    /// shakes. This asks where the solid shapes are, works out where she may stand, and hands
    /// <see cref="VehicleController"/> the velocity that takes her there. So nothing in the world can feel her:
    /// nobody is pushed, a towed body is not fought, and a parked machine asks nothing and costs nothing.</para>
    ///
    /// <para><b>Never inside a wall, by construction.</b> She starts each step clear and only ever takes a
    /// position that has been checked clear, turn included. When no such place is found she stays where she
    /// is. The one exception is a solid she is ALREADY standing in (something was put down on her): that one
    /// does not hold her, so she can be driven out of it.</para>
    ///
    /// <para>Deterministic (rule 5) and allocation-free after the first use: one machine asks at a time, so the
    /// lists are shared.</para>
    /// </summary>
    public static class VehicleWallContact
    {
        // How the search is done, not how she feels: none of these is a tunable. (Her feel is on VehicleDef.)

        /// <summary>The gap she is kept from a wall, metres: a third of a pixel. Without one, a machine at rest
        /// against a wall is in it on one tick and out of it on the next.</summary>
        public const float SkinMeters = 0.01f;

        private const float Tolerance = 1e-4f;
        private const float StandingInMeters = 0.02f;
        private const float StrideMeters = 0.05f;
        private const float FeelMeters = 0.02f;
        private const float WidestTurnShoveMeters = 0.1f;
        private const int Pushes = 12;

        private struct Solid
        {
            public int First, Count;
            public float Radius;
            public bool StoodIn;
        }

        /// <summary>One step of a machine that has met something.</summary>
        public struct Step
        {
            /// <summary>How far her root goes this tick, metres on the map.</summary>
            public Vector2 Shift;
            /// <summary>How far she turns this tick, degrees, counter-clockwise.</summary>
            public float TurnDegrees;
            /// <summary>Her speed over the ground after it, m/s, negative going astern. This is what the needle
            /// on her card shows.</summary>
            public float Speed;
        }

        private static bool s_woodOnly; // a machine that drives through walls still meets a tree
        private static readonly List<Collider2D> s_near = new List<Collider2D>(16);
        private static readonly List<Vector2> s_points = new List<Vector2>(128);
        private static readonly List<Vector2> s_shapePoints = new List<Vector2>(16);
        private static readonly List<Solid> s_solids = new List<Solid>(32);
        private static readonly PhysicsShapeGroup2D s_shapes = new PhysicsShapeGroup2D(8, 64);
        private static readonly Vector2[] s_straight = new Vector2[VehicleFootprint.CornerCount];
        private static readonly Vector2[] s_turned = new Vector2[VehicleFootprint.CornerCount];

        /// <summary>
        /// Take one tick's motion as far as the world allows. False when nothing is in her way, and then the
        /// caller moves her exactly as it always has.
        /// </summary>
        /// <param name="root">Her own transform: nothing on it or under it can be in her way.</param>
        /// <param name="at">Her root on the map.</param>
        /// <param name="nose">Her heading, unit length.</param>
        /// <param name="speed">The speed the pedals have just asked for, signed along the nose.</param>
        /// <param name="yawDegreesPerSecond">The turn that goes with it.</param>
        /// <param name="ceiling">Her top speed this way round, which a slide takes a share of.</param>
        public static bool TryStep(VehicleDef vehicle, Transform root, Vector2 at, Vector2 nose, float speed,
                                   float yawDegreesPerSecond, float ceiling, float deltaTime, out Step step,
                                   bool woodOnly = false)
            => TryStep(vehicle, root, at, nose, nose, speed, yawDegreesPerSecond, ceiling, deltaTime, out step, woodOnly);

        /// <summary>The same for a machine whose nose stands off the way she goes (<paramref name="travel"/>).</summary>
        public static bool TryStep(VehicleDef vehicle, Transform root, Vector2 at, Vector2 nose, Vector2 travel, float speed,
                                   float yawDegreesPerSecond, float ceiling, float deltaTime, out Step step,
                                   bool woodOnly = false)
        {
            step = default;
            s_woodOnly = woodOnly;
            VehicleMeshDef mesh = vehicle != null ? vehicle.Mesh : null;
            if (mesh == null || !mesh.HasCollider || deltaTime <= 0f) return false;

            float asked = Mathf.Abs(speed) * deltaTime;
            float turn = yawDegreesPerSecond * deltaTime;
            if (asked < 1e-7f && Mathf.Abs(turn) < 1e-5f) return false;

            Vector2 along = speed < 0f ? -travel : travel;
            VehicleFootprint.Write(mesh.ColliderMinMeters, mesh.ColliderMaxMeters, vehicle.SolidCornerMeters,
                                   nose, s_straight);
            VehicleFootprint.Write(mesh.ColliderMinMeters, mesh.ColliderMaxMeters, vehicle.SolidCornerMeters,
                                   Turned(nose, turn), s_turned);

            Gather(root, at, along * asked, asked + FeelMeters + SkinMeters);
            if (s_solids.Count == 0) return false;
            if (IsClear(s_turned, along * asked)) return false;

            // ---- the turn first: a tail swung into a fence moves her off it, or she does not turn ----------
            Vector2[] outline = s_turned;
            Vector2 start = Vector2.zero;
            if (!PushClear(outline, ref start) || start.magnitude > WidestTurnShoveMeters)
            {
                outline = s_straight;
                start = Vector2.zero;
                turn = 0f;
            }

            // ---- then the way she is going, felt a little past the step so a crawl still finds the wall ----
            float feel = Mathf.Max(asked, FeelMeters);
            Vector2 reached = March(outline, start, along * feel);
            Vector2 lost = reached - start - along * feel;
            if (lost.magnitude < Tolerance)
            {
                step = new Step { Shift = start + along * asked, TurnDegrees = turn, Speed = speed };
                return true;
            }

            if (asked < 1e-7f) { step = new Step { Shift = start, TurnDegrees = turn }; return true; }

            Vector2 wall = lost.normalized;                               // out of the wall, toward her
            float into = Mathf.Clamp01(-Vector2.Dot(along, wall));        // 0 along the wall, 1 nose on
            float close = Mathf.Clamp(Vector2.Dot(reached - start, wall), -asked * into, 0f);
            float held = Mathf.Min(Mathf.Abs(speed), ceiling * SlideShare(into, vehicle.WallStopDegrees));
            if (held * deltaTime < 1e-6f)
            {
                step = Stopped(wall * close);
                return true;
            }

            Vector2 slide = (along + wall * into).normalized;
            Vector2 end = start + wall * close + slide * (held * deltaTime);
            if (!PushClear(outline, ref end))
            {
                end = March(outline, start, along * asked);
                if (!IsClear(outline, end)) { step = Stopped(Vector2.zero); return true; }
            }

            // A second wall across the slide has the last word: she shows what she covered, not what she asked.
            float covered = Mathf.Min(held, (end - start).magnitude / deltaTime);
            step = new Step { Shift = end, TurnDegrees = turn, Speed = speed < 0f ? -covered : covered };
            return true;
        }

        /// <summary>
        /// The share of her top speed she keeps along a wall. <paramref name="into"/> is the sine of the angle
        /// between her nose and the wall's face: all of it going along the wall, none from
        /// <paramref name="stopDegrees"/> up.
        /// </summary>
        public static float SlideShare(float into, float stopDegrees)
        {
            float along = Mathf.Sqrt(Mathf.Max(0f, 1f - into * into));
            float stop = Mathf.Cos(Mathf.Clamp(stopDegrees, 1f, 90f) * Mathf.Deg2Rad);
            return Mathf.Clamp01((along - stop) / (1f - stop));
        }

        /// <summary>
        /// How far a machine standing at <paramref name="at"/> is from the nearest solid, metres, looking no
        /// further than <paramref name="reach"/>; negative when she stands in one. For a survey or a test: the
        /// same outline and the same shapes the drive uses.
        /// </summary>
        public static float ClearanceMeters(VehicleDef vehicle, Transform root, Vector2 at, Vector2 nose,
                                            float reach, out Collider2D nearest)
        {
            nearest = null;
            s_woodOnly = false;
            VehicleMeshDef mesh = vehicle != null ? vehicle.Mesh : null;
            if (mesh == null || !mesh.HasCollider) return reach;
            VehicleFootprint.Write(mesh.ColliderMinMeters, mesh.ColliderMaxMeters, vehicle.SolidCornerMeters,
                                   nose, s_straight);
            for (int i = 0; i < s_straight.Length; i++) s_turned[i] = s_straight[i];
            FindNear(at, Vector2.zero, reach);

            float best = reach;
            for (int i = 0; i < s_near.Count; i++)
            {
                if (IsHers(s_near[i], root)) continue;
                s_points.Clear();
                s_solids.Clear();
                AddShapes(s_near[i], at);
                float d = Clearance(s_straight, Vector2.zero, out _);
                if (d >= best) continue;
                best = d;
                nearest = s_near[i];
            }
            return best;
        }

        // ---- the solids round her --------------------------------------------------------------------

        private static void Gather(Transform root, Vector2 at, Vector2 travel, float margin)
        {
            s_points.Clear();
            s_solids.Clear();
            FindNear(at, travel, margin);
            for (int i = 0; i < s_near.Count; i++)
                if (!IsHers(s_near[i], root)) AddShapes(s_near[i], at);

            for (int i = 0; i < s_solids.Count; i++)
            {
                Solid solid = s_solids[i];
                solid.StoodIn = VehicleFootprint.Separation(s_straight, Vector2.zero, s_points, solid.First,
                                                            solid.Count, solid.Radius, out _) < -StandingInMeters;
                s_solids[i] = solid;
            }
        }

        /// <summary>Everything a walker cannot walk through near her: any layer, no triggers.</summary>
        private static void FindNear(Vector2 at, Vector2 travel, float margin)
        {
            Vector2 low = s_straight[0], high = s_straight[0];
            for (int i = 0; i < s_straight.Length; i++)
            {
                low = Vector2.Min(low, Vector2.Min(s_straight[i], s_turned[i]));
                high = Vector2.Max(high, Vector2.Max(s_straight[i], s_turned[i]));
            }
            low = Vector2.Min(low, low + travel) - Vector2.one * margin;
            high = Vector2.Max(high, high + travel) + Vector2.one * margin;

            s_near.Clear();
            var solidOnly = new ContactFilter2D { useTriggers = false };
            Physics2D.OverlapBox(at + (low + high) * 0.5f, high - low, 0f, solidOnly, s_near);
        }

        private static bool IsHers(Collider2D found, Transform root) =>
            found == null || (root != null && found.transform.IsChildOf(root)) || (s_woodOnly && !found.TryGetComponent(out GentleStop _));

        /// <summary>A collider's convex pieces, relative to <paramref name="origin"/> so the arithmetic stays
        /// fine a long way from the middle of the map.</summary>
        private static void AddShapes(Collider2D collider, Vector2 origin)
        {
            s_shapes.Clear();
            int count = collider.GetShapes(s_shapes);
            Matrix4x4 toWorld = collider.localToWorldMatrix;
            for (int i = 0; i < count; i++)
            {
                PhysicsShape2D shape = s_shapes.GetShape(i);
                s_shapes.GetShapeVertices(i, s_shapePoints);
                int first = s_points.Count;
                for (int v = 0; v < s_shapePoints.Count; v++)
                    s_points.Add((Vector2)toWorld.MultiplyPoint3x4(s_shapePoints[v]) - origin);

                if (shape.shapeType == PhysicsShapeType2D.Edges)
                    for (int v = 0; v + 1 < s_shapePoints.Count; v++)
                        s_solids.Add(new Solid { First = first + v, Count = 2, Radius = shape.radius });
                else
                    s_solids.Add(new Solid { First = first, Count = s_shapePoints.Count, Radius = shape.radius });
            }
        }

        // ---- where she may stand ---------------------------------------------------------------------

        private static float Clearance(Vector2[] outline, Vector2 at, out Vector2 away)
        {
            float nearest = float.PositiveInfinity;
            away = Vector2.up;
            for (int i = 0; i < s_solids.Count; i++)
            {
                Solid solid = s_solids[i];
                if (solid.StoodIn) continue;
                float d = VehicleFootprint.Separation(outline, at, s_points, solid.First, solid.Count,
                                                      solid.Radius, out Vector2 clear);
                if (d >= nearest) continue;
                nearest = d;
                away = clear;
            }
            return nearest;
        }

        private static bool IsClear(Vector2[] outline, Vector2 at) =>
            Clearance(outline, at, out _) >= SkinMeters - Tolerance;

        /// <summary>Move her out of whatever she is in, the shortest way, one solid at a time. False when there
        /// is no room (a gap narrower than she is), and then <paramref name="at"/> means nothing.</summary>
        private static bool PushClear(Vector2[] outline, ref Vector2 at)
        {
            for (int i = 0; i < Pushes; i++)
            {
                float d = Clearance(outline, at, out Vector2 away);
                if (d >= SkinMeters - Tolerance) return true;
                at += away * (SkinMeters - d);
            }
            return Clearance(outline, at, out _) >= SkinMeters * 0.5f;
        }

        /// <summary>Go as far along <paramref name="travel"/> as there is room, in strides short enough that the
        /// shortest way out of a wall is always back the way she came.</summary>
        private static Vector2 March(Vector2[] outline, Vector2 at, Vector2 travel)
        {
            int strides = Mathf.Max(1, Mathf.CeilToInt(travel.magnitude / StrideMeters));
            for (int i = 0; i < strides; i++)
            {
                Vector2 next = at + travel / strides;
                if (!PushClear(outline, ref next)) break;
                at = next;
            }
            return at;
        }

        /// <summary>At rest against it, the last of the gap taken up.</summary>
        private static Step Stopped(Vector2 close)
        {
            bool settles = close.sqrMagnitude > Tolerance * Tolerance && IsClear(s_straight, close);
            return new Step { Shift = settles ? close : Vector2.zero };
        }

        private static Vector2 Turned(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
        }
    }
}
