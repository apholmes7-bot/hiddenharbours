using System.Collections.Generic;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Deckhand slice S2: signing on to a skipper's boat by the owner's id (<see cref="CrewAboard"/>), the
    /// three hand signals, and the GameServices wiring. Hand-built roster, owners and share Def so each
    /// rule is pinned on its own; the shipped Def is checked in <see cref="HandShareContentValidationTests"/>.
    /// </summary>
    public class CrewAboardTests
    {
        private const string Skipper = "role.skipper";
        private const string Deckhand = "role.deckhand";
        private const string Owner = "owner.test_skipper";
        private const string OwnerHull = "boat.test_lobster";
        private const string OwnHull = "boat.test_punt";
        private const string Player = "player.test";

        private sealed class FakeOwners : IBoatOwnerHulls
        {
            public readonly Dictionary<string, string> Hulls = new Dictionary<string, string>();
            public bool TryGetHull(string ownerId, out string hullId)
            {
                hullId = null;
                return ownerId != null && Hulls.TryGetValue(ownerId, out hullId);
            }
        }

        private CrewRoster _roster;
        private FakeOwners _owners;
        private HandShareDef _share;
        private CrewAboard _aboard;
        private readonly List<HandSignedOn> _signedOn = new List<HandSignedOn>();

        private void OnSignedOn(HandSignedOn e) => _signedOn.Add(e);

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            var roles = StaffRoleBook.FromPairs(new[]
            {
                (Skipper, new[] { StaffRoleBook.HelmTask }, new string[0]),
                (Deckhand, new[] { "task.haul_pots" }, new string[0]),
            });
            var catalog = new VoyageSpecCatalog(new[]
            {
                new VoyageSpec(OwnerHull, 2, 2, TripKind.Overnight, new[] { 1, 1, 1, 1 }, null),
                new VoyageSpec(OwnHull, 1, 0, TripKind.Day, new[] { 1, 1, 1, 1 }, null),
            });
            _roster = new CrewRoster(() => catalog, () => roles, () => CrewPolicy.Default);
            _owners = new FakeOwners();
            _owners.Hulls[Owner] = OwnerHull;
            _share = ScriptableObject.CreateInstance<HandShareDef>();
            _share.Id = "handshare.test";
            _share.HandRoleId = Deckhand;
            _aboard = new CrewAboard(() => _roster, () => _owners, () => _share);
            _signedOn.Clear();
            EventBus.Subscribe<HandSignedOn>(OnSignedOn);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<HandSignedOn>(OnSignedOn);
            Object.DestroyImmediate(_share);
            GameServices.Reset();
        }

        [Test]
        public void SignOnPlayer_PutsThePlayerOnTheOwnersHull_AsDeckhand()
        {
            VoyageVerdict v = _aboard.SignOnPlayer(Owner, Player);
            Assert.That(v.Allowed, Is.True, v.ToString());
            Assert.That(_roster.HullOf(Owner), Is.EqualTo(OwnerHull), "the owner id is the roster's boat key");
            IReadOnlyList<CrewMember> aboard = _aboard.Aboard(Owner);
            Assert.That(aboard.Count, Is.EqualTo(1));
            Assert.That(aboard[0].MemberId, Is.EqualTo(Player));
            Assert.That(aboard[0].Kind, Is.EqualTo(CrewMemberKind.Player));
            Assert.That(aboard[0].RoleId, Is.EqualTo(Deckhand));
        }

        [Test]
        public void SignOn_RaisesHandSignedOn_Once_WithItsFields()
        {
            _aboard.SignOnPlayer(Owner, Player);
            Assert.That(_signedOn.Count, Is.EqualTo(1));
            HandSignedOn e = _signedOn[0];
            Assert.That(e.SkipperId, Is.EqualTo(Owner));
            Assert.That(e.HullId, Is.EqualTo(OwnerHull));
            Assert.That(e.MemberId, Is.EqualTo(Player));
            Assert.That(e.RoleId, Is.EqualTo(Deckhand));
            Assert.That(e.IsPlayer, Is.True);

            _aboard.SignOn(Owner, CrewMember.Hand("npc.hand", Deckhand));
            Assert.That(_signedOn.Count, Is.EqualTo(2));
            Assert.That(_signedOn[1].IsPlayer, Is.False);
        }

        [Test]
        public void SignOn_RefusesABlankOrUnknownOwner_AndRaisesNothing()
        {
            Assert.That(_aboard.SignOnPlayer("", Player).Reason, Is.EqualTo(VoyageRefusal.InvalidBoat));
            VoyageVerdict unknown = _aboard.SignOnPlayer("owner.nobody", Player);
            Assert.That(unknown.Reason, Is.EqualTo(VoyageRefusal.UnknownBoatOwner));
            Assert.That(unknown.Detail, Is.EqualTo("owner.nobody"));
            Assert.That(_signedOn, Is.Empty);
            Assert.That(_roster.TryGetBoatOf(Player, out _), Is.False);
        }

        [Test]
        public void SignOnPlayer_WithNoShareDef_IsRefusedAsUnknownRole()
        {
            var bare = new CrewAboard(() => _roster, () => _owners, () => null);
            Assert.That(bare.SignOnPlayer(Owner, Player).Reason, Is.EqualTo(VoyageRefusal.UnknownRole));
            Assert.That(_signedOn, Is.Empty);
        }

        [Test]
        public void SignOnPlayer_NeedsTheActingPlayersId_AndKeepsTwoPlayersApart()
        {
            Assert.That(_aboard.SignOnPlayer(Owner, "").Reason, Is.EqualTo(VoyageRefusal.InvalidMember));
            Assert.That(_aboard.SignOnPlayer(Owner, null).Reason, Is.EqualTo(VoyageRefusal.InvalidMember));
            Assert.That(_aboard.SignOnPlayer(Owner, "player.one").Allowed, Is.True);
            Assert.That(_aboard.SignOnPlayer(Owner, "player.two").Allowed, Is.True);
            Assert.That(_aboard.Aboard(Owner).Count, Is.EqualTo(2), "two players aboard are two people");
        }

        [Test]
        public void SignOn_KeepsTheRostersCrewSlotLimit()
        {
            Assert.That(_aboard.SignOn(Owner, CrewMember.Hand("npc.skipper", Skipper)).Allowed, Is.True);
            Assert.That(_aboard.SignOnPlayer(Owner, Player).Allowed, Is.True);
            VoyageVerdict full = _aboard.SignOn(Owner, CrewMember.Hand("npc.second", Deckhand));
            Assert.That(full.Reason, Is.EqualTo(VoyageRefusal.OverCrewSlots));
            Assert.That(_signedOn.Count, Is.EqualTo(2), "a refused sign-on raises nothing");
        }

        [Test]
        public void APlayerOnHisOwnBoat_MustLeaveIt_BeforeHeSignsOn()
        {
            Assert.That(_roster.TryBoard("fleet.own", OwnHull, CrewMember.Player(Player, Skipper)).Allowed, Is.True);
            VoyageVerdict twice = _aboard.SignOnPlayer(Owner, Player);
            Assert.That(twice.Reason, Is.EqualTo(VoyageRefusal.AlreadyAboard));
            Assert.That(_aboard.TryGetBoatOwner(Player, out _), Is.False, "his own boat is not an owner's");
            Assert.That(_aboard.SignOff(Player), Is.False, "SignOff never takes him off his own boat");
            Assert.That(_roster.TryGetBoatOf(Player, out string key), Is.True);
            Assert.That(key, Is.EqualTo("fleet.own"));

            Assert.That(_roster.Leave(Player), Is.True);
            Assert.That(_aboard.SignOnPlayer(Owner, Player).Allowed, Is.True);
        }

        [Test]
        public void WhoIsAboard_AndInWhichRole_AreReadFromTheRoster()
        {
            _aboard.SignOn(Owner, CrewMember.Hand("npc.skipper", Skipper));
            _aboard.SignOnPlayer(Owner, Player);
            Assert.That(_aboard.TryGetBoatOwner(Player, out string owner), Is.True);
            Assert.That(owner, Is.EqualTo(Owner));
            Assert.That(_aboard.TryGetRole(Player, out string role), Is.True);
            Assert.That(role, Is.EqualTo(Deckhand));
            Assert.That(_aboard.TryGetRole("npc.skipper", out string skipperRole), Is.True);
            Assert.That(skipperRole, Is.EqualTo(Skipper));
            Assert.That(_aboard.TryGetRole("npc.nobody", out _), Is.False);
            Assert.That(_aboard.Aboard("owner.nobody"), Is.Empty);
            Assert.That(_aboard.Aboard(null), Is.Empty);

            Assert.That(_aboard.Aboard(Owner)[0].MemberId, Is.EqualTo("npc.skipper"), "boarding order");
        }

        [Test]
        public void SignOff_TakesTheHandOff_AndFreesTheSlot()
        {
            _aboard.SignOnPlayer(Owner, Player);
            Assert.That(_aboard.SignOff(Player), Is.True);
            Assert.That(_aboard.SignOff(Player), Is.False);
            Assert.That(_aboard.TryGetBoatOwner(Player, out _), Is.False);
            Assert.That(_aboard.Aboard(Owner), Is.Empty);
            Assert.That(_aboard.SignOnPlayer(Owner, Player).Allowed, Is.True, "he may sign on again");
        }

        [Test]
        public void TheSameCalls_GiveTheSameRoster_InAnyRun()
        {
            string Run()
            {
                var roles = StaffRoleBook.FromPairs(new[]
                {
                    (Skipper, new[] { StaffRoleBook.HelmTask }, new string[0]),
                    (Deckhand, new string[0], new string[0]),
                });
                var catalog = new VoyageSpecCatalog(new[] { new VoyageSpec(OwnerHull, 2, 2, TripKind.Overnight, null, null) });
                var roster = new CrewRoster(() => catalog, () => roles, () => CrewPolicy.Default);
                var aboard = new CrewAboard(() => roster, () => _owners, () => _share);
                aboard.SignOn(Owner, CrewMember.Hand("npc.skipper", Skipper));
                aboard.SignOnPlayer(Owner, Player);
                return string.Join("|", aboard.Aboard(Owner));
            }
            Assert.That(Run(), Is.EqualTo(Run()));
        }

        [Test]
        public void HandDayPaid_AndHandMissedMuster_CarryTheirFields_ThroughTheBus()
        {
            HandDayPaid paid = default;
            HandMissedMuster missed = default;
            void OnPaid(HandDayPaid e) => paid = e;
            void OnMissed(HandMissedMuster e) => missed = e;
            EventBus.Subscribe<HandDayPaid>(OnPaid);
            EventBus.Subscribe<HandMissedMuster>(OnMissed);
            try
            {
                EventBus.Publish(new HandDayPaid(Owner, Player, 840, 15f, 126));
                EventBus.Publish(new HandMissedMuster(Owner, Player, 12, Season.HighSummer, 1));
            }
            finally
            {
                EventBus.Unsubscribe<HandDayPaid>(OnPaid);
                EventBus.Unsubscribe<HandMissedMuster>(OnMissed);
            }
            Assert.That(paid.SkipperId, Is.EqualTo(Owner));
            Assert.That(paid.MemberId, Is.EqualTo(Player));
            Assert.That(paid.LandedValue, Is.EqualTo(840));
            Assert.That(paid.SharePercent, Is.EqualTo(15f));
            Assert.That(paid.Amount, Is.EqualTo(126));
            Assert.That(missed.SkipperId, Is.EqualTo(Owner));
            Assert.That(missed.MemberId, Is.EqualTo(Player));
            Assert.That(missed.DayOfSeason, Is.EqualTo(12));
            Assert.That(missed.Season, Is.EqualTo(Season.HighSummer));
            Assert.That(missed.Year, Is.EqualTo(1));
        }

        [Test]
        public void GameServices_CrewAboardIsNeverNull_OwnersDefaultToEmpty_AndResetClears()
        {
            Assert.That(GameServices.CrewAboard, Is.Not.Null);
            Assert.That(GameServices.BoatOwnerHulls, Is.SameAs(EmptyBoatOwnerHulls.Instance));
            Assert.That(GameServices.CrewAboard.SignOnPlayer(Owner, Player).Reason, Is.EqualTo(VoyageRefusal.UnknownBoatOwner),
                "with no owner registered nobody can sign on, never guessed");

            GameServices.BoatOwnerHulls = _owners;
            GameServices.CrewAboard = _aboard;
            GameServices.HandShare = _share;
            Assert.That(GameServices.BoatOwnerHulls, Is.SameAs(_owners));
            Assert.That(GameServices.CrewAboard, Is.SameAs(_aboard));
            Assert.That(GameServices.HandShare, Is.SameAs(_share));

            GameServices.Reset();
            Assert.That(GameServices.BoatOwnerHulls, Is.SameAs(EmptyBoatOwnerHulls.Instance));
            Assert.That(GameServices.CrewAboard, Is.Not.SameAs(_aboard));
            Assert.That(GameServices.HandShare, Is.Not.SameAs(_share));
        }

        [Test]
        public void TheLiveSeam_ReadsTheLiveServices()
        {
            GameServices.Crew = _roster;
            GameServices.BoatOwnerHulls = _owners;
            GameServices.HandShare = _share;
            Assert.That(GameServices.CrewAboard.SignOnPlayer(Owner, Player).Allowed, Is.True);
            Assert.That(GameServices.Crew.HullOf(Owner), Is.EqualTo(OwnerHull));
        }
    }
}
