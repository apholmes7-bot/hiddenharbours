#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>In the real St Peters: somebody in the lupins has them on both sides, bushes slow him and trees stop him.</summary>
    public class PlantGivePlayTests
    {
        WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator TearDown() { Time.captureFramerate = 0; if (_stage != null) yield return _stage.TearDown(); _stage = null; }

        sealed class Feet : IControlIntentSource<WalkIntents>
        {
            public Vector2 Way; public bool Run;
            public WalkIntents Read() => new WalkIntents(Way, Run, false, false);
        }

        PlantField _field; Transform _player; Rigidbody2D _body; Feet _feet;
        List<(Vector2 root, PlantSpeciesDef species, PlantGroupDef group, PlantGiveKind kind)> _sites;
        static readonly ContactFilter2D Solids = new ContactFilter2D { useTriggers = false };
        static readonly List<RaycastHit2D> Hits = new List<RaycastHit2D>();

        IEnumerator Open()
        {
            _stage = new WharfNightStage("StPeters", "PlantGive");
            yield return _stage.Load();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            GameServices.OpeningCinematicRunning = false;
            ShellFlow.Reset(); TitleScreen.CloseIfOpen(); InteractionGate.Reset(); Time.timeScale = 1f;
            GameServices.Clock.IsPaused = GameServices.Clock.IsHeld = false;
            GameServices.Clock.TimeScale = 0;
            GameServices.Clock.SeekTo((HiddenHarbours.Tests.Support.PlateCalendar.ElapsedDay(GameServices.Config, Season.HighSummer, 5) + .5) * GameServices.Config.SecondsPerDay);
            _field = Object.FindFirstObjectByType<PlantField>();
            _player = GameServices.PlayerTransform; _body = _player.GetComponent<Rigidbody2D>();
            _feet = new Feet(); _player.GetComponent<PlayerWalkController>().ConfigureWalkInput(_feet);
            for (int i = 0; i < 60 && (i < 20 || OnFootPresences.Active.Count == 0); i++) yield return null;
            Assert.That(_player.GetComponent<PlayerWalkController>().isActiveAndEnabled, "he has his legs");
            _field.RefreshAppearance(); _sites = _field.GiveSites().ToList();
            Time.captureFramerate = 50;
        }

        // Nothing solid along the way, trees' feet included.
        static bool Clear(Vector2 from, Vector2 to, float half) => Physics2D.CircleCast(from, half, to - from, Solids, Hits, (to - from).magnitude) == 0;

        IEnumerator Go(Vector2 from, Vector2 way, bool run, float seconds, List<float> speeds)
        {
            yield return Stand(from);
            _feet.Way = way; _feet.Run = run; Vector2 last = _body.position;
            for (float t = 0; t < seconds; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                speeds?.Add(_body.linearVelocity.magnitude); last = _body.position;
            }
            _feet.Way = Vector2.zero;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ThePlayerStandsInAPatch_AndInABush_AndBothSlowHim()
        {
            yield return Open();
            Vector2 lupins = _sites.First(s => s.species.SpeciesKey == "Lupin" && s.group != null && Physics2D.OverlapCircle(s.root, 1f) == null).root;
            yield return Stand(lupins + Vector2.up * .3f); BothSides("lupins");
            Assert.That(_field.NearChunkCount, Is.InRange(1, 200), "only the plants near are drawn by the giving shader");

            Vector2 rose = _sites.First(s => s.species.SpeciesKey == "WildRose" && s.group != null &&
                Clear(s.root + new Vector2(-3, .35f), s.root + new Vector2(3, .35f), .8f) &&
                !_sites.Any(o => o.kind != null && o.kind.Slows && o.root != s.root && Mathf.Abs(o.root.x - s.root.x) < 5 && Mathf.Abs(o.root.y - s.root.y) < 1.2f)).root + Vector2.up * .35f;
            yield return Stand(rose); BothSides("rose bush");
            foreach (bool run in new[] { false, true })
            {
                var speeds = new List<float>();
                yield return Go(rose + Vector2.left * 3, Vector2.right, run, run ? 1.6f : 3f, speeds);
                float open = speeds.Skip(5).Take(5).Average(), least = speeds.Skip(5).Min();
                Debug.Log($"[Plants] {(run ? "run" : "walk")} open {open:0.00} in the rose bush {least:0.00} m/s, leaves {_field.LeafCount}");
                Assert.That(least / open, Is.InRange(.55f, .7f), "pushed through, never stopped");
                Assert.That(_body.position.x, Is.GreaterThan(rose.x + .8f), "and out of the other side");
                for (int i = 11; i < speeds.Count; i++) Assert.That(Mathf.Abs(speeds[i] - speeds[i - 1]), Is.LessThan(open * .08f), "no jerk");
            }
            Assert.That(_field.LeafCount, Is.GreaterThan(0), "a few leaves");
            Assert.That(_field.LeafCount, Is.LessThan(30));
            // Two overlapping plants never add up, and a road holds nobody back.
            float most = _sites.Where(s => s.kind != null).Max(s => _field.SlowingAt(s.root, false));
            Assert.That(most, Is.LessThanOrEqualTo(.45f));
            foreach (var s in _sites) if (((IPlantFieldGround)_field.GroundSource).Sample(s.root.x, s.root.y).Excluded) Assert.That(_field.SlowingAt(s.root, false), Is.Zero);
        }

        void BothSides(string what)
        {
            Assert.That(_field.PartDrawCount, Is.GreaterThan(0), what + " is drawn in two parts");
            int order = _player.GetComponent<SpriteRenderer>().sortingOrder;
            var parts = _field.GetComponentsInChildren<SortingGroup>().Where(g => g.name == "Behind" || g.name == "InFront").ToList();
            Assert.That(parts.Any(g => g.name == "Behind" && g.sortingOrder == order - 1), Is.True, what);
            Assert.That(parts.Any(g => g.name == "InFront" && g.sortingOrder == order + 1), Is.True, what);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ATreeStopsTheWalker_WhoSlidesRoundIt_AndRollsAQuadGentlyBack()
        {
            yield return Open();
            yield return Stand(_body.position);
            Assert.That(_field.Trunks.Count, Is.GreaterThan(200));
            var foot = _player.GetComponent<CircleCollider2D>();
            var tree = OpenTree();
            Vector2 middle = tree.transform.localPosition;
            yield return Go(middle + Vector2.left * 2f, Vector2.right, false, 2.5f, null);
            float touch = tree.size.x * .5f + foot.radius;
            Debug.Log($"[Plants] walker stops {middle.x - _body.position.x:0.00} m from the middle of {tree.size.x:0.00} m of wood");
            Assert.That(middle.x - _body.position.x, Is.InRange(touch - .05f, touch + .1f), "stopped at the drawn foot");
            yield return Go(middle + new Vector2(-2f, .12f), Vector2.right, false, 4f, null);
            Assert.That(_body.position.x, Is.GreaterThan(middle.x + .3f), "a little aside he slides round");

            foreach (string name in new[] { StPetersMachines.QuadName, StPetersMachines.TrikeName, StPetersMachines.EnduroName })
                yield return RollBack(name, GameObject.Find(name).GetComponent<VehicleController>(), tree, .25f, 1.81f);
        }

        /// <summary>A truck drives through walls for now, but not through a tree: she stops there and rolls back less than a quad.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ATreeStopsATruckToo_AndSendsHerBackLess()
        {
            yield return Open();
            yield return Stand(_body.position);
            var tree = OpenTree(12f);   // a truck is seven metres long: room for all of her, and to back out
            var machine = GameObject.Find(StPetersMachines.QuadName).GetComponent<VehicleController>();
            VehicleDef quad = machine.Vehicle;
            try
            {
                foreach (string truck in new[] { "Dually3500", "CaboverBox" })
                {
                    var def = UnityEditor.AssetDatabase.LoadAssetAtPath<VehicleDef>($"Assets/_Project/Data/Vehicles/{truck}.asset");
                    Assert.That(def.StopsAtWalls, Is.False, "she is the kind that drives through walls");
                    machine.SetVehicle(def);
                    yield return RollBack(truck, machine, tree, .03f, .56f);
                }
            }
            finally { machine.SetVehicle(quad); }
        }

        CapsuleCollider2D OpenTree(float room = 6f) => _field.Trunks.First(c => Clear((Vector2)c.bounds.center + new Vector2(-room, 0), (Vector2)c.bounds.center + Vector2.left * 1.4f, 1.1f) &&
            Clear((Vector2)c.bounds.center + new Vector2(-room, .7f), (Vector2)c.bounds.center + new Vector2(-1.4f, .7f), 1.1f) &&
            new[] { .5f, 1f }.All(part => ((IPlantFieldGround)_field.GroundSource).Sample(c.bounds.center.x - room * part, c.bounds.center.y).Elevation > 1f));

        IEnumerator RollBack(string name, VehicleController machine, CapsuleCollider2D tree, float least, float most)
        {
            var rb = machine.GetComponent<Rigidbody2D>(); var door = machine.GetComponent<VehicleDoor>();
            yield return Stand((Vector2)tree.transform.localPosition + Vector2.up * 30);
            float ahead = machine.Vehicle.Mesh.ColliderMaxMeters.y;
            Vector2 wood = tree.bounds.center; Vector2 from = wood + Vector2.left * (ahead + 4.3f);
            machine.transform.SetPositionAndRotation(new Vector3(from.x, from.y, machine.transform.position.z), Quaternion.Euler(0, 0, -90));
            rb.position = from; rb.rotation = -90; Physics2D.SyncTransforms();
            door.TakeControls(); float top = 0, back = 0, nose = float.MinValue; int bumps = machine.WoodBumps;
            for (int i = 0; i < 400; i++)
            {
                door.SetDriveInput(1, 0, false); yield return new WaitForFixedUpdate();
                top = Mathf.Max(top, machine.SpeedMetersPerSecond); back = Mathf.Min(back, machine.SpeedMetersPerSecond);
                nose = Mathf.Max(nose, rb.position.x + ahead);
            }
            Debug.Log($"[Plants] {name}: met the tree at {top:0.0} m/s, rolled back at {-back:0.00}, {machine.WoodBumps - bumps} bumps, rests at {machine.SpeedMetersPerSecond:0.00}, nose {wood.x - nose:0.00} m from its middle");
            Assert.That(machine.WoodBumps - bumps, Is.InRange(1, 6), name + ": a bounce or two, then she stands"); Assert.That(-back, Is.InRange(least, most), name + ": gently");
            Assert.That(nose, Is.LessThan(wood.x + .02f), name + ": never through it");
            Assert.That(nose, Is.GreaterThan(wood.x - 1f), name + ": and it was the tree that stopped her");
            float held = rb.position.x;
            for (int i = 0; i < 150; i++) { door.SetDriveInput(-1, 0, false); yield return new WaitForFixedUpdate(); }
            Debug.Log($"[Plants] {name}: backed out {held - rb.position.x:0.00} m from the tree at {wood}, {machine.WoodBumps - bumps} bumps by then");
            Assert.That(held - rb.position.x, Is.GreaterThan(.5f), name + ": and she can always back out");
            door.ReleaseControls();
            Vector2 away = wood + new Vector2(0, 40); machine.transform.position = away; rb.position = away; Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
        }

        /// <summary>Ground laid out for something else: what grew there slows nobody and is drawn round nobody, and comes back
        /// to both with the ground.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator OnGroundLaidOut_ThePlantsThatAreGoneHoldNobodyBack()
        {
            yield return Open();
            Vector2 lupins = _sites.First(s => s.species.SpeciesKey == "Lupin" && s.group != null && Physics2D.OverlapCircle(s.root, 1f) == null).root;
            Vector2 within = lupins + Vector2.up * .3f;
            yield return Stand(within); BothSides("lupins");
            float slows = _field.SlowingAt(within, false);
            int parts = _field.PartDrawCount, plants = _field.PlantCount;
            Assert.That(slows, Is.GreaterThan(0f), "premise");
            var owner = new object();
            try
            {
                Core.Placing.GroundClearings.Set(owner, new Rect(lupins - new Vector2(8f, 8f), new Vector2(16f, 16f)));
                for (int i = 0; i < 30; i++) yield return null;
                Assert.That(_field.PlantCount, Is.LessThan(plants), "premise: they are taken off it");
                Assert.That(_field.SlowingAt(within, false), Is.Zero, "nothing unseen holds him back");
                Assert.That(_field.PartDrawCount, Is.Zero, "and nothing of it is drawn round him");
                _field.Rebuild();
                for (int i = 0; i < 30; i++) yield return null;
                Assert.That(_field.SlowingAt(within, false), Is.Zero, "nor after the whole field is grown again");
            }
            finally { Core.Placing.GroundClearings.Clear(owner); }
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(_field.PlantCount, Is.EqualTo(plants), "all of them are back");
            Assert.That(_field.SlowingAt(within, false), Is.EqualTo(slows).Within(1e-4f));
            Assert.That(_field.PartDrawCount, Is.EqualTo(parts)); BothSides("lupins again");
        }

        /// <summary>The hazelnuts the scene drew itself stand in the field now, each at its place, and give way like the others.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheScenesOwnBushesGiveWayToo()
        {
            yield return Open();
            var bushes = _field.SceneBushes.ToList();
            int Of(string kind) => bushes.Count(b => b.name.StartsWith(kind + "_"));
            Assert.That(Of("BeakedHazelnut"), Is.EqualTo(28)); Assert.That(Of("Meadowsweet"), Is.EqualTo(4));
            Assert.That(bushes.Count, Is.EqualTo(32), "the shore's own plants stay with the shore");
            bool Gives(SpriteRenderer b) => b.sharedMaterial.IsKeywordEnabled("_PLANT_GIVE");
            var bush = bushes.First(b => b.name.StartsWith("BeakedHazelnut_") && Clear((Vector2)b.transform.position + new Vector2(-1f, .1f), (Vector2)b.transform.position + new Vector2(1f, .1f), .5f));
            Vector2 open = bush.transform.position;
            yield return Stand(open + new Vector2(12f, 0f)); for (int i = 0; i < 200; i++) yield return null;
            Material own = bush.sharedMaterial;
            Assert.That(Gives(bush), Is.False, "nobody by: drawn as it always was");
            yield return Stand(open + Vector2.up * .1f);
            Assert.That(Gives(bush), Is.True, "somebody in it: it leans");
            Assert.That(bush.sharedMaterial.shader, Is.SameAs(own.shader), "in its own picture and light");
            Assert.That(bush.sharedMaterial.GetVector("_GiveBush").z, Is.GreaterThan(1f), "and far enough to be seen");
            Assert.That(bushes.All(b => b.enabled), Is.True);
            Assert.That(bushes.Count(Gives), Is.LessThan(8), "only those near him");
            Assert.That(_field.SlowingAt(open, false), Is.InRange(.3f, .45f));
            _field.Rebuild();
            Assert.That(_field.SceneBushes.Count(), Is.EqualTo(32), "a rebuild finds them once");
            yield return Stand(open + new Vector2(12f, 0f)); for (int i = 0; i < 300; i++) yield return null;
            Assert.That(bush.sharedMaterial, Is.SameAs(own), "and its own material comes back");
        }

        /// <summary>Every villager's and every animal's whole day, a weekday and a Sunday, against every tree's foot;
        /// and no tree on a path or before a door.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator NoTreeStandsInAnybodysWay()
        {
            yield return Open();
            var wood = _field.Trunks.Select(c => (at: (Vector2)c.transform.localPosition, half: c.size * .5f)).ToList();
            foreach (var own in Object.FindObjectsByType<GentleStop>(FindObjectsSortMode.None))
                if (!own.transform.IsChildOf(_field.transform)) { var b = own.GetComponent<Collider2D>().bounds; wood.Add((b.center, b.extents)); }
            float Room(Vector2 at) => wood.Min(w => { var d = at - w.at; return (new Vector2(d.x, d.y / IsoGround.GroundDepthScale)).magnitude - w.half.x; });
            var met = new SortedSet<string>(); int seen = 0; float least = 99;
            void Look(string who, Vector2 at, float need) { seen++; float r = Room(at); least = Mathf.Min(least, r); if (r < need) met.Add($"{who} at {at.x:0.0},{at.y:0.0}: {r:0.00} m"); }

            var folk = Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            double day = GameServices.Config.SecondsPerDay, start = System.Math.Floor(GameServices.Clock.TotalSeconds / day) * day;
            var walked = new HashSet<string>();
            for (int d = 0; d < 7; d += 3)
                for (int minute = 0; minute < 1440; minute += 3)
                {
                    GameServices.Clock.SeekTo(start + d * day + minute * day / 1440.0);
                    yield return null;
                    foreach (var one in folk)
                        if (one.isActiveAndEnabled && !one.IsAway && one.DrawnShelter == RoutineShelter.Outdoors) { walked.Add(one.name); Look(one.name, one.transform.position, .1f); }
                    foreach (var mover in Object.FindObjectsByType<PlantMover>(FindObjectsSortMode.None))
                        if (!mover.IsPlayer && !mover.IsMachine && mover.GetComponent<VillagerRoutine>() == null) { walked.Add("animal " + mover.name); Look(mover.name, mover.transform.position, 0f); }
                }
            foreach (var table in Object.FindObjectsByType<RoutineStations>(FindObjectsSortMode.None))
                foreach (var s in table.Stations) if (!s.Indoors) Look("station " + s.Id, s.Position, .2f);
            foreach (var leaf in Object.FindObjectsByType<DoorLeaf>(FindObjectsSortMode.None)) Look("door " + leaf.name, leaf.transform.position, .6f);
            var ground = (IGroundZoneSource)_field.GroundSource;
            int paths = wood.Count(w => ground.TryGetZone(w.at, out string zone) && zone == "path");
            Debug.Log($"[Plants] {wood.Count} trees, {walked.Count} walkers, {seen} places looked at, least room {least:0.00} m, {paths} trees on a path; met: {string.Join("; ", met.Take(60))}");
            Assert.That(walked.Count, Is.GreaterThan(5)); Assert.That(paths, Is.Zero);
            Assert.That(met, Is.Empty, string.Join("\n", met));
        }

        IEnumerator Stand(Vector2 at)
        {
            _feet.Way = Vector2.zero;
            _player.position = new Vector3(at.x, at.y, _player.position.z);
            _body.position = at; _body.linearVelocity = Vector2.zero; Physics2D.SyncTransforms();
            for (int i = 0; i < 60; i++) yield return null;   // the camera comes along, and the field looks again
        }
    }
}
#endif
