using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The quad, the trike and the enduro against St Peters itself</b>: ridden with real key presses into
    /// the store, a yard fence, the apple tree and a hull ashore, and then down every street, path and gate of
    /// the island to see that nothing which used to be open has been shut.
    ///
    /// <para>Nothing asserted here needs a renderer. With <c>HH_WALLS_OUTPUT</c> set to a folder it also writes
    /// pictures, film frames and the clearance table there; with <c>HH_WALLS_FAULT=1</c> as well, the machines
    /// have the wall rule switched off, which is how they drove before it.</para>
    /// </summary>
    public partial class RidesStopAtWallsPlayTests
    {
        const float Dt = 0.02f;
        const float Lowest = 1.0f;                 // metres of clear run a target must have in front of it
        static readonly string Output = System.Environment.GetEnvironmentVariable("HH_WALLS_OUTPUT");
        static readonly bool Fault = System.Environment.GetEnvironmentVariable("HH_WALLS_FAULT") == "1";

        WharfNightStage _stage;
        Keyboard _keyboard;
        InputSettings _original, _temporary;
        ControlSwitcher _switcher;
        VehicleDashHost _host;
        readonly List<VehicleDashHost> _previous = new List<VehicleDashHost>();
        readonly List<VehicleDef> _switchedOff = new List<VehicleDef>();
        SimulationMode2D _simulation;

        static bool Pictures => !string.IsNullOrEmpty(Output) &&
                                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

        // =============================================================================================
        //  THE STAGE
        // =============================================================================================

        IEnumerator Open()
        {
            _simulation = Physics2D.simulationMode;
            _stage = new WharfNightStage("StPeters", "RidesStopAtWalls");
            yield return _stage.Load();
            Time.timeScale = 1f;
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.OpeningCinematicRunning = false;
            ShellFlow.Reset();
            TitleScreen.CloseIfOpen();
            InteractionGate.Reset();
            GameServices.Clock.IsPaused = GameServices.Clock.IsHeld = false;
            GameServices.Clock.TimeScale = 0;
            _original = InputSystem.settings;
            _temporary = Object.Instantiate(_original);
            _temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _temporary.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _temporary;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(_keyboard);
            _switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.IsNotNull(_switcher);

            // Another class may have cleared the vehicle signal: a dash that listens afresh.
            foreach (var host in Object.FindObjectsByType<VehicleDashHost>(FindObjectsSortMode.None))
            {
                _previous.Add(host);
                host.enabled = false;
            }
            _host = new GameObject("Ride instruments").AddComponent<VehicleDashHost>();

            Time.captureFramerate = 50;
            HudScreen.Override(new Vector2Int(1280, 720));
            GameServices.Clock.SeekTo(1.5d * GameServices.Config.SecondsPerDay);       // noon
            yield return Frames(20);

            if (!Fault) yield break;
            foreach (var (name, _) in StPetersMachines.Row)
            {
                VehicleDef def = Controller(name).Vehicle;
                if (!def.StopsAtWalls) continue;
                def.StopsAtWalls = false;
                _switchedOff.Add(def);
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            Physics2D.simulationMode = _simulation;
            foreach (VehicleDef def in _switchedOff) def.StopsAtWalls = true;
            _switchedOff.Clear();
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_original != null) InputSystem.settings = _original;
            if (_temporary != null) Object.Destroy(_temporary);
            if (_host != null) Object.Destroy(_host.gameObject);
            foreach (var previous in _previous) if (previous) previous.enabled = true;
            _previous.Clear();
            HudScreen.Reset();
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        static IEnumerator Frames(int count)
        {
            while (count-- > 0) yield return null;
        }

        IEnumerator Keys(int frames, params Key[] held)
        {
            Hold(held);
            yield return Frames(frames);
        }

        void Hold(params Key[] held)
        {
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(held));
        }

        static VehicleController Controller(string name)
        {
            GameObject go = GameObject.Find(name);
            Assert.IsNotNull(go, $"{name} is not on the island");
            return go.GetComponent<VehicleController>();
        }

        static void Pose(VehicleController m, Vector2 at, float compass)
        {
            var body = m.GetComponent<Rigidbody2D>();
            m.transform.SetPositionAndRotation(new Vector3(at.x, at.y, m.transform.position.z),
                                               Quaternion.Euler(0f, 0f, -compass));
            body.position = at;
            body.rotation = -compass;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Physics2D.SyncTransforms();
        }

        /// <summary>Walk up to her where she stands and get on with the key.</summary>
        IEnumerator GetOn(VehicleController m)
        {
            var door = m.GetComponent<VehicleDoor>();
            Transform player = GameServices.PlayerTransform;
            player.position = door.DoorWorldPosition;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = door.DoorWorldPosition; body.linearVelocity = Vector2.zero; }
            Physics2D.SyncTransforms();
            yield return Keys(3);
            yield return Keys(3, Key.E);
            yield return Keys(10);
            Assert.AreEqual(ControlMode.Driving, _switcher.Mode, m.name);
            Assert.AreSame(door, _switcher.DrivenSeat);
        }

        IEnumerator GetOff(VehicleController m)
        {
            yield return Keys(60, Key.Space);
            yield return Keys(3, Key.E);
            yield return Keys(4);
            Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode, m.name);
        }

        static float Clearance(VehicleController m, out Collider2D nearest) => Clearance(m, m.GetComponent<Rigidbody2D>().position,
                                                                                         m.transform.up, out nearest);

        static float Clearance(VehicleController m, Vector2 at, Vector2 nose, out Collider2D nearest) =>
            VehicleWallContact.ClearanceMeters(m.Vehicle, m.transform, at, nose, 3f, out nearest);

        static Vector2 Nose(float compass) =>
            new Vector2(Mathf.Sin(compass * Mathf.Deg2Rad), Mathf.Cos(compass * Mathf.Deg2Rad));

        static string PathOf(Component c)
        {
            if (c == null) return "nothing";
            string path = c.name;
            for (Transform t = c.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
            return path;
        }

        // =============================================================================================
        //  1 and 8. INTO THE STORE, A FENCE, A TREE AND A BOAT
        // =============================================================================================

        sealed class Target
        {
            public string Name;
            public Collider2D Solid;
            public float[] From;             // the compass courses to try, best first
            public Vector2 Start;
            public float Compass, Run;
        }

        static Collider2D SolidAt(Vector2 at)
        {
            var found = new List<Collider2D>();
            Physics2D.OverlapPoint(at, new ContactFilter2D { useTriggers = false }, found);
            Assert.AreEqual(1, found.Count, $"one solid is expected at {at}");
            return found[0];
        }

        /// <summary>The school's fence, from the street: nothing stands between it and the camera.</summary>
        static readonly Vector2 Fence = new Vector2(-14.3f, 30f);

        static List<Target> Targets()
        {
            float[] all = { 0f, 180f, 90f, 270f, 45f, 135f, 225f, 315f };
            Collider2D tree = Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None)
                .FirstOrDefault(c => !c.isTrigger && PathOf(c).Contains("old_apple"));
            Assert.IsNotNull(tree, "the old apple tree has no trunk");
            GameObject keelUp = GameObject.Find("StPetersKeelUpDory");
            Assert.IsNotNull(keelUp);
            Collider2D dory = keelUp.GetComponentsInChildren<Collider2D>().First(c => !c.isTrigger);
            return new List<Target>
            {
                new Target { Name = "store", Solid = SolidAt(new Vector2(0f, 32.3f)), From = new[] { 0f } },
                new Target { Name = "fence", Solid = SolidAt(Fence), From = new[] { 0f } },
                new Target { Name = "tree", Solid = tree, From = all },
                new Target { Name = "boat", Solid = dory, From = all },
            };
        }

        /// <summary>Find a straight run at it over open dry ground, longest first.</summary>
        static bool FindRun(VehicleController m, Target target)
        {
            foreach (float compass in target.From)
            {
                Vector2 nose = Nose(compass);
                Vector2 aim = target.Solid.bounds.center;
                if (target.Name == "store") aim = new Vector2(0f, 32.3f);
                if (target.Name == "fence") aim = Fence;

                // Back from the solid until she is clear of it, then on back while the way stays open.
                float touch = -1f, open = -1f;
                for (float d = 0f; d < 16f; d += 0.05f)
                {
                    Vector2 at = aim - nose * d;
                    float clear = Clearance(m, at, nose, out Collider2D nearest);
                    if (touch < 0f)
                    {
                        if (clear > 0.02f) touch = d;
                        continue;
                    }
                    bool ours = nearest == null || nearest == target.Solid;
                    if ((!ours && clear < 0.25f) || !VehicleGrounding.IsDryLandNow(at)) break;
                    open = d;
                    if (d - touch > 7f) break;
                }
                if (touch < 0f || open - touch < Lowest) continue;
                target.Start = aim - nose * open;
                target.Compass = compass;
                target.Run = open - touch;
                return true;
            }
            return false;
        }

        /// <summary>Everything on the island a walker cannot walk through, by where it hangs in the scene: how
        /// many, what shape, which physics layer. Things that only look solid are not in it, and stop nobody.</summary>
        static string Census() => string.Join("\n", Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None)
            .Where(c => !c.isTrigger && c.enabled)
            .GroupBy(c =>
            {
                string[] path = PathOf(c).Split('/');
                return $"{path[0]}\t{(path.Length > 2 ? path[1] : "")}\t{c.name}\t{c.GetType().Name}\t{LayerMask.LayerToName(c.gameObject.layer)}";
            })
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => $"{g.Count()}\t{g.Key}"));

        [UnityTest, Timeout(1200000)]
        public IEnumerator RiddenWithTheKeys_IntoTheStoreAFenceATreeAndABoat_SheStops()
        {
            yield return Open();
            if (!string.IsNullOrEmpty(Output)) Record("solids.tsv", Census());
            var missed = new List<string>();
            foreach (var (name, _) in StPetersMachines.Row)
            {
                VehicleController m = Controller(name);
                Vector2 home = m.transform.position;
                float homeCompass = -m.transform.eulerAngles.z;
                yield return GetOn(m);
                foreach (Target target in Targets())
                {
                    Assert.IsTrue(FindRun(m, target), $"{name}: no open run at the {target.Name}");
                    Pose(m, target.Start, target.Compass);
                    yield return Keys(Pictures ? 60 : 10, Key.Space);

                    float fastest = 0f, deepest = float.PositiveInfinity;
                    Vector2 nose = Nose(target.Compass);
                    Hold(Key.W);
                    bool pictured = false;
                    for (int i = 0; i < 400; i++)
                    {
                        yield return null;
                        float speed = m.SpeedMetersPerSecond;
                        fastest = Mathf.Max(fastest, speed);
                        deepest = Mathf.Min(deepest, Clearance(m, out _));
                        if (Fault && !pictured && Vector2.Dot(m.GetComponent<Rigidbody2D>().position - target.Start, nose) > target.Run + 1.1f)
                        {
                            pictured = true;
                            yield return Still($"before-{target.Name}-{name}");
                        }
                        if (Fault && Vector2.Dot(m.GetComponent<Rigidbody2D>().position - target.Start, nose) > target.Run + 6f) break;
                        if (!Fault && speed == 0f && fastest > 1f && i > 60) break; // a tree rolls her back a little first
                    }

                    float rest = Clearance(m, out Collider2D nearest);
                    string line = $"RideHeadOn {name} {target.Name}: course {target.Compass:0}, run {target.Run:0.0} m, " +
                                  $"top {fastest:0.0} m/s, ends at {m.SpeedMetersPerSecond:0.00} m/s, " +
                                  $"{rest:0.000} m from {PathOf(nearest)}, least {deepest:0.000} m";
                    Debug.Log(line);
                    Record("head-on.txt", line);
                    if (Fault) { yield return Keys(80, Key.Space); continue; }

                    if (fastest < 1.5f) missed.Add(line + " | she never got going");
                    if (m.SpeedMetersPerSecond != 0f) missed.Add(line + " | the needle is not at nothing");
                    if (deepest <= 0f) missed.Add(line + " | she was inside it");
                    if (nearest != target.Solid || rest > 0.03f) missed.Add(line + " | she did not stop at it");
                    if (Pictures) yield return Still($"after-{target.Name}-{name}");

                    // And out again, with the key a player would use.
                    Vector2 held = m.GetComponent<Rigidbody2D>().position;
                    yield return Keys(70, Key.S);
                    float back = Vector2.Dot(m.GetComponent<Rigidbody2D>().position - held, -nose);
                    if (back < 0.4f) missed.Add(line + $" | backed only {back:0.00} m");
                    yield return Keys(40, Key.Space);
                }
                if (!Fault) yield return IntoAHullFreeToMove(m, missed);
                Pose(m, home, homeCompass);
                yield return GetOff(m);
            }
            Assert.IsEmpty(missed, string.Join("\n", missed));
        }

        /// <summary>A hull nothing holds, light as a dinghy, across her way: she stops at it and it never feels her.</summary>
        IEnumerator IntoAHullFreeToMove(VehicleController m, List<string> missed)
        {
            Target grass = Targets().First(t => t.Name == "tree");             // open ground in front of it
            Assert.IsTrue(FindRun(m, grass));
            var hull = new GameObject("Free hull").AddComponent<Rigidbody2D>();
            _stage.Track(hull.gameObject);
            hull.gravityScale = 0f;
            hull.gameObject.AddComponent<CapsuleCollider2D>().size = new Vector2(2f, 1f);
            Vector2 at = grass.Start + Nose(grass.Compass) * 3.5f;
            hull.transform.position = at;
            Pose(m, grass.Start, grass.Compass);
            yield return Keys(10, Key.Space);
            Assert.That(Vector2.Distance(hull.position, at), Is.LessThan(0.001f), "the hull was put down in something");
            yield return Keys(150, Key.W);
            float rest = Clearance(m, out Collider2D nearest);
            if (nearest == null || nearest.attachedRigidbody != hull || rest <= 0f || m.SpeedMetersPerSecond != 0f)
                missed.Add($"{m.name}: {m.SpeedMetersPerSecond:0.00} m/s, {rest:0.000} m from {PathOf(nearest)}, not stopped at the free hull");
            if (Vector2.Distance(hull.position, at) > 0.001f) missed.Add($"{m.name}: she shoved the free hull {Vector2.Distance(hull.position, at):0.0000} m");
            Object.DestroyImmediate(hull.gameObject);
        }

        /// <summary>The frame rate only changes how many ticks a frame holds; it must not change what a wall does.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator At25_60And144FramesASecond_TheWallAndTheFenceHold()
        {
            yield return Open();
            if (Fault) yield break;
            VehicleController m = Controller(StPetersMachines.EnduroName);         // the fastest of the three
            yield return GetOn(m);
            var body = m.GetComponent<Rigidbody2D>();
            foreach (int fps in new[] { 25, 60, 144 })
            {
                Time.captureFramerate = fps;
                var store = Targets()[0];
                Assert.IsTrue(FindRun(m, store));
                Pose(m, store.Start, store.Compass);
                yield return Keys(fps / 5, Key.Space);
                Hold(Key.W);
                for (int i = 0; i < fps * 4; i++)
                {
                    yield return null;
                    Assert.That(Clearance(m, out _), Is.GreaterThan(0f), $"{fps} frames a second: inside the store wall");
                }
                Assert.AreEqual(0f, m.SpeedMetersPerSecond, $"{fps} frames a second");
                Vector2 at = body.position;
                yield return Keys(fps, Key.W);
                Assert.That(Vector2.Distance(at, body.position), Is.LessThan(0.002f), $"{fps} frames a second: she shakes");

                // Along the farmhouse's north fence at a slant, on the open side of it.
                Pose(m, new Vector2(33.5f, 24.2f), 108f);
                yield return Keys(fps / 5, Key.Space);
                Hold(Key.W);
                float slid = 0f;
                for (int i = 0; i < fps * 3 && body.position.x < 46f; i++)
                {
                    yield return null;
                    Assert.That(Clearance(m, out _), Is.GreaterThan(0f), $"{fps} frames a second: inside the fence");
                    Assert.That(Mathf.DeltaAngle(body.rotation, -108f), Is.EqualTo(0f).Within(0.05f), "the fence turned her");
                    if (Clearance(m, out _) < 0.03f) slid = Mathf.Max(slid, m.SpeedMetersPerSecond);
                }
                Assert.That(slid, Is.GreaterThan(3f), $"{fps} frames a second: she stuck to the fence");
                Assert.That(body.position.x, Is.GreaterThan(44f), $"{fps} frames a second: she did not slide along");
                yield return Keys(fps, Key.Space);
            }
        }

        // =============================================================================================
        //  6. GETTING OFF BESIDE A WALL
        // =============================================================================================

        [UnityTest, Timeout(1200000)]
        public IEnumerator BesideTheStoreWall_SheStepsOffOnTheOpenSide_AndWalledInSheStaysOn()
        {
            yield return Open();
            if (Fault) yield break;
            var feet = GameServices.PlayerTransform.GetComponent<CircleCollider2D>();
            Assert.IsNotNull(feet, "the walker has no footprint");
            var solids = new ContactFilter2D { useTriggers = false };
            var found = new List<Collider2D>();
            foreach (var (name, _) in StPetersMachines.Row)
            {
                VehicleController m = Controller(name);
                Vector2 home = m.transform.position;
                float homeCompass = -m.transform.eulerAngles.z, half = m.Vehicle.Mesh.ColliderMaxMeters.x;
                yield return GetOn(m);

                // Nose south along the outside of the store's west wall: her street side is the wall.
                Vector2 at = new Vector2(-1.5f - half - 0.08f, 35.6f);
                Pose(m, at, 180f);
                yield return Keys(5);
                Assert.That(Clearance(m, out _), Is.InRange(0.02f, 0.2f), $"{name} is not beside the wall");
                yield return Keys(3, Key.E);
                yield return Keys(4);
                Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode, name);
                Assert.That(GameServices.PlayerTransform.position.x, Is.LessThan(at.x), $"{name}: she got off into the store");
                Physics2D.SyncTransforms();
                feet.Overlap(solids, found);
                Assert.IsEmpty(found.Where(c => !c.transform.IsChildOf(GameServices.PlayerTransform)).Select(PathOf),
                    $"{name}: she is standing in something");

                // A wall on the open side too.
                yield return GetOn2(m);
                var other = new GameObject("Second wall").AddComponent<BoxCollider2D>();
                _stage.Track(other.gameObject);
                other.size = new Vector2(0.3f, 8f);
                other.transform.position = new Vector2(at.x - half - 0.4f, at.y);
                Physics2D.SyncTransforms();
                var told = new List<string>();
                void Hear(DevNotice notice) => told.Add(notice.Text);
                EventBus.Subscribe<DevNotice>(Hear);
                yield return Keys(3, Key.E);
                yield return Keys(4);
                EventBus.Unsubscribe<DevNotice>(Hear);
                Assert.AreEqual(ControlMode.Driving, _switcher.Mode, $"{name}: she got off into a wall");
                CollectionAssert.Contains(told, ControlSwitcher.NoticeNoRoomToStepOff);
                if (Pictures && name == StPetersMachines.QuadName) yield return Still("after-no-room-to-step-off");
                Object.DestroyImmediate(other.gameObject);

                Pose(m, home, homeCompass);
                yield return GetOff(m);
            }
        }

        /// <summary>Get on from wherever she was put down: the key, from the far side.</summary>
        IEnumerator GetOn2(VehicleController m)
        {
            yield return Keys(6);
            yield return Keys(3, Key.E);
            yield return Keys(6);
            Assert.AreEqual(ControlMode.Driving, _switcher.Mode, $"{m.name}: she could not get back on from the open side");
        }

        // =============================================================================================
        //  4. WHAT MUST STAY PASSABLE
        // =============================================================================================

        sealed class Way
        {
            public string Name, Kind;
            public Vector2[] Points;
            public bool Must;                 // a street, a track, a gate, the crossing, the wharf
        }

        static List<Way> Ways()
        {
            var ways = new List<Way>();
            foreach (string guid in AssetDatabase.FindAssets("t:RouteDef", new[] { "Assets/_Project/Data/Regions/StPetersVillage" }))
            {
                var r = AssetDatabase.LoadAssetAtPath<RouteDef>(AssetDatabase.GUIDToAssetPath(guid));
                ways.Add(new Way { Name = r.Id.Replace("route.stpeters.", ""), Kind = $"{r.Class} {r.WidthMetres:0.0}",
                                   Points = r.Points, Must = r.Class == "street" });
            }
            foreach (string guid in AssetDatabase.FindAssets("t:PathDef", new[] { "Assets/_Project/Data/Terrain/StPetersPlan" }))
            {
                var p = AssetDatabase.LoadAssetAtPath<PathDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (p.Points.Length < 2) continue;
                ways.Add(new Way { Name = p.Id.Replace("path.stp_", "").Replace("path.", ""), Kind = $"{p.Kind} {p.Width:0.0}",
                                   Points = p.Points, Must = p.Kind != PathKind.Footpath });
            }
            foreach (Yard yard in StPetersYards.Yards)
                foreach (Vector2 gate in yard.Gates)
                {
                    Vector2 across = GateCourse(yard, gate);
                    ways.Add(new Way { Name = yard.Name + " gate", Kind = "gate", Must = true,
                                       Points = new[] { gate - across * 1.6f, gate + across * 1.6f } });
                }
            Rect deck = StPetersWharf.WholeFootprint();
            float middle = deck.center.y, end = deck.xMin;
            while (end < deck.xMax && VehicleGrounding.IsDryLandNow(new Vector2(end + 1f, middle))) end += 0.25f;
            Debug.Log($"RideWay the wharf runs {deck.xMin:0.0} to {deck.xMax:0.0}, dry to a wheel as far as {end:0.0}");
            ways.Add(new Way { Name = "wharf ramp and deck", Kind = "wharf", Must = true,
                               // From the beach path: the fuel shed stands square in front of the ramp.
                               Points = new[] { new Vector2(178.4f, 0.9f), new Vector2(deck.xMin + 2f, middle), new Vector2(end, middle) } });
            ways.Add(new Way { Name = "beach under the landing", Kind = "beach",
                               Points = new[] { new Vector2(178.4f, 0.9f), new Vector2(181.6f, 6f), new Vector2(184.1f, 12.1f) } });
            return ways;
        }

        /// <summary>Square to the fence the gate stands in, on the map.</summary>
        static Vector2 GateCourse(in Yard yard, Vector2 gate)
        {
            float best = float.PositiveInfinity;
            Vector2 along = Vector2.right;
            IReadOnlyList<Vector2> corners = yard.Polygon.Vertices;
            for (int i = 0; i < corners.Count; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % corners.Count], side = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(gate - a, side) / side.sqrMagnitude);
                float d = (a + side * t - gate).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                along = side.normalized;
            }
            return new Vector2(-along.y, along.x);
        }

        static float Length(Vector2[] points)
        {
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += Vector2.Distance(points[i - 1], points[i]);
            return length;
        }

        static Vector2 Along(Vector2[] points, float s, out Vector2 course)
        {
            course = Vector2.up;
            for (int i = 1; i < points.Length; i++)
            {
                float side = Vector2.Distance(points[i - 1], points[i]);
                if (side < 1e-4f) continue;
                course = (points[i] - points[i - 1]) / side;
                if (s <= side || i == points.Length - 1) return points[i - 1] + course * Mathf.Min(s, side);
                s -= side;
            }
            return points[points.Length - 1];
        }

        /// <summary>
        /// Every street, path and gate of the island with every machine, both ways: first how much room there is
        /// on the middle of the line, then ridden end to end on her own pedals and wheel. A way she fits is one
        /// she must get through without being held.
        /// </summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator EveryStreetPathAndGate_StaysPassable()
        {
            yield return Open();
            if (Fault) yield break;
            LowestTide();
            yield return Frames(20);
            Physics2D.simulationMode = SimulationMode2D.Script;
            Time.captureFramerate = 0;

            var table = new List<string> { "way\tkind\tmachine\tdirection\tnarrowest m\tat\tbeside\tridden" };
            var shut = new List<string>();
            List<Way> ways = Ways();
            Assert.Greater(ways.Count, 40, "the island's ways were not found");
            foreach (var (name, _) in StPetersMachines.Row)
            {
                VehicleController m = Controller(name);
                Vector2 home = m.transform.position;
                float homeCompass = -m.transform.eulerAngles.z;
                float half = m.Vehicle.Mesh.ColliderMaxMeters.y + 0.1f;
                foreach (Way way in ways)
                    foreach (bool back in new[] { false, true })
                    {
                        Vector2[] line = back ? way.Points.Reverse().ToArray() : way.Points;
                        float length = Length(line), from = half, to = length - half;
                        if (to - from < 0.5f) { from = 0f; to = length; }

                        // A line that ends at a door or in a bed: she sets out from, and is asked to reach, the
                        // first place on it she can stand. Put down inside a wall she would be let out of it.
                        float set = from, stop = to;
                        while (set < stop && !Stands(m, line, set)) set += 0.1f;
                        while (stop > set && !Stands(m, line, stop)) stop -= 0.1f;

                        float room = float.PositiveInfinity;
                        Vector2 where = line[0];
                        Collider2D beside = null;
                        for (float s = from; s <= to; s += 0.1f)
                        {
                            Vector2 at = Along(line, s, out Vector2 course);
                            float d = Clearance(m, at, course, out Collider2D near);
                            if (d >= room) continue;
                            room = d;
                            where = at;
                            beside = near;
                        }

                        string ridden = stop - set < 0.5f ? "she fits nowhere on it" : Ride(m, line, set, stop);
                        bool through = ridden == "through";
                        if (!through)
                        {
                            // The line on the plan runs through something. Is there a way round it to the far end?
                            Vector2[] round = WayRound(m, line, set, stop);
                            string again = round == null ? "no way round" : Ride(m, round, 0f, Length(round));
                            if (again == "through")
                            {
                                through = true;
                                ridden += $"; round it, through ({Length(round):0} m for {stop - set:0} m)";
                            }
                            else ridden += "; " + (round == null ? again : "round it, " + again);
                        }
                        if (set - from + to - stop > 0.5f) ridden += $"; ends short, {set - from:0.0} and {to - stop:0.0} m";
                        table.Add(string.Join("\t", way.Name, way.Kind, name.Replace("AtTheStore", ""), back ? "back" : "out",
                            room >= 3f ? "over 3" : room.ToString("0.00", CultureInfo.InvariantCulture),
                            $"{where.x:0.0},{where.y:0.0}", PathOf(beside), ridden));
                        if (!through && (way.Must || room > 0.1f)) shut.Add(table[table.Count - 1]);
                    }
                Pose(m, home, homeCompass);
                yield return null;
            }
            foreach (string row in table) if (row.Contains("gate\t") || !row.EndsWith("through")) Debug.Log("RideWay " + row);
            Record("clearance.tsv", string.Join("\n", table));
            Assert.IsEmpty(shut, "\n" + string.Join("\n", shut));
        }

        // The search for a way round moves her a metre at a time on eight courses, half a right angle a move.
        const float Cell = 0.25f, Room = 0.06f, Wander = 14f;
        static readonly Vector2Int[] Moves =
        {
            new Vector2Int(0, 4), new Vector2Int(3, 3), new Vector2Int(4, 0), new Vector2Int(3, -3),
            new Vector2Int(0, -4), new Vector2Int(-3, -3), new Vector2Int(-4, 0), new Vector2Int(-3, 3),
        };

        /// <summary>The shortest way from one end of a line to the other that she fits, on dry ground and never
        /// far from the line; null when there is none. What it finds is then ridden: this only says where.</summary>
        static Vector2[] WayRound(VehicleController m, Vector2[] line, float from, float to)
        {
            Vector2 start = Along(line, from, out Vector2 set), goal = Along(line, to, out _);
            Vector2 low = start, high = start;
            foreach (Vector2 p in line) { low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
            low -= Vector2.one * Wander;
            high += Vector2.one * Wander;

            var fits = new Dictionary<Vector3Int, bool>();
            bool Fits(Vector2Int cell, int course)
            {
                var key = new Vector3Int(cell.x, cell.y, course);
                if (fits.TryGetValue(key, out bool known)) return known;
                Vector2 at = start + (Vector2)cell * Cell, nose = ((Vector2)Moves[course]).normalized;
                bool open = at.x > low.x && at.y > low.y && at.x < high.x && at.y < high.y
                            && VehicleGrounding.IsDryLandNow(at) && VehicleGrounding.IsDryLandNow(at + nose)
                            && Clearance(m, at, nose, out _) >= Room;
                return fits[key] = open;
            }

            var came = new Dictionary<Vector3Int, Vector3Int>();
            var cost = new Dictionary<Vector3Int, float>();
            var open = new SortedSet<(float score, int order, Vector3Int at)>(
                Comparer<(float score, int order, Vector3Int at)>.Create((a, b) =>
                    a.score != b.score ? a.score.CompareTo(b.score) : a.order.CompareTo(b.order)));
            int count = 0;
            for (int d = 0; d < Moves.Length; d++)
            {
                var first = new Vector3Int(0, 0, d);
                if (Vector2.Angle(set, Moves[d]) > 91f || !Fits(Vector2Int.zero, d)) continue;
                cost[first] = 0f;
                open.Add((Vector2.Distance(start, goal), count++, first));
            }

            while (open.Count > 0 && cost.Count < 60000)
            {
                var best = open.Min;
                open.Remove(best);
                Vector3Int here = best.at;
                Vector2 at = start + new Vector2(here.x, here.y) * Cell;
                if (Vector2.Distance(at, goal) < 0.8f)
                {
                    var way = new List<Vector2> { at };
                    while (came.TryGetValue(here, out Vector3Int before))
                    {
                        here = before;
                        way.Add(start + new Vector2(here.x, here.y) * Cell);
                    }
                    way.Reverse();
                    return way.Count > 1 ? way.ToArray() : null;
                }
                for (int turn = -1; turn <= 1; turn++)
                {
                    int course = (here.z + turn + 8) % 8;
                    Vector2Int move = Moves[course], step = new Vector2Int(Math.Sign(move.x), Math.Sign(move.y));
                    int steps = Mathf.Max(Mathf.Abs(move.x), Mathf.Abs(move.y));
                    var cell = new Vector2Int(here.x, here.y);
                    bool clear = Fits(cell, course);
                    for (int i = 0; i < steps && clear; i++) clear = Fits(cell += step, course);
                    if (!clear) continue;
                    var next = new Vector3Int(cell.x, cell.y, course);
                    float paid = cost[new Vector3Int(here.x, here.y, here.z)] + ((Vector2)move).magnitude * Cell + (turn == 0 ? 0f : 0.2f);
                    if (cost.TryGetValue(next, out float had) && had <= paid) continue;
                    cost[next] = paid;
                    came[next] = here;
                    open.Add((paid + Vector2.Distance(start + (Vector2)cell * Cell, goal), count++, next));
                }
            }
            return null;
        }

        static bool Stands(VehicleController m, Vector2[] line, float s)
        {
            Vector2 at = Along(line, s, out Vector2 course);
            return Clearance(m, at, course, out _) >= Room;
        }
        /// <summary>Ride the line with pedals and wheel, a tick at a time.</summary>
        static string Ride(VehicleController m, Vector2[] line, float from, float to)
        {
            var body = m.GetComponent<Rigidbody2D>();
            Vector2 start = Along(line, from, out Vector2 course);
            Pose(m, start, Mathf.Atan2(course.x, course.y) * Mathf.Rad2Deg);
            for (int i = 0; i < 100 && m.SpeedMetersPerSecond != 0f; i++) Tick(m, 0f, 0f, true);
            Pose(m, start, Mathf.Atan2(course.x, course.y) * Mathf.Rad2Deg);

            float s = from;
            int held = 0;
            int ticks = Mathf.CeilToInt((to - from) / 1.2f / Dt) + 400;
            for (int i = 0; i < ticks; i++)
            {
                // The nearest point of the line a little ahead of the last one, then aim past it.
                float best = float.PositiveInfinity, next = s;
                for (float k = s; k <= Mathf.Min(to, s + 1f); k += 0.05f)
                {
                    float d = (Along(line, k, out _) - body.position).sqrMagnitude;
                    if (d < best) { best = d; next = k; }
                }
                s = next;
                if (to - s < 0.15f) return "through";
                if (!VehicleGrounding.IsDryLandNow(body.position + (Vector2)m.transform.up * m.Vehicle.Mesh.FrontAxleY))
                    return $"water at {body.position.x:0.0},{body.position.y:0.0}";

                Vector2 aim = Along(line, Mathf.Min(s + 1.3f, to + 0.6f), out Vector2 ahead);
                if (s + 1.3f > to) aim += ahead * 0.6f;
                float off = Vector2.SignedAngle(m.transform.up, aim - body.position);    // positive to the left
                float wanted = Mathf.Abs(off) > 25f ? 1.2f : 3f;
                Tick(m, m.SpeedMetersPerSecond < wanted ? 0.8f : 0f, Mathf.Clamp(off / 12f, -1f, 1f), m.SpeedMetersPerSecond > wanted + 0.6f);
                held = m.SpeedMetersPerSecond < 0.05f ? held + 1 : 0;
                if (held > 50)
                {
                    Clearance(m, out Collider2D wall);
                    return $"held at {body.position.x:0.0},{body.position.y:0.0} by {PathOf(wall)}";
                }
            }
            return $"lost at {body.position.x:0.0},{body.position.y:0.0}";
        }

        static void Tick(VehicleController m, float throttle, float steer, bool brake)
        {
            m.Throttle = throttle;
            m.SteerDemand = steer;
            m.Brake = brake;
            m.StepPhysics(Dt);
            // Only she moves, by the velocity she was just given: stepping the whole island eighty thousand
            // times would move the boats with it.
            var body = m.GetComponent<Rigidbody2D>();
            Vector2 at = body.position + body.linearVelocity * Dt;
            float turn = body.rotation + body.angularVelocity * Dt;
            m.transform.SetPositionAndRotation(new Vector3(at.x, at.y, m.transform.position.z), Quaternion.Euler(0f, 0f, turn));
            body.position = at;
            body.rotation = turn;
        }

        static void LowestTide()
        {
            double day = GameServices.Config.SecondsPerDay, best = day;
            float low = float.PositiveInfinity;
            for (int i = 0; i < 288; i++)
            {
                double t = day * (1d + i / 288d);
                float level = GameServices.Environment.WaterLevelAt(t);
                if (level >= low) continue;
                low = level;
                best = t;
            }
            GameServices.Clock.SeekTo(best);
        }

        /// <summary>The row by the store with real keys: each machine out of her place and back into it, past the
        /// ones still parked, and the walker through both gaps between them.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator TheStoresParkingRow_StaysInUse()
        {
            yield return Open();
            if (Fault) yield break;
            foreach (var (name, _) in StPetersMachines.Row)
            {
                VehicleController m = Controller(name);
                Assert.IsEmpty(m.GetComponentsInChildren<Collider2D>(true), $"{name}: parked, she must bar nobody's way");
                float parked = Clearance(m, out Collider2D near);
                Record("head-on.txt", $"RideParked {name}: {parked:0.00} m from {PathOf(near)}");
                Assert.That(parked, Is.GreaterThan(0.1f), $"{name} is parked against {PathOf(near)}");
                Vector2 home = m.transform.position;
                float homeCompass = -m.transform.eulerAngles.z;
                yield return GetOn(m);
                yield return Keys(75, Key.W);
                yield return Keys(75, Key.Space);
                Vector2 went = (Vector2)m.transform.position - home;
                Assert.That(Vector2.Dot(went, Nose(homeCompass)), Is.GreaterThan(3f), $"{name} was held in her place");
                Hold(Key.S);
                for (int i = 0; i < 500 && Vector2.Dot((Vector2)m.transform.position - home, Nose(homeCompass)) > 0.1f; i++)
                    yield return null;
                yield return Keys(30, Key.Space);
                Assert.That(Vector2.Distance(m.transform.position, home), Is.LessThan(0.6f), $"{name} could not back into her place");
                Pose(m, home, homeCompass);
                yield return GetOff(m);
            }

            // Between two parked machines, on foot, by the key.
            Transform player = GameServices.PlayerTransform;
            var body = player.GetComponent<Rigidbody2D>();
            for (int i = 0; i + 1 < StPetersMachines.Row.Count; i++)
            {
                Vector2 a = Controller(StPetersMachines.Row[i].Name).transform.position;
                Vector2 b = Controller(StPetersMachines.Row[i + 1].Name).transform.position;
                Vector2 gap = (a + b) * 0.5f + new Vector2(3f, 0.7f);
                player.position = gap;
                body.position = gap;
                Physics2D.SyncTransforms();
                yield return Keys(3);
                Hold(Key.A);
                for (int f = 0; f < 250 && body.position.x > a.x; f++) yield return null;
                Assert.That(body.position.x, Is.LessThan(a.x + 0.1f), $"gap {i}: the walker is stopped between them");
                yield return Keys(5);
            }
        }

        // =============================================================================================
        //  PICTURES
        // =============================================================================================

        /// <summary>A film of a slant slide along a fence and of a head-on stop at the store, frame by frame
        /// through the game's own camera with the dash in it.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator Film_ASlantSlide_AndAHeadOnStop()
        {
            if (!Pictures || Fault) Assert.Ignore("a film needs HH_WALLS_OUTPUT and a graphics device");
            yield return Open();
            VehicleController m = Controller(StPetersMachines.QuadName);
            yield return GetOn(m);

            // The farmhouse's street fence, from the street.
            Pose(m, new Vector2(39f, 9.6f), 68f);
            yield return Keys(100, Key.Space);
            yield return Reel("slide", 80, i => i < 12 ? new Key[0] : new[] { Key.W });
            yield return Keys(100, Key.Space);                 // a pose moves her, it does not stop her

            Target store = Targets()[0];
            Assert.IsTrue(FindRun(m, store));
            Pose(m, store.Start, store.Compass);
            yield return Keys(100, Key.Space);
            yield return Reel("stop", 130, i => i < 12 ? new Key[0] : i < 85 ? new[] { Key.W } : new[] { Key.S });
        }

        IEnumerator Reel(string name, int frames, Func<int, Key[]> keys)
        {
            string folder = Path.Combine(Output, "film-" + name);
            Directory.CreateDirectory(folder);
            Time.captureFramerate = 25;
            yield return Expose(1280, 720, target => Roll(folder, target, frames, keys));
            Time.captureFramerate = 50;
        }

        IEnumerator Roll(string folder, RenderTexture target, int frames, Func<int, Key[]> keys)
        {
            for (int i = 0; i < frames; i++)
            {
                Hold(keys(i));
                yield return null;
                Develop(target, Path.Combine(folder, $"{i:0000}.jpg"));
            }
        }

        /// <summary>One picture, with the world held still while it settles.</summary>
        IEnumerator Still(string name)
        {
            if (!Pictures) yield break;
            Time.timeScale = 0f;
            Directory.CreateDirectory(Output);
            yield return Expose(1280, 720, target => Settle(target, Path.Combine(Output, name + ".png")));
            Time.timeScale = 1f;
        }

        static IEnumerator Settle(RenderTexture target, string file)
        {
            yield return Frames(6);
            Develop(target, file);
        }

        static IEnumerator Expose(int width, int height, Func<RenderTexture, IEnumerator> work)
        {
            Camera camera = Camera.main;
            RenderTexture old = camera.targetTexture;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var overlays = new List<(Canvas canvas, Camera camera, float distance, int layer)>();
            HudScreen.Override(new Vector2Int(width, height));
            camera.targetTexture = target;
            try
            {
                yield return null;
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    overlays.Add((canvas, canvas.worldCamera, canvas.planeDistance, canvas.sortingLayerID));
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1f;
                    canvas.sortingLayerName = "Reading";
                }
                Canvas.ForceUpdateCanvases();
                yield return Frames(3);
                yield return work(target);
            }
            finally
            {
                foreach (var entry in overlays)
                {
                    if (!entry.canvas) continue;
                    entry.canvas.sortingLayerID = entry.layer;
                    entry.canvas.worldCamera = entry.camera;
                    entry.canvas.planeDistance = entry.distance;
                    entry.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                camera.targetTexture = old;
                RenderTexture.ReleaseTemporary(target);
                HudScreen.Override(new Vector2Int(1280, 720));
            }
        }

        static void Develop(RenderTexture target, string file)
        {
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            RenderTexture active = RenderTexture.active;
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = active;
            File.WriteAllBytes(file, file.EndsWith(".jpg") ? image.EncodeToJPG(92) : image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }

        static void Record(string file, string text)
        {
            if (string.IsNullOrEmpty(Output)) return;
            Directory.CreateDirectory(Output);
            File.AppendAllText(Path.Combine(Output, file), text + "\n");
        }
    }
}
