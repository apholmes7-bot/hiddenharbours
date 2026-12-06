using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A stair lands him on the floor</b> (tavern round 9: going up the tavern's stair stood the player on
    /// the flat's north wall line). Each two-storey building is climbed through the stair's own press
    /// (<see cref="InteriorStair.Interact"/>, the gate included), the walk is played to its end, and the
    /// landing is checked both ways: his feet on the storey's walkable floor, inside its walls and inside
    /// nothing solid, and he stands where the stair says it lands him rather than where a wall pushed him.
    ///
    /// <para>The walker is the shipped fisher's body: a dynamic body with a foot circle below his pivot, as
    /// <c>PersistentCoreBuilder</c> builds him. The foot is what the floor and the walls meet, so a landing
    /// that put his pivot on the stair head put his feet a stride south of it.</para>
    /// </summary>
    public class StairLandingTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";

        /// <summary>The fisher's foot circle (<c>PersistentCoreBuilder</c>: radius 0.35 m, 0.7 m below his
        /// pivot). Mirrored here, not read, because the builder writes it into a scene object.</summary>
        const float FootRadius = 0.35f;
        static readonly Vector2 FootOffset = new Vector2(0f, -0.7f);

        /// <summary>One frame of the climb's walk.</summary>
        const float Frame = 1f / 60f;

        /// <summary>How far from the stair's own landing point he may stand on arrival: float noise, not a
        /// push.</summary>
        const float LandingTolerance = 0.02f;

        /// <summary>Overlap slack for the clear-floor check, under Unity's contact offset.</summary>
        const float OverlapSlack = 0.01f;

        sealed class WarmToAll : IRelationshipService
        {
            public readonly List<string> Asked = new();
            public RelationshipStage Stage(string a, string b) { Asked.Add(a); return RelationshipStage.Friend; }
            public bool Record(in RelationshipEvent e) => false;
            public int ApplyDay() => 0;
        }

        [Test]
        public void TheTavernsStair_LandsHimOnTheFlatsFloor_AndBackAtTheFootInTheBar()
        {
            IRelationshipService before = GameServices.Relationships;
            var spawned = new List<Object>();
            try
            {
                GameServices.Relationships = new WarmToAll();
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath));
                spawned.Add(go);
                go.transform.position = StPetersTavern.Site;
                string report = ClimbBothWays(go.GetComponent<BuildingInterior>(), spawned);
                Assert.That(report, Is.Empty, report);
            }
            finally
            {
                GameServices.Relationships = before;
                foreach (Object o in spawned) if (o != null) Object.DestroyImmediate(o);
            }
        }

        /// <summary>Co-op is in the demo: the press hands the gate the key of the player who made it, and the
        /// gate answers for him (round 9). A gate that only records who it was asked about stands in for the
        /// tavern's.</summary>
        sealed class Recorder : MonoBehaviour, IStairGate
        {
            public readonly List<string> Asked = new();
            public bool LetsThrough(string playerKey) { Asked.Add(playerKey); return false; }
            public string ClosedLine => "";
        }

        [Test]
        public void ThePressHandsTheGateThePressingPlayersKey()
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath));
            try
            {
                go.transform.position = StPetersTavern.Site;
                var bi = go.GetComponent<BuildingInterior>();
                InteriorStair up = go.GetComponentsInChildren<InteriorStair>(true).Single(s => s.FromLevel == 0);
                var recorder = go.AddComponent<Recorder>();
                up.SetGate(recorder);
                StandInside(bi);

                up.Interact(new InteractActor(up.WorldPosition, Vector2.up, InteractContext.OnFoot, "player.guest"));
                up.Interact(new InteractActor(up.WorldPosition, Vector2.up, InteractContext.OnFoot));
                Assert.That(recorder.Asked, Is.EqualTo(new[] { "player.guest", InteractActor.LocalPlayerKey }),
                            "each press is asked about the player who made it");
                Assert.That(bi.Level, Is.Zero, "a shut gate leaves him where he stands");
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Round 9: the stair is no use if his feet cannot get to it. From the barroom floor inside the
        /// street door, flood the ground storey on his foot circle (with the walk audit's clearance) and reach
        /// the up stair's press range. On failure the map of the bar and the backroom says where it stops.</summary>
        [Test]
        public void TheTavernsStairFoot_CanBeWalkedTo_FromTheStreetDoor()
        {
            const float Cell = 0.1f, Clearance = 0.025f, Arrive = 0.1f;
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath));
            try
            {
                go.transform.position = StPetersTavern.Site;
                var bi = go.GetComponent<BuildingInterior>();
                // Stand him inside, as the doorway would: the ground storey's furniture and walls come on.
                StandInside(bi);
                Physics2D.SyncTransforms();
                Assert.That(bi.Level, Is.Zero);
                InteriorStair up = go.GetComponentsInChildren<InteriorStair>(true).Single(s => s.FromLevel == 0);
                InteriorFootprint floor = bi.FootprintFor(0);

                var filter = new ContactFilter2D { useTriggers = false };
                var hits = new List<Collider2D>();
                var castHits = new List<RaycastHit2D>();
                bool Open(Vector2 feet)
                {
                    if (!floor.Contains(feet, 0f)) return false;
                    hits.Clear();
                    return Physics2D.OverlapCircle(feet, FootRadius + Clearance, filter, hits) == 0;
                }
                bool Reaches(Vector2 feet) =>
                    Vector2.Distance(feet - FootOffset, up.WorldPosition) <= up.ReachMeters - Arrive;

                Vector2 origin = StPetersTavern.Site;
                TestContext.WriteLine($"site {origin:F2} stair {up.WorldPosition:F2} door {bi.DoorWorld:F2}");
                Assert.That(go.GetComponentsInChildren<Collider2D>(false).Any(c => c.name == "bar counter" && c.isActiveAndEnabled),
                            Is.True, "inside, the barroom's furniture stands (the counter's collider is on)");
                Vector2 inward = (origin - bi.DoorWorld).normalized;
                Vector2 start = bi.DoorWorld + inward * (FootRadius + bi.WallThicknessMetres + 0.3f);
                Assert.That(Open(start), Is.True, $"the floor inside the street door at {start:F2} is open");

                Vector2Int Key(Vector2 p) => new Vector2Int(Mathf.RoundToInt((p.x - origin.x) / Cell),
                                                            Mathf.RoundToInt((p.y - origin.y) / Cell));
                Vector2 At(Vector2Int k) => origin + (Vector2)k * Cell;
                var seen = new HashSet<Vector2Int> { Key(start) };
                var queue = new Queue<Vector2Int>(seen);
                bool reached = false;
                while (queue.Count > 0 && !reached)
                {
                    Vector2Int here = queue.Dequeue();
                    if (Reaches(At(here)))
                    {
                        reached = true;
                        TestContext.WriteLine($"reached the stair's press range at feet {At(here):F2} after {seen.Count} cells");
                        break;
                    }
                    foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        Vector2Int next = here + d;
                        // The step itself must be clear too (a cast, as the walk audit casts), or a pinch a
                        // little narrower than his feet is stepped over between two open cells.
                        if (seen.Contains(next) || !Open(At(next)) ||
                            Physics2D.CircleCast(At(here), FootRadius + Clearance, (Vector2)d, filter, castHits, Cell) > 0)
                            continue;
                        seen.Add(next);
                        queue.Enqueue(next);
                    }
                }
                if (reached) return;

                // The map: east half of the ground floor, north at the top. o reached, . open but cut off,
                // # blocked; S the stair's press point. Then what blocks along the row behind the bar.
                var map = new System.Text.StringBuilder("\n");
                for (int y = 32; y >= -6; y--)
                {
                    for (int x = 0; x <= 62; x++)
                    {
                        var k = new Vector2Int(x, y);
                        Vector2 p = At(k);
                        map.Append(Vector2.Distance(p - FootOffset, up.WorldPosition) < Cell * 0.75f ? 'S'
                                   : seen.Contains(k) ? 'o' : Open(p) ? '.' : '#');
                    }
                    map.Append($"  y{y * Cell:0.0}\n");
                }
                var blockers = new SortedSet<string>();
                for (float x = 0.5f; x <= 3.4f; x += Cell)
                    for (float y = 1.6f; y <= 2.6f; y += Cell)
                    {
                        hits.Clear();
                        Physics2D.OverlapCircle(origin + new Vector2(x, y), FootRadius, filter, hits);
                        foreach (Collider2D c in hits) blockers.Add(c.name);
                    }
                Assert.Fail($"no foot-clear way from the street door to the stair ({up.WorldPosition:F2}); " +
                            $"reached {seen.Count} cells. Behind the bar: {string.Join(", ", blockers)}{map}");
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Every two-storey building in St Peters with a working pair of stairs (Ginny's cottage, the
        /// tavern), the same climb. A building with a storey above and no stair is listed, not climbed.</summary>
        [Test]
        public void EveryStPetersStair_LandsHimOnFloor_BothWays()
        {
            IRelationshipService before = GameServices.Relationships;
            var spawned = new List<Object>();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                GameServices.Relationships = new WarmToAll();
                BuildingInterior[] buildings = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<BuildingInterior>(true))
                    .Where(b => b.HasUpperLevel).OrderBy(b => b.name).ToArray();
                var problems = new List<string>();
                var climbed = new List<string>();
                var noStair = new List<string>();
                foreach (BuildingInterior b in buildings)
                {
                    if (b.GetComponentsInChildren<InteriorStair>(true).Length == 0) { noStair.Add(b.name); continue; }
                    string r = ClimbBothWays(b, spawned);
                    if (r.Length > 0) problems.Add(r);
                    climbed.Add(b.name);
                }
                TestContext.WriteLine("climbed: " + string.Join(", ", climbed) + " | storey above, no stair: " + string.Join(", ", noStair));
                Assert.That(climbed, Does.Contain("sageCottage"), "Ginny's cottage (its building is sageCottage) is climbed");
                Assert.That(climbed.Count, Is.GreaterThanOrEqualTo(2), "and the tavern");
                Assert.That(problems, Is.Empty, string.Join("\n", problems));
            }
            finally
            {
                GameServices.Relationships = before;
                foreach (Object o in spawned) if (o != null) Object.DestroyImmediate(o);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Stand a fisher at the up stair, press it, walk the climb out, check the landing; press the
        /// down stair from where he landed, walk it out, check again. Answers what read wrong, or "".</summary>
        static string ClimbBothWays(BuildingInterior bi, List<Object> spawned)
        {
            InteriorStair[] stairs = bi.GetComponentsInChildren<InteriorStair>(true);
            InteriorStair up = stairs.Single(s => s.FromLevel == 0 && s.ToLevel == 1);
            InteriorStair down = stairs.Single(s => s.FromLevel == 1 && s.ToLevel == 0);

            var fisher = new GameObject("fisher");
            spawned.Add(fisher);
            var body = fisher.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            var foot = fisher.AddComponent<CircleCollider2D>();
            foot.radius = FootRadius;
            foot.offset = FootOffset;

            Place(fisher, body, up.WorldPosition);
            bi.SetOccupant(fisher.transform);
            StandInside(bi);

            var wrong = new List<string>();
            Press(bi, up, fisher, body);
            Check(bi, 1, up, fisher, body, "going up", wrong);
            Press(bi, down, fisher, body);
            Check(bi, 0, down, fisher, body, "coming down", wrong);

            bi.SetOccupant(null);
            return wrong.Count == 0 ? "" : bi.name + ": " + string.Join("; ", wrong);
        }

        /// <summary>Inside, as the doorway makes him: the flag, and the storey's furniture and walls on (the
        /// building's own reveal), so the floor he is checked against is the floor he would walk.</summary>
        static void StandInside(BuildingInterior bi)
        {
            typeof(BuildingInterior).GetProperty(nameof(BuildingInterior.IsInside))
                .GetSetMethod(true).Invoke(bi, new object[] { true });
            MethodInfo apply = typeof(BuildingInterior).GetMethod("Apply", BindingFlags.Instance | BindingFlags.NonPublic,
                                                                  null, new[] { typeof(bool) }, null);
            Assert.That(apply, Is.Not.Null, "update the test for the renamed BuildingInterior.Apply(bool)");
            apply.Invoke(bi, new object[] { true });
            Physics2D.SyncTransforms();
        }

        static void Place(GameObject fisher, Rigidbody2D body, Vector2 at)
        {
            fisher.transform.position = at;
            body.position = at;
            Physics2D.SyncTransforms();
        }

        /// <summary>The ordinary press, from where he stands, as the local player; then the walk to its end.</summary>
        static void Press(BuildingInterior bi, InteriorStair stair, GameObject fisher, Rigidbody2D body)
        {
            Physics2D.SyncTransforms();
            stair.Interact(new InteractActor(fisher.transform.position, Vector2.up, InteractContext.OnFoot));
            for (int i = 0; i < 600 && bi.IsClimbing; i++) bi.AdvanceClimb(Frame);
            Physics2D.SyncTransforms();
        }

        static void Check(BuildingInterior bi, int level, InteriorStair pressed, GameObject fisher, Rigidbody2D body,
                          string way, List<string> wrong)
        {
            if (bi.Level != level) { wrong.Add($"{way}: still on storey {bi.Level}"); return; }
            Vector2 pivot = fisher.transform.position;
            Vector2 feet = bi.FootingOf(fisher.transform);
            InteriorFootprint storey = bi.FootprintFor(level);

            if (pressed.Landing != null && Vector2.Distance(pivot, pressed.Landing.position) > LandingTolerance)
                wrong.Add($"{way}: stood at {pivot:F2}, not at the stair's landing {(Vector2)pressed.Landing.position:F2} (pushed by a wall or the stairwell)");
            if (!storey.Contains(feet, bi.WallThicknessMetres))
                wrong.Add($"{way}: feet at {feet:F2} are not on the storey's floor inside its walls");
            if (!storey.Contains(pivot, 0f))
                wrong.Add($"{way}: he stands at {pivot:F2}, beyond the storey's wall line");

            var hits = new List<Collider2D>();
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(fisher.layer));
            Physics2D.OverlapCircle(feet, FootRadius - OverlapSlack, filter, hits);
            foreach (Collider2D c in hits)
                if (c != null && !c.isTrigger && c.attachedRigidbody != body)
                    wrong.Add($"{way}: feet at {feet:F2} stand inside {c.name}");
        }
    }
}
