using System.Linq;
using System.IO;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace HiddenHarbours.Tests.RigBaking
{
    public sealed class HullWalkImportParityTests
    {
        [Test]
        public void ReimportPreservesEveryWalkInterior()
        {
            const string folder = "Assets/_Project/Data/Boats/Interiors";
            using var host = RigScriptHostFactory.Create();
            int checkedRooms = 0;
            foreach (string path in Directory.GetFiles(folder, "*.asset"))
            {
                string stem = Path.GetFileNameWithoutExtension(path);
                var prior = AssetDatabase.LoadAssetAtPath<BoatInteriorDef>(path.Replace('\\', '/'));
                if (prior == null || prior.SourceSidecar?.EndsWith(".walk.json") != true) continue;
                var hull = HullMeshFleet.Hulls.Single(h => Path.GetFileName(h.MeshAssetPath) == stem + "HullMesh.asset");
                var rig = RigMeshExtractor.ExtractFrom(host, hull.ScriptPath, hull.GlobalName, hull: hull.Extraction);
                var deck = ScriptableObject.CreateInstance<BoatDeckDef>();
                var room = ScriptableObject.CreateInstance<BoatInteriorDef>();
                try
                {
                    // Repeat Import's copy and populate on transient objects. The save path leaves
                    // byte-identical serialized rooms untouched, including omitted default fields.
                    EditorUtility.CopySerialized(prior, room);
                    var result = HullWalkSidecarImporter.Populate(rig.Walk, rig, stem, deck, room);
                    Assert.IsTrue(result.Ok, string.Join("; ", result.Refusals));
                    Assert.AreEqual(JsonUtility.ToJson(prior), JsonUtility.ToJson(room), stem);
                    checkedRooms++;

                    // Distinct values ensure even an all-default multi-door hull catches an index copy.
                    var doors = new[] { room.Door }.Concat(room.AdditionalDoors)
                        .Where(d => !string.IsNullOrEmpty(d?.Id)).ToArray();
                    for (int i = 0; i < doors.Length; i++)
                    {
                        doors[i].PullConeDegrees = 31 + i;
                        doors[i].PullReachClearWidths = 2 + i;
                        doors[i].CrossingConeDegrees = 51 + i;
                        doors[i].CrossingSettleSeconds = .1f * (i + 1);
                    }
                    if (doors.Length < 2) continue;
                    string expected = JsonUtility.ToJson(room);
                    room.Door = doors.Last();
                    room.AdditionalDoors = doors.Take(doors.Length - 1).Reverse().ToArray();
                    Assert.IsTrue(HullWalkSidecarImporter.Populate(rig.Walk, rig, stem, deck, room).Ok, stem);
                    Assert.AreEqual(expected, JsonUtility.ToJson(room), stem);
                }
                finally { Object.DestroyImmediate(deck); Object.DestroyImmediate(room); }
            }
            Assert.GreaterOrEqual(checkedRooms, 15);
        }

        /// <summary>The real import, onto the real file: a room it reads back unchanged keeps its bytes. The
        /// side dragger's file is older than the stair reaches and leaves them out, so saving her unchanged
        /// room would write them in; the carrier's has every field. Whatever the import wrote, a room or a
        /// deck, is put back as it was.</summary>
        [TestCase("LobsterCarrierIso")]
        [TestCase("SideDraggerIso")]
        public void ImportLeavesAnUnchangedRoomFileByteForByte(string stem)
        {
            string roomPath = "Assets/_Project/Data/Boats/Interiors/" + stem + ".asset";
            string deckPath = DeckSidecarImporter.DeckAssetPath(stem);
            var before = new[] { roomPath, deckPath }.ToDictionary(p => p, File.ReadAllBytes);
            Assert.That(File.ReadAllText(roomPath).Contains("FromReach:"), Is.EqualTo(stem == "LobsterCarrierIso"),
                "premise: only the carrier's file names the stair reaches");
            var hull = HullMeshFleet.Hulls.Single(h => Path.GetFileName(h.MeshAssetPath) == stem + "HullMesh.asset");
            var mesh = ScriptableObject.CreateInstance<HullMeshDef>();
            try
            {
                using var host = RigScriptHostFactory.Create();
                var rig = RigMeshExtractor.ExtractFrom(host, hull.ScriptPath, hull.GlobalName, hull: hull.Extraction);
                var result = HullWalkSidecarImporter.Import(rig, stem, mesh, new BoatVisualDef[0]);
                Assert.IsTrue(result.Ok, string.Join("; ", result.Refusals));
                Assert.That(File.ReadAllBytes(roomPath).SequenceEqual(before[roomPath]), Is.True,
                    roomPath + " was rewritten though nothing in the room had changed");
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                foreach (var file in before)
                {
                    if (File.ReadAllBytes(file.Key).SequenceEqual(file.Value)) continue;
                    File.WriteAllBytes(file.Key, file.Value);
                    AssetDatabase.ImportAsset(file.Key, ImportAssetOptions.ForceUpdate);
                }
            }
        }

        [Test]
        public void DeckBarge_IsAWalkableTowWithoutDriveOrPropWash()
        {
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/DeckBarge.asset");
            Assert.That(hull.Id, Is.EqualTo("boat.deck_barge"));
            Assert.That(hull.Propulsion, Is.EqualTo(PropulsionType.Towed));
            Assert.That(hull.EnginePower, Is.Zero);
            Assert.That(hull.OarPower, Is.Zero);
            Assert.That(hull.AutopilotOffered, Is.False);
            Assert.That(hull.Visual.HullMesh.Id, Is.EqualTo(HullMeshFleet.Get("deckBarge").MeshId));
            Assert.That(hull.Visual.Deck.HasWalkableDeck(), Is.True);
            Assert.That(hull.Visual.Deck.HasHelmStation, Is.False);
            Assert.That(hull.Visual.Deck.Cleats.Length, Is.EqualTo(8));
            Assert.That(hull.WakeStyle, Is.EqualTo(WakeStyle.Displacement));
            var trail = WakeTrailMath.ForStyle(WakeTrailConfig.Default, hull.WakeStyle);
            Assert.That(trail.CenterChurnFraction, Is.Zero);
            Assert.That(trail.ChurnPuffsPerDeposit, Is.Zero);
        }

        [TestCase("deckBarge", 1, 0)]
        [TestCase("goFast", 23, 0)]
        [TestCase("bowrider", 4, 0)]
        [TestCase("expressCruiser", 25, 1)]
        public void RecreationWalk_EqualsItsCommittedDeckAndRoom(string key, int areaCount, int roomLevels)
        {
            var hull = HullMeshFleet.Get(key);
            using var host = RigScriptHostFactory.Create();
            var rig = RigMeshExtractor.ExtractFrom(host, hull.ScriptPath, hull.GlobalName, hull: hull.Extraction);
            string stem = Path.GetFileName(hull.MeshAssetPath).Replace("HullMesh.asset", "");
            var deck = ScriptableObject.CreateInstance<BoatDeckDef>();
            var room = ScriptableObject.CreateInstance<BoatInteriorDef>();
            try
            {
                Assert.That(HullWalkSidecarImporter.Populate(rig.Walk, rig, stem, deck, room).Ok, Is.True);
                var committed = AssetDatabase.LoadAssetAtPath<BoatDeckDef>(DeckSidecarImporter.DeckAssetPath(stem));
                Assert.That(committed, Is.Not.Null, key);
                Assert.That(deck.Areas.Length, Is.EqualTo(areaCount));
                Assert.That(committed.Id, Is.EqualTo(deck.Id));
                Assert.That(committed.DerivedFromRigSha256, Is.EqualTo(deck.DerivedFromRigSha256));
                Assert.That(committed.HelmStationLocalMeters, Is.EqualTo(deck.HelmStationLocalMeters));
                Assert.That(committed.Areas.Length, Is.EqualTo(deck.Areas.Length));
                for (int i = 0; i < deck.Areas.Length; i++)
                {
                    Assert.That(committed.Areas[i].Id, Is.EqualTo(deck.Areas[i].Id));
                    CollectionAssert.AreEqual(committed.Areas[i].Outline, deck.Areas[i].Outline);
                    Assert.That(committed.Areas[i].HeightPlane, Is.EqualTo(deck.Areas[i].HeightPlane));
                    Assert.That(committed.Areas[i].Holes.Length, Is.EqualTo(deck.Areas[i].Holes.Length));
                }
                Assert.That(room.Levels.Length, Is.EqualTo(roomLevels));
                if (rig.Walk.House != null)
                {
                    var saved = AssetDatabase.LoadAssetAtPath<BoatInteriorDef>("Assets/_Project/Data/Boats/Interiors/" + stem + ".asset");
                    Assert.That(saved, Is.Not.Null, key);
                    Assert.That(saved.Id, Is.EqualTo(room.Id));
                    Assert.That(saved.Levels.Select(l => l.Id), Is.EqualTo(room.Levels.Select(l => l.Id)));
                    Assert.That(saved.Door.ThresholdPoint, Is.EqualTo(room.Door.ThresholdPoint));
                    Assert.That(saved.Door.KeepClear, Is.EqualTo(room.Door.KeepClear));
                    if (key == "expressCruiser")
                    {
                        var landing = room.Door.EntryLanding;
                        var committedLanding = saved.Door.EntryLanding;
                        Assert.That(landing, Is.Not.Null);
                        Assert.That(committedLanding, Is.Not.Null);
                        Assert.That(landing.RouteId, Is.EqualTo("companionway"));
                        Assert.That(landing.OpeningStart, Is.EqualTo(new Vector2(-0.62f, -0.51f)));
                        Assert.That(landing.OpeningEnd, Is.EqualTo(new Vector2(0.02f, -0.51f)));
                        Assert.That(landing.HeightMetres, Is.EqualTo(1.17f));
                        CollectionAssert.AreEqual(new[] { new Vector2(-0.23f, -0.76f), new Vector2(-0.23f, -0.36f),
                            new Vector2(-0.37f, -0.36f), new Vector2(-0.37f, -0.76f) }, landing.UpperPlateau);
                        Assert.That(committedLanding.RouteId, Is.EqualTo(landing.RouteId));
                        Assert.That(committedLanding.OpeningStart, Is.EqualTo(landing.OpeningStart));
                        Assert.That(committedLanding.OpeningEnd, Is.EqualTo(landing.OpeningEnd));
                        Assert.That(committedLanding.HeightMetres, Is.EqualTo(landing.HeightMetres));
                        CollectionAssert.AreEqual(committedLanding.UpperPlateau, landing.UpperPlateau);
                        Assert.That(room.Levels.Length, Is.EqualTo(1), "the landing is not another room");
                        Assert.That(deck.Areas.Length, Is.EqualTo(25), "the landing is not another deck area");
                    }
                    else Assert.That(room.Door.EntryLanding == null || string.IsNullOrEmpty(room.Door.EntryLanding.RouteId), Is.True);
                }
                var mesh = AssetDatabase.LoadAssetAtPath<HullMeshDef>(hull.MeshAssetPath);
                Assert.That(mesh, Is.Not.Null, key);
                Assert.That(mesh.LayoutSchema, Is.EqualTo(rig.Walk.Schema));
            }
            finally { Object.DestroyImmediate(deck); Object.DestroyImmediate(room); }
        }

        [TestCase("sportFisherConvertible", 13)]
        [TestCase("sportFisherSkybridge", 14)]
        [TestCase("expeditionYacht120", 66)]
        [TestCase("yachtTender", 1)]
        [TestCase("motorYacht84", 51)]
        public void SwitchedHull_EqualsDeliveredWalk(string key, int walkAreas)
        {
            var hull = HullMeshFleet.Get(key);
            using var host = RigScriptHostFactory.Create();
            var rig = RigMeshExtractor.ExtractFrom(host, hull.ScriptPath, hull.GlobalName, hull: hull.Extraction);
            Assert.That(rig.Walk.Areas.Count, Is.EqualTo(walkAreas));
            string stem = Path.GetFileName(hull.MeshAssetPath).Replace("HullMesh.asset", "");
            var deck = ScriptableObject.CreateInstance<BoatDeckDef>();
            var room = ScriptableObject.CreateInstance<BoatInteriorDef>();
            try
            {
                var result = HullWalkSidecarImporter.Populate(rig.Walk, rig, stem, deck, room);
                Assert.That(result.Ok, Is.True, string.Join(";", result.Refusals));
                var savedDeck = AssetDatabase.LoadAssetAtPath<BoatDeckDef>(DeckSidecarImporter.DeckAssetPath(stem));
                Assert.That(savedDeck, Is.Not.Null, key);
                // The boarding block is AUTHORED on the saved asset, not delivered by the walk, and the
                // importer carries it across exactly like this before it saves. Every imported field is
                // still compared whole below.
                deck.CopyAuthoredBoardingRuleFrom(savedDeck);
                Assert.That(JsonUtility.ToJson(savedDeck), Is.EqualTo(JsonUtility.ToJson(deck)), key + ": complete imported deck, helm and cleats");
                var savedRoom = AssetDatabase.LoadAssetAtPath<BoatInteriorDef>("Assets/_Project/Data/Boats/Interiors/" + stem + ".asset");
                if (rig.Walk.House == null) Assert.That(savedRoom, Is.Null, key + ": an open tender has no room");
                else
                {
                    Assert.That(savedRoom, Is.Not.Null, key);
                    Assert.That(JsonUtility.ToJson(savedRoom), Is.EqualTo(JsonUtility.ToJson(room)), key + ": complete imported room, doors and routes");
                }
                var mesh = AssetDatabase.LoadAssetAtPath<HullMeshDef>(hull.MeshAssetPath);
                Assert.That(mesh, Is.Not.Null, key);
                Assert.That(mesh.LayoutSchema, Is.EqualTo(HullWalkSidecarReader.Schema));
            }
            finally { Object.DestroyImmediate(deck); Object.DestroyImmediate(room); }
        }

        [Test]
        public void AuthoredBoardingRule_IsCarriedOntoAFreshImport_AndNothingElseIs()
        {
            var authored = ScriptableObject.CreateInstance<BoatDeckDef>();
            var fresh = ScriptableObject.CreateInstance<BoatDeckDef>();
            var untouched = ScriptableObject.CreateInstance<BoatDeckDef>();
            try
            {
                authored.Id = "deck.authored";
                authored.LoaMeters = 9f;
                authored.BoardingFreeboardMetres = 1.36f;
                authored.RailsBlockTheSide = true;
                authored.ClimbAboardOnlyAtBoardingPoints = true;
                authored.BoardingPoints = new[] { new BoardingPoint { Id = "stern_ladder",
                    Kind = BoardingPointKind.Ladder, DeckLocalMeters = new Vector2(0f, -7.75f), ReachMetres = 1.5f } };
                fresh.Id = untouched.Id = "deck.fresh";
                fresh.LoaMeters = untouched.LoaMeters = 12f;

                fresh.CopyAuthoredBoardingRuleFrom(authored);

                Assert.That(fresh.BoardingFreeboardMetres, Is.EqualTo(1.36f));
                Assert.That(fresh.RailsBlockTheSide, Is.True);
                Assert.That(fresh.ClimbAboardOnlyAtBoardingPoints, Is.True);
                Assert.That(fresh.BoardingPoints, Is.EqualTo(authored.BoardingPoints));
                Assert.That(fresh.BoardingPoints, Is.Not.SameAs(authored.BoardingPoints), "a copy, not a shared array");

                // Undo the carry: what is left must be the untouched import, field for field.
                fresh.CopyAuthoredBoardingRuleFrom(untouched);
                Assert.That(JsonUtility.ToJson(fresh), Is.EqualTo(JsonUtility.ToJson(untouched)),
                    "the carry touches the boarding block only");
            }
            finally
            {
                Object.DestroyImmediate(authored); Object.DestroyImmediate(fresh); Object.DestroyImmediate(untouched);
            }
        }

        [Test]
        public void BoxWalk_EqualsHandBuiltDeckRoomHelmAndStair()
        {
            using var host = RigScriptHostFactory.Create();
            var rig = HullWalkFixture.Extract(host);
            var deck = ScriptableObject.CreateInstance<BoatDeckDef>();
            var room = ScriptableObject.CreateInstance<BoatInteriorDef>();
            try
            {
                var result = HullWalkSidecarImporter.Populate(rig.Walk, rig, "boxWalkRig", deck, room);
                Assert.That(result.Ok, Is.True);
                Assert.That(deck.Id, Is.EqualTo("deck.box_walk"));
                Assert.That(deck.Areas.Length, Is.EqualTo(1));
                var expected = DeckArea.From("deck", DeckAreaKind.Deck, new[] {
                    new Vector3(-2,-3,0),new Vector3(2,-3,0),new Vector3(2,3,0),new Vector3(-2,3,0) });
                CollectionAssert.AreEqual(expected.Outline, deck.Areas[0].Outline);
                Assert.That(DeckAreaMath.HeightAt(deck.Areas[0].HeightPlane, new Vector2(1,1)), Is.Zero);
                Assert.That(DeckAreaMath.Contains(deck.Areas[0], Vector2.zero), Is.False);
                Assert.That(deck.HelmStationLocalMeters, Is.EqualTo(new Vector3(.5f,1,2)));
                Assert.That(deck.HasHelmStation, Is.True);
                Assert.That(deck.Cleats.Single().PositionMeters, Is.EqualTo(new Vector3(0,-3,0)));
                Assert.That(room.Levels.Select(l => l.Id), Is.EqualTo(new[] { "room", "top" }));
                Assert.That(room.Levels.Select(l => l.SoleZMeters), Is.EqualTo(new[] { 1f, 2f }));
                foreach (var level in room.Levels)
                {
                    Assert.That(DeckAreaMath.Contains(level.Outline, new Vector2(-.75f,1)), Is.True);
                    Assert.That(DeckAreaMath.Contains(level.Outline, new Vector2(.75f,1)), Is.True);
                    Assert.That(DeckAreaMath.Contains(level.Outline, new Vector2(1.5f,1)), Is.False);
                }
                Assert.That(room.Door.ThresholdPoint, Is.EqualTo(new Vector3(0,-2,1)));
                Assert.That(room.Door.ClearWidthMeters, Is.EqualTo(1));
                Assert.That(room.Door.ClearHeightMeters, Is.EqualTo(1));
                Assert.That(room.Door.Mechanism, Is.EqualTo(BoatInteriorDoorMechanism.Sliding));
                Assert.That(room.Anchors.Single().ReachPoint, Is.EqualTo(new Vector3(.5f,1,2)));
                var route = room.Routes.Single();
                Assert.That(route.FromPoint, Is.EqualTo(new Vector3(0,-3,0)));
                Assert.That(route.ToPoint, Is.EqualTo(new Vector3(0,-2,1)));
                Assert.That(route.FromLevel, Is.EqualTo("deck"));
                Assert.That(route.ToLevel, Is.EqualTo("room"));
                Assert.That(route.TotalRiseMeters, Is.EqualTo(1));
                Assert.That(route.Exterior, Is.False);
                Assert.That(route.Placed, Is.True);
            }
            finally { Object.DestroyImmediate(deck); Object.DestroyImmediate(room); }
        }

        [Test]
        public void LeaflessDoorway_ImportsAlwaysOpenPassageWithoutLeaf()
        {
            using var host = RigScriptHostFactory.Create();
            var rig = HullWalkFixture.Extract(host);
            var walk = HullWalkFixture.Read(HullWalkFixture.WithLeafless);
            var deck = ScriptableObject.CreateInstance<BoatDeckDef>();
            var room = ScriptableObject.CreateInstance<BoatInteriorDef>();
            try
            {
                var result = HullWalkSidecarImporter.Populate(walk, rig, "boxWalkRig", deck, room);
                Assert.That(result.Refusals, Is.Empty);
                Assert.That(result.Ok, Is.True);
                var arch = room.AdditionalDoors.Single();
                Assert.That(arch.Id, Is.EqualTo("open_arch"));
                Assert.That(arch.OpeningMode, Is.EqualTo(BoatInteriorDoorOpeningMode.AlwaysOpen));
                Assert.That(arch.OpeningReason, Is.EqualTo("No leaf on this arch"));
                Assert.That(arch.ThresholdPoint, Is.EqualTo(new Vector3(0, 2, 2)));
                Assert.That(arch.ClearWidthMeters, Is.EqualTo(1));
                Assert.That(arch.ClearHeightMeters, Is.EqualTo(1));
                Assert.That(arch.CueFrames, Is.Zero);
                Assert.That(HullWalkRigExtractor.DeclaredDoors(walk).Select(d => HullLayoutJson.Text(d, "id")),
                    Does.Not.Contain("open_arch"), "an always-open arch contributes no leaf faces");
                Assert.That(room.Door.Id, Is.EqualTo("entry"));
            }
            finally { Object.DestroyImmediate(deck); Object.DestroyImmediate(room); }
        }

        [Test]
        public void ShipLeaflessPassages_AllDeliveredIdsAndLevelsSurviveImport()
        {
            var hull = HullMeshFleet.Get("expeditionYacht120");
            using var host = RigScriptHostFactory.Create();
            var rig = RigMeshExtractor.ExtractFrom(host, hull.ScriptPath, hull.GlobalName, hull: hull.Extraction);
            var deck = ScriptableObject.CreateInstance<BoatDeckDef>();
            var room = ScriptableObject.CreateInstance<BoatInteriorDef>();
            try
            {
                Assert.That(HullWalkSidecarImporter.Populate(rig.Walk, rig, "ExpeditionYacht120Iso", deck, room).Ok, Is.True);
                string[] below = { "lazarette", "guest_aft_port", "laundry", "guest_aft_stbd", "linen", "ensuite_aft_port",
                    "ensuite_aft_stbd", "vip_port", "vip_stbd", "ensuite_vip_port", "ensuite_vip_stbd", "crew", "crew_passage",
                    "crew_port", "crew_stbd", "crew_head" };
                string[] house = { "galley", "day_head", "master", "ensuite_master" };
                string[] bridge = { "captain", "captain_head" };
                CollectionAssert.AreEquivalent(below.Concat(house).Concat(bridge), room.InternalPassages.Select(p => p.Id));
                var authored = HullLayoutJson.Array(rig.Walk.House, "doorways").Select(v => HullLayoutJson.Object(v, "house.doorways"))
                    .ToDictionary(d => HullLayoutJson.Text(d, "id"));
                foreach (var passage in room.InternalPassages)
                {
                    string lv = below.Contains(passage.Id) ? "below" : house.Contains(passage.Id) ? "house" : "bridge";
                    float z = lv == "below" ? 1.9f : lv == "house" ? 4.3f : 7f;
                    Assert.That(passage.RigLevelId, Is.EqualTo(lv), passage.Id);
                    Assert.That(passage.LevelId, Is.EqualTo(lv + "_sole"), passage.Id);
                    Assert.That(passage.SoleZMeters, Is.EqualTo(z).Within(.00001f), passage.Id);
                    var d = authored[passage.Id];
                    Assert.That(passage.WallAxis, Is.EqualTo(HullLayoutJson.Text(d, "wall")), passage.Id);
                    Assert.That(passage.WallAtMeters, Is.EqualTo(HullLayoutJson.Number(d, "at")), passage.Id);
                    var u = HullLayoutJson.Array(d, "u");
                    Assert.That(passage.ApertureMeters, Is.EqualTo(new Vector2((float)(double)u[0], (float)(double)u[1])), passage.Id);
                    Assert.That(passage.ClearWidthMeters, Is.EqualTo(HullLayoutJson.Number(HullLayoutJson.Child(d, "clear"), "width")), passage.Id);
                    Assert.That(passage.ClearHeightMeters, Is.EqualTo(HullLayoutJson.Number(HullLayoutJson.Child(d, "clear"), "height")), passage.Id);
                    Assert.That(passage.Reason, Is.EqualTo("an open doorway, no leaf: walked through, never shut"));
                    Assert.That(room.AdditionalDoors.Select(door => door.Id), Does.Not.Contain(passage.Id));
                    Assert.That(HullWalkRigExtractor.DeclaredDoors(rig.Walk).Select(door => HullLayoutJson.Text(door, "id")), Does.Not.Contain(passage.Id));
                }
            }
            finally { Object.DestroyImmediate(deck); Object.DestroyImmediate(room); }
        }

        [Test]
        public void PolygonUnion_PreservesConcavityAndEnclosedHole()
        {
            Vector2[] Rect(float x0,float y0,float x1,float y1) => new[] { new Vector2(x0,y0),new Vector2(x1,y0),new Vector2(x1,y1),new Vector2(x0,y1) };
            var concave = HullWalkPolygonUnion.Union(new[] { Rect(0,0,2,1),Rect(0,0,1,2) });
            Assert.That(DeckAreaMath.Contains(concave[0], new Vector2(1.5f,1.5f)), Is.False);
            var hole = HullWalkPolygonUnion.Union(new[] { Rect(0,0,3,1),Rect(0,2,3,3),Rect(0,1,1,2),Rect(2,1,3,2) });
            Assert.That(hole.Length, Is.EqualTo(2));
            Assert.That(DeckAreaMath.Contains(hole[1], new Vector2(1.5f,1.5f)), Is.True);
        }

        [Test]
        public void AnotherAreaCanFillAHoleInTheUnion()
        {
            Vector2[] Rect(float n) => new[] { new Vector2(-n,-n),new Vector2(n,-n),new Vector2(n,n),new Vector2(-n,n) };
            var rings = HullWalkPolygonUnion.Union(new[] {
                new HullWalkArea { Polygon = Rect(2), Holes = new[] { Rect(1) } },
                new HullWalkArea { Polygon = Rect(1), Holes = System.Array.Empty<Vector2[]>() } });
            Assert.That(rings.Length, Is.EqualTo(1));
            Assert.That(DeckAreaMath.Contains(rings[0], Vector2.zero), Is.True);
        }

        [Test]
        public void RampWithFlatEnds_PreservesClampedHeightAndPlayerCentreOutline()
        {
            var area = new HullWalkArea { Id = "ramp", Polygon = new[] {
                new Vector2(-1,-2),new Vector2(1,-2),new Vector2(1,2),new Vector2(-1,2) },
                Holes = System.Array.Empty<Vector2[]>(), Ramp = new HullWalkRamp { Axis = "y", A0 = -1, A1 = 1, Z0 = 0, Z1 = 2 } };
            var pieces = HullWalkSidecarImporter.DeckAreas(area).ToArray();
            Assert.That(pieces.Length, Is.EqualTo(3));
            foreach (float y in new[] { -1.5f, -.5f, .5f, 1.5f })
            {
                var p = new Vector2(.9f,y);
                var piece = pieces.Single(a => DeckAreaMath.Contains(a, p));
                Assert.That(DeckAreaMath.HeightAt(piece.HeightPlane, p), Is.EqualTo(area.HeightAt(p)).Within(.00001));
            }
        }
    }
}
