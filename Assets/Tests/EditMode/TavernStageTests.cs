using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The Dory &amp; Lantern's stage and dance floor.</b> The barroom rearranged for the band: the stage on the north
    /// wall clear of the chimney (4.8 m by 2.0 m), the dance floor in front of it (3.9 m by 4.0 m) clear of furniture
    /// and reached on foot, the way from the street door to the bar clear even while the floor is full, the five
    /// players on the stage facing the room, the couples side by side on one phase, and nobody on the floor or in the
    /// audience taken off a job, a child, or left without a way home.
    /// </summary>
    public sealed class TavernStageTests
    {
        /// <summary>How near the brief's "about" sizes the stage and the floor must be, metres: the boxes are laid on
        /// the ground's own depth scale, so a round 4.0 m deep floor is 3.98 m drawn.</summary>
        const float Real = 0.05f;

        static TavernBandDef Band() => StPetersTavern.LoadBand();

        static float K => SpriteLightMath.GroundDepthScale;

        // ---- the room ------------------------------------------------------------------------------------

        [Test]
        public void TheStageIsOnTheNorthWall_AndTheDanceFloorStraightInFrontOfIt_AtTheirSizes()
        {
            TavernBandDef band = Band();
            Assert.DoesNotThrow(() => StPetersTavern.CheckTheStage(band));
            (Vector2 s0, Vector2 s1) = StPetersTavern.StageBox(band);
            (Vector2 d0, Vector2 d1) = StPetersTavern.DanceFloorBox(band);
            // Floor metres: across as drawn, deep undone from the ground's depth scale.
            Assert.That(s1.x - s0.x, Is.EqualTo(4.8f).Within(Real), "the stage stops at the chimney");
            Assert.That(s0.x, Is.EqualTo(-5.12f).Within(.001f), "only the west end is shortened");
            Assert.That((s1.y - s0.y) / K, Is.EqualTo(2.0f).Within(Real), "the stage is 2.0 m deep");
            Assert.That(d1.x - d0.x, Is.EqualTo(3.9f).Within(Real), "the dance floor is 3.9 m across");
            Assert.That((d1.y - d0.y) / K, Is.EqualTo(4.0f).Within(Real), "the dance floor is 4.0 m deep");
            Assert.That(s1.y, Is.EqualTo(StPetersTavernKit.BackWallFootY).Within(1e-3f), "the stage's back on the wall's foot");
            Assert.That(d1.y, Is.EqualTo(s0.y).Within(1e-3f), "the floor starts at the stage's front");
            Assert.That(s1.x, Is.LessThan(StPetersTavern.BehindBarWayX - StPetersTavernKit.WalkerPassMetres * 0.5f),
                        "the stage stops short of the keeper's way behind the bar");
            // The tavern keeps its footprint.
            Assert.That(StPetersTavern.Rooms.OuterHalfWidth * 2f, Is.EqualTo(12.04f).Within(1e-4f));
            Assert.That(StPetersTavern.Rooms.OuterHalfDepth * 2f / K, Is.EqualTo(8.88f).Within(Real));
        }

        [Test]
        public void ThePrefabAsStood_HasNothingOnTheStageOrTheFloor_ButTheStageStools()
        {
            TavernBandDef band = Band();
            (Vector2 s0, Vector2 s1) = StPetersTavern.StageBox(band);
            (Vector2 d0, Vector2 d1) = StPetersTavern.DanceFloorBox(band);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            var go = Object.Instantiate(prefab);
            try
            {
                Transform ground = go.transform.Find(BuildingInteriorStander.PropsChildName);
                Assert.That(ground, Is.Not.Null);
                var platform = ground.Find("band platform");
                Assert.IsNotNull(platform);
                var stop = platform.GetComponent<BoxCollider2D>();
                Assert.IsTrue(stop.enabled && !stop.isTrigger);
                Assert.Less(Vector2.Distance((Vector2)platform.localPosition + stop.offset, (s0 + s1) / 2f), .001f);
                Assert.Less(Vector2.Distance(stop.size, s1 - s0), .001f);
                var deck = platform.GetComponent<SpriteRenderer>().sprite;
                Assert.That(deck.rect.width - 2, Is.EqualTo(stop.size.x * deck.pixelsPerUnit).Within(.5f),
                            "the boards inside the one-pixel margins match the collider");
                Assert.AreEqual(.30f, band.StageHeightMetres, .001f);
                foreach (var chair in StPetersTavern.StageStoolNames)
                {
                    var old = ground.Find(chair);
                    Assert.IsFalse(old.GetComponent<SpriteRenderer>().enabled);
                    var picture = ground.Find(chair + " chair").GetComponent<SpriteRenderer>();
                    Assert.That(picture.sprite.name, Does.EndWith("stageChair"));
                    var foot = picture.transform.localPosition.y + (picture.sprite.rect.height - 27f - picture.sprite.pivot.y) / picture.sprite.pixelsPerUnit;
                    Assert.AreEqual(old.localPosition.y + band.StageLift, foot, .001f);
                }
                var lamps = go.GetComponent<TavernLamps>();
                lamps.ApplyHour(12, false);
                Assert.IsFalse(ground.Find("music tonight").gameObject.activeSelf);
                lamps.ApplyHour(22, true);
                Assert.IsTrue(ground.Find("music tonight").gameObject.activeSelf);
                int looked = 0;
                foreach (Transform t in ground)
                {
                    var col = t.GetComponent<PolygonCollider2D>();
                    bool stool = t.name.Contains("stool");
                    if (col == null && !stool) continue;   // lamps, glows, wall pieces, the night glass
                    looked++;
                    Vector2 a = t.localPosition, b = t.localPosition;
                    if (col != null)
                    {
                        Vector2[] pts = Enumerable.Range(0, col.pathCount).SelectMany(i => col.GetPath(i)).ToArray();
                        a = (Vector2)t.localPosition + new Vector2(pts.Min(p => p.x), pts.Min(p => p.y));
                        b = (Vector2)t.localPosition + new Vector2(pts.Max(p => p.x), pts.Max(p => p.y));
                    }
                    Assert.That(Overlaps(a, b, d0, d1), Is.False, t.name + " stands on the dance floor");
                    bool onStage = Overlaps(a, b, s0, s1);
                    bool bandSeat = StPetersTavern.StageStoolNames.Any(name => t.name == name || t.name == name + " chair");
                    Assert.That(onStage, Is.EqualTo(bandSeat),
                                t.name + (onStage ? " stands on the stage" : " is a stage stool off the stage"));
                }
                Assert.That(looked, Is.GreaterThan(10), "the barroom's pieces were looked at");
                foreach (string name in StPetersTavern.StageStoolNames)
                    Assert.That(ground.Cast<Transform>().Count(t => t.name == name), Is.EqualTo(1), name + " stands once");
                foreach (string name in StPetersTavernKit.RetiredKit)
                    Assert.That(StPetersTavernKit.RetiredKitChildren(ground, name), Is.Empty, name + " is gone");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static bool Overlaps(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1) =>
            a0.x <= b1.x && a1.x >= b0.x && a0.y <= b1.y && a1.y >= b0.y;

        [Test]
        public void TheStepsSecondRun_WritesNothing_OnTheCommittedPrefabAndScene()
        {
            var log = new StringBuilder();
            Assert.That(RunTavernStagePrefab(false, log), Is.Zero, "the prefab is as the step stands it:\n" + log);
            SceneYaml scene = SceneYaml.Parse(File.ReadAllText(ScenePath));
            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), StPetersTavern.PrefabPath);
            long interior = TavernInteriorId(scene, facts, StPetersTavern.BuildingName);
            LayerPatch patch = PlanTavernStage(scene, interior, StPetersTavern.Rows(StPetersTavern.Site));
            Assert.That(patch.IsEmpty, Is.True, "the scene's stations are the stage's plan:\n" + patch.Summary());
        }

        // ---- on foot -------------------------------------------------------------------------------------

        const float Cell = 0.05f;

        /// <summary>The ground floor's solid boxes (the tavern's own solid pieces, the kit's, the stair's run, the
        /// hearth's breast, the partition less its doorway, the stove), and when asked the stage and the dance floor
        /// too, as a full floor of dancers and players would block them.</summary>
        static List<(Vector2 min, Vector2 max)> Solids(bool floorFull)
        {
            var boxes = new List<(Vector2, Vector2)>();
            foreach (StPetersTavern.Piece own in StPetersTavern.Furniture)
            {
                if (!own.Solid || own.Level != 0) continue;
                bool across = own.Facing % 4 == 0;
                Vector2 half = new Vector2(across ? own.Sheet.FootW : own.Sheet.FootD, (across ? own.Sheet.FootD : own.Sheet.FootW) * K) * 0.5f;
                boxes.Add((own.Offset - half, own.Offset + half));
            }
            foreach (StPetersTavernKit.Stood kit in StPetersTavernKit.Plan(new StPetersTavernKit.EditorKitAssets(), Vector2.zero))
                if (kit.Piece.Level == 0 && kit.Walls.Count > 0) boxes.Add((kit.FootMin, kit.FootMax));
            boxes.Add((new Vector2(StPetersTavern.Rooms.StairX0, StPetersTavern.Rooms.StairY0),
                       new Vector2(StPetersTavern.Rooms.StairX1, StPetersTavern.Rooms.StairY1)));
            float inside = StPetersTavern.Rooms.OuterHalfWidth - StPetersTavern.Rooms.WallThickness;
            boxes.Add((new Vector2(-inside, -0.85f * K), new Vector2(-inside + 0.7f, 0.85f * K)));   // the hearth's breast
            boxes.Add((new Vector2(StPetersTavern.Rooms.PartitionX0, -StPetersTavern.Rooms.OuterHalfDepth),
                       new Vector2(StPetersTavern.Rooms.PartitionX1, StPetersTavern.Rooms.PartitionDoorY0)));
            boxes.Add(StPetersTavern.StoveBox);
            if (floorFull)
            {
                boxes.Add(StPetersTavern.StageBox(Band()));
                boxes.Add(StPetersTavern.DanceFloorBox(Band()));
            }
            return boxes;
        }

        /// <summary>Every cell a walker's feet can stand on, reached from inside the street door.</summary>
        static HashSet<Vector2Int> Reach(bool floorFull)
        {
            float rad = StPetersTavernKit.WalkerFootRadiusMetres;
            float inside = StPetersTavern.Rooms.OuterHalfWidth - StPetersTavern.Rooms.WallThickness;
            float y0 = -StPetersTavern.Rooms.OuterHalfDepth, y1 = StPetersTavernKit.BackWallFootY;
            List<(Vector2 min, Vector2 max)> solids = Solids(floorFull);
            bool Free(Vector2Int c)
            {
                Vector2 p = new Vector2(c.x * Cell, c.y * Cell);
                if (p.x < -inside + rad || p.x > inside - rad || p.y < y0 + rad || p.y > y1 - rad) return false;
                foreach ((Vector2 min, Vector2 max) in solids)
                    if (StPetersTavernKit.GapToBox(p, min, max) < rad) return false;
                return true;
            }
            var start = new Vector2Int(0, Mathf.RoundToInt((y0 + rad + Cell) / Cell));
            Assert.That(Free(start), Is.True, "the street door is open");
            var seen = new HashSet<Vector2Int> { start };
            var todo = new Queue<Vector2Int>();
            todo.Enqueue(start);
            var steps = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (todo.Count > 0)
            {
                Vector2Int c = todo.Dequeue();
                foreach (Vector2Int s in steps)
                {
                    Vector2Int n = c + s;
                    if (seen.Contains(n) || !Free(n)) continue;
                    seen.Add(n);
                    todo.Enqueue(n);
                }
            }
            return seen;
        }

        static bool Reaches(HashSet<Vector2Int> reach, Vector2 at, float within)
        {
            int r = Mathf.CeilToInt(within / Cell);
            var c = new Vector2Int(Mathf.RoundToInt(at.x / Cell), Mathf.RoundToInt(at.y / Cell));
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                    if (dx * dx + dy * dy <= r * r && reach.Contains(c + new Vector2Int(dx, dy))) return true;
            return false;
        }

        const float Near = 0.15f;

        [Test]
        public void TheWalkGrid_EveryPlaceIsReached_AndEverySpotOnTheStageAndTheFloor()
        {
            HashSet<Vector2Int> reach = Reach(false);
            // A table seat's station is the sitter's feet, half a stride in under the table's edge: what is walked to
            // is her stool beside it (the way's last point), and she steps in as she sits.
            foreach (StPetersTavern.Seat s in StPetersTavern.AllStations.Where(s => s.Level == 0))
                Assert.That(Reaches(reach, WalkedTo(s), Near), Is.True, s.Id + " is reached on foot");
            Assert.That(Reaches(reach, StPetersTavern.PartitionDoorwayOffset, Near), Is.True, "the staff doorway");
            TavernBandDef band = Band();
            foreach (NpcBeatLoopActivityDef spot in band.Players.Cast<NpcBeatLoopActivityDef>().Concat(band.Dancers))
                Assert.That(Reaches(reach, StPetersTavern.StageStationOffset + spot.OffsetFromStation, Near), Is.True,
                            spot.Id + "'s spot is reached on foot");
        }

        /// <summary>The bar, the keeper's post, the east table and the staff doorway are reached from the street door
        /// with the stage and the floor counted solid. The door table's two seats are reached across the floor (the
        /// aisle runs over it): their sitters are in by 19:45 and 20:39, before the band strikes up at 21:30, and
        /// leave at 23:00 as it stops, so nobody crosses the floor while it is danced on.</summary>
        [Test]
        public void TheWayFromTheStreetDoorToTheBar_StaysClear_WithTheStageAndTheFloorFull()
        {
            HashSet<Vector2Int> reach = Reach(true);
            foreach (string id in new[] { StPetersRoutines.StationTavernBarA, StPetersRoutines.StationTavernBarB,
                                          StPetersRoutines.StationTavernBarC, StPetersRoutines.StationTavernKeeper,
                                          StPetersRoutines.StationTavernTableC })
                Assert.That(Reaches(reach, WalkedTo(StPetersTavern.AllStations.Single(s => s.Id == id)), Near), Is.True,
                            id + " is reached from the street door without crossing the stage or the dance floor");
            Assert.That(Reaches(reach, StPetersTavern.PartitionDoorwayOffset, Near), Is.True, "the staff doorway");

            const float MusicFrom = 21.5f, MusicTo = 23f;
            foreach (RoutineDef r in StPetersRoutines.LoadRoutines())
            {
                RoutineEntry[] e = r.Entries;
                for (int i = 0; i < e.Length; i++)
                {
                    if (e[i].StationId != StPetersRoutines.StationTavernTableA && e[i].StationId != StPetersRoutines.StationTavernTableB) continue;
                    // Staying in the seat she already has (the block before is the same seat) is no walk at all.
                    if (i > 0 && e[i - 1].StationId == e[i].StationId) continue;
                    float end = i + 1 < e.Length ? e[i + 1].StartHour : e[0].StartHour + 24f;
                    bool spans = e[i].StartHour < MusicTo && end > MusicFrom;
                    if (!spans) continue;
                    Assert.That(e[i].StartHour, Is.LessThan(MusicFrom), r.Id + " walks to the door table across the floor while it is danced on");
                    Assert.That(end, Is.GreaterThanOrEqualTo(MusicTo), r.Id + " leaves the door table across the floor while it is danced on");
                }
            }
        }

        [Test]
        public void TheStagesWay_ComesUpTheAisleToItsFront()
        {
            StPetersTavern.Seat stage = StPetersTavern.Stage.Single();
            Assert.That(stage.Id, Is.EqualTo(StPetersRoutines.StationTavernStage));
            Assert.That(StPetersRoutines.TavernStationIds, Contains.Item(stage.Id));
            Assert.That(StPetersRoutines.AllStationIds, Contains.Item(stage.Id));
            Assert.That(StPetersRoutines.TavernSeatIds, Has.No.Member(stage.Id), "a band's place, not a customer's seat");
            Vector2[] way = StPetersTavern.InsideWayOffsets(stage);
            Assert.That(way, Is.Not.Null);
            Assert.That(way[0], Is.EqualTo(new Vector2(0f, StPetersTavern.AisleY)), "up from the street door to the aisle");
            Assert.That(way[way.Length - 1].x, Is.EqualTo(stage.Offset.x).Within(1e-4f), "along it to under the stage");
            Assert.That(stage.Heading, Is.EqualTo(180f), "faces the room");
        }

        // ---- the band --------------------------------------------------------------------------------------

        /// <summary>The fiddle and the whistle stand side by side in the middle of the stage, this far apart: more than
        /// a dancing couple's 0.56 m, so the two figures never overlap.</summary>
        const float StandingPairMetres = 0.7f;

        static bool Stands(BandInstrument i) => i == BandInstrument.Fiddle || i == BandInstrument.TinWhistle;

        [Test]
        public void FivePlayers_FiveInstruments_OnTheStage_FacingTheRoom_SpreadOut()
        {
            TavernBandDef band = Band();
            Assert.That(band.AnchorStationId, Is.EqualTo(StPetersRoutines.StationTavernStage));
            Assert.That(band.Players.Length, Is.EqualTo(5));
            (Vector2 s0, Vector2 s1) = StPetersTavern.StageBox(band);
            var spots = new List<Vector2>();
            var seated = new List<Vector2>();
            foreach (NpcBandActivityDef p in band.Players)
            {
                Vector2 at = StPetersTavern.StageStationOffset + p.OffsetFromStation;
                Assert.That(at.x, Is.InRange(s0.x, s1.x), p.Id + " on the stage");
                Assert.That(at.y, Is.InRange(s0.y, s1.y), p.Id + " on the stage");
                Assert.That(p.FacingDegrees, Is.EqualTo(180f), p.Id + " faces the room (south)");
                Assert.That(p.Seated, Is.EqualTo(!Stands(p.Instrument)), p.Id + ": the fiddle and the whistle stand, the rest sit");
                if (p.Seated)
                {
                    Assert.That(StPetersTavern.Furniture.Count(f => StPetersTavern.StageStoolNames.Contains(f.Name) &&
                                                                     Vector2.Distance(f.Offset, at) < 0.01f), Is.EqualTo(1),
                                p.Id + " sits on a stage stool");
                    seated.Add(at);
                }
                spots.Add(at);
            }
            // The whistle beside the fiddle: side by side (one depth), a standing pair's width apart.
            NpcBandActivityDef fiddle = band.Players.Single(p => p.Instrument == BandInstrument.Fiddle);
            NpcBandActivityDef whistle = band.Players.Single(p => p.Instrument == BandInstrument.TinWhistle);
            Assert.That(whistle.OffsetFromStation.y, Is.EqualTo(fiddle.OffsetFromStation.y).Within(1e-4f), "side by side");
            Assert.That(Vector2.Distance(whistle.OffsetFromStation, fiddle.OffsetFromStation),
                        Is.EqualTo(StandingPairMetres).Within(1e-3f), "the whistle beside the fiddle");
            // Spread so each reads: no two players closer than the standing pair (no two figures overlap), no two seated
            // players closer than a metre, and none of them on the bar's stools.
            for (int i = 0; i < spots.Count; i++)
            for (int j = i + 1; j < spots.Count; j++)
                Assert.That(Vector2.Distance(spots[i], spots[j]), Is.GreaterThanOrEqualTo(StandingPairMetres - 1e-3f),
                            "players " + i + " and " + j);
            for (int i = 0; i < seated.Count; i++)
            for (int j = i + 1; j < seated.Count; j++)
                Assert.That(Vector2.Distance(seated[i], seated[j]), Is.GreaterThanOrEqualTo(1.0f), "seated players " + i + " and " + j);
            foreach (StPetersTavern.Piece barStool in StPetersTavern.Furniture.Where(f => f.Name.StartsWith("bar stool")))
                Assert.That(spots.Min(s => Vector2.Distance(s, barStool.Offset)), Is.GreaterThan(1f), "nobody plays on " + barStool.Name);
            Assert.That(StPetersTavern.StageStoolNames.Length, Is.EqualTo(band.Players.Count(p => p.Seated)), "one stool per seated player");
        }

        [Test]
        public void ThePlayersAreRoseEileenBasilJuniorAndGinny()
        {
            var byPart = new Dictionary<BandInstrument, string>();
            foreach (RoutineDef r in StPetersRoutines.LoadRoutines())
                foreach (RoutineEntry e in r.Entries.Concat((r.WeeklyDays ?? new RoutineWeeklyDay[0]).SelectMany(w => w.Entries)))
                    if (e.Doing is NpcBandActivityDef part) byPart[part.Instrument] = r.Npc.Id;
            Assert.That(byPart[BandInstrument.Fiddle], Is.EqualTo("npc.rose_macisaac"));
            Assert.That(byPart[BandInstrument.TinWhistle], Is.EqualTo("npc.eileen_doiron"));
            Assert.That(byPart[BandInstrument.Accordion], Is.EqualTo("npc.basil_samson"));
            Assert.That(byPart[BandInstrument.Guitar], Is.EqualTo("npc.junior_poirier"));
            Assert.That(byPart[BandInstrument.Bodhran], Is.EqualTo("npc.aunt_ginny"));
        }

        // ---- the floor and the audience ---------------------------------------------------------------------

        [Test]
        public void TheCouples_StandSideBySide_OnOnePhase_Deterministically()
        {
            TavernBandDef band = Band();
            var cast = CharacterSkinAssetBaker.RoutineActivities().ToLookup(pair => pair.activity, pair => pair.npc);
            CharacterSkinDef Dancer(NpcDanceActivityDef spot)
            {
                var person = cast[spot].Distinct().SingleOrDefault();
                if (person) return person.Build.Visual.Skin;
                Assert.IsFalse(spot.TravelsInHold, spot.Id + " needs an assigned partner");
                return SkinOf("npc.eileen_doiron"); // Unoccupied second pair, both standing clips.
            }
            foreach (IGrouping<string, NpcDanceActivityDef> couple in band.Dancers.GroupBy(d => d.CoupleId))
            {
                NpcDanceActivityDef lead = couple.Single(d => d.Role == DanceRole.Lead);
                NpcDanceActivityDef follow = couple.Single(d => d.Role == DanceRole.Follow);
                var left = Dancer(lead);
                var rightSkin = Dancer(follow);
                Assert.That(lead.DrawsOn(left) && follow.DrawsOn(rightSkin), Is.True, couple.Key);
                Assert.That(follow.FacingDegrees, Is.EqualTo(lead.FacingDegrees));
                float f = lead.FacingDegrees * Mathf.Deg2Rad;
                var right = new Vector2(Mathf.Cos(f), -Mathf.Sin(f));
                Assert.That(Vector2.Distance(follow.OffsetFromStation - lead.OffsetFromStation, right * band.Circuit.HoldGapMetres), Is.LessThan(1e-3f),
                            couple.Key + ": the follow the hold's gap to the lead's right");
                for (int k = 0; k < 30; k++)
                {
                    double flow = 5000.25 + k * 0.41;
                    double a = lead.LoopPhase(null, flow), b = follow.LoopPhase(null, flow);
                    Assert.That(a, Is.EqualTo(b), couple.Key + ": one phase");
                    Assert.That(lead.LoopPhase(null, flow), Is.EqualTo(a), "the same clock, the same phase");
                    Assert.IsTrue(lead.TryPoseAt(left, a, out _, out float sa));
                    Assert.IsTrue(follow.TryPoseAt(rightSkin, b, out _, out float sb));
                    if (lead.TravelsInHold)
                    {
                        lead.WaltzAt(flow, out _, out _, out _, out float la);
                        follow.WaltzAt(flow, out _, out _, out _, out float lb);
                        Assert.AreEqual(la, lb);
                    }
                    Assert.That(sa, Is.EqualTo(sb), couple.Key + ": both on one frame");
                }
            }
            // Two couples apart: at least a couple's width between any two dancers.
            NpcDanceActivityDef[] all = band.Dancers;
            for (int i = 0; i < all.Length; i++)
            for (int j = i + 1; j < all.Length; j++)
                Assert.That(Vector2.Distance(all[i].OffsetFromStation, all[j].OffsetFromStation), Is.GreaterThanOrEqualTo(0.56f - 1e-3f));
        }

        /// <summary>Every routine in the game (every region's) whose block names a dance spot or a St Peters tavern
        /// place from another region: grown, not taken off a job, never alone on the floor, and home at the end of
        /// the day. Since the whistle came back (Eileen plays it) only the floor's first couple is danced: Lionel and
        /// Bernadette (visitors from Nine Mile Creek); Marguerite sits and listens.</summary>
        [Test]
        public void EveryDancerAndVisitor_IsGrown_FreeAtThatHour_NeverDancesAlone_AndGoesHome()
        {
            var tavern = new HashSet<string>(StPetersRoutines.TavernStationIds);
            var dancing = new Dictionary<(string couple, float hour), HashSet<DanceRole>>();
            int checkedBlocks = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:RoutineDef", new[] { "Assets/_Project/Data" }))
            {
                var r = AssetDatabase.LoadAssetAtPath<RoutineDef>(AssetDatabase.GUIDToAssetPath(guid));
                var days = new List<RoutineEntry[]> { r.Entries };
                days.AddRange((r.WeeklyDays ?? new RoutineWeeklyDay[0]).Select(w => w.Entries));
                foreach (RoutineEntry[] e in days)
                for (int i = 0; i < e.Length; i++)
                {
                    bool dance = e[i].Doing is NpcDanceActivityDef;
                    bool visit = tavern.Contains(e[i].StationId) && r.RegionId != StPetersLayerRefresh.StPetersRegionId;
                    if (!dance && !visit) continue;
                    checkedBlocks++;
                    string who = r.Id + " at " + e[i].StartHour;
                    Assert.That(i, Is.GreaterThan(0), who);
                    Assert.That(e[i - 1].Activity, Is.Not.EqualTo(RoutineActivity.Work), who + " is taken off a job");
                    Assert.That(e[i - 1].Uninterruptible, Is.False, who);
                    Assert.That(e[i].Activity, Is.EqualTo(RoutineActivity.Recreation), who);
                    Assert.That(IsGrown(r), Is.True, who + " is a child");
                    Assert.That(e[e.Length - 1].Activity, Is.EqualTo(RoutineActivity.Home), who + " does not go home");
                    Assert.That(r.RegionOf(e[e.Length - 1]), Is.EqualTo(r.RegionId), who + " ends the day away from home");
                    if (dance)
                    {
                        var spot = (NpcDanceActivityDef)e[i].Doing;
                        Assert.That(spot.DrawsOn(r.Npc?.Build?.Visual?.Skin), Is.True, who + " cannot draw " + spot.StateKey);
                        var key = (spot.CoupleId, e[i].StartHour);
                        if (!dancing.TryGetValue(key, out HashSet<DanceRole> roles)) dancing[key] = roles = new HashSet<DanceRole>();
                        roles.Add(spot.Role);
                    }
                }
            }
            foreach (KeyValuePair<(string couple, float hour), HashSet<DanceRole>> c in dancing)
                Assert.That(c.Value.Count, Is.EqualTo(2), c.Key.couple + " at " + c.Key.hour + " is half a couple");
            TestContext.WriteLine($"{checkedBlocks} dancing or visiting block(s) checked");
        }

        /// <summary>Eileen and Marguerite sit at the door table off work until the band strikes up. Then Eileen goes up to
        /// the stage with her tin whistle (arrive-by, at the band's hour, on a skin that draws it) and no longer dances;
        /// Marguerite, whose lead she was, stays in her seat and listens until the band stops. Nobody dances the floor's
        /// second couple.</summary>
        [Test]
        public void EileenPlaysTheWhistle_AndMargueriteSitsAndListens()
        {
            TavernBandDef band = Band();
            foreach (string id in new[] { "routine.eileen_doiron", "routine.marguerite_leblanc" })
            {
                RoutineDef r = StPetersRoutines.LoadRoutines().Single(x => x.Id == id);
                float[] hours = r.Entries.Select(e => e.StartHour).ToArray();
                RoutineEntry before = r.Entries[RoutineSchedule.BlockIndexAt(21.0f, hours)];
                Assert.That(before.StationId, Is.EqualTo(StPetersRoutines.StationTavernTableA).Or.EqualTo(StPetersRoutines.StationTavernTableB),
                            $"{id} before the band");
                Assert.That(before.Doing, Is.InstanceOf<NpcSeatedActivityDef>(), $"{id} sits before the band");
                Assert.That(r.Entries.Any(e => e.Doing is NpcDanceActivityDef), Is.False, id + " no longer dances");
                foreach (float h in new[] { 21.6f, 22.0f, 22.75f })
                {
                    RoutineEntry e = r.Entries[RoutineSchedule.BlockIndexAt(h, hours)];
                    Assert.That(e.StartHour, Is.EqualTo(RoutineDefsBuilder.BandHour), $"{id} at {h}");
                    Assert.That(e.Activity, Is.EqualTo(RoutineActivity.Recreation));
                    if (id == "routine.eileen_doiron")
                    {
                        Assert.That(e.StationId, Is.EqualTo(StPetersRoutines.StationTavernStage), $"{id} at {h}");
                        Assert.That(e.ArriveByStartHour, Is.True, $"{id} is on the stage when the band strikes up");
                        var part = e.Doing as NpcBandActivityDef;
                        Assert.That(part, Is.Not.Null, $"{id} at {h} plays");
                        Assert.That(part.Instrument, Is.EqualTo(BandInstrument.TinWhistle), $"{id} at {h}");
                        Assert.That(band.Players, Does.Contain(part));
                        Assert.That(part.DrawsOn(r.Npc?.Build?.Visual?.Skin), Is.True, $"{id} cannot draw {part.StateKey}");
                    }
                    else
                    {
                        Assert.That(e.StationId, Is.EqualTo(before.StationId), $"{id} at {h} keeps her seat");
                        Assert.That(e.Doing, Is.SameAs(before.Doing), $"{id} at {h} sits as she did");
                    }
                }
            }
        }

        // ---- the placement pass -----------------------------------------------------------------------------

        /// <summary>The point a seat's walker arrives at on foot: a table seat's stool (her feet then step in under the
        /// table's edge as she sits), any other place itself.</summary>
        static Vector2 WalkedTo(StPetersTavern.Seat s) => StPetersTavern.StoolOf(s) ?? s.Offset;

        [Test]
        public void TheWestPlayer_ClearsTheHearth_AndTheBandIsEvenlySpaced_OnItsStools()
        {
            TavernBandDef band = Band();
            float inside = StPetersTavern.Rooms.OuterHalfWidth - StPetersTavern.Rooms.WallThickness;
            float hearthFace = -inside + 0.7f;   // the hearth's breast's room face, as Solids() stands it
            // The four columns: each seated player's, and the standing pair's middle (the fiddle and the whistle stand
            // either side of the column the fiddle had alone).
            float StageX(NpcBandActivityDef p) => StPetersTavern.StageStationOffset.x + p.OffsetFromStation.x;
            float standingMiddle = band.Players.Where(p => !p.Seated).Average(StageX);
            float[] xs = band.Players.Where(p => p.Seated).Select(StageX).Append(standingMiddle).OrderBy(x => x).ToArray();
            Assert.That(xs.Length, Is.EqualTo(4));
            Assert.That(xs[0], Is.EqualTo(-4.845f + 0.3f).Within(1e-3f), "the west player 0.3 m east of where she was squeezed");
            // It stood 0.025 m into the hearth's breast; now a quarter metre clear of it.
            Assert.That(xs[0] - StPetersTavern.Stool.FootW * 0.5f - hearthFace, Is.GreaterThan(0.25f),
                        "the west stool stands clear of the hearth's chimney");
            for (int i = 1; i < xs.Length; i++)
                Assert.That(xs[i] - xs[i - 1], Is.EqualTo(xs[1] - xs[0]).Within(1e-3f), "evenly spaced: player " + i);
            for (int i = 0; i < xs.Length; i++)
                Assert.That(xs[i], Is.EqualTo(StPetersTavern.StagePlayerX(i)).Within(1e-3f), "on the tavern's own column " + i);
            Assert.DoesNotThrow(() => StPetersTavern.CheckTheStage(band), "every seated part still has its stool under it");
        }

        [Test]
        public void TheToolShelf_StandsInTheSouthEastCorner_ClearOfTheStairsFootAndEveryPlace_AndThePrefabHasItSo()
        {
            Assert.DoesNotThrow(() => StPetersTavern.CheckTheShelf());
            (Vector2 min, Vector2 max) = StPetersTavern.ToolShelfBox;
            Assert.That(max.y, Is.LessThan(StPetersTavern.Rooms.StairY0), "south of the stair's foot, not over its run or its top");
            Assert.That(min.y, Is.EqualTo(-(StPetersTavern.Rooms.OuterHalfDepth - StPetersTavern.Rooms.WallThickness)).Within(1e-3f),
                        "its back on the front wall's inside face");
            // His feet where the stair sets him down: a walker's foot and skin clear of the shelf, both ways.
            foreach (var (what, at) in StPetersTavern.GroundStairPoints())
            {
                Vector2 feet = at - new Vector2(0f, StPetersTavernKit.WalkerFootBelowPivotMetres);
                Assert.That(StPetersTavernKit.GapToBox(feet, min, max),
                            Is.GreaterThanOrEqualTo(StPetersTavernKit.WalkerFootRadiusMetres + StPetersTavernKit.WalkerSkinMetres),
                            "his feet at " + what + " are clear of the shelf");
            }
            // Off every walk: the backroom's places are still reached with it standing.
            HashSet<Vector2Int> reach = Reach(false);
            foreach (StPetersTavern.Seat s in StPetersTavern.Posts.Where(s => s.Level == 0))
                Assert.That(Reaches(reach, s.Offset, Near), Is.True, s.Id + " is reached with the shelf standing");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Transform ground = prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            Transform shelf = ground.Cast<Transform>().Single(t => t.name == "tool shelf");
            Assert.That(Vector2.Distance(shelf.localPosition, StPetersTavern.ToolShelfOffset), Is.LessThan(1e-4f));
            Assert.That(shelf.GetComponent<SpriteRenderer>().sprite.name, Does.EndWith("_d" + StPetersTavern.ToolShelfFacing),
                        "drawn with its back to the camera, its shelves open to the room");
            Vector2[] path = shelf.GetComponent<PolygonCollider2D>().GetPath(0);
            Assert.That(path.Max(p => p.x) - path.Min(p => p.x), Is.EqualTo(StPetersTavern.ToolShelf.FootW).Within(0.02f),
                        "its collider turned with it: its width along the front wall");
        }

        [Test]
        public void EveryTableSeat_PutsTheSittersSeatOnItsStool()
        {
            foreach (string id in StPetersTavern.TableSeatIds)
            {
                StPetersTavern.Seat s = StPetersTavern.Seats.Single(x => x.Id == id);
                Vector2? stool = StPetersTavern.StoolOf(s);
                Assert.That(stool.HasValue, Is.True, id);
                Assert.That(StPetersTavern.Furniture.Count(p => p.Sheet.Stem == StPetersTavern.Stool.Stem &&
                                                                Vector2.Distance(p.Offset, stool.Value) < 0.01f), Is.EqualTo(1),
                            id + ": one stool under her seat");
                Vector2 seat = s.Offset - StPetersTavern.Ahead(s.Heading) * StPetersTavern.SeatBehindFeetMetres;
                Assert.That(Vector2.Distance(seat, stool.Value), Is.LessThan(1e-4f), id + ": her seat over the stool's middle");
                Vector2[] way = StPetersTavern.InsideWayOffsets(s);
                Assert.That(way[way.Length - 1], Is.EqualTo(stool.Value), id + ": walked to her stool, not across the table");
            }
        }

        /// <summary>The seat behind the feet is the rig's own: every grown build's seat pin in the tavern clips' gameplay
        /// sidecars lands within 0.05 m of <see cref="StPetersTavern.SeatBehindFeetMetres"/>, inside the stool's top.</summary>
        [Test]
        public void SeatBehindFeet_IsTheRigsOwnSeatPin_ForEveryGrownBuild()
        {
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "docs/art/rigs/character/rig12-tavern-clips/gameplay");
            Assert.That(Directory.Exists(dir), Is.True, dir);
            var pin = new System.Text.RegularExpressions.Regex("\"seat\":\\{\"z\":[0-9.]+,\"at\":\\[0,(-?[0-9.]+),");
            int grown = 0;
            foreach (string file in Directory.GetFiles(dir, "*.tavern.gameplay.json"))
            {
                string build = Path.GetFileName(file).Split('.')[1];
                if (build == "boy" || build == "girl") continue;   // children are never sent to the tavern's seats
                var m = pin.Match(File.ReadAllText(file));
                Assert.That(m.Success, Is.True, build + " has a seat pin");
                float behind = -float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(Mathf.Abs(behind - StPetersTavern.SeatBehindFeetMetres), Is.LessThanOrEqualTo(0.05f),
                            build + "'s seat is " + behind + " m behind its feet");
                Assert.That(Mathf.Abs(behind - StPetersTavern.SeatBehindFeetMetres), Is.LessThan(StPetersTavern.Stool.FootW * 0.5f));
                grown++;
            }
            Assert.That(grown, Is.GreaterThanOrEqualTo(6), "the grown builds were read");
        }

        [Test]
        public void TheStep_PlansThePlacementPass_FromTheFurnitureList()
        {
            Assert.That(TavernStagePlacedPieces, Is.EquivalentTo(new[] { "tool shelf" }));
            foreach (string id in StPetersTavern.TableSeatIds)
                Assert.That(TavernStageRowIds, Contains.Item(id), id + "'s row is the step's to move");
            Assert.That(StPetersTavern.Furniture.Single(p => p.Name == "stage stool west").Offset.x,
                        Is.EqualTo(StPetersTavern.StageWestPlayerX).Within(1e-4f));
        }

        // ---- helpers ---------------------------------------------------------------------------------------

        static bool IsGrown(RoutineDef r)
        {
            string id = r.Npc != null ? r.Npc.Id : "";
            if (!id.StartsWith("npc.")) return false;
            string key = id.Substring("npc.".Length);
            CharacterOutfits.Outfit outfit = CharacterOutfits.Find(CharacterRigKit.Rig10, key)
                                             ?? CharacterOutfits.Find(CharacterRigKit.Rig10, key.Split('_')[0]);
            return outfit != null && outfit.BasePreset != "boy" && outfit.BasePreset != "girl";
        }

        static CharacterSkinDef SkinOf(string npcId)
        {
            RoutineDef r = StPetersRoutines.LoadRoutines().Single(x => x.Npc != null && x.Npc.Id == npcId);
            return r.Npc.Build.Visual.Skin;
        }
    }
}
