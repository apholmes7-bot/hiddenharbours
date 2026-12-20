using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The storekeeper's closing and opening are acted out (2026-12-20): before half past five she is busy along the
    /// front, then she walks to the board and turns it to CLOSED, then carries the three goods in one at a time; each
    /// goes from its place to her hands to gone only as she lifts it and takes it through the door. In the morning the
    /// same backwards. Her evening (the green, the tavern) keeps its hours, on every world seed's jitter.
    /// </summary>
    public class StoreClosingActedOutTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string RoutinePath = "Assets/_Project/Data/Routines/MargueriteLeBlancRoutine.asset";
        const string FrontPath = "Assets/_Project/Data/Resources/StoreFronts/StPetersGeneralStoreFront.asset";
        const string ClosePath = "Assets/_Project/Data/NPCs/Activities/StoreCloseUpActivity.asset";
        const string OpenPath = "Assets/_Project/Data/NPCs/Activities/StoreOpenUpActivity.asset";
        const string TendPath = "Assets/_Project/Data/NPCs/Activities/StoreCounterTendingActivity.asset";
        const string SkinPath = "Assets/_Project/Data/Characters/SkinNext/marguerite_leblanc_rig12.asset";
        const float ShutsHour = 17.5f;
        const float JitterHours = 5f / 60f;
        static readonly string[] Goods = { "front.buoy_rack", "front.potato_crate", "front.bucket_stand" };
        static readonly int[] Seeds = { 4242, 0, 1, 7, 42, 99, 1234, 2026, 31337, 65535, -1, 8675309, 12, 77, 500 };

        Scene _scene;
        bool _openedHere;
        RoutineStations _stations;
        RoutineLanes _lanes;
        RoutineDef _marguerite;
        NpcChoreographyActivityDef _close, _open;
        StoreFrontDef _front;
        float _perHour;

        [OneTimeSetUp]
        public void Load()
        {
            _marguerite = AssetDatabase.LoadAssetAtPath<RoutineDef>(RoutinePath);
            _close = AssetDatabase.LoadAssetAtPath<NpcChoreographyActivityDef>(ClosePath);
            _open = AssetDatabase.LoadAssetAtPath<NpcChoreographyActivityDef>(OpenPath);
            _front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            Assert.That(_marguerite, Is.Not.Null, RoutinePath);
            Assert.That(_close, Is.Not.Null, ClosePath);
            Assert.That(_open, Is.Not.Null, OpenPath);
            Assert.That(_front, Is.Not.Null, FrontPath);
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _openedHere = !_scene.isLoaded;
            if (_openedHere) _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (_lanes == null) _lanes = root.GetComponentInChildren<RoutineLanes>(true);
                if (_stations == null) _stations = root.GetComponentInChildren<RoutineStations>(true);
            }
            Assert.That(_lanes, Is.Not.Null, "the scene has no RoutineLanes");
            Assert.That(_stations, Is.Not.Null, "the scene has no RoutineStations");
            _perHour = GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_openedHere && _scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        RoutinePlan PlanFor(int seed)
        {
            RoutinePlan plan = RoutinePlanner.Build(_marguerite, _stations, _lanes, seed, out _, out string problem, _perHour);
            Assert.That(plan, Is.Not.Null, problem);
            return plan;
        }

        static int BlockDoing(RoutinePlan plan, NpcActivityDef doing)
        {
            for (int b = 0; b < plan.BlockCount; b++) if (plan.DoingAt(b) == doing) return b;
            return -1;
        }

        // ---------------------------------------------------------------------------------- the shipped day

        [Test]
        public void HerDay_ClosesAndOpensActedOut_AndTendsTheCounterBetween()
        {
            RoutineEntry[] e = _marguerite.Entries;
            Assert.That(e.Count(x => x.Doing == _close), Is.EqualTo(1), "one closing a day");
            Assert.That(e.Count(x => x.Doing == _open), Is.EqualTo(1), "one opening a day");
            Assert.That(_close.StoreFrontId, Is.EqualTo(_front.Id));
            Assert.That(_open.StoreFrontId, Is.EqualTo(_front.Id));
            Assert.That(_close.TurnsToOpen, Is.False);
            Assert.That(_open.TurnsToOpen, Is.True);
            var tend = AssetDatabase.LoadAssetAtPath<NpcStandingActivityDef>(TendPath);
            Assert.That(tend, Is.Not.Null, TendPath);
            foreach (RoutineEntry x in e.Where(x => x.StationId == StPetersRoutines.StationStoreCounter))
                Assert.That(x.Doing, Is.Not.Null, $"at her counter from {x.StartHour}: she has something to do there");
        }

        /// <summary>She leaves for the green at its old hour (half past five and the board's twelve minutes), so her
        /// evening, the fire on the sand and the tavern, is what it was; the closing work starts earlier to fit, and the
        /// board turns a few minutes before half past five, the goods all in before she goes.</summary>
        [Test]
        public void TheBoardTurnsNearHalfPastFive_TheGoodsAreInBeforeSheLeaves_AndHerEveningKeepsItsHours_OnEverySeed()
        {
            const float GreenHour = ShutsHour + 12f / 60f;
            const float EarliestTurn = ShutsHour - 12f / 60f;
            foreach (int seed in Seeds)
            {
                RoutinePlan plan = PlanFor(seed);
                int block = BlockDoing(plan, _close);
                Assert.That(block, Is.GreaterThanOrEqualTo(0), $"seed {seed}: no closing block");
                NpcChoreographyActivityDef.Window(plan, block, 0f, _perHour, out _, out double window);
                _close.Layout(window, plan.WalkSpeedMetresPerSecond, out float opening, out _, out int cycles,
                              out double closingStart, out _, out _);
                Assert.That(closingStart, Is.GreaterThanOrEqualTo(opening - 1e-3),
                            $"seed {seed}: the window ({window:0.0} s) is long enough for the whole closing");
                double turn = _close.TurnSecondsAfterArrival(window, plan.WalkSpeedMetresPerSecond);
                Assert.That(double.IsNaN(turn), Is.False);
                float turnHour = plan.ArrivalHour(block, _perHour) + (float)(turn / _perHour);
                Assert.That(turnHour, Is.InRange(EarliestTurn - JitterHours, ShutsHour + JitterHours),
                            $"seed {seed}: the board turns at {turnHour:0.000}");
                foreach (string piece in Goods)
                    Assert.That(_close.PieceAt(piece, window - 1e-3, window, plan.WalkSpeedMetresPerSecond, out _),
                                Is.EqualTo(ChoreoPieceWhere.Gone), $"seed {seed}: {piece} is in before she leaves");

                // The green after it: she sets off at its hour, as before the closing was acted out.
                Assert.That(_marguerite.Entries[block + 1].StartHour, Is.EqualTo(GreenHour).Within(1e-4f),
                            "the green keeps its hour");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(plan.DepartureHours[block + 1] * 15f, GreenHour * 15f)) / 15f,
                            Is.LessThanOrEqualTo(JitterHours + 1e-3f), $"seed {seed}: she leaves for the green on its hour");
            }
        }

        [Test]
        public void TheBoardTurnsToOpenSoonAfterSeven_AndTheGoodsAreOutBeforeSheServes_OnEverySeed()
        {
            foreach (int seed in Seeds)
            {
                RoutinePlan plan = PlanFor(seed);
                int block = BlockDoing(plan, _open);
                Assert.That(block, Is.GreaterThanOrEqualTo(0));
                NpcChoreographyActivityDef.Window(plan, block, 0f, _perHour, out _, out double window);
                _open.Layout(window, plan.WalkSpeedMetresPerSecond, out float opening, out _, out _,
                             out double closingStart, out _, out _);
                Assert.That(closingStart, Is.GreaterThanOrEqualTo(opening - 1e-3),
                            $"seed {seed}: the window ({window:0.0} s) is long enough for the whole opening");
                double turn = _open.TurnSecondsAfterArrival(window, plan.WalkSpeedMetresPerSecond);
                float turnHour = plan.ArrivalHour(block, _perHour) + (float)(turn / _perHour);
                Assert.That(turnHour, Is.InRange(_front.OpensHour - JitterHours, _front.OpensHour + 0.25f),
                            $"seed {seed}: OPEN at {turnHour:0.000}");
                foreach (string piece in Goods)
                    Assert.That(_open.PieceAt(piece, window - 1e-3, window, plan.WalkSpeedMetresPerSecond, out _),
                                Is.EqualTo(ChoreoPieceWhere.AtHome), $"seed {seed}: {piece} is out when she goes to her counter");
            }
        }

        // ---------------------------------------------------------------------------------- the order of it

        [Test]
        public void Closing_IsBusyBeforeTheBoard_TurnsIt_ThenCarriesEachPieceInThroughTheDoor()
        {
            Assert.That(_close.Closing.Any(s => s.Stretch), Is.False,
                        "no slack after the board: whatever time is spare is spent tidying before it");
            Assert.That(_close.Opening.Any(s => s.Stretch && !s.Walk && !string.IsNullOrEmpty(s.State)), Is.True,
                        "the spare time before the board is spent working (a clip), not standing");
            Assert.That(_close.Loop.Length, Is.GreaterThan(0), "she goes along the front straightening the goods");
            ChoreoStep[] closing = _close.Closing;
            int turn = System.Array.FindIndex(closing, s => s.Action == ChoreoPieceAction.Turn);
            Assert.That(turn, Is.GreaterThanOrEqualTo(0), "the closing turns the board");
            Assert.That(closing[turn].Piece, Is.EqualTo("front.aframe_closed"));
            int last = turn;
            foreach (string piece in Goods)
            {
                int pick = System.Array.FindIndex(closing, s => s.Piece == piece && s.Action == ChoreoPieceAction.PickUp);
                int put = System.Array.FindIndex(closing, s => s.Piece == piece && s.Action == ChoreoPieceAction.PutAway);
                Assert.That(pick, Is.GreaterThan(last), piece + " is lifted after the board and after the piece before it");
                Assert.That(put, Is.GreaterThan(pick), piece + " goes through the door after she lifts it");
                Assert.That(closing.Skip(pick + 1).Take(put - pick - 1).Any(s => s.Walk), Is.True,
                            piece + " is carried (a walk between lifting and putting away)");
                last = put;
            }
        }

        [Test]
        public void EachPiece_StaysUntilSheLiftsIt_IsInHerHands_ThenGone_AndNeverComesBackTheSameEvening()
        {
            const double Window = 3600d;   // a long window: the layout tidies, then closes
            const float Speed = 1.1f;
            foreach (string piece in Goods)
            {
                var seen = new List<ChoreoPieceWhere>();
                for (double t = 0d; t < Window; t += 0.1d)
                {
                    ChoreoPieceWhere w = _close.PieceAt(piece, t, Window, Speed, out _);
                    if (seen.Count == 0 || seen[seen.Count - 1] != w) seen.Add(w);
                }
                Assert.That(seen, Is.EqualTo(new[] { ChoreoPieceWhere.AtHome, ChoreoPieceWhere.InHands, ChoreoPieceWhere.Gone }),
                            piece + ": on its place, then in her hands, then in through the door");
            }
        }

        [Test]
        public void SheLiftsEachPiece_StandingBesideIt_AndPutsItAwayAtHerDoor()
        {
            Vector2 ground = BuildingGroundPoint(_front.BuildingName);
            Vector2 station = StPetersVillageStations.Current[StPetersRoutines.StationStoreCounter].Position;
            const double Window = 3600d;
            const float Speed = 1.1f;
            foreach (string piece in Goods)
            {
                Vector2 at = ground + _front.Pieces.Single(p => p.Id == piece).Offset;
                double lifted = FirstMoment(piece, ChoreoPieceWhere.InHands, Window, Speed);
                Assert.That(_close.TrySampleAt(lifted, Window, Speed, 0d, out NpcChoreographyActivityDef.Sample s), Is.True);
                float apart = Vector2.Distance(station + s.Offset, at);
                Assert.That(apart, Is.LessThan(1.6f), $"{piece}: she lifts it standing beside it ({apart:0.00} m)");
                Assert.That(s.State, Is.EqualTo("twoHandLift"), piece + " is lifted with her two-handed lift");
                double gone = FirstMoment(piece, ChoreoPieceWhere.Gone, Window, Speed);
                Assert.That(_close.TrySampleAt(gone, Window, Speed, 0d, out s), Is.True);
                Assert.That(s.State, Is.EqualTo("twoHandSet"), piece + " is set down inside the door");
            }
        }

        double FirstMoment(string piece, ChoreoPieceWhere where, double window, float speed)
        {
            for (double t = 0d; t < window; t += 0.02d)
                if (_close.PieceAt(piece, t, window, speed, out _) == where) return t + 0.01d;
            Assert.Fail($"{piece} is never {where}");
            return 0d;
        }

        [Test]
        public void AroundTheBoard_SheIsNeverStandingIdle_MoreThanABreath()
        {
            const float Speed = 1.1f;
            foreach (double window in new[] { 45d, 60d, 75d, 90d })
            {
                double idle = 0d;
                for (double t = 0d; t < window; t += 0.05d)
                {
                    Assert.That(_close.TrySampleAt(t, window, Speed, t, out NpcChoreographyActivityDef.Sample s), Is.True);
                    if (!s.Walking && s.State == null) idle += 0.05d;
                }
                Assert.That(idle, Is.LessThan(0.6d), $"window {window} s: {idle:0.00} s of standing with nothing to do");
            }
        }

        [Test]
        public void EveryClipSheIsGiven_IsOneHerSkinDraws_AtItsOwnLength()
        {
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(SkinPath);
            Assert.That(skin, Is.Not.Null, SkinPath);
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);
            foreach (NpcChoreographyActivityDef def in new[] { _close, _open })
                foreach (ChoreoStep s in def.Opening.Concat(def.Loop).Concat(def.Closing))
                {
                    if (string.IsNullOrEmpty(s.State)) continue;
                    Assert.That(lengths.TryClip(s.State, out float seconds, out _), Is.True,
                                $"{def.Id}: her skin draws '{s.State}' ({s.Note})");
                    Assert.That(skin.DrawsAsMesh(s.State), Is.True, $"{def.Id}: '{s.State}' is drawn on her mesh rig");
                    if (s.ClipSeconds > 0f)
                        Assert.That(s.ClipSeconds, Is.EqualTo(seconds).Within(1e-2f), $"{def.Id}: '{s.State}' keeps its length");
                }
        }

        static Vector2 BuildingGroundPoint(string buildingName)
        {
            string text = File.ReadAllText(ScenePath);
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
