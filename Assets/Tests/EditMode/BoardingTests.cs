using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The one answer to "may I come aboard?" (<see cref="Boarding"/>), for every pot boat with a berth, and
    /// when each of them next leaves it.</summary>
    public class BoardingTests
    {
        private const double Day = GameConfig.DefaultSecondsPerDay;
        private const string Him = "player.one", Other = "player.two";

        private sealed class Roster : ICrewAboard
        {
            public readonly Dictionary<string, List<CrewMember>> On = new();
            public IReadOnlyList<CrewMember> Aboard(string ownerId)
                => On.TryGetValue(ownerId, out List<CrewMember> l) ? l : (IReadOnlyList<CrewMember>)Array.Empty<CrewMember>();
            public VoyageVerdict SignOn(string ownerId, CrewMember member) => default;
            public VoyageVerdict SignOnPlayer(string ownerId, string playerId)
            {
                On[ownerId] = new List<CrewMember> { CrewMember.Player(playerId, "role.deckhand") };
                return default;
            }
            public bool SignOff(string memberId) { On.Clear(); return true; }
            public bool TryGetBoatOwner(string memberId, out string ownerId) { ownerId = null; return false; }
            public bool TryGetRole(string memberId, out string roleId) { roleId = null; return false; }
        }

        private Roster _crew;

        public static IEnumerable<NpcPotDayDef> Boats()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:NpcPotDayDef", new[] { "Assets/_Project/Data" }))
                yield return AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Boarding.Reset();
            GameServices.CrewAboard = _crew = new Roster();
        }

        [TearDown]
        public void TearDown() { Boarding.Reset(); GameServices.Reset(); }

        private static BoardingAsk Lies(NpcPotDayDef boat, string keeper, double minutesLeft = 300, bool atBerth = true, bool forWork = true)
            => new BoardingAsk(boat.OwnerId, keeper, atBerth, minutesLeft, forWork);

        private static void Know(string keeper, int strength)
        {
            var people = new RelationshipService(() => Array.Empty<RelationshipTieDef>());
            people.Restore(new[] { new RelationshipPairState(RelationshipGraph.PlayerId, keeper, strength) });
            GameServices.Relationships = people;
        }

        [Test]
        public void TheAssetSaysFriend_ThirtyAndTen_AndTheThreeLines()
        {
            BoardingRulesDef r = Resources.Load<BoardingRulesDef>(Boarding.ResourceName);
            Assert.IsNotNull(r);
            Assert.AreEqual(RelationshipStage.Friend, r.BoardsFrom);
            Assert.AreEqual(30f, r.ClosesGameMinutes);
            Assert.AreEqual(10f, r.AshoreGameMinutes);
            Assert.AreEqual("Maybe when we know each other better.", r.NotFriends);
            Assert.AreEqual("We're about to head out. Another time!", r.LeavingSoon);
            Assert.AreEqual("We're heading out soon. Time to hop off!", r.HopOff);
        }

        [TestCase(0, BoardingAnswer.NotFriends)]
        [TestCase(10, BoardingAnswer.NotFriends)]
        [TestCase(34, BoardingAnswer.NotFriends)]
        [TestCase(35, BoardingAnswer.Yes)]
        [TestCase(70, BoardingAnswer.Yes)]
        public void AFriendOfHerKeeper_MayBoard_AndNobodyLess(int strength, BoardingAnswer expected)
        {
            Know("npc.keeper", strength);
            foreach (NpcPotDayDef boat in Boats()) Assert.AreEqual(expected, Boarding.Ask(Lies(boat, "npc.keeper"), Him), boat.Id);
        }

        [Test]
        public void HerHand_MayBoard_StrangerOrNot_AndStopsWhenTheJobDoes([ValueSource(nameof(Boats))] NpcPotDayDef boat)
        {
            Assert.AreEqual(BoardingAnswer.NotFriends, Boarding.Ask(Lies(boat, boat.PersonId), Him));
            _crew.SignOnPlayer(boat.OwnerId, Him);
            Assert.AreEqual(BoardingAnswer.Yes, Boarding.Ask(Lies(boat, boat.PersonId), Him));
            Assert.AreEqual(BoardingAnswer.Yes, Boarding.Ask(Lies(boat, boat.PersonId, 1), Him), "right up to her leaving");
            foreach (NpcPotDayDef other in Boats())
                if (other != boat) Assert.AreEqual(BoardingAnswer.NotFriends, Boarding.Ask(Lies(other, other.PersonId), Him), "not " + other.Id);
            _crew.SignOff(Him);
            Assert.AreEqual(BoardingAnswer.NotFriends, Boarding.Ask(Lies(boat, boat.PersonId), Him));
        }

        [Test]
        public void AGuest_MayBoard_WhileHeIsInvited_AndSailsOnlyWhenAskedAlong([ValueSource(nameof(Boats))] NpcPotDayDef boat)
        {
            Boarding.Invite(boat.OwnerId, Him, sailsToo: false);
            Assert.AreEqual(BoardingAnswer.Yes, Boarding.Ask(Lies(boat, ""), Him));
            Assert.AreEqual(BoardingAnswer.LeavingSoon, Boarding.Ask(Lies(boat, "", 30), Him));
            Assert.IsFalse(Boarding.SailsWithHer(boat.OwnerId, Him));
            Boarding.Invite(boat.OwnerId, Him, sailsToo: true);
            Assert.IsTrue(Boarding.SailsWithHer(boat.OwnerId, Him));
            Assert.AreEqual(BoardingAnswer.Yes, Boarding.Ask(Lies(boat, "", 5), Him));
            Boarding.EndInvitation(boat.OwnerId, Him);
            Assert.AreEqual(BoardingAnswer.NotFriends, Boarding.Ask(Lies(boat, ""), Him));
        }

        [Test]
        public void BeforeSheLeaves_NobodyButHerCrewBoards_FriendOrNot()
        {
            Know("npc.keeper", 70);
            foreach (NpcPotDayDef boat in Boats())
            {
                Assert.AreEqual(BoardingAnswer.Yes, Boarding.Ask(Lies(boat, "npc.keeper", 30.1), Him));
                Assert.AreEqual(BoardingAnswer.LeavingSoon, Boarding.Ask(Lies(boat, "npc.keeper", 30), Him));
                _crew.SignOnPlayer(boat.OwnerId, Him);
                Assert.AreEqual(BoardingAnswer.LeavingSoon, Boarding.Ask(Lies(boat, "npc.keeper", 20, forWork: false), Him),
                                "off to her mooring: no hand goes with her");
                _crew.SignOff(Him);
            }
        }

        [Test]
        public void UnderWay_NobodyBoards_AndNothingIsSaid()
        {
            Know("npc.keeper", 70);
            foreach (NpcPotDayDef boat in Boats())
            {
                _crew.SignOnPlayer(boat.OwnerId, Him);
                Assert.AreEqual(BoardingAnswer.NotAtBerth, Boarding.Ask(Lies(boat, "npc.keeper", atBerth: false), Him));
            }
            Assert.IsNull(Boarding.LineFor(BoardingAnswer.NotAtBerth));
            Assert.IsNull(Boarding.LineFor(BoardingAnswer.Yes));
        }

        [Test]
        public void TwoPlayers_AreAskedOneByOne()
        {
            foreach (NpcPotDayDef boat in Boats())
            {
                _crew.SignOnPlayer(boat.OwnerId, Him);
                Assert.IsTrue(Boarding.SailsWithHer(boat.OwnerId, Him));
                Assert.IsFalse(Boarding.SailsWithHer(boat.OwnerId, Other), boat.Id);
                Assert.AreEqual(BoardingAnswer.NotFriends, Boarding.Ask(Lies(boat, ""), Other));
            }
        }

        [Test]
        public void HerNextLeaving_IsTheMomentSheGoes_OnEveryDay([ValueSource(nameof(Boats))] NpcPotDayDef boat)
        {
            int leavings = 0;
            for (int d = 0; d < 7; d++)
            {
                NpcPotDay day = NpcPotDay.Build(boat, 4242, d, Day);
                double t = d * Day;
                while (true)
                {
                    double next = day.NextLeavesBerth(t, out bool forWork);
                    if (double.IsInfinity(next)) break;
                    leavings++;
                    Assert.AreEqual(NpcPotBoatStage.AtBerth, day.PoseAt(next - 0.05).Stage, $"{boat.Id} day {d}: at her berth till {next}");
                    NpcPotBoatStage after = day.PoseAt(next + 0.5).Stage;
                    Assert.AreNotEqual(NpcPotBoatStage.AtBerth, after, $"{boat.Id} day {d}: gone after {next}");
                    Assert.AreEqual(!forWork, after == NpcPotBoatStage.Harbour && day.ReturnSeconds <= next, $"{boat.Id} day {d}: work or mooring at {next}");
                    t = next;
                }
            }
            Assert.Greater(leavings, 0, "she does leave");
        }

        // ---- where he is stood -------------------------------------------------------------------------

        [Test]
        public void TheQuay_HerLandingFirst_ThenTheNearestFreeSpot_NeverABadOne()
        {
            var landing = new Vector2(10f, 5f);
            Assert.IsTrue(QuaySpot.TryFind(landing, 6f, _ => true, out Vector2 spot));
            Assert.AreEqual(landing, spot);

            bool Quay(Vector2 p) => p.y >= 5f && (p - landing).magnitude > 1f;   // water south, somebody on the landing
            Assert.IsTrue(QuaySpot.TryFind(landing, 6f, Quay, out spot));
            Assert.IsTrue(Quay(spot));
            Assert.Less((spot - landing).magnitude, 1.3f, "the nearest");

            Assert.IsFalse(QuaySpot.TryFind(landing, 6f, _ => false, out spot));
            Assert.AreEqual(landing, spot, "nothing free: her own planks");
        }

        private sealed class Sea : IEnvironmentService
        {
            public float Level;
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        private sealed class Shore : ITidalTerrain { public float ElevationAt(Vector2 p) => p.x < 0f ? -3f : 3f; }   // quay east of 0, bed west

        [Test]
        public void InTheWorld_NeverInWater_NorOnTheBedBelow_NorOnAnother_AtHighAndLowTide()
        {
            GameServices.TidalTerrain = new Shore();
            var sea = new Sea();
            GameServices.Environment = sea;
            var landing = new Vector2(0.1f, 0f);
            var somebody = new GameObject("Somebody", typeof(CircleCollider2D));
            try
            {
                somebody.GetComponent<CircleCollider2D>().radius = 0.25f;
                somebody.transform.position = landing;
                Physics2D.SyncTransforms();
                foreach (float level in new[] { 1.5f, 0f, -4f })   // at -4 the bed beside the quay is dry
                {
                    sea.Level = level;
                    Assert.IsFalse(QuaySpot.IsGood(landing, landing, null), "somebody stands there");
                    Assert.IsFalse(QuaySpot.IsGood(new Vector2(-1f, 0f), landing, null), $"level {level}: below the quay");
                    Assert.IsTrue(QuaySpot.TryFind(landing, 6f, at => QuaySpot.IsGood(at, landing, null), out Vector2 spot));
                    Assert.GreaterOrEqual(spot.x, 0f, $"level {level}: on the quay");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(somebody); }
        }
    }
}
