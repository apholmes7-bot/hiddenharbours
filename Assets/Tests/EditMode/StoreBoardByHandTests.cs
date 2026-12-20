using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The general store's OPEN/CLOSED board is turned by its keeper's hand (2026-12-19): at closing she walks to the
    /// board and a reach plays, and the board turns on the frame her hand is at it; in the morning the same to OPEN. On
    /// a day she does not (no keeper, a day off, a day away) the board keeps the clock's hours.
    /// </summary>
    public class StoreBoardByHandTests
    {
        const string FrontPath = "Assets/_Project/Data/Resources/StoreFronts/StPetersGeneralStoreFront.asset";
        const string OpenPath = "Assets/_Project/Data/NPCs/Activities/StoreBoardOpenActivity.asset";
        const string ClosePath = "Assets/_Project/Data/NPCs/Activities/StoreBoardCloseActivity.asset";
        const string RoutinePath = "Assets/_Project/Data/Routines/MargueriteLeBlancRoutine.asset";
        const string SkinPath = "Assets/_Project/Data/Characters/Skin/marguerite_leblanc.asset";
        const string Scene = "Assets/_Project/Scenes/StPeters.unity";

        readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        // ---------------------------------------------------------------------------------- the pure answers

        [Test]
        public void ByHand_TheBoardTurnsAtHerHours_AndAtTheClocksWhereSheDoesNot()
        {
            Assert.That(StoreFrontDef.IsOpenByHandAt(17.52f, 7f, 17.5f, 7.02f, 17.53f), Is.True,
                        "past the closing hour, but she has not turned it yet");
            Assert.That(StoreFrontDef.IsOpenByHandAt(17.53f, 7f, 17.5f, 7.02f, 17.53f), Is.False, "she has turned it");
            Assert.That(StoreFrontDef.IsOpenByHandAt(7.01f, 7f, 17.5f, 7.02f, 17.53f), Is.False,
                        "past the opening hour, but she has not turned it to OPEN yet");
            Assert.That(StoreFrontDef.IsOpenByHandAt(7.02f, 7f, 17.5f, 7.02f, 17.53f), Is.True);
            Assert.That(StoreFrontDef.IsOpenByHandAt(17.5f, 7f, 17.5f, float.NaN, float.NaN), Is.False,
                        "no turn by hand: the clock's closing hour");
            Assert.That(StoreFrontDef.IsOpenByHandAt(7f, 7f, 17.5f, float.NaN, float.NaN), Is.True,
                        "no turn by hand: the clock's opening hour");
        }

        [Test]
        public void TheReach_StartsAfterSheStops_AndTheBoardTurnsInsideIt()
        {
            var board = ScriptableObject.CreateInstance<NpcStoreBoardActivityDef>();
            _made.Add(board);
            board.ReachSeconds = 0.6f;
            board.ReachDelaySeconds = 0.4f;
            board.TurnAtScrub01 = 0.62f;
            Assert.That(board.TryReachAt(0.39, out _), Is.False, "standing, not yet reaching");
            Assert.That(board.TryReachAt(board.ReachDelaySeconds, out float start), Is.True);
            Assert.That(start, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(board.TryReachAt(0.7, out float mid), Is.True);
            Assert.That(mid, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(board.TryReachAt(1.01, out _), Is.False, "the reach is done");
            Assert.That(board.TryReachAt(-1.0, out _), Is.False, "still walking");
            Assert.That(board.TurnSecondsAfterArrival, Is.EqualTo(0.4f + 0.62f * 0.6f).Within(1e-5f));
            Assert.That(board.TryReachAt(board.TurnSecondsAfterArrival, out float atTurn), Is.True,
                        "the board turns while her hand is out");
            Assert.That(atTurn, Is.EqualTo(0.62f).Within(1e-4f));

            const float secondsPerGameHour = 75f;
            Assert.That(board.TurnHour(17.5f, secondsPerGameHour),
                        Is.EqualTo(17.5f + board.TurnSecondsAfterArrival / secondsPerGameHour).Within(1e-5f));
            Assert.That(board.TurnHour(23.9999f, secondsPerGameHour), Is.LessThan(1f), "the day wraps");
            Assert.That(board.ValidAt(true, out _), Is.False, "the board is out of doors");
            Assert.That(board.ValidAt(false, out _), Is.True);
        }

        // ---------------------------------------------------------------------------------- the front

        StoreFront BuildFront(out GameObject open, out GameObject shut, out GameObject crate)
        {
            var def = ScriptableObject.CreateInstance<StoreFrontDef>();
            _made.Add(def);
            def.OpensHour = 7f;
            def.ClosesHour = 17.5f;
            def.Pieces = new List<StoreFrontPiece>
            {
                new StoreFrontPiece { Id = "front.aframe_open", OnlyWhileOpen = true, ByKeepersHand = true },
                new StoreFrontPiece { Id = "front.aframe_closed", OnlyWhileClosed = true, ByKeepersHand = true },
                new StoreFrontPiece { Id = "front.crate", OnlyWhileOpen = true },
            };
            var building = new GameObject("generalStore");
            _made.Add(building);
            StoreFront front = StoreFront.Build(def, building.transform);
            open = front.transform.Find("front.aframe_open").gameObject;
            shut = front.transform.Find("front.aframe_closed").gameObject;
            crate = front.transform.Find("front.crate").gameObject;
            return front;
        }

        [Test]
        public void TheBoardTurnsAtHerHand_NotAtTheClock()
        {
            StoreFront front = BuildFront(out GameObject open, out GameObject shut, out GameObject crate);
            const float turnedOpenAt = 7.03f, turnedClosedAt = 17.52f;
            front.ApplyHour(17.51f, turnedOpenAt, turnedClosedAt);
            Assert.That(open.activeSelf && !shut.activeSelf, Is.True, "17:30:36: she has not reached the board: OPEN");
            Assert.That(front.BoardShowsClosed, Is.False);
            Assert.That(front.ApplyHour(17.52f, turnedOpenAt, turnedClosedAt), Is.True, "her hand turns it");
            Assert.That(!open.activeSelf && shut.activeSelf, Is.True, "CLOSED");
            Assert.That(front.BoardShowsClosed, Is.True);
            Assert.That(front.ApplyHour(17.6f, turnedOpenAt, turnedClosedAt), Is.False, "nothing more to change");

            front.ApplyHour(7.01f, turnedOpenAt, turnedClosedAt);
            Assert.That(!open.activeSelf && shut.activeSelf, Is.True, "07:00:36: she is not out yet: CLOSED");
            front.ApplyHour(7.03f, turnedOpenAt, turnedClosedAt);
            Assert.That(open.activeSelf && !shut.activeSelf, Is.True, "she turns it to OPEN");
            Assert.That(crate.activeSelf, Is.True);
        }

        [Test]
        public void OnADayWithoutHerHand_TheBoardKeepsTheClocksHours()
        {
            StoreFront front = BuildFront(out GameObject open, out GameObject shut, out _);
            front.ApplyHour(17.49f);
            Assert.That(open.activeSelf && !shut.activeSelf, Is.True);
            front.ApplyHour(17.5f);
            Assert.That(!open.activeSelf && shut.activeSelf, Is.True, "nobody turns it, so the hour does");
            Assert.That(front.FlipHoursToday().All(float.IsNaN), Is.True, "no keeper: no turn by hand");
        }

        [Test]
        public void APieceNotTurnedByHand_KeepsTheClocksHours()
        {
            StoreFront front = BuildFront(out GameObject open, out GameObject shut, out GameObject crate);
            front.ApplyHour(17.51f, 7.03f, 17.52f);
            Assert.That(crate.activeSelf, Is.False, "a piece not turned by hand goes in at the clock's hour");
            Assert.That(open.activeSelf, Is.True, "the board waits for her");
        }

        // ---------------------------------------------------------------------------------- the shipped content

        [Test]
        public void TheShippedFront_NamesHerAsKeeper_AndHerBoardIsTurnedByHand()
        {
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            var routine = AssetDatabase.LoadAssetAtPath<RoutineDef>(RoutinePath);
            Assert.That(front, Is.Not.Null);
            Assert.That(routine, Is.Not.Null);
            Assert.That(front.Keeper, Is.SameAs(routine.Npc), "the store's keeper is the one whose day turns its board");
            foreach (string id in new[] { "front.aframe_open", "front.aframe_closed" })
                Assert.That(front.Pieces.Single(p => p.Id == id).ByKeepersHand, Is.True, id + " is turned by her hand");

            // Since 2026-12-20 the board turns inside her acted opening and closing (the goods carried out and in).
            var boards = routine.Entries.Where(e => e.Doing is NpcChoreographyActivityDef c && c.StoreFrontId == front.Id)
                                .Select(e => (NpcChoreographyActivityDef)e.Doing).ToArray();
            Assert.That(boards.Count(b => b.TurnsToOpen), Is.EqualTo(1), "one turn to OPEN a day");
            Assert.That(boards.Count(b => !b.TurnsToOpen), Is.EqualTo(1), "one turn to CLOSED a day");
            foreach (NpcChoreographyActivityDef b in boards)
            {
                string board = b.TurnsToOpen ? "front.aframe_open" : "front.aframe_closed";
                int turns = new[] { b.Opening, b.Loop, b.Closing }.SelectMany(l => l)
                                .Count(st => st.Action == ChoreoPieceAction.Turn && st.Piece == board);
                Assert.That(turns, Is.EqualTo(1), b.Id + " turns " + board + " once");
            }
            foreach (RoutineEntry e in routine.Entries.Where(e => e.Doing is NpcChoreographyActivityDef))
            {
                Assert.That(e.StationId, Is.EqualTo(StPetersRoutines.StationStoreCounter), "from her counter");
                Assert.That(e.Uninterruptible, Is.True, "a timed beat: she does not stop halfway to talk");
            }
            RoutineEntry morning = routine.Entries.First(e => e.Doing is NpcChoreographyActivityDef b && b.TurnsToOpen);
            Assert.That(morning.StartHour, Is.EqualTo(front.OpensHour).Within(1e-4f), "she comes out at opening");
        }

        /// <summary>The goods out front (the crate, the bucket stand, the buoy rack) do not go in on the clock with
        /// nobody near: they go in, and come out, at the moment she turns the board, standing in the row between them.
        /// There is no carrying; the change happens in her presence instead of in an empty street.</summary>
        [Test]
        public void TheGoodsOutFront_GoInAndComeOut_WhenSheTurnsTheBoard()
        {
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            StoreFrontPiece[] goods = front.Pieces.Where(p => p.OnlyWhileOpen && !p.HideWhileInside
                                                              && p.Id != "front.aframe_open").ToArray();
            Assert.That(goods.Length, Is.GreaterThanOrEqualTo(2), "the store has goods out front");
            foreach (StoreFrontPiece piece in goods)
                Assert.That(piece.ByKeepersHand, Is.True, piece.Id + " goes in when she turns the board, not on the clock");

            // The same moment as the board, built from the shipped front.
            var copy = Object.Instantiate(front);
            _made.Add(copy);
            var building = new GameObject(copy.BuildingName);
            _made.Add(building);
            StoreFront built = StoreFront.Build(copy, building.transform);
            const float turnedOpenAt = 7.03f, turnedClosedAt = 17.51f;
            built.ApplyHour(17.505f, turnedOpenAt, turnedClosedAt);
            foreach (StoreFrontPiece piece in goods)
                Assert.That(built.transform.Find(piece.Id).gameObject.activeSelf, Is.True,
                            piece.Id + " is still out at the closing hour while she walks to the board");
            built.ApplyHour(17.51f, turnedOpenAt, turnedClosedAt);
            foreach (StoreFrontPiece piece in goods)
                Assert.That(built.transform.Find(piece.Id).gameObject.activeSelf, Is.False, piece.Id + " is in once she turns it");
            built.ApplyHour(7.02f, turnedOpenAt, turnedClosedAt);
            foreach (StoreFrontPiece piece in goods)
                Assert.That(built.transform.Find(piece.Id).gameObject.activeSelf, Is.False, piece.Id + " waits for her in the morning");
            built.ApplyHour(7.03f, turnedOpenAt, turnedClosedAt);
            foreach (StoreFrontPiece piece in goods)
                Assert.That(built.transform.Find(piece.Id).gameObject.activeSelf, Is.True, piece.Id + " is out once she turns it");
        }

        [Test]
        public void HerReach_IsAClipHerSkinAlreadyDraws_AndTheBoardKeepsItsLength()
        {
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(SkinPath);
            Assert.That(skin, Is.Not.Null, SkinPath);
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);
            foreach (string path in new[] { OpenPath, ClosePath })
            {
                var board = AssetDatabase.LoadAssetAtPath<NpcStoreBoardActivityDef>(path);
                Assert.That(board, Is.Not.Null, path);
                Assert.That(lengths.TryClip(board.ReachState, out float seconds, out _), Is.True,
                            $"her skin draws '{board.ReachState}'");
                Assert.That(board.ReachSeconds, Is.EqualTo(seconds).Within(1e-3f),
                            "the board turns on the reach's own frames, so it keeps the clip's length");
            }
        }

        [Test]
        public void HerPlaceAtTheBoard_IsBesideIt_FacingIt_WithinReach()
        {
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            Vector2 ground = BuildingGroundPoint(front.BuildingName);
            StoreFrontPiece piece = front.Pieces.Single(p => p.Id == "front.aframe_closed");
            Vector2 boardFoot = ground + piece.Offset;
            var station = new RoutineStationEntry
            {
                Position = StPetersVillageStations.Current[StPetersRoutines.StationStoreCounter].Position,
            };
            foreach (string path in new[] { OpenPath, ClosePath })
            {
                var board = AssetDatabase.LoadAssetAtPath<NpcStoreBoardActivityDef>(path);
                Assert.That(board.TryPlaceAt(in station, out Vector2 at, out float heading), Is.True);
                float apart = Vector2.Distance(at, boardFoot);
                Assert.That(apart, Is.InRange(0.4f, 1.0f), "beside the board, an arm's length from it");
                Vector2 to = boardFoot - at;
                float toBoard = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(heading, toBoard)), Is.LessThan(30f), "facing it");
                int herSort = Mathf.RoundToInt(SortingBands.DecorBase - SortingBands.OrdersPerMetre * at.y);
                Assert.That(herSort, Is.GreaterThan(piece.SortingOrder), "she stands in front of it, not behind it");
            }
        }

        static Vector2 BuildingGroundPoint(string buildingName)
        {
            string text = File.ReadAllText(Scene);
            Match go = Regex.Match(text, @"--- !u!1 &(\d+)\r?\nGameObject:(?:\r?\n  .*)*?\r?\n  m_Name: " +
                                         Regex.Escape(buildingName) + @"\r?\n");
            Assert.That(go.Success, Is.True, buildingName + " in the scene");
            Match tr = Regex.Match(text, @"--- !u!4 &\d+\r?\nTransform:(?:\r?\n  .*)*?\r?\n  m_GameObject: \{fileID: " +
                                         go.Groups[1].Value + @"\}(?:\r?\n  .*)*?\r?\n  m_LocalPosition: \{x: ([-\d.]+), y: ([-\d.]+)");
            Assert.That(tr.Success, Is.True, buildingName + "'s transform");
            return new Vector2(float.Parse(tr.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                               float.Parse(tr.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
