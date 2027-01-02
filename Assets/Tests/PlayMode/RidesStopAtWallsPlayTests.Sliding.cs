using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    // The slide of the quad, the trike and the dirt bike away from the heath: every street, path and gate, the
    // beach and the wharf, the grass, dry and wet, and past the people who stand about. With HH_WALLS_OUTPUT set it writes
    // what it measured to sliding.tsv there.
    public partial class RidesStopAtWallsPlayTests
    {
        const float InTheWall = -0.03f;
        static readonly LiveGroundPrintGround Underfoot = new LiveGroundPrintGround();

        static VehicleSlideDef SlideOf(VehicleController m) =>
            AssetDatabase.FindAssets("t:VehicleSlideDef").Select(g => AssetDatabase.LoadAssetAtPath<VehicleSlideDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Single(s => s.Vehicle == m.Vehicle);

        /// <summary>What one machine did in one kind of weather.</summary>
        sealed class Ridden
        {
            public int Ticks, Touched, Stood, Wetted, Kept;
            public float Nearest = float.PositiveInfinity, Widest, Deepest;
            public readonly Dictionary<GroundSurface, float> Furthest = new Dictionary<GroundSurface, float>();
            public readonly List<string> Wrong = new List<string>();
        }

        /// <summary>Metres of water at the wetter of her two axles; 0 on dry land.</summary>
        static float WheelsIn(VehicleController m)
        {
            Vector2 at = m.GetComponent<Rigidbody2D>().position, nose = m.transform.up;
            float Deep(float along) => VehicleGrounding.DepthAt(GameServices.TidalTerrain, GameServices.Environment, GameServices.Clock.TotalSeconds, at + nose * along);
            return Mathf.Max(0f, Deep(m.Vehicle.Mesh.FrontAxleY), Deep(m.Vehicle.Mesh.RearAxleY));
        }

        static bool FrontDry(VehicleController m) => VehicleGrounding.IsDryLandNow(m.GetComponent<Rigidbody2D>().position + (Vector2)m.transform.up * m.Vehicle.Mesh.FrontAxleY);
        static bool RearDry(VehicleController m) => VehicleGrounding.IsDryLandNow(m.GetComponent<Rigidbody2D>().position + (Vector2)m.transform.up * m.Vehicle.Mesh.RearAxleY);

        /// <summary>One tick, and what must be true after it: not in a wall, and how deep a wheel has gone.</summary>
        static void Watch(VehicleController m, float throttle, float steer, bool brake, Ridden told, string where)
        {
            float before = Clearance(m, out _), pace = Mathf.Abs(m.SpeedMetersPerSecond);
            Tick(m, throttle, steer, brake);
            float clear = Clearance(m, out Collider2D near);
            Vector2 at = m.GetComponent<Rigidbody2D>().position;
            told.Ticks++;
            told.Deepest = Mathf.Max(told.Deepest, WheelsIn(m));
            told.Nearest = Mathf.Min(told.Nearest, clear);
            GroundSurface on = Underfoot.SurfaceAt(at);
            told.Furthest.TryGetValue(on, out float most);
            told.Furthest[on] = Mathf.Max(most, Mathf.Abs(m.SlideDegrees));
            if (pace > 1f && Mathf.Abs(m.SpeedMetersPerSecond) < pace * 0.5f) told.Touched++;
            if (told.Wrong.Count > 20) return;
            if (clear < InTheWall && before >= InTheWall) told.Wrong.Add($"{where}: in {PathOf(near)} by {-clear:0.00} at {at}");
        }

        static void StandStill(VehicleController m, Vector2 at, Vector2 course)
        {
            float compass = Mathf.Atan2(course.x, course.y) * Mathf.Rad2Deg;
            Pose(m, at, compass);
            for (int i = 0; i < 200 && (m.SpeedMetersPerSecond != 0f || m.SlideDegrees != 0f); i++) Tick(m, 0f, 0f, true);
            Pose(m, at, compass);
        }

        /// <summary>Flat out down a line with a hand that aims a little way ahead. True when she gets to the end of it.</summary>
        static bool Fast(VehicleController m, Vector2[] line, Ridden told, string where)
        {
            var body = m.GetComponent<Rigidbody2D>();
            float half = m.Vehicle.Mesh.ColliderMaxMeters.y + 0.1f, to = Length(line) - half, s = half;
            while (s < to && !Stands(m, line, s)) s += 0.1f;
            while (to > s && !Stands(m, line, to)) to -= 0.1f;
            if (to - s < 3f) return true;
            StandStill(m, Along(line, s, out Vector2 course), course);
            int held = 0;
            for (int i = 0; i < 3000; i++)
            {
                float best = float.PositiveInfinity, next = s;
                for (float k = s; k <= Mathf.Min(to, s + 2f); k += 0.1f)
                {
                    float d = (Along(line, k, out _) - body.position).sqrMagnitude;
                    if (d < best) { best = d; next = k; }
                }
                s = next;
                told.Widest = Mathf.Max(told.Widest, Mathf.Sqrt(best));
                if (to - s < 0.5f) return true;
                float ahead = 1.3f + 0.35f * Mathf.Abs(m.SpeedMetersPerSecond);
                float off = Vector2.SignedAngle(m.transform.up, Along(line, Mathf.Min(s + ahead, to), out _) - body.position);
                Watch(m, Mathf.Abs(off) > 60f && m.SpeedMetersPerSecond > 2f ? 0f : 1f, Mathf.Clamp(off / 12f, -1f, 1f), false, told, where);
                held = Mathf.Abs(m.SpeedMetersPerSecond) < 0.05f ? held + 1 : 0;
                if (held > 50) { told.Stood++; return false; }
            }
            return false;
        }

        /// <summary>Flat out from a place with the wheel thrown from side to side, whatever is in the way.</summary>
        static void Wild(VehicleController m, Vector2 at, Vector2 course, int beat, Ridden told, string where)
        {
            StandStill(m, at, course);
            if (Clearance(m, out _) < Room || !FrontDry(m) || !RearDry(m)) return;
            for (int i = 0; i < 250; i++) Watch(m, 1f, i < 40 ? 0f : (i / beat) % 2 == 0 ? 1f : -1f, false, told, where);
            if (WheelsIn(m) <= 0f) return;
            // The land's edge holds the axle that leads; the other may swing over it. She must always get out again.
            told.Wetted++;
            for (int i = 0; i < 100; i++) Tick(m, 0f, 0f, true);
            for (int i = 0; i < 150 && WheelsIn(m) > 0f; i++) Tick(m, -1f, 0f, false);
            for (int i = 0; i < 150 && WheelsIn(m) > 0f; i++) Tick(m, 1f, 0f, false);
            if (WheelsIn(m) <= 0f) return;
            told.Kept++;
            told.Wrong.Add($"{where}: kept in the sea at {m.GetComponent<Rigidbody2D>().position}, {WheelsIn(m):0.00} m deep");
        }

        /// <summary>
        /// Each machine, without her slide and with it, dry and soaked: down every way of the island flat out, and wildly from
        /// forty places on them and along the water. The slide may cost her the line; it may not put her in a wall or in the sea,
        /// nor shut a way to somebody who rides it with care.
        /// </summary>
        [UnityTest, Timeout(2400000)]
        public IEnumerator SlidingOffTheTrack_NobodyEndsInAWallOrTheSea()
        {
            yield return Open();
            if (Fault) yield break;
            LowestTide();
            yield return Frames(20);
            Physics2D.simulationMode = SimulationMode2D.Script;
            Time.captureFramerate = 0;
            List<Way> ways = Ways();
            var table = new List<string> { "machine\tslide\twet\tways flat out\tgot through\tstopped short\thard touches a minute\tfurthest off the line m\tnearest m\tended with a wheel in the sea\tcould not get out\tdeepest wheel m\tfurthest slide by ground" };
            List<string> wrong = new List<string>(), plainly = new List<string>();
            foreach (var (name, _) in StPetersMachines.Row)
            {
                VehicleController m = Controller(name);
                Vector2 home = m.transform.position;
                float homeCompass = -m.transform.eulerAngles.z;
                foreach (var (slides, wet) in new[] { (false, 0f), (true, 0f), (true, 1f) })
                {
                    m.Slide = slides ? SlideOf(m) : null;
                    m.GroundWetForced = wet;
                    var told = new Ridden();
                    int ridden = 0, through = 0, places = 0;
                    foreach (Way way in ways)
                        foreach (bool back in new[] { false, true })
                        {
                            Vector2[] line = back ? way.Points.Reverse().ToArray() : way.Points;
                            string where = $"{name} {(slides ? "sliding" : "plain")} {(wet > 0f ? "wet" : "dry")} {way.Name}{(back ? " back" : "")}";
                            ridden++;
                            if (Fast(m, line, told, where)) through++;
                            if (Length(line) < 6f) continue;
                            for (float s = 3f; s < Length(line); s += 25f, places++)
                            {
                                Vector2 at = Along(line, s, out Vector2 course);
                                Wild(m, at, course, 30 + 15 * (places % 4), told, where + " wildly");
                            }
                        }
                    // Along the water and straight at it, from the beach and from the wharf's deck.
                    Rect deck = StPetersWharf.WholeFootprint();
                    foreach (Vector2 at in new[] { new Vector2(181.6f, 6f), new Vector2(178.4f, 0.9f), new Vector2(deck.xMin + 6f, deck.center.y) })
                        for (int k = 0; k < 16; k++)
                            Wild(m, at, Nose(k * 22.5f), 25 + 10 * (k % 5), told, $"{name} {(slides ? "sliding" : "plain")} {(wet > 0f ? "wet" : "dry")} by the water {at} {k * 22.5f}");
                    // With care, a slide shuts nothing: the streets, gates and the wharf at a walk's pace twice over.
                    if (slides)
                        foreach (Way way in ways.Where(w => w.Must))
                        {
                            float half = m.Vehicle.Mesh.ColliderMaxMeters.y + 0.1f, to = Length(way.Points) - half, from = half;
                            while (from < to && !Stands(m, way.Points, from)) from += 0.1f;
                            while (to > from && !Stands(m, way.Points, to)) to -= 0.1f;
                            if (to - from < 0.5f) continue;
                            string now = Ride(m, way.Points, from, to);
                            if (now == "through") continue;
                            m.Slide = null;
                            string plain = Ride(m, way.Points, from, to);
                            m.Slide = SlideOf(m);
                            if (plain == "through") told.Wrong.Add($"{name} {way.Name}, with care: {now}, and through without the slide");
                        }
                    table.Add(string.Join("\t", name.Replace("AtTheStore", ""), slides ? "yes" : "no", wet > 0f ? "yes" : "no", ridden, through, told.Stood,
                        (told.Touched / (told.Ticks * Dt / 60f)).ToString("0.0", CultureInfo.InvariantCulture), told.Widest.ToString("0.0", CultureInfo.InvariantCulture),
                        told.Nearest.ToString("0.000", CultureInfo.InvariantCulture),
                        told.Wetted, told.Kept, told.Deepest.ToString("0.00", CultureInfo.InvariantCulture),
                        string.Join(", ", told.Furthest.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value.ToString("0.0", CultureInfo.InvariantCulture)}"))));
                    Debug.Log("RideSlide " + table[table.Count - 1]);
                    if (slides && told.Deepest > m.Vehicle.Mesh.WheelRadiusMeters) told.Wrong.Add($"{name}: a wheel {told.Deepest:0.00} m deep");
                    if (slides) wrong.AddRange(told.Wrong);
                    else plainly.AddRange(told.Wrong);
                    yield return null;
                }
                m.Slide = null;
                m.GroundWetForced = null;
                StandStill(m, home, Nose(homeCompass));
            }
            if (!string.IsNullOrEmpty(Output)) { Directory.CreateDirectory(Output); File.WriteAllLines(Path.Combine(Output, "sliding.tsv"), table.Concat(wrong).Append("without the slide:").Concat(plainly)); }
            Assert.IsEmpty(wrong, "\n" + string.Join("\n", wrong));
        }

        /// <summary>With the real keys, and the slide she is given when she is mounted: at whoever stands about, and round in front of
        /// them. She stops short of a person or goes by, and they are not moved.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator SlidingPastPeople_TheyAreNotMoved()
        {
            yield return Open();
            if (Fault) yield break;
            VehicleController m = Controller(StPetersMachines.QuadName);
            yield return GetOn(m);
            Assert.IsNotNull(m.Slide, "she slides wherever she is ridden");
            Assert.That(m.SlideStrength, Is.EqualTo(m.Slide.Strength));
            m.GroundWetForced = 1f;
            var people = Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None)
                .Where(p => p.isActiveAndEnabled && VehicleGrounding.IsDryLandNow(p.transform.position)).OrderBy(p => p.name).ToList();
            Assert.That(people, Is.Not.Empty);
            int met = 0;
            float nearest = float.PositiveInfinity, slid = 0f;
            foreach (VillagerRoutine person in people)
            {
                Vector2 stood = person.transform.position;
                int runs = 0;
                for (int k = 0; k < 16 && runs < 3; k++)
                {
                    Vector2 way = Nose(k * 22.5f);
                    bool open = true;
                    for (float d = 2.5f; d <= 11f && open; d += 0.5f)
                        open = VehicleGrounding.IsDryLandNow(stood - way * d) && Clearance(m, stood - way * d, way, out _) > 0.15f;
                    if (!open) continue;
                    yield return Keys(100, Key.Space);
                    Pose(m, stood - way * 11f, k * 22.5f);
                    yield return Keys(3);
                    Assert.That(Vector2.Distance(person.transform.position, stood), Is.LessThan(0.02f), person.name + " is walking; the clock should be still");
                    // At them; then hard over at the last moment, one way and the other.
                    for (int f = 0; f < 140; f++)
                    {
                        Hold(runs == 0 || f < 55 ? new[] { Key.W } : new[] { Key.W, runs == 1 ? Key.A : Key.D });
                        yield return null;
                        slid = Mathf.Max(slid, Mathf.Abs(m.SlideDegrees));
                        float clear = Clearance(m, out Collider2D near);
                        nearest = Mathf.Min(nearest, clear);
                        Assert.That(clear, Is.GreaterThan(InTheWall), $"{person.name} run {runs} frame {f}: in {PathOf(near)}");
                        Assert.That(Vector2.Distance(person.transform.position, stood), Is.LessThan(0.02f), $"{person.name} run {runs} frame {f}: moved");
                    }
                    runs++;
                }
                if (runs > 0) met++;
            }
            Record("people.txt", $"{people.Count} people, {met} ridden at, furthest slide {slid:0.0}, nearest to anything solid {nearest:0.000} m");
            Debug.Log($"RideSlide people {people.Count}, ridden at {met}, slide {slid:0.0}, nearest {nearest:0.000}");
            Assert.That(met, Is.GreaterThan(0), "nobody stood where she could ride at them");
            Assert.That(slid, Is.GreaterThan(5f), "and she did slide");
            yield return Keys(100, Key.Space);
        }
    }
}
