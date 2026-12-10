using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The player's own pot stacks: the ledger (stack, take, one trap per stack, every pot in one place), the deck's
    /// packer limit, the licence cap, and the weight the deck stack publishes to the boat's load ledger.
    /// </summary>
    public sealed class PlayerPotStacksTests
    {
        private const string Lobster = "trap.lobster";
        private const string Crab = "trap.crab";
        private const string Me = "player.local";
        private const string DefPath = "Assets/_Project/Data/Resources/Catalog/Traps/PlayerPotStacks.asset";
        private const string PotPath = "Assets/_Project/Data/Resources/Catalog/Boats/LobsterPotStack.asset";
        private const string TrapPath = "Assets/_Project/Data/Traps/LobsterTrap.asset";

        private GameObject _boat;
        private GameObject _him;

        [TearDown]
        public void TearDown()
        {
            if (_boat != null) Object.DestroyImmediate(_boat);
            if (_him != null) Object.DestroyImmediate(_him);
            PlayerPotStacks.State.Seed(null);
        }

        // ---- the ledger ---------------------------------------------------------------------------------

        [Test]
        public void APotTakenOffOneStack_IsInHisHands_ThenOnTheOther_AndNoPotIsEverMadeOrLost()
        {
            var s = new PotStacksState();
            s.Seed(new[] { new PotStackRecord("wharf", Lobster, 5) });
            Assert.AreEqual(5, s.HeldPots);
            Assert.AreEqual(PotStackRefusal.None, s.TryTake("wharf", Me, out string trap));
            Assert.AreEqual(Lobster, trap);
            Assert.AreEqual(4, s.CountAt("wharf"));
            Assert.AreEqual(1, s.Carried);
            Assert.AreEqual(5, s.HeldPots, "in his hands, still his");
            Assert.AreEqual(PotStackRefusal.None, s.TryStack("deck", 10, Me));
            Assert.AreEqual(1, s.CountAt("deck"));
            Assert.AreEqual(0, s.Carried);
            Assert.AreEqual(5, s.HeldPots);
            Assert.AreEqual(PotStackRefusal.NothingCarried, s.TryStack("deck", 10, Me), "nothing in hand to stack");
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(PotStackRefusal.None, s.TryTake("wharf", Me, out _));
                Assert.AreEqual(PotStackRefusal.None, s.TryStack("deck", 10, Me));
            }
            Assert.AreEqual(PotStackRefusal.Empty, s.TryTake("wharf", Me, out _));
            Assert.AreEqual(5, s.CountAt("deck"));
            Assert.AreEqual("", s.TrapAt("wharf"), "an empty spot holds no kind");
        }

        [Test]
        public void AStackHoldsOneKindOfTrap()
        {
            var s = new PotStacksState();
            s.Seed(new[] { new PotStackRecord("wharf", Lobster, 2), new PotStackRecord("shed", Crab, 1) });
            Assert.AreEqual(PotStackRefusal.None, s.TryTake("shed", Me, out _));
            Assert.AreEqual(PotStackRefusal.OtherTrap, s.TryStack("wharf", 40, Me));
            Assert.AreEqual(1, s.Carried, "refused: still in his hands");
            Assert.AreEqual(PotStackRefusal.None, s.TryStack("deck", 40, Me));
            Assert.AreEqual(Crab, s.TrapAt("deck"));
        }

        [Test]
        public void TheStateIsAPlainRecordList_ThatSeedsBackToTheSameStacks()
        {
            var s = new PotStacksState();
            s.Seed(new[] { new PotStackRecord("wharf", Lobster, 7), new PotStackRecord("wharf", Lobster, 3),
                           new PotStackRecord("deck", Lobster, 0), new PotStackRecord("", Lobster, 4) });
            Assert.AreEqual(10, s.CountAt("wharf"), "two rows for one spot merge");
            PotStackRecord[] snap = s.Snapshot();
            Assert.AreEqual(1, snap.Length, "empty and nameless rows are not kept");
            string json = JsonUtility.ToJson(new Wrapper { Rows = snap });
            var back = new PotStacksState();
            back.Seed(JsonUtility.FromJson<Wrapper>(json).Rows);
            Assert.AreEqual(10, back.CountAt("wharf"));
            Assert.AreEqual(Lobster, back.TrapAt("wharf"));
        }

        [System.Serializable]
        private sealed class Wrapper { public PotStackRecord[] Rows; }

        [Test]
        public void BringingAPotOut_NeedsOneInTheLocker_TheSameTrap_AndRoom()
        {
            var s = new PotStacksState();
            s.Seed(new[] { new PotStackRecord("shed", Crab, 1), new PotStackRecord("wharf", Lobster, 3) });
            Assert.AreEqual(PotStackRefusal.NoneInLocker, s.TryBringOut("wharf", Lobster, 40, 0, 3, 40), "none left in the locker");
            Assert.AreEqual(PotStackRefusal.OtherTrap, s.TryBringOut("shed", Lobster, 40, 2, 3, 40), "the crab stack takes no lobster pot");
            Assert.AreEqual(PotStackRefusal.SpotFull, s.TryBringOut("wharf", Lobster, 3, 2, 3, 40), "the spot is full");
            Assert.AreEqual(PotStackRefusal.NoSpot, s.TryBringOut("", Lobster, 40, 2, 3, 40));
            Assert.AreEqual(3, s.CountAt("wharf"), "every refusal changed nothing");
            Assert.AreEqual(PotStackRefusal.None, s.TryBringOut("wharf", Lobster, 40, 2, 3, 40));
            Assert.AreEqual(4, s.CountAt("wharf"));
        }

        [Test]
        public void TheDeckSpotId_HasOneDefault()
        {
            Assert.AreEqual("spot.player_deck", PlayerPotStacksDef.DefaultDeckSpotId);
            Assert.AreEqual("spot.player_deck.boat.x", PlayerPotStacks.DeckSpotOf(null, "boat.x"));
            var def = AssetDatabase.LoadAssetAtPath<PlayerPotStacksDef>(DefPath);
            Assert.AreEqual(PlayerPotStacksDef.DefaultDeckSpotId, def.DeckSpotId, "the shipped data uses the default");
        }

        // ---- the licence cap ----------------------------------------------------------------------------

        [Test]
        public void TheLicenceTiers_Are40_80_120_AndBringingAPotOutIsRefusedAtTheCap()
        {
            var def = AssetDatabase.LoadAssetAtPath<PlayerPotStacksDef>(DefPath);
            Assert.IsNotNull(def, DefPath);
            CollectionAssert.AreEqual(new[] { 40, 80, 120 }, def.LicenceTierPots);
            var tiered = ScriptableObject.CreateInstance<PlayerPotStacksDef>();
            try
            {
                foreach (int tier in new[] { 0, 1, 2 })
                {
                    tiered.LicenceTier = tier;
                    int cap = tiered.LicenceCap;
                    Assert.AreEqual(new[] { 40, 80, 120 }[tier], cap);
                    var s = new PotStacksState();
                    s.Seed(new[] { new PotStackRecord("wharf", Lobster, cap - 1) });
                    // He owns cap + 5: cap - 1 are out of the locker (on the stack), 6 are in it.
                    Assert.AreEqual(PotStackRefusal.None, s.TryBringOut("wharf", Lobster, 999, 6, cap - 1, cap),
                                    "the last pot the licence allows out of the locker");
                    Assert.AreEqual(cap, s.CountAt("wharf"));
                    Assert.AreEqual(PotStackRefusal.LicenceCap, s.TryBringOut("wharf", Lobster, 999, 5, cap, cap), $"tier {tier}: one over");
                    Assert.AreEqual(cap, s.CountAt("wharf"), "refused: nothing moved");
                    Assert.AreEqual(PotStackRefusal.None, s.TryTake("wharf", Me, out _), "moving his own pots is never capped");
                    Assert.AreEqual(PotStackRefusal.None, s.TryStack("deck", 999, Me));
                }
                tiered.LicenceTier = 9;
                Assert.AreEqual(120, tiered.LicenceCap, "past the top tier reads the top tier");
            }
            finally { Object.DestroyImmediate(tiered); }
        }

        // ---- his pot in his arms ------------------------------------------------------------------------

        [Test]
        public void HisPot_CannotBePutDownOrStowedLoose_SoTakePutDownTakeNeverRaisesHisCarriedCount()
        {
            _him = new GameObject("Him");
            _him.AddComponent<Rigidbody2D>().gravityScale = 0f;
            _him.AddComponent<PlayerWalkController>();
            CarryHands hands = _him.AddComponent<CarryHands>();
            PotStackHands pots = _him.AddComponent<PotStackHands>();
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord("wharf", Lobster, 3) });
            var wharf = new Spot("wharf", 3);

            Assert.AreEqual(PotStackRefusal.None, pots.TryTakeOne(wharf));
            CarriableTrap pot = pots.Carried;
            Assert.IsNotNull(pot, "in both arms");
            string key = pots.CarrierKey;
            Assert.AreEqual(CarryRefusal.GoesOnAStack, hands.TryPlace(pot), "no loose put-down ashore");
            Assert.AreEqual(CarryRefusal.GoesOnAStack, hands.TryPlace(pot, true), "nor on a deck");
            Assert.IsFalse(hands.TryStowInto(pot, _him.transform), "nor into a rack or holder");
            Assert.AreSame(pot, pots.Carried, "still in his arms");
            Assert.AreNotEqual(PotStackRefusal.None, pots.TryTakeOne(wharf), "his arms are full: no second pot");
            Assert.AreEqual(1, PlayerPotStacks.State.CarriedBy(key).Count, "take, put-down, take: still one");
            Assert.AreEqual(2, PlayerPotStacks.State.CountAt("wharf"), "and the stack gave up only one");
            Assert.AreEqual(3, PlayerPotStacks.State.HeldPots, "no pot made or lost");
        }

        // ---- the deck: packer limit and weight ----------------------------------------------------------

        [Test]
        public void HisDeckHoldsWhatItsPackerColumnsHold_AndNoMore()
        {
            PlayerDeckPotStack deck = Deck(out PotStackDef pot, out BoatDeckDef deckDef, out _, out _);
            int expected = DeckPotPacker.Capacity(DeckPotPacker.Pack(deckDef, pot.StowageFor(deckDef), pot));
            Assert.Greater(expected, 0);
            Assert.AreEqual(expected, deck.Capacity, $"{deckDef.name}: the packer's columns");
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord("wharf", Lobster, expected + 3) });
            var wharf = new Spot("wharf", expected + 3);
            for (int i = 0; i < expected; i++)
            {
                Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(wharf, Me, out _));
                Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryStack(deck, Me), $"pot {i + 1}");
            }
            Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(wharf, Me, out _));
            Assert.AreEqual(PotStackRefusal.SpotFull, PlayerPotStacks.TryStack(deck, Me), "the deck is full");
            Assert.AreEqual(expected, deck.PotsAboard);
            Assert.AreEqual(1, PlayerPotStacks.State.Carried);
        }

        [Test]
        public void EveryPotOnHisDeck_IsWeighedByTheBoat_AtItsTrapsOwnMass()
        {
            PlayerDeckPotStack deck = Deck(out _, out _, out TrapDef trap, out BoatLoadAboard ledger);
            BoatLoadEffect empty = ledger.Resolve();
            Assert.AreEqual(0f, empty.LoadKg);
            Assert.AreEqual(1f, empty.SpeedFactor, "an empty deck is the empty boat");
            Assert.AreEqual(0f, empty.SinkMeters);
            int cap = deck.Capacity;
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord("wharf", Lobster, cap) });
            var wharf = new Spot("wharf", cap);
            float lastSpeed = 1f, lastSink = 0f;
            for (int n = 1; n <= cap; n++)
            {
                PlayerPotStacks.TryTake(wharf, Me, out _);
                Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryStack(deck, Me));
                BoatLoadEffect e = ledger.Resolve();
                Assert.AreEqual(n * trap.MassKg, e.LoadKg, 1e-3f, $"{n} pots aboard");
                Assert.AreEqual(n, deck.PotsAboard);
                Assert.LessOrEqual(e.SpeedFactor, lastSpeed, "slower as he loads");
                Assert.GreaterOrEqual(e.SinkMeters, lastSink, "lower as he loads");
                lastSpeed = e.SpeedFactor;
                lastSink = e.SinkMeters;
            }
            Assert.Less(lastSpeed, 1f);
            Assert.Greater(lastSink, 0f);
            Debug.Log($"[pot-stacks] {deck.SpotId}: {cap} pots = {cap * trap.MassKg:0} kg, speed x{lastSpeed:0.000}, sink {lastSink:0.000} m");
            Assert.IsTrue(deck.MassIsAssumption == trap.MassIsAssumption);
        }

        private PlayerDeckPotStack Deck(out PotStackDef pot, out BoatDeckDef deckDef, out TrapDef trap, out BoatLoadAboard ledger)
        {
            pot = AssetDatabase.LoadAssetAtPath<PotStackDef>(PotPath);
            trap = AssetDatabase.LoadAssetAtPath<TrapDef>(TrapPath);
            Assert.IsNotNull(pot, PotPath);
            Assert.IsNotNull(trap, TrapPath);
            PotStackDef p = pot;
            BoatHullDef hull = AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(h => h != null && h.Visual != null && h.Visual.Deck != null && p.StowageFor(h.Visual.Deck) != null)
                .OrderBy(h => h.Id, System.StringComparer.Ordinal)
                .FirstOrDefault();
            Assert.IsNotNull(hull, "a hull whose deck has pot stowage");
            deckDef = hull.Visual.Deck;
            _boat = new GameObject("PlayerBoat");
            ledger = _boat.AddComponent<BoatLoadAboard>();
            ledger.SetHull(hull);
            var deck = _boat.AddComponent<PlayerDeckPotStack>();
            deck.Configure(PlayerPotStacks.DeckSpotOf(null, hull.Id), deckDef, hull, pot, trap.MassKg, trap.MassIsAssumption, 4f);
            PlayerPotStacks.State.Seed(null);
            return deck;
        }

        private sealed class Spot : IPotStackSpot
        {
            public Spot(string id, int capacity) { SpotId = id; Capacity = capacity; }
            public string SpotId { get; }
            public bool IsDeck => false;
            public int Capacity { get; }
            public Vector2 WorldPosition => Vector2.zero;
            public float ReachMeters => 1f;
            public bool IsLive => true;
        }
    }
}
