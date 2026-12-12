using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>THE THREE MACHINES OUTSIDE THE SHOP</b> — that they stand somewhere three machines can
    /// stand, that every number saying where is DERIVED from the village rather than typed, and that
    /// the committed scene agrees with the builder that can never be re-run.
    ///
    /// <para><b>⭐ Why the scene half of this matters more here than anywhere else.</b>
    /// <c>StPetersBuilder.Build()</c> is a full rebuild that wipes the hand-authored layer, and the
    /// refresh command its own guard names does not exist for this region (memory
    /// <c>st-peters-scene-cannot-be-rebuilt</c>). So the row was written into
    /// <c>StPeters.unity</c> by hand, and nothing will ever reconcile the two automatically. This
    /// fixture is that reconciliation: it reads the committed bytes and holds them against
    /// <see cref="StPetersMachines"/>'s own arithmetic, so moving the shop and forgetting the scene
    /// fails here instead of in a screenshot six weeks later
    /// (<c>scene-wired-is-not-builder-wired</c>).</para>
    ///
    /// <para><b>It reads the scene as TEXT rather than opening it</b>, and that is deliberate twice
    /// over: opening <c>StPeters.unity</c> in an editor normalises ~590 stale hunks the moment it is
    /// saved, and a PlayMode fixture that loads a committed region scene is a known red-maker on this
    /// repo right now. The mechanical facts a load would prove — anchors resolve, components point
    /// back at their GameObject, the roots are registered — are asserted below on the bytes.</para>
    /// </summary>
    public class StPetersMachinesTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";

        static string SceneText => File.ReadAllText(ScenePath);

        static Vector2 Store => new Vector2(StPetersBuilder.GeneralStorePos.x,
                                            StPetersBuilder.GeneralStorePos.y);

        static List<float> Beams()
        {
            List<float> beams = StPetersMachines.Beams();
            Assert.That(beams, Has.Count.EqualTo(StPetersMachines.Row.Count),
                "one of the three defs did not load, so nothing below is measuring the shipped row.");
            return beams;
        }

        static Vector2 Stand(int i) => StPetersMachines.StandFor(i, Beams());

        // =============================================================================================
        //  1. THE COLUMN IS DERIVED — no typed coordinate anywhere in it
        // =============================================================================================

        /// <summary>The column is measured in GROUND metres down the gable and foreshortened into world y,
        /// and keeps the published beams plus <see cref="StPetersMachines.GapMetres"/> between bodies.</summary>
        [Test]
        public void SideLot_UsesGroundMetres_AndKeepsThePublishedBeamGaps()
        {
            var hull = new Vector4(-1.5f, 32.209f, 6.5f, 38.636f);
            var beams = new[] { 1.28f, 1.2f, .86f };
            Vector2 previous = Vector2.zero;
            for (int i = 0; i < beams.Length; i++)
            {
                Vector2 at = StPetersMachines.StandBesideGable(hull, i, beams);
                Assert.That(at.x - hull.z, Is.EqualTo(StPetersMachines.SideLotCentreOffWallMetres).Within(1e-5f));
                if (i == 0)
                    Assert.That((at.y - hull.y) / IsoGround.GroundDepthScale,
                        Is.EqualTo(StPetersMachines.SideLotSetBackMetres + beams[0] * .5f).Within(1e-4f));
                else
                    Assert.That((at.y - previous.y) / IsoGround.GroundDepthScale,
                        Is.EqualTo((beams[i - 1] + beams[i]) * .5f + StPetersMachines.GapMetres).Within(1e-4f));
                previous = at;
            }
        }

        /// <summary>The column is measured from the shop building's OWN footprint — the village plan's box
        /// at the lot — rather than from a second statement of where its walls are.</summary>
        [Test]
        public void TheColumnIsMeasuredFromTheShopsOwnFootprint()
        {
            Vector4 hull = StPetersVillageYards.HullFor(StPetersYards.GeneralStoreYard);
            Assert.That(Vector4.Distance(StPetersMachines.StoreHull, hull), Is.LessThan(1e-4f));
            Assert.That(hull.z, Is.GreaterThan(hull.x), "the shop's box is not a box");
            Assert.That(Store.x, Is.InRange(hull.x, hull.z), "the store's lot is not inside its own building box");
        }

        /// <summary>
        /// ⭐ <b>Noses OUT, and it is not a taste.</b> The enduro has no reverse worth the name (1.2 m/s
        /// — her class has no reverse gear at all), so a machine parked nose-in would have to be pushed
        /// out of the column before she could be ridden. Out, here, is away from the gable onto the open
        /// grass. <c>transform.up</c> is the nose, the fleet's one heading convention.
        /// </summary>
        [Test]
        public void EveryMachineIsParkedNoseOut()
        {
            Vector3 nose = StPetersMachines.Heading * Vector3.up;

            Assert.That(nose.z, Is.EqualTo(0f).Within(1e-5f), "a ground vehicle's nose stays on the map");
            Assert.That(Vector2.Distance(new Vector2(nose.x, nose.y), StPetersMachines.Forward),
                Is.LessThan(1e-4f), "her nose points out from the gable, ready to ride away.");
            Assert.That(Vector2.Dot(StPetersMachines.Forward, Stand(0) - Store), Is.GreaterThan(0f),
                "out is AWAY from the shop, not into its wall.");
            Assert.That(Vector2.Dot(StPetersMachines.Across, StPetersMachines.Forward), Is.EqualTo(0f).Within(1e-5f),
                "the column runs along the gable, square to the way they point.");
        }

        // =============================================================================================
        //  2. THREE MACHINES FIT, WITH ROOM TO GET ON ONE, AND NOT ON THE DOORSTEP
        // =============================================================================================

        /// <summary>⭐ The spacing is the ART's: each gap is that pair's own published beams plus
        /// <see cref="StPetersMachines.GapMetres"/> of clear ground (in ground metres, so the
        /// foreshortened world distance is divided back out).</summary>
        [Test]
        public void NeighboursAreSpacedByTheirOwnPublishedBeams()
        {
            List<float> beams = Beams();

            for (int i = 1; i < beams.Count; i++)
            {
                float centres = Ground(Stand(i)) - Ground(Stand(i - 1));
                float expected = beams[i - 1] * 0.5f + StPetersMachines.GapMetres + beams[i] * 0.5f;
                Assert.That(centres, Is.EqualTo(expected).Within(1e-3f),
                    $"{StPetersMachines.Row[i - 1].Name} → {StPetersMachines.Row[i].Name}");
                Assert.That(Stand(i).x, Is.EqualTo(Stand(i - 1).x).Within(1e-4f), "one straight column");
            }
        }

        /// <summary>
        /// ⭐⭐ <b>Every machine's two ways on are reachable, and none of them is inside a neighbour.</b>
        /// A saddle publishes its mount points 1.15–1.19 m off its own centreline (her ±x, which after the
        /// heading is ±<see cref="StPetersMachines.Across"/>), so three machines a shade too close leave the
        /// middle one mountable from one side only — and silently.
        /// </summary>
        [Test]
        public void NoMachinesWayOnFallsInsideHerNeighbour()
        {
            List<float> beams = Beams();

            for (int i = 0; i < beams.Count; i++)
            {
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(StPetersMachines.Row[i].DefPath);
                Assert.IsNotNull(def, StPetersMachines.Row[i].DefPath);
                float reach = Mathf.Abs(def.Mesh.DriveDoorLocal.x);
                Assert.That(reach, Is.GreaterThan(0f), $"{def.name} publishes no way on");

                foreach (int sign in new[] { -1, 1 })
                {
                    float point = Ground(Stand(i)) + reach * sign;
                    for (int j = 0; j < beams.Count; j++)
                    {
                        if (j == i) continue;
                        Assert.That(Mathf.Abs(point - Ground(Stand(j))), Is.GreaterThan(beams[j] * 0.5f),
                            $"{StPetersMachines.Row[i].Name}'s way on is inside {StPetersMachines.Row[j].Name}'s body.");
                    }
                }
            }
        }

        /// <summary>
        /// ⭐⭐ <b>Promo clip 2: off the doorstep.</b> Every body stands BESIDE the shop — behind its front
        /// line, its tail clear of the east gable wall, its nose short of the post office's lawn — and well
        /// away from the shop's door walk (the gate to the door) and the bench by the door, so nobody walks
        /// round a quad to get in.
        /// </summary>
        [Test]
        public void TheyStandBesideTheShop_NotOnItsDoorstep()
        {
            Vector4 hull = StPetersMachines.StoreHull;
            float postLawnWest = float.PositiveInfinity;
            foreach (Vector2 corner in StPetersVillageYards.Read<YardDef>("yard.st_peters.post_office").Outline)
                postLawnWest = Mathf.Min(postLawnWest, corner.x);

            List<float> beams = Beams();
            Vector2 gate = StPetersMachines.Gate;
            var door = new Vector2(Store.x, hull.y);
            for (int i = 0; i < beams.Count; i++)
            {
                string who = StPetersMachines.Row[i].Name;
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(StPetersMachines.Row[i].DefPath);
                Vector2 p = Stand(i);
                float tail = p.x + def.Mesh.ColliderMinMeters.y;   // nose +x: her local -y is world -x
                float nose = p.x + def.Mesh.ColliderMaxMeters.y;
                float front = p.y - beams[i] * 0.5f * IsoGround.GroundDepthScale;

                Assert.That(front, Is.GreaterThanOrEqualTo(hull.y), $"{who} pokes out in front of the shop.");
                Assert.That(tail - hull.z, Is.GreaterThanOrEqualTo(0.3f), $"{who}'s tail is in the gable wall.");
                Assert.That(nose, Is.LessThan(postLawnWest), $"{who}'s nose is on the post office's lawn.");
                Assert.That(DistanceToSegment(p, gate, door), Is.GreaterThan(3.5f), $"{who} is on the shop's door walk.");
            }
        }

        static float Ground(Vector2 p) => (p.y - StPetersMachines.StoreHull.y) / IsoGround.GroundDepthScale;

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        // =============================================================================================
        //  3. THE GROUND UNDER THEM
        // =============================================================================================

        /// <summary>Nothing grows where they stand and nothing is walked over. The village clearing
        /// keeps the woods off (44 m of it, and the row is inside 10), and both painted paths run east
        /// and west from the green rather than through the shop's frontage — asked through the SAME
        /// predicates the scatter uses, so a moved path moves this answer too.</summary>
        [Test]
        public void NothingIsPlantedOrWalkedWhereTheyStand()
        {
            List<float> beams = Beams();

            for (int i = 0; i < beams.Count; i++)
            {
                Vector2 p = Stand(i);
                string who = StPetersMachines.Row[i].Name;

                Assert.That(Vector2.Distance(p, StPetersBuilder.VillageHearthPos),
                    Is.LessThan(StPetersWoods.VillageClearingRadius),
                    $"{who} stands outside the village clearing, where the woods plant — a machine " +
                    "parked in a spruce.");

                Assert.IsFalse(StPetersWoods.OnPaintedPath(p),
                    $"{who} is parked on one of the two painted paths the villagers walk.");
            }
        }

        // =============================================================================================
        //  4. THE COMMITTED SCENE AGREES WITH THE BUILDER
        // =============================================================================================

        /// <summary>The three are IN the committed scene, once each, as scene ROOTS. A document that is
        /// not in <c>m_Roots</c> simply is not in the hierarchy — it loads, it resolves, and it is
        /// nowhere.</summary>
        [Test]
        public void AllThreeAreCommittedToTheSceneAsRoots()
        {
            string text = SceneText;
            string roots = text.Substring(text.IndexOf("  m_Roots:", System.StringComparison.Ordinal));

            foreach ((string name, string _) in StPetersMachines.Row)
            {
                Assert.That(Regex.Matches(text, "m_Name: " + Regex.Escape(name) + "\r?\n").Count,
                    Is.EqualTo(1), $"{name} appears in StPeters.unity other than exactly once.");

                SceneObject o = ReadFromScene(text, name);
                Assert.That(roots, Does.Contain("- {fileID: " + o.TransformId + "}"),
                    $"{name}'s transform is not registered as a scene root, so she is not in the " +
                    "hierarchy at all.");
            }
        }

        /// <summary>
        /// ⭐⭐ <b>The reconciliation.</b> Where each machine stands in the committed scene, against
        /// where <see cref="StPetersMachines"/> says she stands. Nothing will ever do this
        /// automatically on this island, so it is done here.
        /// </summary>
        [Test]
        public void TheCommittedSceneStandsThemWhereTheBuilderDoes()
        {
            string text = SceneText;
            List<float> beams = Beams();

            for (int i = 0; i < StPetersMachines.Row.Count; i++)
            {
                (string name, string defPath) = StPetersMachines.Row[i];
                SceneObject o = ReadFromScene(text, name);

                Assert.That(Vector2.Distance(o.Position, Stand(i)), Is.LessThan(1e-3f),
                    $"{name} stands at {o.Position} in the scene and at {Stand(i)} in the builder. " +
                    "Move the shop and this is the test that says the scene did not follow.");

                Assert.That(Quaternion.Angle(o.Rotation, StPetersMachines.Heading),
                    Is.LessThan(0.05f),
                    $"{name}'s heading in the scene is {Quaternion.Angle(o.Rotation, StPetersMachines.Heading):0.###}° " +
                    "off the builder's. Compared as an ANGLE, not bit for bit: the scene's floats and " +
                    "Unity's own FromToRotation are two transcriptions of one turn.");

                Assert.That(o.VehicleGuid, Is.EqualTo(AssetDatabase.AssetPathToGUID(defPath)),
                    $"{name} carries a different def in the scene than the builder gives her.");

                Assert.IsTrue(o.Drivable,
                    $"{name} is scenery in the committed scene — she registers no door and refuses " +
                    "every press, silently, which is exactly what a machine the owner is meant to " +
                    "ride must not be.");
            }
        }

        // ---- reading one object out of the committed scene ---------------------------------------

        struct SceneObject
        {
            public string TransformId;
            public Vector2 Position;
            public Quaternion Rotation;
            public string VehicleGuid;
            public bool Drivable;
        }

        /// <summary>Pull one named root out of the scene text: its transform, where it stands, and what
        /// its <c>ParkedVehicle</c> carries. Deliberately a text read — see the fixture remarks.
        ///
        /// <para>Sliced by <c>IndexOf</c> rather than matched with a whole-file regex: this scene is
        /// 6 MB, and a tempered-dot pattern over it costs seconds per call for an answer a linear
        /// scan gives immediately.</para>
        /// </summary>
        static SceneObject ReadFromScene(string text, string name)
        {
            int at = text.IndexOf("\n  m_Name: " + name + "\n", System.StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThan(0), $"{name} is not in {ScenePath}");

            int header = text.LastIndexOf("--- !u!1 &", at, System.StringComparison.Ordinal);
            Assert.That(header, Is.GreaterThan(0), $"{name} has no GameObject document");

            string goId = text.Substring(header + 10, text.IndexOf('\n', header) - header - 10);
            string block = Document(text, header);

            var components = new List<string>();
            foreach (Match m in Regex.Matches(block, @"- component: \{fileID: (\d+)\}"))
                components.Add(m.Groups[1].Value);
            Assert.That(components, Is.Not.Empty, $"{name} has no components");

            var o = new SceneObject();
            foreach (string id in components)
            {
                int start = text.IndexOf(" &" + id + "\n", System.StringComparison.Ordinal);
                Assert.That(start, Is.GreaterThan(0), $"{name}: component {id} does not resolve");
                start = text.LastIndexOf("--- !u!", start, System.StringComparison.Ordinal);

                string type = text.Substring(start + 7, text.IndexOf(' ', start + 7) - start - 7);
                string body = Document(text, start);

                Assert.That(body, Does.Contain("m_GameObject: {fileID: " + goId + "}"),
                    $"{name}: component {id} does not point back at her.");

                if (type == "4")                           // Transform
                {
                    o.TransformId = id;
                    o.Position = Vec2(body, "m_LocalPosition");
                    o.Rotation = Quat(body, "m_LocalRotation");
                }
                else if (body.Contains("HiddenHarbours.Vehicles.ParkedVehicle"))
                {
                    o.VehicleGuid = Regex.Match(body, @"_vehicle: \{fileID: \d+, guid: ([0-9a-f]+)")
                                         .Groups[1].Value;
                    o.Drivable = Regex.Match(body, @"_drivable: (\d)").Groups[1].Value == "1";
                }
            }

            Assert.That(o.TransformId, Is.Not.Null.And.Not.Empty, $"{name} has no Transform");
            Assert.That(o.VehicleGuid, Is.Not.Null.And.Not.Empty, $"{name} carries no ParkedVehicle");
            return o;
        }

        /// <summary>One YAML document, from its <c>--- !u!</c> header to the next one.</summary>
        static string Document(string text, int header)
        {
            int end = text.IndexOf("\n--- ", header, System.StringComparison.Ordinal);
            return end < 0 ? text.Substring(header) : text.Substring(header, end - header);
        }

        static float Field(string body, string mapping, string key)
        {
            Match m = Regex.Match(body, mapping + @": \{[^}]*\b" + key + @": (-?[\d.eE+]+)");
            Assert.IsTrue(m.Success, $"{mapping}.{key} not readable");
            return float.Parse(m.Groups[1].Value,
                               System.Globalization.CultureInfo.InvariantCulture);
        }

        static Vector2 Vec2(string body, string mapping) =>
            new Vector2(Field(body, mapping, "x"), Field(body, mapping, "y"));

        static Quaternion Quat(string body, string mapping) =>
            new Quaternion(Field(body, mapping, "x"), Field(body, mapping, "y"),
                           Field(body, mapping, "z"), Field(body, mapping, "w"));
    }
}
