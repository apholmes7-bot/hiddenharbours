using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;
using Key = UnityEngine.InputSystem.Key;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>What he works at with his hands besides picking up and putting down: the seawater, his pot stack, the ice box, the stove, his dory.</summary>
    public partial class FishingAsANewPlayerPlayTests
    {
        private const string Lobster = "trap.lobster";

        private static CatchItem AClam() =>
            new CatchItem("fish.soft_shell_clam", "Soft-shell clam", FishCategory.Shellfish, 0.05f, 1, 0.3f, 1f, default);

        /// <summary>Clams kept in seawater, and the water tipped out: nothing changes before his hand is at the barrel.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_AtTheSeawater()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            WetBucketPoint water = Object.FindFirstObjectByType<WetBucketPoint>();
            Assert.IsNotNull(water);
            var belt = (ClamBucket)GameServices.PlayerHold;
            belt.Clear();
            Assert.IsTrue(belt.TryAdd(AClam()));
            var acts = _hands.GetComponent<PlayerHandActs>();
            yield return StandAt(water.WorldPosition + new Vector2(0.9f, -0.9f));
            FilmClose("seawater");
            for (int i = 0; i < 2; i++)
            {
                StorageMode was = belt.Items[0].Freshness.Mode;
                Assert.AreEqual(water.Id, InteractVerb.CurrentCandidateId);
                yield return Tap(Key.E);
                Assert.IsTrue(acts.IsReaching, "his hand goes to it");
                float nearest = float.MaxValue;
                for (int f = 0; f < 90 && acts.IsReaching; f++)
                {
                    bool met = acts.Run.Now == HandActRun.Stage.Rising;
                    Assert.AreEqual(met, belt.Items[0].Freshness.Mode != was, "at contact, not before");
                    nearest = Mathf.Min(nearest, Vector2.Distance(_player.position, water.WorldPosition));
                    yield return null;
                }
                Say($"at the seawater: he stood {nearest:0.00} m from the middle of it");
                Assert.AreNotEqual(was, belt.Items[0].Freshness.Mode);
                yield return Frames(15);
            }
            StopFilm();
        }

        /// <summary>His pots on the wharf: off the stack into both arms, and back onto it, low and at his chest.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_AtThePotStack()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            IPotStackSpot spot = PotStackSpots.ById("spot.stp_wharf_player");
            Assert.IsNotNull(spot);
            var stacks = _hands.GetComponent<PotStackHands>();
            Assert.IsNotNull(stacks, "the game gives him the hands that stack and take, though he outlives every scene");
            foreach (int count in new[] { 1, 3 })
            {
                PlayerPotStacks.State.Seed(new[] { new PotStackRecord(spot.SpotId, Lobster, count) });
                PlayerPotStacks.NotifyChanged();
                Assert.IsTrue(spot.TryPlace(count - 1, out Vector2 column, out Vector2 place, out _));
                // The key reaches from the middle of the spot; to the pot itself he steps.
                yield return StandAt(column + (spot.WorldPosition - column).normalized * 0.9f);
                Say($"the stack's middle {spot.WorldPosition}, reach {spot.ReachMeters}, the pot's column {column}, he stands at {(Vector2)_player.position}; offered {InteractVerb.CurrentCandidateId}");
                FilmClose("pots-" + count);
                yield return Frames(6);
                Assert.AreEqual(PotStackHands.TakeLabel, InteractOffer.Current.Label);
                yield return MovesThere(() => stacks.Carried, place, taking: true, $"the pot off a stack of {count}");
                Assert.AreEqual(count - 1, PlayerPotStacks.State.CountAt(spot.SpotId));
                Assert.IsNotNull(stacks.Carried);
                yield return Frames(15);
                Assert.AreEqual(PotStackHands.StackLabel, InteractOffer.Current.Label);
                yield return MovesThere(() => stacks.Carried, place, taking: false, $"the pot back onto {count - 1}");
                Assert.AreEqual(count, PlayerPotStacks.State.CountAt(spot.SpotId));
                Assert.IsNull(stacks.Carried);
                yield return Frames(15);
                StopFilm();
            }
        }

        // The key, and the thing followed from its place into his arms, or from them to its place.
        private IEnumerator MovesThere(System.Func<ICarriable> held, Vector2 place, bool taking, string what)
        {
            var acts = _hands.GetComponent<PlayerHandActs>();
            Vector2 was = default, last = default;
            bool had = false;
            float longest = 0f, atHandOver = float.NaN;
            int frames = 0;
            if (_runner == null) _runner = new GameObject("FilmRunner").AddComponent<FilmRunner>();
            _runner.Watch = () =>
            {
                ICarriable thing = held();
                bool has = thing != null && !(thing is Object o && o == null);
                if (has)
                {
                    Vector2 now = thing.Transform.position;
                    // Where it is drawn: its picture may be lifted off its own point.
                    foreach (Transform picture in thing.Transform) if (picture.gameObject.activeSelf) now = picture.position;
                    if (had && Vector2.Distance(now, was) > 0.15f) Say($"  frame {frames}: {was} to {now}, he is {acts.Run.Now}");
                    if (had) longest = Mathf.Max(longest, Vector2.Distance(now, was));
                    else if (taking && float.IsNaN(atHandOver)) atHandOver = Vector2.Distance(now, place);
                    was = last = now;
                    frames++;
                }
                else if (had && !taking) atHandOver = Vector2.Distance(last, place);
                had = has;
            };
            yield return Tap(Key.E);
            Assert.IsTrue(acts.IsReaching, what + ": he bends to it");
            for (int i = 0; i < 90 && acts.IsReaching; i++) yield return null;
            yield return Frames(12);
            _runner.Watch = null;
            Say($"  {what}: {atHandOver:0.00} m from its place when it changed hands, longest step {longest:0.00} m, {frames} frames in his arms; he is {Vector2.Distance(_player.position, place):0.00} m off");
            Assert.LessOrEqual(atHandOver, 0.12f, what + ": it left its place for another in one frame");
            Assert.LessOrEqual(longest, 0.25f, what + ": it jumped");   // his hands go down .22 m from one picture of the clip to the next
        }

        /// <summary>Aboard his dory: the lid off and on with his hand at it, and a fish lifted out into that hand.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_AtTheIceBox()
        {
            yield return Begin(onTheSlip: false);
            _close = CloseMeters;
            yield return BoardHer();
            HiddenHarbours.Boats.DeckIceBox box = _player.GetComponentInParent<HiddenHarbours.Boats.DeckIceBox>();
            Assert.IsNotNull(box);
            // It stands across her between the thwarts: he stands forward of it.
            Vector2 stands = box.GetComponent<HiddenHarbours.Boats.ShipHold>().Hull.DeckContainerOffset;
            // Beside the tiller the key means the tiller, so he stands forward of it.
            for (float ahead = 0.5f; ahead < 1.3f; ahead += 0.1f)
            {
                _player.GetComponent<DeckWalkController>().SnapToDeckLocal(stands + new Vector2(-0.25f, ahead));
                yield return Frames(20);
                if ((InteractOffer.Current.Label ?? "").Contains("ice box")) break;
            }
            Say($"the box {box.WorldPosition}, he {(Vector2)_player.position}, offered {InteractVerb.CurrentCandidateId}, {InteractOffer.Current.Label}");
            var hold = box.GetComponent<HiddenHarbours.Boats.ShipHold>();
            StringAssert.Contains("ice box", InteractOffer.Current.Label);
            FilmClose("ice-box");
            Vector2 there = _player.GetComponent<DeckWalkController>().DeckLocalPosition;
            for (int i = 0; i < 2; i++)   // on, and off again; a small step in the act must not bring him to the tiller
            {
                _player.GetComponent<DeckWalkController>().SnapToDeckLocal(there);
                yield return Frames(20);
                yield return AtContact(() => box.LidOn ? 1 : 0, "the lid");
            }
            Assert.IsFalse(box.LidOn);
            Assert.IsTrue(hold.TryAdd(ACod(1.6f)));
            _player.GetComponent<DeckWalkController>().SnapToDeckLocal(there);
            yield return Frames(20);
            yield return HoldForTheList();
            Assert.IsTrue(InteractChooser.IsOpen, "the list: " + InteractOffer.Current.Label);
            var acts = _hands.GetComponent<PlayerHandActs>();
            for (int i = 0; i < 4 && !InteractChooser.Rows[InteractChooser.Rows.Selected].Label.Contains("ashore"); i++) { yield return Tap(Key.DownArrow); yield return Frames(4); }
            yield return AtContact(() => hold.UsedUnits, "the fish out of it", () => acts.Run.Hand);
            Assert.AreEqual(0, hold.UsedUnits);
            var cod = (CarriableCatch)_hands.Slots.FirstOf(HandLoad.Catch);
            Assert.IsNotNull(cod, "in his hand");
            Assert.AreEqual(_reachedWith, _hands.Slots.SideOf(cod), "in the hand that went in for it");
            yield return Frames(15);
            StopFilm();
        }

        /// <summary>A cod fillet from his supplies into the pan.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_AtTheStove()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            var stove = Object.Instantiate(Asset<GameObject>("Assets/_Project/Prefabs/Props/Kitchen/Stove.prefab"),
                                           OpenLawn + Vector2.left * 6f, Quaternion.identity).GetComponentInChildren<CookingStationFixture>();
            stove.Configure(stove.Def, "station.seen");
            yield return StandAt(stove.WorldPosition + new Vector2(-0.3f, -0.85f));
            SupplyLocker.Add(_save.Current, "food.cod_fillet", 1);
            yield return Frames(20);
            Assert.AreEqual(stove.Id, InteractVerb.CurrentCandidateId);
            FilmClose("stove");
            yield return AtContact(() => GameServices.Cooking.IsCooking(stove.Id, out _) ? 1 : 0, "the fillet into the pan");
            Assert.IsTrue(GameServices.Cooking.IsCooking(stove.Id, out _));
            Assert.IsFalse(SupplyLocker.Has(_save.Current, "food.cod_fillet"), "and no longer among his supplies");
            yield return Frames(15);
            StopFilm();
        }

        /// <summary>The first job on his dory: he bends to her, and only then is it under way.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_AtTheMending()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            DoryMendingStation station = Object.FindFirstObjectByType<DoryMendingStation>(FindObjectsInactive.Include);
            Assert.IsNotNull(station);
            _save.Current.OwnedBoats.Add(station.Station.Mending.BoatId);
            station.Refresh();
            var bag = Asset<ShoppingBagDef>("Assets/_Project/Data/Resources/ShoppingBags/PaperShoppingBag.asset");
            foreach (var m in DoryMendingStation.NextJob(station.Station.Mending, _save).Materials)
                for (int i = 0; i < m.Count; i++)
                {
                    SupplyLocker.Add(_save.Current, m.ItemId, 1);
                    Assert.AreEqual(ShoppingBagRefusal.None, GameServices.BagHands.TryBag(bag, m.ItemId), m.ItemId);
                }
            foreach (Vector2 side in new[] { new Vector2(0f, -1f), new Vector2(1f, -0.4f), new Vector2(-1f, -0.4f), new Vector2(0f, 1f) })
            {
                yield return StandAt(station.WorldPosition + side);
                if (InteractVerb.CurrentCandidateId == station.Id) break;
            }
            Assert.AreEqual(station.Id, InteractVerb.CurrentCandidateId);
            FilmClose("mending");
            var acts = _hands.GetComponent<PlayerHandActs>();
            Hold(Key.E);
            yield return Frames(2);
            Hold(Key.E);
            Assert.IsTrue(acts.IsReaching, "he bends to her");
            for (int i = 0; i < 60 && acts.IsReaching; i++)
            {
                Assert.AreEqual(acts.Run.Now == HandActRun.Stage.Rising, station.IsWorking, "at contact, not before");
                yield return null;
            }
            yield return Frames(20);
            Assert.IsTrue(station.IsWorking, "the key still down, he works on: " + station.LastReason);
            Hold();
            yield return Frames(4);
            Assert.IsFalse(station.IsWorking);
            StopFilm();
        }

        private CarryHandSide _reachedWith;

        // The key, and what it changes: only when his hand is there.
        private IEnumerator AtContact(System.Func<int> state, string what, System.Func<CarryHandSide> hand = null)
        {
            var acts = _hands.GetComponent<PlayerHandActs>();
            int was = state();
            yield return Tap(Key.E);
            Assert.IsTrue(acts.IsReaching, what + ": his hand goes to it");
            if (hand != null) _reachedWith = hand();
            for (int i = 0; i < 90 && acts.IsReaching; i++)
            {
                Assert.AreEqual(acts.Run.Now == HandActRun.Stage.Rising, state() != was, what + ": at contact, not before");
                yield return null;
            }
            Assert.AreNotEqual(was, state(), what);
            Say($"  {what}: at contact; his feet {(Vector2)_player.position}");
            yield return Frames(12);
        }

        private CarriableFuelContainer ACan(float fill)
        {
            var go = new GameObject("FuelContainer");
            go.transform.position = (Vector2)_player.position;
            go.AddComponent<SpriteRenderer>();
            var level = go.AddComponent<FuelLevelPresenter>();
            level.Container = Asset<FuelContainerDef>("Assets/_Project/Data/FuelContainers/jerry_s20_gas.asset");
            level.Fill = fill;
            go.AddComponent<YSortSprite>();
            var can = go.AddComponent<CarriableFuelContainer>();
            can.Configure("fuel.seen");
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(can));
            return can;
        }

        /// <summary>His can over her filler: the petrol is hers when the can is there, and the can stays in his hand.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_TheCanAtHerTank()
        {
            yield return Begin(onTheSlip: false);
            _close = CloseMeters;
            yield return BoardHer();
            var boat = _player.GetComponentInParent<HiddenHarbours.Boats.BoatController>();
            boat.GetComponentInChildren<HiddenHarbours.Boats.DevBoatPicker>(true).Show(
                Asset<HiddenHarbours.Boats.BoatHullDef>("Assets/_Project/Data/Boats/DoryOutboard.asset"));
            var tank = boat.GetComponent<HiddenHarbours.Boats.BoatFuelTank>();
            tank.SetLitres(1f);
            CarriableFuelContainer can = ACan(0.5f);
            yield return Frames(30);
            Say($"her filler {tank.WorldPosition}, he {(Vector2)_player.position}, offered {InteractVerb.CurrentCandidateId}, {InteractOffer.Current.Label}");
            FilmClose("fuel-tank");
            yield return Frames(6);
            Assert.AreEqual(tank.Id, InteractVerb.CurrentCandidateId);
            yield return AtContact(() => Mathf.RoundToInt(tank.Litres * 10f), "the petrol", () => _hands.GetComponent<PlayerHandActs>().Run.Hand);
            Assert.AreEqual(_reachedWith, _hands.Slots.SideOf(can), "with the hand that holds the can, and it stays there");
            yield return Frames(12);
            StopFilm();
        }

        /// <summary>The empty can held up to a pump on the creek's forecourt.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_TheCanAtThePump()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            yield return TravelTo(NineMileCreekId, NineMileCreek);
            GameServices.Wallet?.Add(500);
            CarriableFuelContainer can = ACan(0f);
            var level = can.GetComponent<FuelLevelPresenter>();
            FuelPump pump = Object.FindObjectsByType<FuelPump>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(p => p.Grade == level.Container.Grade).OrderBy(p => p.Id, System.StringComparer.Ordinal).First();
            foreach (Vector2 side in new[] { Vector2.down, Vector2.right, Vector2.left, Vector2.up })
            {
                yield return StandAt(pump.WorldPosition + side * 0.7f);
                if (InteractVerb.CurrentCandidateId == pump.Id) break;
            }
            Say($"the pump {pump.WorldPosition}, he {(Vector2)_player.position}, offered {InteractVerb.CurrentCandidateId}, {InteractOffer.Current.Label}");
            FilmClose("fuel-pump");
            yield return Frames(6);
            Assert.AreEqual(pump.Id, InteractVerb.CurrentCandidateId);
            yield return AtContact(() => Mathf.RoundToInt(level.Litres * 10f), "the fill", () => _hands.GetComponent<PlayerHandActs>().Run.Hand);
            Assert.AreEqual(_reachedWith, _hands.Slots.SideOf(can), "with the hand that holds the can, and it stays there");
            yield return Frames(12);
            StopFilm();
            _close = 0f;
            yield return Shoot("42-at-the-pump", _player.position);
        }

        /// <summary>The words nobody had seen: at his pot stack, and over the catch on her deck.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Pictures_TheWordsAtTheStackAndOverTheCatch()
        {
            yield return Begin(onTheSlip: false);
            GameServices.Licenses.Grant("license.lobster");
            IPotStackSpot spot = PotStackSpots.ById("spot.stp_wharf_player");
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord(spot.SpotId, Lobster, 1) });
            PlayerPotStacks.NotifyChanged();
            Assert.IsTrue(spot.TryPlace(0, out Vector2 column, out _, out _));
            yield return StandAt(column + (spot.WorldPosition - column).normalized * 0.9f);
            yield return Frames(20);
            Assert.AreEqual(PotStackHands.TakeLabel, InteractOffer.Current.Label);
            yield return Shoot("words-take-a-pot", default);
            PlayerPotStacks.State.Seed(new PotStackRecord[0]);
            PotLocker.AddOwned(_save.Current, Lobster, 2);
            PlayerPotStacks.NotifyChanged();
            yield return Frames(20);
            Say($"with two in the locker and none here: {PlayerPotStacks.CanBringOut(_save.Current, spot)}, {InteractOffer.Current.Label}");
            Assert.AreEqual(PotStackHands.BringOutLabel, InteractOffer.Current.Label);
            yield return Shoot("words-bring-a-pot-out", default);
            _close = CloseMeters;
            FilmClose("pots-out");
            yield return Frames(4);
            yield return AtContact(() => PlayerPotStacks.State.CountAt(spot.SpotId), "a pot out of the locker");
            StopFilm();
            _close = 0f;

            yield return BoardHer();
            var hold = _player.GetComponentInParent<HiddenHarbours.Boats.ShipHold>();
            foreach ((float spoil, string name) in new[] { (0.6f, "turning"), (1f, "spoiled") })
            {
                while (hold.UsedUnits > 0) hold.TryRemoveAt(hold.UsedUnits - 1);
                Assert.IsTrue(hold.TryAdd(ACod(1.6f).WithFreshness(new FreshnessState(spoil, GameServices.Clock.TotalSeconds, StorageMode.Ambient))));
                yield return Frames(75);
                yield return Shoot("words-freshness-" + name, default);
            }
        }
    }
}
