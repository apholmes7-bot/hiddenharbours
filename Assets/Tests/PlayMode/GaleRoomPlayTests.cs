#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>Lays boats at the real walls in a hard blow from every side and holds their drawn outlines, shift
    /// and swing together, against what stands there and against each other.</summary>
    internal static class GaleRoomProof
    {
        private const float Step = 1f / 20f, Seconds = 14f, Inset = 0.02f, Slack = 0.011f;

        public static IEnumerable<BoatHullDef> EveryHull() =>
            AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(h => h != null && h.LengthMeters > 0f).OrderBy(h => h.LengthMeters);

        public static IEnumerable<PlayerBerth> Berths(string region) =>
            AssetDatabase.FindAssets("t:PlayerBerth").Select(g => AssetDatabase.LoadAssetAtPath<PlayerBerth>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(b => b != null && b.RegionId == region);

        /// <summary>A bare hull at a berth: a neighbour's on her two lines, or the player's own.</summary>
        public static MooredTug Lay(BoatHullDef hull, PlayerBerth berth, bool neighbours, List<GameObject> made)
        {
            var root = new GameObject($"Gale_{hull.name}_{berth.name}_{(neighbours ? "two_lines" : "no_line")}");
            made.Add(root);
            root.transform.SetPositionAndRotation(berth.Centre(hull), Quaternion.Euler(0f, 0f, -berth.Heading));
            var picture = new GameObject("picture");
            picture.transform.SetParent(root.transform, false);
            HullPresence.Install(root, hull);
            if (neighbours) root.AddComponent<MooredBoat>(); else root.AddComponent<BoatMooring>();
            MooredTug tug = MooredTug.Ensure(root, picture.transform);
            tug.enabled = false;   // the proof walks her itself
            return tug;
        }

        private static HullFootprint Outline(HullPresence hull, Vector2 shift, float yaw)
        {
            HullFootprint f = hull.Footprint;
            float heading = Mathf.Atan2(f.BowDirection.x, f.BowDirection.y) * Mathf.Rad2Deg + yaw;
            return HullFootprint.FromHeading(f.Center + shift, heading, 2f * f.HalfLength, f.HalfBeam);
        }

        /// <summary>How much of an outline stands in something dry, in points a hand's breadth apart.</summary>
        private static int InTheWall(in HullFootprint o, float level)
        {
            int hits = 0;
            float L = o.HalfLength - Inset, B = o.HalfBeam - Inset;
            int n = Mathf.CeilToInt(2f * L / 0.2f), m = Mathf.CeilToInt(2f * B / 0.2f);
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= m; j++)
                {
                    if (i > 0 && i < n && j > 0 && j < m) continue;
                    Vector2 p = o.Center + o.BowDirection * Mathf.Lerp(-L, L, i / (float)n) + o.StarboardDirection * Mathf.Lerp(-B, B, j / (float)m);
                    bool dry = GameServices.TidalTerrain != null && GameServices.TidalTerrain.ElevationAt(p) > level + 0.1f;
                    if (dry || (StandableSurfaces.TryGetDeckElevationNow(p, out float deck) && deck > level + 0.1f)) hits++;
                }
            return hits;
        }

        /// <summary>Blow on them from eight sides and return what went wrong. <paramref name="unguarded"/> counts
        /// the winds in which the plain throw and swing would have put a boat into something: the control.</summary>
        public static List<string> Blow(IReadOnlyList<MooredTug> boats, StringBuilder log, ref int unguarded)
        {
            var wrong = new List<string>();
            float level = GameServices.Environment.WaterLevelAt(GameServices.Clock.TotalSeconds);
            GaleLookSettings look = GameServices.GaleLook;
            var hulls = boats.Select(b => b.GetComponent<HullPresence>()).ToArray();
            var rest = hulls.Select(h => InTheWall(Outline(h, Vector2.zero, 0f), level)).ToArray();
            var most = new float[boats.Count]; var swing = new float[boats.Count];
            for (int w = 0; w < 8; w++)
            {
                float a = w * 45f * Mathf.Deg2Rad;
                var toward = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                LocalWeather.Set(new LocalWeatherShade(1f, toward * 15f, 1f, 1f));
                var said = new HashSet<string>();
                var bare = new HashSet<int>();
                for (float t = 0f; t < Seconds; t += Step)
                {
                    foreach (MooredTug b in boats) b.Tick(Step);
                    for (int i = 0; i < boats.Count; i++)
                    {
                        most[i] = Mathf.Max(most[i], boats[i].Offset.magnitude);
                        swing[i] = Mathf.Max(swing[i], Mathf.Abs(boats[i].YawDegrees));
                        HullFootprint now = Outline(hulls[i], boats[i].Offset, boats[i].YawDegrees);
                        if (InTheWall(now, level) > rest[i] && said.Add(boats[i].name))
                            wrong.Add($"{boats[i].name}, wind toward {w * 45}: thrown {boats[i].Offset}, swung {boats[i].YawDegrees:0.0}, into the wall");
                        for (int j = i + 1; j < boats.Count; j++)
                        {
                            HullFootprint lies = hulls[i].Footprint, other = hulls[j].Footprint;
                            if (Vector2.Distance(lies.Center, other.Center) > lies.HalfLength + other.HalfLength + 1f) continue;
                            float was = Gap(lies, other), gap = Gap(now, Outline(hulls[j], boats[j].Offset, boats[j].YawDegrees));
                            if (gap < Mathf.Min(was, 0.5f) - Slack && said.Add(boats[i].name + boats[j].name))
                                wrong.Add($"{boats[i].name} and {boats[j].name}, wind toward {w * 45}: {was:0.00} m apart, now {gap:0.00}");
                        }
                    }
                }
                for (int i = 0; i < boats.Count; i++)
                    foreach (float yaw in new[] { -look.BoatYawDegrees, look.BoatYawDegrees })
                        if (InTheWall(Outline(hulls[i], Vector2.zero, yaw), level) > rest[i]) bare.Add(i);
                unguarded += bare.Count;
            }
            LocalWeather.Clear();
            for (int i = 0; i < boats.Count; i++)
                log.AppendLine($"  {boats[i].name}, {2f * hulls[i].Footprint.HalfLength:0.0} m: thrown {most[i]:0.00} m, swung {swing[i]:0.0} deg");
            return wrong;
        }

        /// <summary>The widest gap a straight edge shows between two outlines; negative when they overlap.</summary>
        private static float Gap(in HullFootprint a, in HullFootprint b)
        {
            float widest = float.NegativeInfinity;
            foreach (Vector2 axis in new[] { a.BowDirection, a.StarboardDirection, b.BowDirection, b.StarboardDirection })
                widest = Mathf.Max(widest, Mathf.Abs(Vector2.Dot(a.Center - b.Center, axis)) - Half(a, axis) - Half(b, axis));
            return widest;
        }

        private static float Half(in HullFootprint h, Vector2 axis) =>
            h.HalfLength * Mathf.Abs(Vector2.Dot(axis, h.BowDirection)) + h.HalfBeam * Mathf.Abs(Vector2.Dot(axis, h.StarboardDirection));

        /// <summary>Every hull that fits, one at a time, at every berth of a region, both ways she can be tied.</summary>
        public static List<string> EveryHullAtEveryBerth(string region, StringBuilder log, ref int laid, ref int unguarded)
        {
            var wrong = new List<string>();
            foreach (PlayerBerth berth in Berths(region))
                foreach (BoatHullDef hull in EveryHull().Where(berth.Fits))
                    foreach (bool neighbours in new[] { true, false })
                    {
                        var made = new List<GameObject>();
                        try
                        {
                            MooredTug tug = Lay(hull, berth, neighbours, made);
                            wrong.AddRange(Blow(new[] { tug }, log, ref unguarded));
                            laid++;
                        }
                        finally { foreach (GameObject go in made) Object.DestroyImmediate(go); LocalWeather.Clear(); }
                    }
            return wrong;
        }
    }

    /// <summary>The fleet and every hull at Nine Mile Creek's wall, in a storm the place never has of itself.</summary>
    public class NineMileCreekGaleRoomPlayTests : NineMileCreekBerthProof
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator InAStorm_NoBoatAtTheCreekIsThrownOrSwungIntoTheWallOrAnother()
        {
            Clock.IsPaused = false;
            var log = new StringBuilder("[GaleRoom] Nine Mile Creek\n");
            var wrong = new List<string>();
            int unguarded = 0, laid = 0;
            foreach (double tide in Tides.Take(2))
            {
                yield return Seek(tide);
                var fleet = Fleet.Select(b => b.GetComponent<MooredTug>()).Where(t => t != null).ToArray();
                Assert.Greater(fleet.Length, 4, "the fleet lies at its lines");
                foreach (MooredTug tug in fleet)
                    Assert.AreEqual("region.nine_mile_creek", tug.GetComponent<MooredBoat>().RegionId, "she does not know whose wall she lies at");
                wrong.AddRange(GaleRoomProof.Blow(fleet, log, ref unguarded));
                yield return null;
            }
            wrong.AddRange(GaleRoomProof.EveryHullAtEveryBerth("region.nine_mile_creek", log, ref laid, ref unguarded));
            Debug.Log(log.ToString());
            Assert.Greater(laid, 10);
            Assert.Greater(unguarded, 0, "control: the plain swing puts somebody into the wall");
            Assert.IsEmpty(wrong, string.Join("\n", wrong.Take(12)));
        }
    }

    public partial class StPetersIslandWindPlayTests
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator InTheGale_NoBoatAtTheIslandIsThrownOrSwungIntoThePierOrAnother()
        {
            yield return LoadTheIsland();
            GameServices.Clock.SeekTo(SecondsAt(5 * 24 + 23.0));
            GameServices.Clock.IsPaused = false;
            GameServices.Clock.TimeScale = 0f;
            for (int i = 0; i < 8; i++) yield return null;
            var log = new StringBuilder("[GaleRoom] St Peters\n");
            int unguarded = 0, laid = 0;
            var there = Object.FindObjectsByType<MooredTug>(FindObjectsInactive.Exclude).Where(t => t.GetComponent<HullPresence>() != null).ToArray();
            Assert.IsNotEmpty(there);
            var wrong = GaleRoomProof.Blow(there, log, ref unguarded);
            wrong.AddRange(GaleRoomProof.EveryHullAtEveryBerth(Island, log, ref laid, ref unguarded));
            Debug.Log(log.ToString());
            Assert.Greater(laid, 10);
            Assert.Greater(unguarded, 0, "control: the plain swing puts somebody into the pier");
            Assert.IsEmpty(wrong, string.Join("\n", wrong.Take(12)));
        }
    }
}
#endif
