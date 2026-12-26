#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// Walks every lit way of a place after dark and measures the light on the ground, with the same formula
    /// the lamp pools are drawn with (<see cref="LightMath"/>). It lists the dark stretches, the doors and
    /// ladders nobody could find, the worst crowding of pools in one view, and posts standing in the way.
    /// The numbers it judges by are in <see cref="NightLightRuleDef"/>, the ways in <see cref="NightWalkDef"/>.
    /// </summary>
    public static class NightWalkAudit
    {
        public const string RulePath = "Assets/_Project/Data/NightWalks/NightLightRule.asset";

        public struct Lamp
        {
            public string Id;
            public Vector2 Position;
            public float Height, Reach, Intensity, EdgeSoftness, WallBack, WallSoft, OutAtHour;
            public Vector2 WallFacing;
            public bool HasPost;
            public Vector2 Foot;
            public bool BurnsAt(float hour) => OutAtHour <= 0f || !LampLateHours.IsOut(hour, OutAtHour);
        }

        public struct Line { public string Id; public float Width; public Vector2[] Points; public bool AllNight; }
        public struct Dark { public string WayId; public Vector2 From, To; public float Metres; }

        public sealed class Result
        {
            public readonly List<Dark> DarkStretches = new List<Dark>();
            public readonly List<string> UnseenSights = new List<string>();
            public float WalkedMetres, LitMetres, LongestBlack;
            public int MostPools; public Vector2 MostPoolsAt;
        }

        /// <summary>The ground's brightness on screen here, 0..1 of its daylight brightness.</summary>
        public static float Level(Vector2 at, IEnumerable<Lamp> lamps, Color tint, LampShadowProfile pools)
        {
            float ambient = LightMath.FrameAmbientLuminance(tint, true), gain = 0f;
            foreach (var l in lamps)
            {
                Vector2 to = at - l.Position;
                float d = to.magnitude;
                if (d >= l.Reach) continue;
                gain += LightMath.PoolBaseGain(pools.PoolStrength, l.Intensity, 1f, ambient, pools.PoolMaxGain) *
                    LightMath.GroundIncidence(l.Height, d) * LightMath.PoolFalloff(d, l.Reach, l.EdgeSoftness) *
                    LightMath.PoolWallGate(to, l.WallFacing, l.WallBack, l.WallSoft);
            }
            return Mathf.LinearToGammaSpace(Mathf.Min(ambient * (1f + gain), 1f));
        }

        public static Color NightTint(float hour, float visibility)
        {
            var sky = Resources.Load<DayNightProfile>("DayNightProfile");
            return DayNightMath.DayNightTint(hour, sky, visibility, 0f);
        }

        public static Result Measure(IReadOnlyList<Line> lines, IReadOnlyList<NightWalkDef.Sight> sights,
            IReadOnlyList<Lamp> all, NightLightRuleDef rule, LampShadowProfile pools, float hour, float visibility,
            bool allNightOnly)
        {
            var result = new Result();
            var tint = NightTint(hour, visibility);
            var lamps = all.Where(l => l.BurnsAt(hour)).ToArray();
            var at = new List<Vector2>(); var way = new List<int>();
            for (int w = 0; w < lines.Count; w++)
            {
                if (allNightOnly && !lines[w].AllNight) continue;
                foreach (var p in Samples(lines[w].Points, rule.StepMetres)) { at.Add(p); way.Add(w); }
            }
            int n = at.Count;
            var far = new float[n];
            var queue = new List<int>();
            for (int i = 0; i < n; i++)
            {
                bool lit = Level(at[i], lamps, tint, pools) >= rule.LitLevel;
                far[i] = lit ? 0f : float.PositiveInfinity;
                if (lit) { queue.Add(i); result.LitMetres += rule.StepMetres; }
                result.WalkedMetres += rule.StepMetres;
            }
            // How far each dark spot is from the nearest lit one, on foot, along the ways and across their joins.
            const float Join = 2f;
            for (int head = 0; head < queue.Count; head++)
            {
                int i = queue[head];
                for (int j = 0; j < n; j++)
                {
                    bool next = way[i] == way[j] && Math.Abs(i - j) == 1;
                    if (!next && way[i] == way[j]) continue;
                    float step = Vector2.Distance(at[i], at[j]);
                    if (step > Join + (next ? 99f : 0f) || far[i] + step >= far[j] - 1e-4f) continue;
                    far[j] = far[i] + step; queue.Add(j);
                }
            }
            // Between two lit spots the middle is half the black away from each.
            float half = rule.MaxBlackMetres * .5f;
            for (int i = 0; i < n; i++)
            {
                result.LongestBlack = Mathf.Max(result.LongestBlack, far[i] * 2f);
                if (far[i] <= half) continue;
                int from = i;
                while (i + 1 < n && way[i + 1] == way[from] && far[i + 1] > 0f) { i++; result.LongestBlack = Mathf.Max(result.LongestBlack, far[i] * 2f); }
                while (from > 0 && way[from - 1] == way[from] && far[from - 1] > 0f) from--;
                result.DarkStretches.Add(new Dark { WayId = lines[way[from]].Id, From = at[from], To = at[i], Metres = (i - from + 1) * rule.StepMetres });
            }
            foreach (var s in sights)
            {
                if (allNightOnly && !s.AllNight) continue;
                float best = Level(s.Position, lamps, tint, pools);
                for (int a = 0; a < 8; a++)
                    best = Mathf.Max(best, Level(s.Position + (Vector2)(Quaternion.Euler(0, 0, a * 45f) * Vector3.right) * rule.SightMetres, lamps, tint, pools));
                if (best < rule.LitLevel) result.UnseenSights.Add(s.Id + " " + s.Position + " " + best.ToString("0.000", CultureInfo.InvariantCulture));
            }
            for (int i = 0; i < n; i += 4)
            {
                int count = lamps.Count(l => LightMath.PoolInView(l.Position, l.Reach, at[i], rule.ViewMetres * .5f));
                if (count > result.MostPools) { result.MostPools = count; result.MostPoolsAt = at[i]; }
            }
            return result;
        }

        public static IEnumerable<Vector2> Samples(Vector2[] points, float step)
        {
            if (points.Length == 0) yield break;
            float carried = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                float length = Vector2.Distance(points[i - 1], points[i]);
                for (; carried < length; carried += step) yield return Vector2.Lerp(points[i - 1], points[i], carried / length);
                carried -= length;
            }
            yield return points[points.Length - 1];
        }

        /// <summary>The part of a line between two distances from its first point.</summary>
        public static Vector2[] Cut(Vector2[] points, float from, float to)
        {
            if (from <= 0f && to <= 0f) return points;
            if (to <= 0f) to = float.PositiveInfinity;
            var cut = new List<Vector2>();
            float walked = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                float length = Vector2.Distance(points[i - 1], points[i]);
                if (length <= 0f) continue;
                float a = Mathf.Clamp01((from - walked) / length), b = Mathf.Clamp01((to - walked) / length);
                if (walked + length >= from && walked <= to)
                {
                    if (cut.Count == 0) cut.Add(Vector2.Lerp(points[i - 1], points[i], a));
                    cut.Add(Vector2.Lerp(points[i - 1], points[i], b));
                }
                walked += length;
            }
            return cut.ToArray();
        }

        /// <summary>Every route and path of the project by id, with the two roads whose line is worked out.</summary>
        public static Dictionary<string, Line> KnownLines()
        {
            var known = new Dictionary<string, Line>(StringComparer.Ordinal);
            foreach (var d in Load<PathDef>())
            {
                var points = d.Points.Length > 0 ? d.Points : d.JoinPoints;
                if (d.Id == "path.stp_slip_road") points = StPetersStarterSplat.VillageToSlipPath();
                if (points.Length > 1) known[d.Id] = new Line { Id = d.Id, Width = d.Width, Points = points };
            }
            foreach (var d in Load<RouteDef>())
                if (d.Points.Length > 1) known[d.Id] = new Line { Id = d.Id, Width = d.WidthMetres, Points = d.Points };
            known["splat.stp_bar_road"] = new Line { Id = "splat.stp_bar_road", Width = 1.5f, Points = StPetersStarterSplat.VillageToBarHeadPath() };
            foreach (var (id, points) in FinnigansLandingLife.Walks()) known[id] = new Line { Id = id, Width = 1.5f, Points = points };
            return known;
        }

        static IEnumerable<T> Load<T>() where T : UnityEngine.Object => AssetDatabase.FindAssets("t:" + typeof(T).Name)
            .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).Where(d => d);

        public static List<Line> LitLines(NightWalkDef walk, IReadOnlyDictionary<string, Line> known) => Lines(walk, known, true);

        /// <summary>The place's every way, lit or left dark: a lamp post must stand clear of them all.</summary>
        public static List<Line> EveryLine(NightWalkDef walk, IReadOnlyDictionary<string, Line> known) => Lines(walk, known, false);

        static List<Line> Lines(NightWalkDef walk, IReadOnlyDictionary<string, Line> known, bool litOnly)
        {
            var lines = new List<Line>();
            foreach (var way in walk.Ways)
            {
                if (litOnly && !way.Lit) continue;
                var line = new Line { Id = way.Id, Width = 1.5f, Points = way.Points };
                if (way.Points == null || way.Points.Length == 0)
                {
                    if (!known.TryGetValue(way.Id, out line)) throw new InvalidOperationException(walk.Id + " names a way nobody drew: " + way.Id);
                }
                line.Points = Cut(line.Points, way.FromMetres, way.ToMetres);
                line.AllNight = way.AllNight;
                lines.Add(line);
            }
            return lines;
        }

        public static Lamp Read(SceneLight light)
        {
            var preset = light.GetComponent<PreconfiguredLight>();
            var mount = preset ? LampMounts.Current.For(light.name, preset.Preset) : default;
            var late = light.GetComponent<LampLateHours>();
            float height = light.LampHeightMeters;
            // A post is drawn on a child in the village and on the lamp itself on a wharf.
            var post = light.transform.Find("Post");
            if (!post && light.GetComponent<SpriteRenderer>()) post = light.transform;
            return new Lamp
            {
                Id = light.name, Position = light.WorldOrigin, Height = height,
                Reach = preset ? PreconfiguredLight.ResolvedReach(preset.Preset, preset.ReachOverrideMetres) : light.ReachMetres,
                Intensity = preset ? LightPresets.For(preset.Preset).Intensity * preset.IntensityScale : light.Intensity,
                EdgeSoftness = LampShadowProfileSoftness, OutAtHour = late ? late.OutAtHour : 0f,
                WallFacing = mount.HasWall ? mount.Facing : Vector2.zero, WallBack = mount.WallBackMetres,
                WallSoft = LampMounts.Current.WallSoftMetres, HasPost = post, Foot = post ? (Vector2)post.position : light.WorldOrigin,
            };
        }

        static float LampShadowProfileSoftness => Pools.PoolEdgeSoftness;
        public static LampShadowProfile Pools => Resources.Load<LampShadowProfile>("LampShadowProfile");

        /// <summary>Lamps that light the ground outdoors in the open scenes, every evening: a fire lit only on some is no lamp.</summary>
        public static List<Lamp> LampsInOpenScenes() =>
            UnityEngine.Object.FindObjectsByType<SceneLight>(FindObjectsInactive.Exclude)
                .Where(l => l.enabled && !l.Indoor && l.Intensity > 0f && l.LampHeightMeters > 0f && !l.GetComponent<VillageHearthHours>())
                .Select(Read).Where(l => l.Reach > 0f).OrderBy(l => l.Id, StringComparer.Ordinal).ToList();

        /// <summary>Doors and ladders the open scenes have, so a place's list can be held against them.</summary>
        public static List<(string id, Vector2 at)> DoorsInOpenScenes()
        {
            var found = new List<(string, Vector2)>();
            foreach (var d in UnityEngine.Object.FindObjectsByType<BuildingInterior>(FindObjectsInactive.Exclude)) found.Add((d.name, d.DoorWorld));
            foreach (var d in UnityEngine.Object.FindObjectsByType<KnockDoor>(FindObjectsInactive.Exclude)) found.Add((d.name, d.transform.position));
            foreach (var d in UnityEngine.Object.FindObjectsByType<HiddenHarbours.Economy.HomeDoor>(FindObjectsInactive.Exclude)) found.Add((d.name, d.transform.position));
            foreach (var d in UnityEngine.Object.FindObjectsByType<WharfLadder>(FindObjectsInactive.Exclude)) found.Add((d.name, d.transform.position));
            foreach (var d in UnityEngine.Object.FindObjectsByType<StoreFront>(FindObjectsInactive.Exclude)) found.Add((d.name, d.transform.position));
            return found;
        }

        public static string Report(NightWalkDef walk, NightLightRuleDef rule, IReadOnlyList<Lamp> lamps)
        {
            var lines = LitLines(walk, KnownLines());
            var text = new StringBuilder();
            void Case(string name, float hour, float visibility, bool allNight)
            {
                var r = Measure(lines, walk.Sights, lamps, rule, Pools, hour, visibility, allNight);
                text.Append(FormattableString.Invariant($"{name}: walked {r.WalkedMetres:0} m, lit {r.LitMetres:0} m, longest black {r.LongestBlack:0.0} m, most pools {r.MostPools} at {r.MostPoolsAt}, dark stretches {r.DarkStretches.Count}, unseen {r.UnseenSights.Count}\n"));
                foreach (var d in r.DarkStretches) text.Append(FormattableString.Invariant($"  dark {d.WayId} {d.From} to {d.To}, {d.Metres:0.0} m\n"));
                foreach (var s in r.UnseenSights) text.Append("  unseen ").Append(s).Append('\n');
            }
            Case("evening, clear", rule.EveningHour, 1f, false);
            Case("evening, fog", rule.EveningHour, rule.FogVisibility, false);
            Case("asleep, clear", rule.SleepingHour, 1f, true);
            Case("asleep, fog", rule.SleepingHour, rule.FogVisibility, true);
            foreach (string wrong in PostsInTheWay(EveryLine(walk, KnownLines()), DoorsInOpenScenes().Select(d => d.at), lamps, rule)) text.Append("  post ").Append(wrong).Append('\n');
            return text.ToString();
        }

        /// <summary>Posts standing in the way: too little of a way left to pass, or too near a door.</summary>
        public static List<string> PostsInTheWay(IEnumerable<Line> ways, IEnumerable<Vector2> doors, IEnumerable<Lamp> lamps, NightLightRuleDef rule)
        {
            var wrong = new List<string>();
            foreach (var l in lamps.Where(l => l.HasPost))
            {
                Vector2 foot = l.Foot;
                foreach (var way in ways)
                {
                    float off = Mathf.Sqrt(WalkedPathMap.DistanceSquared(new WalkedPathMap.Line { Points = way.Points }, foot));
                    if (off < way.Width * .5f && off + way.Width * .5f < rule.PassMetres) wrong.Add(l.Id + " stands in " + way.Id);
                }
                if (doors.Any(d => Vector2.Distance(d, foot) < rule.PostOffDoorMetres)) wrong.Add(l.Id + " stands in a doorway");
            }
            return wrong;
        }

        [MenuItem("Hidden Harbours/World/Measure Night Walk (open scene)")]
        public static void MeasureOpenScene()
        {
            var rule = AssetDatabase.LoadAssetAtPath<NightLightRuleDef>(RulePath);
            string scene = EditorSceneManager.GetActiveScene().name;
            Directory.CreateDirectory("artifacts/night-walks");
            var lamps = LampsInOpenScenes();
            var text = new StringBuilder();
            foreach (var l in lamps) text.Append(FormattableString.Invariant($"lamp,{l.Id},{l.Position.x},{l.Position.y},{l.Height},{l.Reach},{l.Intensity},{l.OutAtHour},{l.WallFacing.x},{l.WallFacing.y},{l.WallBack},{(l.HasPost ? 1 : 0)}\n"));
            foreach (var d in DoorsInOpenScenes()) text.Append(FormattableString.Invariant($"door,{d.id},{d.at.x},{d.at.y}\n"));
            File.WriteAllText("artifacts/night-walks/" + scene + ".csv", text.ToString());
            foreach (var walk in Load<NightWalkDef>().Where(w => w.name.EndsWith(scene, StringComparison.Ordinal)))
            {
                string report = Report(walk, rule, lamps);
                File.WriteAllText("artifacts/night-walks/" + scene + ".txt", report);
                Debug.Log(walk.Id + "\n" + report);
            }
        }

        public static void MeasureStPetersBatch() => MeasureScene("StPeters");
        public static void MeasureRicePointBatch() => MeasureScene("RicePoint");
        public static void MeasureCumberlandBatch() => MeasureScene("Cumberland");
        public static void MeasureFinnigansLandingBatch() => MeasureScene("FinnigansLanding");
        static void MeasureScene(string name)
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity");
            MeasureOpenScene();
        }
    }
}
#endif