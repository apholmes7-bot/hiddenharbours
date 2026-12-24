using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>THE ST PETERS TAVERN</b> (owner, 2026-12-03: open noon to midnight, villagers in of an evening and
    /// a few through the day). The hours come from the <see cref="TavernDef"/>, the door shuts outside them,
    /// nobody's day puts them inside when it is shut, every day still ends in bed, and the scene stands one
    /// tavern whose seats are on its floor.
    /// </summary>
    public class StPetersTavernTests
    {
        const string FrontPath = "Assets/_Project/Data/Resources/StoreFronts/StPetersTavernFront.asset";

        static TavernDef Def()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(StPetersTavern.DefPath);
            Assert.That(def, Is.Not.Null, "no TavernDef at " + StPetersTavern.DefPath);
            return def;
        }

        /// <summary>The customers' seats and the stage: the places the hours rule holds a villager to.</summary>
        static readonly HashSet<string> Seats = new HashSet<string>(
            StPetersRoutines.TavernSeatIds.Concat(StPetersRoutines.TavernMusicStationIds), System.StringComparer.Ordinal);

        /// <summary>Every day a St Peters villager can live: the base day and each weekly variant.</summary>
        static IEnumerable<(RoutineDef routine, string day, RoutineEntry[] entries, float jitterHours)> Days()
        {
            foreach (RoutineDef r in StPetersRoutines.LoadRoutines())
            {
                float j = r.ScheduleJitterMinutes / 60f;
                yield return (r, "every day", r.Entries, j);
                foreach (RoutineWeeklyDay w in r.WeeklyDays ?? System.Array.Empty<RoutineWeeklyDay>())
                    yield return (r, w.Weekday.ToString(), w.Entries, Mathf.Max(j, w.DayJitterMinutes / 60f));
            }
        }

        // ---- hours, from data --------------------------------------------------------------------

        [Test]
        public void TheHoursAreTheDefs_NoonToMidnight_AndTheFrontKeepsTheSameHours()
        {
            TavernDef def = Def();
            Assert.That(def.Id, Is.EqualTo("tavern.st_peters"));
            Assert.That(def.OpensHour, Is.EqualTo(12f), "owner 2026-12-03: open 12");
            Assert.That(def.ClosesHour, Is.EqualTo(24f), "owner 2026-12-03: to 12 midnight");
            Assert.That(def.BuildingName, Is.EqualTo(StPetersTavern.BuildingName));

            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            Assert.That(front, Is.Not.Null, FrontPath);
            Assert.That(front.BuildingName, Is.EqualTo(def.BuildingName));
            Assert.That(front.OpensHour, Is.EqualTo(def.OpensHour), "the windows light by the same hours the door opens");
            Assert.That(front.ClosesHour, Is.EqualTo(def.ClosesHour));
            Assert.That(front.Pieces.Where(p => p.Glows).All(p => p.GlowsOnlyWhileOpen), Is.True,
                        "a lamp outside the tavern is dark when it is shut");
            Assert.That(front.Pieces.Any(p => p.Id == "front.sign"), Is.True, "the sign hangs on the building");
        }

        [Test]
        public void ItIsTheDoryAndLantern_AndBothLampsHangOverTheEndsOfItsBoard()
        {
            Assert.That(Def().DisplayName, Is.EqualTo("The Dory & Lantern"), "owner 2026-12-03: \"call it The Dory & Lantern\"");

            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            Assert.That(front, Is.Not.Null, FrontPath);
            StoreFrontPiece sign = front.Pieces.Single(p => p.Id == "front.sign");
            Assert.That(sign.Sprite, Is.Not.Null, "the board has its picture");
            Assert.That(sign.NightSprite, Is.Not.Null, "and its night picture");
            Assert.That(sign.NightSprite.rect.size, Is.EqualTo(sign.Sprite.rect.size), "day and night boards are one size");
            float halfBoard = sign.Sprite.rect.width / sign.Sprite.pixelsPerUnit / 2f;
            foreach (string id in new[] { "front.sign_lamp_left", "front.sign_lamp_right" })
            {
                StoreFrontPiece lamp = front.Pieces.Single(p => p.Id == id);
                Assert.That(Mathf.Abs(lamp.Offset.x - sign.Offset.x),
                            Is.EqualTo(halfBoard - StPetersTavern.LampInsetFromBoardEnd).Within(1e-4f),
                            id + " stands over its end of the board, as over LeBlanc's");
                Assert.That(lamp.Offset.y, Is.GreaterThan(sign.Offset.y), id + " hangs above the board");
            }
        }

        [TestCase(11.99f, false)] [TestCase(12f, true)] [TestCase(18f, true)] [TestCase(23.99f, true)]
        [TestCase(0f, false)] [TestCase(3f, false)] [TestCase(9f, false)]
        public void IsOpenAt_NoonUpToMidnight(float hour, bool open) =>
            Assert.That(Def().IsOpenAt(hour), Is.EqualTo(open));

        [Test]
        public void IsOpenAt_AClosingHourBeforeTheOpeningWrapsPastMidnight()
        {
            Assert.That(TavernDef.IsOpenAt(23f, 18f, 2f), Is.True);
            Assert.That(TavernDef.IsOpenAt(1f, 18f, 2f), Is.True);
            Assert.That(TavernDef.IsOpenAt(2f, 18f, 2f), Is.False);
            Assert.That(TavernDef.IsOpenAt(12f, 18f, 2f), Is.False);
        }

        [Test]
        public void TheBarIsKept_ByItsOwnResident_WhoAloneIsSentBehindIt()
        {
            TavernDef def = Def();
            Assert.That(def.KeeperStaffed, Is.True, "round 5 (owner 2026-12-03): a new resident keeps it");
            Assert.That(def.Keeper, Is.Not.Null, "a staffed bar names its keeper");
            Assert.That(def.Keeper.Id, Is.EqualTo("npc.hubert_gaudet"));
            Assert.That(def.Keeper.Build, Is.Not.Null, "he has a body of his own");
            Assert.That(def.Keeper.Build.Preset, Is.EqualTo("hubert"), "his own outfit, not another villager's");
            var behind = Days().Where(d => d.entries.Any(e => e.StationId == StPetersRoutines.StationTavernKeeper))
                               .Select(d => d.routine).Distinct().ToList();
            Assert.That(behind.Count, Is.EqualTo(1), "one keeper behind the bar");
            Assert.That(behind[0].Npc, Is.EqualTo(def.Keeper), "and it is the one the tavern names");
        }

        // ---- the keeper's day --------------------------------------------------------------------

        static RoutineDef Hubert() => StPetersRoutines.LoadRoutines().Single(r => r.Id == "routine.hubert_gaudet");

        static string HubertAt(float hour)
        {
            RoutineDef r = Hubert();
            float[] hours = r.Entries.Select(e => e.StartHour).ToArray();
            return r.Entries[RoutineSchedule.BlockIndexAt(hour, hours)].StationId;
        }

        [TestCase(12.1f)] [TestCase(15f)] [TestCase(21f)] [TestCase(23.9f)]
        public void TheKeeperIsBehindTheBar_FromNoonToMidnight(float hour) =>
            Assert.That(HubertAt(hour), Is.EqualTo(StPetersRoutines.StationTavernKeeper));

        [Test]
        public void TheKeeperGoesBehindTheBarAtOpening_AndNotBefore()
        {
            // His first block at work (he comes back to the bar after each turn at the hearth).
            RoutineEntry bar = Hubert().Entries.Where(e => e.StationId == StPetersRoutines.StationTavernKeeper)
                                       .OrderBy(e => e.StartHour).First();
            Assert.That(bar.StartHour, Is.EqualTo(Def().OpensHour), "behind the bar when the door opens");
            Assert.That(bar.Activity, Is.EqualTo(RoutineActivity.Work));
            Assert.That(Hubert().Entries.Where(e => System.Array.IndexOf(StPetersRoutines.TavernKeeperWorkStationIds, e.StationId) >= 0)
                                .All(e => e.StartHour >= Def().OpensHour), Is.True, "none of his work begins before he opens");
        }

        [TestCase(1f)] [TestCase(4f)] [TestCase(8.5f)]
        public void AfterClosing_TheKeeperIsHomeInTheFlat_UntilMorning(float hour) =>
            Assert.That(StPetersRoutines.TavernFlatStationIds, Contains.Item(HubertAt(hour)),
                        "upstairs in his own flat (round 8: real stops on the flat's storey)");

        [Test]
        public void TheKeeperGoesUpAfterClosing_NotBeforeIt()
        {
            RoutineEntry home = Hubert().Entries.First();
            Assert.That(home.StationId, Is.EqualTo(StPetersRoutines.StationTavernFlatBed));
            Assert.That(home.Activity, Is.EqualTo(RoutineActivity.Home));
            float closesAfterMidnight = Def().ClosesHour % 24f;
            Assert.That(home.StartHour - Hubert().ScheduleJitterMinutes / 60f, Is.GreaterThanOrEqualTo(closesAfterMidnight),
                        "he locks up first");
            Assert.That(home.StartHour, Is.LessThan(Def().FlatLampsOutHour), "and is upstairs before the flat goes dark");
        }

        [Test]
        public void TheKeeperHasAMorningErrandInTheVillage()
        {
            var errands = Hubert().Entries.Where(e => e.Activity == RoutineActivity.Errand).ToList();
            Assert.That(errands, Is.Not.Empty, "some morning errand in the village");
            Assert.That(errands.All(e => e.StartHour >= 6f && e.StartHour < Def().OpensHour), Is.True, "in the morning, before he opens");
            Assert.That(errands.All(e => System.Array.IndexOf(StPetersRoutines.TavernStationIds, e.StationId) < 0), Is.True,
                        "out in the village, not in his own house");
        }

        [Test]
        public void TheKeepersHomeIsInTheBackroom_AtTheStairFoot_AndHisPostBehindTheCounter()
        {
            Vector2 home = StPetersTavern.Posts.Single(s => s.Id == StPetersRoutines.StationHomeTavern).Offset;
            Vector2 post = StPetersTavern.Posts.Single(s => s.Id == StPetersRoutines.StationTavernKeeper).Offset;
            (float bx0, float bx1) = StPetersTavern.Rooms.Span(StPetersTavern.TavernRoom.Backroom);
            Assert.That(home.x, Is.InRange(bx0, bx1), "his home station is behind the staff door");
            (float px0, float px1) = StPetersTavern.Rooms.Span(StPetersTavern.TavernRoom.Public);
            Assert.That(post.x, Is.InRange(px0, px1), "his post is in the barroom");
            StPetersTavern.Piece counter = StPetersTavern.Furniture.Single(p => p.Name == "bar counter");
            Assert.That(post.y, Is.GreaterThan(counter.Offset.y), "behind the counter, on the far side from the customers");
        }

        // ---- the door ----------------------------------------------------------------------------

        [Test]
        public void TheDoorShutsOutsideTheHours_ButNeverOnSomeoneInside()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null, StPetersTavern.PrefabPath);
            var go = Object.Instantiate(prefab);
            try
            {
                var door = go.GetComponent<TavernDoor>();
                Assert.That(door, Is.Not.Null, "the prefab carries its TavernDoor");
                Assert.That(door.Def, Is.EqualTo(Def()), "the door reads the St Peters tavern's hours");
                Assert.That(door.ApplyHour(9f), Is.True, "shut at nine in the morning");
                Assert.That(door.IsShut, Is.True);
                Assert.That(door.ApplyHour(12f), Is.False, "open at noon");
                Assert.That(door.ApplyHour(21f), Is.False, "open at nine at night");
                Assert.That(door.ApplyHour(0.5f), Is.True, "shut at half past midnight");

                var bi = go.GetComponent<BuildingInterior>();
                PropertyInfo inside = typeof(BuildingInterior).GetProperty(nameof(BuildingInterior.IsInside));
                inside.GetSetMethod(true).Invoke(bi, new object[] { true });
                Assert.That(door.ApplyHour(0.5f), Is.False, "whoever is inside at closing can still walk out");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ThePrefabIsOneMovableBuilding_NamedForItsFront()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.name, Is.EqualTo("Tavern"));
            Assert.That(prefab.GetComponent<BuildingInterior>(), Is.Not.Null, "a seamless room");
            Assert.That(prefab.GetComponent<SpriteRenderer>()?.sprite, Is.Not.Null, "the baked shell");
            Assert.That(prefab.transform.position, Is.EqualTo(Vector3.zero), "the prefab stands at its own origin");
        }

        // ---- the villagers -----------------------------------------------------------------------

        [Test]
        public void NobodyIsSentInWhileTheTavernIsShut()
        {
            TavernDef def = Def();
            int blocks = 0;
            foreach (var d in Days())
            {
                RoutineEntry[] e = d.entries;
                for (int i = 0; i < e.Length; i++)
                {
                    if (!Seats.Contains(e[i].StationId)) continue;
                    blocks++;
                    float start = e[i].StartHour, end = i + 1 < e.Length ? e[i + 1].StartHour : e[0].StartHour + 24f;
                    Assert.That(start - d.jitterHours, Is.GreaterThanOrEqualTo(def.OpensHour),
                                $"{d.routine.Id} ({d.day}) is sent in at {start} less {d.jitterHours:0.00} h of jitter, before it opens");
                    Assert.That(end + d.jitterHours, Is.LessThanOrEqualTo(def.ClosesHour),
                                $"{d.routine.Id} ({d.day}) leaves at {end} plus jitter, after it shuts");
                    // One block is one seat. A villager may move on to another seat in the same room only because the
                    // walk between two ground-floor seats now crosses the room by their ways (RoutinePlanner), and never
                    // goes out of the door and back in: both seats must have one. A band part's own spot is measured
                    // from its station, and the walk up to the stage is the same crossing.
                    if (i + 1 < e.Length && Seats.Contains(e[i + 1].StationId))
                    {
                        StPetersTavern.Seat from = StPetersTavern.AllStations.Single(s => s.Id == e[i].StationId);
                        StPetersTavern.Seat to = StPetersTavern.AllStations.Single(s => s.Id == e[i + 1].StationId);
                        Assert.That(StPetersTavern.InsideWayOffsets(from) != null && StPetersTavern.InsideWayOffsets(to) != null, Is.True,
                                    $"{d.routine.Id} ({d.day}) goes from one seat to another with no way across the room between them");
                    }
                }
            }
            Assert.That(blocks, Is.GreaterThanOrEqualTo(5), "the tavern is visited at all");
        }

        [Test]
        public void EveryDayThatVisitsTheTavernStillEndsInBed()
        {
            int checkedDays = 0;
            foreach (var d in Days().Where(x => x.entries.Any(e => Seats.Contains(e.StationId))))
            {
                RoutineEntry last = d.entries[d.entries.Length - 1];
                // Aunt Ginny's bed is her own cottage on her plot, whose night station is its step (it has no home_
                // station of its own); she plays in the band and walks home to it.
                Assert.That(last.StationId.StartsWith("station.st_peters.home_")
                            || last.StationId == StPetersRoutines.StationCottageStep, Is.True,
                            $"{d.routine.Id} ({d.day}) ends the day at {last.StationId}, not at home");
                Assert.That(last.Activity, Is.EqualTo(RoutineActivity.Home));
                checkedDays++;
            }
            Assert.That(checkedDays, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void SeveralAreIn_AtNineAtNight_CountingTheWalk()
        {
            StPetersRoutines.LaneTable t = StPetersRoutines.BuildLaneTable();
            float secondsPerGameHour = GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;
            var nodePath = new int[t.Count * 2 + 2];
            var poly = new Vector2[t.Count + t.Via.Length + 8];
            var inside = new List<string>();
            foreach (RoutineDef r in StPetersRoutines.LoadRoutines())
            {
                float[] hours = r.Entries.Select(e => e.StartHour).ToArray();
                int i = RoutineSchedule.BlockIndexAt(21f, hours);
                if (i < 0 || !Seats.Contains(r.Entries[i].StationId)) continue;
                int from = (i - 1 + r.Entries.Length) % r.Entries.Length;
                string fromNode = NodeBefore(r.Entries[from].StationId);
                int count = RoutineLaneTree.WriteNodePath(t.Parents, t.IndexOf(fromNode), t.IndexOf(StPetersRoutines.LaneTavern), nodePath);
                int pc = RoutineLaneTree.WritePolyline(t.Parents, t.Positions, t.ViaStart, t.ViaCount, t.Via, nodePath, count, poly);
                float travel = RoutineSchedule.TravelHours(RoutineLaneTree.PolylineLength(poly, 0, pc),
                                                           r.WalkSpeedMetresPerSecond, secondsPerGameHour);
                // An arrive-by block's hour is its arrival (it sets off early by this very walk); any other's is
                // its departure.
                float arrives = hours[i] + r.ScheduleJitterMinutes / 60f + (r.Entries[i].ArriveByStartHour ? 0f : travel);
                if (arrives <= 21f) inside.Add($"{r.Id} (in by {arrives:0.00})");
            }
            Assert.That(inside.Count, Is.GreaterThanOrEqualTo(4),
                        "a handful in of an evening: " + string.Join(", ", inside));
        }

        [Test]
        public void SomeoneDropsInThroughTheDay()
        {
            var midday = Days().Where(d => d.day == "every day" && d.entries.Any(e => Seats.Contains(e.StationId) && e.StartHour < 17f))
                               .Select(d => d.routine.Id).ToList();
            Assert.That(midday.Count, Is.GreaterThanOrEqualTo(1), "a few come at midday or in the afternoon");
        }

        [Test]
        public void RosesMorningStepAndEveningGreenStand_SoHerClueStillReads()
        {
            RoutineDef rose = StPetersRoutines.LoadRoutines().Single(r => r.Id == "routine.rose_macisaac");
            float[] hours = rose.Entries.Select(e => e.StartHour).ToArray();
            Assert.That(rose.Entries[RoutineSchedule.BlockIndexAt(7.5f, hours)].StationId, Is.EqualTo(StPetersRoutines.StationSaltboxDooryard));
            Assert.That(rose.Entries[RoutineSchedule.BlockIndexAt(19f, hours)].StationId, Is.EqualTo(StPetersRoutines.StationGreenA));
            Assert.That(rose.Entries[RoutineSchedule.BlockIndexAt(21.4f, hours)].StationId, Is.EqualTo(StPetersRoutines.StationGreenA));
        }

        /// <summary>The lane node the leg INTO a tavern block starts from: only the stations a tavern block
        /// follows. A new one fails here loudly rather than being measured from nowhere.</summary>
        static string NodeBefore(string station)
        {
            if (System.Array.IndexOf(StPetersRoutines.GreenSlotIds, station) >= 0) return StPetersRoutines.LaneGreen;
            if (station == StPetersRoutines.StationWharfHead) return StPetersRoutines.LaneWharfHead;
            if (station == StPetersRoutines.StationFlatsLookout || station == StPetersRoutines.StationFlatsHead ||
                station == StPetersRoutines.StationFlatsDig) return StPetersRoutines.LaneFlatsHead;
            if (station == StPetersRoutines.StationSchoolDesk) return StPetersRoutines.LaneSchool;
            Assert.Fail("no lane node known for the station before a tavern block: " + station);
            return null;
        }

        // ---- the scene ---------------------------------------------------------------------------

        [Test]
        public void TheSceneStandsOneTavern_AndItsSeatsAndJunction()
        {
            SceneYaml scene = SceneYaml.Parse(File.ReadAllText(ScenePath));
            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), StPetersTavern.PrefabPath);
            var instances = scene.Docs.Where(d => d.ClassId == 1001 && ObjRef.Parse(d.Field("m_SourcePrefab")).Guid == facts.Guid).ToList();
            Assert.That(instances.Count, Is.EqualTo(1), "one tavern");
            StringAssert.Contains("propertyPath: m_LocalPosition.x\n      value: " + F(StPetersTavern.Site.x) + "\n", instances[0].Text);
            StringAssert.Contains("propertyPath: m_LocalPosition.y\n      value: " + F(StPetersTavern.Site.y) + "\n", instances[0].Text);
            long interior = TavernInteriorId(scene, facts, StPetersTavern.BuildingName);
            Assert.That(interior, Is.Not.Zero, "the seats' room is in the scene");

            // A second plan on the committed scene changes nothing.
            Assert.That(PlanTavernInstance(scene, facts, StPetersTavern.BuildingName, StPetersTavern.Site).IsEmpty, Is.True,
                        "the committed tavern is the planned one");
            Assert.That(PlanTavernRoutines(scene, interior, StPetersTavern.Rows(StPetersTavern.Site), StPetersRoutines.LaneTavern,
                                           StPetersTavern.Dooryard, StPetersRoutines.LaneGreen).IsEmpty, Is.True,
                        "the committed seats and junction are the planned ones");

            Doc stations = scene.Docs.Single(d => d.IsScript(typeof(RoutineStations).FullName));
            foreach (string id in StPetersRoutines.TavernStationIds)
            {
                StringAssert.Contains("  - Id: " + id + "\n", stations.Text);
                Assert.That(StPetersRoutines.AllStationIds, Contains.Item(id));
            }
            Assert.That(stations.Text.Split('\n').Count(l => l == $"    Interior: {{fileID: {interior}}}"),
                        Is.EqualTo(StPetersRoutines.TavernStationIds.Length));
        }

        [Test]
        public void EverySeatIsOnTheTavernsFloor_AndTheJunctionIsOutsideItsDoor()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var go = Object.Instantiate(prefab);
            try
            {
                go.transform.position = StPetersTavern.Site;
                var bi = go.GetComponent<BuildingInterior>();
                foreach (TavernStationRow row in StPetersTavern.Rows(StPetersTavern.Site))
                    Assert.That(bi.FootprintFor(row.Storey).Contains(row.Position, StPetersTavern.SeatInsetMetres), Is.True,
                                row.Id + " on storey " + row.Storey);
                Assert.That(bi.Footprint.Contains(StPetersTavern.Dooryard, 0f), Is.False, "the junction is outdoors");
                Vector2 stride = bi.DoorWorld + Vector2.down * StPetersTavern.DooryardStrideMetres;
                Assert.That(Vector2.Distance(stride, StPetersTavern.Dooryard), Is.LessThanOrEqualTo(StPetersTavern.DooryardToleranceMetres));
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the flat: the gate and the keeper's own storey (round 8) ------------------------------

        [Test]
        public void TheUpStairAsksTheFlatGate_AndTheWayDownIsAlwaysOpen()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var go = Object.Instantiate(prefab);
            try
            {
                InteriorStair[] stairs = go.GetComponentsInChildren<InteriorStair>(true);
                InteriorStair up = stairs.Single(s => s.FromLevel == 0 && s.ToLevel == 1);
                InteriorStair down = stairs.Single(s => s.FromLevel == 1 && s.ToLevel == 0);
                Assert.That(up.Gate, Is.InstanceOf<TavernFlatGate>(), "the way up asks how the player stands with the keeper");
                Assert.That(((TavernFlatGate)up.Gate).Def, Is.EqualTo(Def()), "and reads the St Peters tavern's stage");
                Assert.That(down.Gate, Is.Null, "nobody is ever shut in upstairs");
                Assert.That(Def().FlatOpensAtStage, Is.EqualTo(RelationshipStage.Acquaintance));
                Assert.That(Def().FlatClosedLine, Is.Not.Empty);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheKeeperClimbsToHisOwnFlat_WhateverThePlayersStanding()
        {
            IRelationshipService before = GameServices.Relationships;
            var spawned = new List<Object>();
            try
            {
                GameServices.Relationships = new StrangerToAll();
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath));
                spawned.Add(go);
                go.transform.position = StPetersTavern.Site;
                var bi = go.GetComponent<BuildingInterior>();
                List<TavernStationRow> rows = StPetersTavern.Rows(StPetersTavern.Site, StPetersTavern.StairFactsOf(bi, StPetersTavern.Site));

                var stationsGo = new GameObject("stations");
                spawned.Add(stationsGo);
                var stations = stationsGo.AddComponent<RoutineStations>();
                stations.Configure(rows.Select(r => new RoutineStationEntry
                {
                    Id = r.Id, Position = r.Position, Interior = bi, LaneNodeName = "tavern",
                    Storey = r.Storey, StairApproach = r.StairApproach, StairHead = r.StairHead,
                }).ToArray());
                var lanesGo = new GameObject("lanes");
                spawned.Add(lanesGo);
                var lanes = lanesGo.AddComponent<RoutineLanes>();
                lanes.Configure(new[] { StPetersTavern.Dooryard + Vector2.down * 6f, StPetersTavern.Dooryard },
                                new[] { RoutineLaneTree.NoParent, 0 }, new[] { "green", "tavern" },
                                new int[2], new int[2], System.Array.Empty<Vector2>());

                // Hubert's own day, the blocks spent in his own house.
                RoutineDef real = Hubert();
                var day = ScriptableObject.CreateInstance<RoutineDef>();
                spawned.Add(day);
                day.Id = real.Id;
                day.WalkSpeedMetresPerSecond = real.WalkSpeedMetresPerSecond;
                day.ScheduleJitterMinutes = 0f;
                day.Entries = real.Entries.Where(e => System.Array.IndexOf(StPetersRoutines.TavernStationIds, e.StationId) >= 0).ToArray();
                Assert.That(day.Entries.Length, Is.GreaterThanOrEqualTo(3));

                RoutinePlan plan = RoutinePlanner.Build(day, stations, lanes, 7, out _, out string problem);
                Assert.That(plan, Is.Not.Null, problem);
                Assert.That(plan.HasStoreys, Is.True);
                float sph = GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;

                RoutinePose night = plan.SampleAt(1f, sph);
                Assert.That(night.Storey, Is.EqualTo(1), "abed upstairs at one in the morning, the stair shut or not");
                Assert.That(Vector2.Distance(night.Position, rows.Single(r => r.Id == StPetersRoutines.StationTavernFlatBed).Position),
                            Is.LessThan(1e-3f));
                Assert.That(RoutinePlan.IsVisible(night.Shelter, true, night.Storey, 0), Is.False, "and not drawn in the bar below");

                RoutinePose evening = plan.SampleAt(21f, sph);
                Assert.That(evening.Storey, Is.EqualTo(0), "behind the bar at nine at night");
                Assert.That(Vector2.Distance(evening.Position, rows.Single(r => r.Id == StPetersRoutines.StationTavernKeeper).Position),
                            Is.LessThan(1e-3f));
                Assert.That(RoutinePlan.IsVisible(evening.Shelter, true, evening.Storey, 0), Is.True);
            }
            finally
            {
                GameServices.Relationships = before;
                foreach (Object o in spawned) if (o != null) Object.DestroyImmediate(o);
            }
        }

        sealed class StrangerToAll : IRelationshipService
        {
            public RelationshipStage Stage(string a, string b) => RelationshipStage.Stranger;
            public bool Record(in RelationshipEvent e) => false;
            public int ApplyDay() => 0;
        }

        // ---- the lights --------------------------------------------------------------------------

        [Test]
        public void TheWindowsAndTheLampsLightFromTheTavernsOwnDusk_HeldInOneHour()
        {
            TavernDef def = Def();
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            Assert.That(def.LampsLitFromHour, Is.GreaterThan(def.OpensHour).And.LessThan(def.ClosesHour),
                        "dusk falls while it is open");
            Assert.That(front.LitFromHour, Is.EqualTo(def.LampsLitFromHour), "the windows light with the lamps");
            Assert.That(front.Pieces.Any(p => p.Id == "front.windows_lit" || p.Id == "front.upper_windows_lit"), Is.False,
                        "no lit-window pictures on the front: the shell's own emitter sheet lights the windows");
        }

        /// <summary>The shell lights on its own sheets like every house on the rig, emitter and all, and the
        /// lamps hold that shell so the hours can gate its windows.</summary>
        [Test]
        public void TheShell_BindsItsEmitterSheet_AndTheLampsGateIt()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null, StPetersTavern.PrefabPath);
            var shell = prefab.GetComponent<SpriteRenderer>();
            var binder = prefab.GetComponent<HiddenHarbours.Art.SpriteLightBinder>();
            Assert.That(binder, Is.Not.Null, "the shell carries its light binder");
            Assert.That(binder.HasLightSheet && binder.HasNormalSheet && binder.HasEmitSheet, Is.True,
                        "mask, normal and emitter are all bound");
            Assert.That(prefab.GetComponent<TavernLamps>().Shell, Is.SameAs(shell), "the lamps gate the shell's windows");
        }

        /// <summary>The windows outside are dark outside the tavern's hours and lit inside them: the ground
        /// floor's rooms with the bar's lamps, the flat's with the flat's.</summary>
        [TestCase(10f, false, 0f, 0f)]    // morning: shut and light
        [TestCase(15f, false, 0f, 0f)]    // open, but daylight
        [TestCase(21f, false, 1f, 1f)]    // open, after dusk
        [TestCase(23.5f, true, 1f, 1f)]   // open, at night
        [TestCase(0.5f, true, 0f, 1f)]    // shut at midnight, the keeper still up
        [TestCase(3f, true, 0f, 0f)]      // shut, the keeper in bed
        public void TheWindows_AreDarkOutsideTheHours_AndLitInsideThem(float hour, bool skyNight, float ground, float upper)
        {
            var go = new GameObject("tavern");
            try
            {
                var shell = go.AddComponent<SpriteRenderer>();
                var lamps = go.AddComponent<TavernLamps>();
                lamps.Configure(Def(), new GameObject[0], new GameObject[0], shell);
                lamps.ApplyHour(hour, skyNight);
                EmitterSourceGains.Read(shell, out Vector4 low, out Vector4 high);
                foreach (int s in new[] { EmitterSourceGains.Kitchen, EmitterSourceGains.Parlour, EmitterSourceGains.Hall, EmitterSourceGains.Porch })
                    Assert.That(EmitterSourceGains.GainOf(s, low, high), Is.EqualTo(ground), $"ground-floor source {s} at {hour}");
                Assert.That(EmitterSourceGains.GainOf(EmitterSourceGains.Upper, low, high), Is.EqualTo(upper), $"the flat at {hour}");
                Assert.That(ground == 1f, Is.EqualTo(Def().LampsLitAt(hour, skyNight)), "the ground floor follows the bar's lamps");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(12f, false, false)] [TestCase(19f, false, false)] [TestCase(20.5f, false, true)]
        [TestCase(23.5f, false, true)] [TestCase(13f, true, true)] [TestCase(0.5f, true, false)]
        public void TheLampsAreLit_WhileOpenAndFromDuskOrNight(float hour, bool skyNight, bool lit) =>
            Assert.That(Def().LampsLitAt(hour, skyNight), Is.EqualTo(lit));

        [Test]
        public void IsLitAt_ZeroKeepsTheSharedSunsetOnly()
        {
            Assert.That(StoreFrontDef.IsLitAt(21f, false, 0f), Is.False);
            Assert.That(StoreFrontDef.IsLitAt(21f, true, 0f), Is.True);
            Assert.That(StoreFrontDef.IsLitAt(21f, false, 20f), Is.True);
            Assert.That(StoreFrontDef.IsLitAt(19f, false, 20f), Is.False);
        }

        [Test]
        public void ThePrefabsLampsSwitchTheirLitPicturesAndGlows()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var go = Object.Instantiate(prefab);
            try
            {
                var lamps = go.GetComponent<TavernLamps>();
                Assert.That(lamps, Is.Not.Null, "the prefab carries its TavernLamps");
                Assert.That(lamps.Def, Is.EqualTo(Def()));
                int wallLamps = StPetersTavern.Furniture.Count(p => p.Lamp && p.Room != StPetersTavern.TavernRoom.Flat);
                int flatLamps = StPetersTavern.Furniture.Count(p => p.Lamp && p.Room == StPetersTavern.TavernRoom.Flat);
                int evening = 1 + go.transform.Find(StPetersTavernLight.WindowPoolsName).childCount + 1;   // + the post lantern
                int door = 1;   // the light through the open front door (StPetersTavernDoor)
                Assert.That(lamps.LitObjects.Length, Is.EqualTo(wallLamps * 2 + 1 + evening + door),
                            "each barroom and backroom lamp's lit picture and its glow, the night glass on the panes, " +
                            "the evening light's hearth, window pools and post lantern (StPetersTavernLight), " +
                            "and the light through the open door (StPetersTavernDoor)");
                Assert.That(lamps.FlatLitObjects.Length, Is.EqualTo(flatLamps * 2), "each of the flat's lamps, picture and glow");
                Assert.That(flatLamps, Is.GreaterThanOrEqualTo(1), "the flat has lamps of its own");
                Assert.That(lamps.LitObjects.Concat(lamps.FlatLitObjects).All(o => o != null), Is.True);
                Assert.That(lamps.ApplyHour(21f, false), Is.True);
                Assert.That(lamps.LitObjects.All(o => o.activeSelf), Is.True, "lit at nine at night");
                Assert.That(lamps.FlatLitObjects.All(o => o.activeSelf), Is.True, "the flat lit at nine at night too");
                Assert.That(lamps.ApplyHour(12f, false), Is.False);
                Assert.That(lamps.LitObjects.Any(o => o.activeSelf), Is.False, "out at noon");
                Assert.That(lamps.FlatLitObjects.Any(o => o.activeSelf), Is.False, "the flat dark at noon");
                Assert.That(lamps.ApplyHour(0.5f, true), Is.False, "the barroom out once it is shut, dark or not");
                Assert.That(lamps.FlatLitObjects.All(o => o.activeSelf), Is.True, "the keeper going up to bed at half past twelve");
                Assert.That(lamps.ApplyHour(1f, true), Is.False);
                Assert.That(lamps.FlatLitObjects.Any(o => o.activeSelf), Is.False, "and the flat dark once he is in bed");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void EachRoomPicture_HasItsRoomLight_AndEveryLampOnItIsIndoor()
        {
            // Round 7: the barroom and backroom share the ground floor's picture, the flat has its own; each takes
            // the even room light, and is lit by the indoor lamps whose foot stands on it.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var rooms = new Dictionary<int, HiddenHarbours.Art.RoomAmbient>();
                foreach (var (child, level) in new[] { (BuildingInteriorStander.RoomChildName, 0), (BuildingInteriorStander.UpperRoomChildName, 1) })
                {
                    var sheet = go.transform.Find(child)?.GetComponent<SpriteRenderer>();
                    Assert.That(sheet, Is.Not.Null, child);
                    var ambient = sheet.GetComponent<HiddenHarbours.Art.RoomAmbient>();
                    Assert.That(ambient, Is.Not.Null, child + " has its room light");
                    Assert.That(ambient.Room, Is.SameAs(sheet), child + ": lights its own picture");
                    rooms[level] = ambient;
                }
                var glows = go.GetComponentsInChildren<HiddenHarbours.Art.SceneLight>(true)
                              .GroupBy(s => s.name).ToDictionary(g => g.Key, g => g.First());
                foreach (StPetersTavern.Piece p in StPetersTavern.Furniture.Where(p => p.Lamp))
                {
                    Assert.That(glows.TryGetValue(StPetersTavern.GlowId(p), out var glow), Is.True, p.Name + " has its glow");
                    Assert.That(glow.Indoor, Is.True, p.Name + ": marked indoor");
                    Bounds b = rooms[p.Level].Room.bounds;
                    Vector2 foot = glow.transform.position;
                    Assert.That(foot.x, Is.InRange(b.min.x, b.max.x), p.Name + ": its foot stands on its room's picture (x)");
                    Assert.That(foot.y, Is.InRange(b.min.y, b.max.y), p.Name + ": its foot stands on its room's picture (y)");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void EachGlowStandsUnderItsFlame_BloomsInTheGlass_AndIsMountedOnItsWall()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            // The evening light's hearth and window pools are lights with no lamp fitting, and its post lantern stands
            // outside on its post, not on a wall (StPetersTavernLight).
            var lights = prefab.GetComponentsInChildren<HiddenHarbours.Art.PreconfiguredLight>(true);
            var oven = lights.Single(g => g.name == "oven glow");
            Assert.AreEqual("kitchen range", oven.transform.parent.name);
            Assert.AreEqual(HiddenHarbours.Art.LightPresets.Kind.Lantern, oven.Preset);
            var glows = lights.Where(g => g != oven && g.name != StPetersTavernLight.HearthName
                                          && g.name != StPetersTavernLight.PostLanternName
                                          && g.name != StPetersTavernDoor.SpillLightName   // the light through the open door

                                          && !g.name.StartsWith(StPetersTavernLight.WindowPoolPrefix)).ToArray();
            StPetersTavern.Piece[] lamps = StPetersTavern.Furniture.Where(p => p.Lamp).ToArray();
            Assert.That(glows.Length, Is.EqualTo(lamps.Length), "one glow a wall lamp");
            HiddenHarbours.Art.LampMounts mounts = HiddenHarbours.Art.LampMounts.Current;
            foreach (StPetersTavern.Piece p in lamps)
            {
                var glow = glows.SingleOrDefault(g => g.name == StPetersTavern.GlowId(p));
                Assert.That(glow, Is.Not.Null, p.Name + " has its glow");
                Assert.That(glow.Preset, Is.EqualTo(StPetersTavern.LampGlowPreset), glow.name);
                Assert.That(glow.FittingWidthMetres, Is.EqualTo(StPetersTavern.WallLampLit.FootW), glow.name + ": the lamp's own glass");
                Vector2 foot = glow.transform.localPosition;
                Assert.That(foot, Is.EqualTo(StPetersTavern.GlowFootOffset(p)), glow.name + ": on the floor under the flame");
                Assert.That(foot.y, Is.EqualTo(0f), glow.name + ": its foot is where the lamp is fixed, not up the wall");
                var scene = glow.GetComponent<HiddenHarbours.Art.SceneLight>();
                Assert.That(scene, Is.Not.Null, glow.name);
                Assert.That(scene.BloomLiftMetres, Is.EqualTo(StPetersTavern.LampFlameLiftMetres).Within(1e-5f), glow.name + ": blooms in the glass");
                Assert.That(scene.LampHeightMeters, Is.EqualTo(StPetersTavern.LampFlameHeightMetres).Within(1e-5f), glow.name + ": lit from the flame's height");
                var mount = mounts.For(glow.name, glow.Preset);
                Assert.That(mount.HasWall, Is.True, glow.name + " is listed as a lamp on a wall in Resources/LampMounts");
                Vector2 facing = mount.Facing.normalized;
                if (p.Wall == StPetersTavern.LampWall.Back)
                    Assert.That(Vector2.Dot(facing, Vector2.down), Is.GreaterThan(0.99f), glow.name + ": the back wall faces the camera");
                else
                {
                    // Square off its own wall into the room: turned toward the back it lit the yard outside the
                    // side wall behind it.
                    Vector2 into = p.Wall == StPetersTavern.LampWall.West ? Vector2.right : Vector2.left;
                    Assert.That(Vector2.Dot(facing, into), Is.GreaterThan(0.99f), glow.name + ": faces into the room");
                }
            }
        }

        [Test]
        public void TheDoorEndHasALampOnEachSideWall_InFrontOfTheFrontTables()
        {
            StPetersTavern.Piece[] doorEnd = StPetersTavern.Furniture.Where(p => p.Lamp && p.Wall != StPetersTavern.LampWall.Back &&
                                                                               p.Room == StPetersTavern.TavernRoom.Public).ToArray();
            Assert.That(doorEnd.Count(p => p.Wall == StPetersTavern.LampWall.West), Is.EqualTo(1));
            Assert.That(doorEnd.Count(p => p.Wall == StPetersTavern.LampWall.East), Is.EqualTo(1));
            // Round 5: the front tables' people sit on the tables' stools; the door-end lamps hang a little north
            // of the stools' row so their pools stay indoors (the evening-indoors fix), still in front of the back
            // tables' people, whose faces the back-wall lamps behind them cannot light.
            // The back row: the band on the stage, where the booths stood along the back wall (the stage's front
            // edge; its players stand and sit behind it).
            float backTables = StPetersTavern.StageStationOffset.y;
            foreach (StPetersTavern.Piece p in doorEnd)
            {
                Assert.That(p.Offset.y, Is.LessThan(backTables), p.Name);
                Assert.That(Mathf.Sign(p.Offset.x - (StPetersTavern.Rooms.OuterHalfWidth * -1f + StPetersTavern.Rooms.PartitionX0) / 2f),
                            Is.EqualTo(p.Wall == StPetersTavern.LampWall.West ? -1f : 1f), p.Name + ": on its own side of the barroom");
                Assert.That(p.Facing, Is.EqualTo(p.Wall == StPetersTavern.LampWall.West
                    ? StPetersTavern.WestWallLampFacing : StPetersTavern.EastWallLampFacing), p.Name);
            }
            TavernDef def = Def();
            Assert.That(def.FrontLampGlowIntensityScale, Is.GreaterThan(0f));
            Assert.That(def.FrontLampGlowReachMetres, Is.GreaterThan(0f));
        }

        [Test]
        public void FromInsideAtNight_EveryPaneIsDarkGlass_SwitchedWithTheLamps()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var go = Object.Instantiate(prefab);
            try
            {
                var lamps = go.GetComponent<TavernLamps>();
                GameObject glass = lamps.LitObjects.SingleOrDefault(o => o != null && o.name == StPetersTavern.NightGlassName);
                Assert.That(glass, Is.Not.Null, "the night glass is switched with the lamps");
                Assert.That(glass.transform.parent.name, Is.EqualTo("Furniture"), "shown only while someone is inside");
                var room = go.transform.Find("Interior").GetComponent<SpriteRenderer>();
                var sr = glass.GetComponent<SpriteRenderer>();
                Assert.That(sr.sortingLayerID, Is.EqualTo(room.sortingLayerID));
                Assert.That(sr.sortingOrder, Is.EqualTo(room.sortingOrder + 1), "just over the room, under everything in it");
                Assert.That(sr.sprite.rect.size, Is.EqualTo(room.sprite.rect.size), "the room picture's own cell");
                Assert.That(Vector2.Distance(sr.sprite.pivot, room.sprite.pivot), Is.LessThan(0.01f), "at the room's own pivot");
                Assert.That(sr.sprite.pixelsPerUnit, Is.EqualTo(room.sprite.pixelsPerUnit));
                Assert.That((Vector2)glass.transform.position, Is.EqualTo((Vector2)room.transform.position));

                // Over every pane and nothing else, and dark.
                var sheet = new Texture2D(2, 2);
                var night = new Texture2D(2, 2);
                try
                {
                    Assert.That(sheet.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(room.sprite.texture))), Is.True);
                    Assert.That(night.LoadImage(System.IO.File.ReadAllBytes(StPetersTavern.NightGlassPath)), Is.True);
                    Rect r = room.sprite.rect;
                    Color32[] s = sheet.GetPixels32(), n = night.GetPixels32();
                    Color colour = Def().NightGlassColour;
                    float darkest = Mathf.Max(colour.r, colour.g, colour.b);
                    int panes = 0;
                    for (int y = 0; y < (int)r.height; y++)
                        for (int x = 0; x < (int)r.width; x++)
                        {
                            Color32 a = s[((int)r.y + y) * sheet.width + (int)r.x + x];
                            Color32 b = n[y * night.width + x];
                            bool isGlass = StPetersTavern.IsGlass(a);
                            Assert.That(b.a > 0, Is.EqualTo(isGlass), $"pixel ({x},{y})");
                            if (!isGlass) continue;
                            panes++;
                            Assert.That(Mathf.Max(b.r, b.g, b.b) / 255f, Is.LessThan(darkest * 1.25f), $"dark glass at ({x},{y})");
                        }
                    Assert.That(panes, Is.GreaterThan(0), "the barroom has window glass to darken");
                }
                finally { Object.DestroyImmediate(sheet); Object.DestroyImmediate(night); }

                Assert.That(lamps.ApplyHour(21f, false), Is.True);
                Assert.That(glass.activeSelf, Is.True, "dark glass while the lamps are lit");
                lamps.ApplyHour(12f, false);
                Assert.That(glass.activeSelf, Is.False, "the day's pale sky at noon");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheBoardGoesDarkWithItsLamps_AtClosing()
        {
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            StoreFrontPiece sign = front.Pieces.Single(p => p.Id == "front.sign");
            Assert.That(sign.NightSprite, Is.Not.Null);
            Assert.That(sign.NightOnlyWhileOpen, Is.True, "the lit board is put out with the lamps when it shuts");
        }

        [Test]
        public void EveryPieceOfFurnitureStandsOnTheFloor_AndEverySeatIsAStool()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            var go = Object.Instantiate(prefab);
            try
            {
                go.transform.position = StPetersTavern.Site;
                var bi = go.GetComponent<BuildingInterior>();
                foreach (StPetersTavern.Piece p in StPetersTavern.Furniture.Where(p => p.Level == 0))
                    Assert.That(bi.Footprint.Contains(StPetersTavern.Site + p.Offset, 0f), Is.True, p.Name);
                // Each storey's pieces on that storey's floor and each room's on its side of the partition.
                Assert.DoesNotThrow(() => StPetersTavern.CheckAgainstTheRoom());
                // Each table seat is a stool (a booth's bench was one too, until the stage took the booths' wall).
                // The bar's three places are where a drinker stands at the counter BESIDE the stools: on the stools'
                // row, clear of every stool's foot, within the counter's length, facing the keeper.
                var bar = new HashSet<string>(new[]
                {
                    StPetersRoutines.StationTavernBarA, StPetersRoutines.StationTavernBarB, StPetersRoutines.StationTavernBarC,
                }, System.StringComparer.Ordinal);
                StPetersTavern.Piece counter = StPetersTavern.Furniture.Single(p => p.Sheet.Stem == StPetersTavern.BarCounter.Stem);
                StPetersTavern.Piece[] stools = StPetersTavern.Furniture
                    .Where(p => p.Sheet.Stem == StPetersTavern.Stool.Stem && p.Name.StartsWith("bar stool")).ToArray();
                Assert.That(stools.Length, Is.EqualTo(3));
                foreach (StPetersTavern.Seat s in StPetersTavern.Seats)
                {
                    if (bar.Contains(s.Id))
                    {
                        Assert.That(s.Offset.y, Is.EqualTo(stools[0].Offset.y).Within(1e-4f), s.Id + " stands on the stools' row");
                        foreach (StPetersTavern.Piece st in stools)
                            Assert.That(Mathf.Abs(s.Offset.x - st.Offset.x), Is.GreaterThan(StPetersTavern.Stool.FootW * 0.5f),
                                        s.Id + " stands in " + st.Name);
                        Assert.That(Mathf.Abs(s.Offset.x - counter.Offset.x), Is.LessThan(StPetersTavern.BarCounter.FootW * 0.5f),
                                    s.Id + " stands past the counter's end");
                        Assert.That(s.Heading, Is.EqualTo(0f), s.Id + " faces the keeper");
                        continue;
                    }
                    // A table seat's station is the sitter's feet; her stool is behind them (SeatBehindFeetMetres).
                    Vector2? under = StPetersTavern.StoolOf(s);
                    Assert.That(under.HasValue, Is.True, s.Id + " is a table seat with a stool behind the sitter's feet");
                    Assert.That(StPetersTavern.Furniture.Any(p => p.Sheet.Stem == StPetersTavern.Stool.Stem &&
                                                               Vector2.Distance(p.Offset, under.Value) < 0.01f), Is.True,
                                s.Id + " sits on a stool");
                }
                Transform furniture = go.transform.Find("Furniture");
                Assert.That(furniture, Is.Not.Null);
                Assert.That(furniture.childCount, Is.GreaterThanOrEqualTo(StPetersTavern.Furniture.Count(p => p.Level == 0)));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
