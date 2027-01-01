using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed partial class FishingAsANewPlayerPlayTests
    {
        private const string Ice = "supply.ice";
        private Gamepad _icePad;   // null: the keyboard

        private int IceOfHis => SupplyLocker.Count(_save.Current, Ice);
        private CarriableSupplyBag BagHeld => _hands.Slots.Left as CarriableSupplyBag;

        // Where the bag is from the middle of his two hands, as they are drawn. (His bend is a clip of few pictures: the
        // hands themselves go a quarter of a metre from one to the next, and the bag with them.)
        private Vector2 FromHisHands(CarriableSupplyBag bag)
        {
            var body = _hands.GetComponent<DeckRiderMeshPresenter>();
            IsoCharacterFigureRenderer figure = body.DrawsAshore ? body.AshoreFigure : body.Figure;
            CharacterCarryPoseDef.Row row = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath).TwoHandItem;
            Assert.IsTrue(HeldCatchMesh.TrySocketWorld(figure, row.SocketLeft, out Vector2 left));
            Assert.IsTrue(HeldCatchMesh.TrySocketWorld(figure, row.SocketRight, out Vector2 right));
            return (Vector2)bag.transform.position - (left + right) * 0.5f;
        }

        private IEnumerator Press(int frames)
        {
            if (_icePad == null) Hold(Key.E); else InputSystem.QueueStateEvent(_icePad, new GamepadState(GamepadButton.South));
            yield return Frames(frames);
            if (_icePad == null) Hold(); else InputSystem.QueueStateEvent(_icePad, new GamepadState());
            yield return Frames(2);
        }

        // The list by a held press, and down to the row.
        private IEnumerator ListRow(string words)
        {
            yield return Press(Mathf.CeilToInt(GameServices.Config.InteractHoldSeconds * 30f) + 4);
            Assert.IsTrue(InteractChooser.IsOpen, "the list: " + InteractOffer.Current.Label);
            string rows = string.Join(" | ", Enumerable.Range(0, InteractChooser.Rows.Count).Select(i => InteractChooser.Rows[i].Label));
            Say("the list: " + rows);
            for (int i = 0; i < 6 && !InteractChooser.Rows[InteractChooser.Rows.Selected].Label.Contains(words); i++)
            {
                if (_icePad == null) yield return Tap(Key.DownArrow);
                else
                {
                    InputSystem.QueueStateEvent(_icePad, new GamepadState(GamepadButton.DpadDown));
                    yield return Frames(2);
                    InputSystem.QueueStateEvent(_icePad, new GamepadState());
                    yield return Frames(2);
                }
                yield return Frames(4);
            }
            StringAssert.Contains(words, InteractChooser.Rows[InteractChooser.Rows.Selected].Label, rows);
            yield return Frames(12);
        }

        /// <summary>A bag of ice out of the locker at Ginny's into both his arms, aboard, and into the box; with a loaded
        /// game between, none in his arms, a shut box and a full one. By the keys and by the pad.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_TheIceFromTheLockerIntoTheBox([Values("keys", "pad")] string by)
        {
            yield return Begin(onTheSlip: false);
            _close = CloseMeters;
            _icePad = by == "pad" ? InputSystem.AddDevice<Gamepad>() : null;
            _icePad?.MakeCurrent();
            try { yield return TheIce(by); }
            finally { if (_icePad != null) InputSystem.RemoveDevice(_icePad); _icePad = null; }
        }

        private IEnumerator TheIce(string by)
        {
            var acts = _hands.GetComponent<PlayerHandActs>();
            SupplyBagDef def = SupplyBagDef.Of(Ice);
            Assert.IsNotNull(def);
            StowageRack locker = Object.FindObjectsByType<StowageRack>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(r => r.Id.Contains("locker"));
            Assert.AreEqual(1, locker.ActionCount, "no ice, no row");
            SupplyLocker.Add(_save.Current, Ice, 3);
            BuildingInterior house = locker.GetComponentInParent<BuildingInterior>(true);
            yield return StandAt(house.Footprint.Centre);
            yield return Frames(30);
            Assert.IsTrue(house.TryGoToLevel(InteriorLevelLayout.UpperLevel), "up the stairs");
            for (float until = Time.time + 20f; house.IsClimbing && Time.time < until;) yield return null;
            foreach (Vector2 side in new[] { new Vector2(0f, -0.7f), new Vector2(0.6f, -0.4f), new Vector2(-0.6f, -0.4f), new Vector2(0f, -0.35f) })
            {
                yield return StandAt(locker.WorldPosition + side);
                if (InteractVerb.CurrentCandidateId == locker.Id) break;
            }
            FilmClose("ice-locker-" + by);
            yield return ListRow(def.TakeLabel);
            yield return Press(2);
            Assert.IsTrue(acts.IsReaching, "his arms go in for it");
            Assert.IsNull(BagHeld, "not in his arms before he is there");
            Vector2 was = default;
            bool seen = false;
            float most = 0f;
            for (int i = 0; i < 120 && acts.IsReaching; i++)
            {
                yield return null;
                if (BagHeld == null) continue;
                Vector2 at = BagHeld.transform.position - _player.position;
                if (seen) most = Mathf.Max(most, (at - was).magnitude);
                seen = true;
                was = at;
            }
            Say($"  out of the locker: its longest step {most:0.000} m");
            Assert.Less(most, 0.2f, "it comes with his hands");
            Assert.IsNotNull(BagHeld, Held());
            Assert.AreEqual(CarryHandSide.Both, _hands.Slots.SideOf(BagHeld), "in both arms");
            Assert.AreEqual(3, IceOfHis, "his until it is poured");
            yield return Frames(20);
            StopFilm();

            // A load between: it is among his supplies again, and his arms are free.
            var saved = new SaveData();
            _hands.WriteHeld(saved);
            Assert.AreEqual(0, CarriedItemRows.Held(saved, _hands.SaveKey).Count, "nothing of it is written");
            EventBus.Publish(new GameLoaded());
            yield return Frames(3);
            Assert.IsFalse(_hands.IsCarrying, Held());
            Assert.IsNull(Object.FindFirstObjectByType<CarriableSupplyBag>(), "no bag is left about");
            Assert.AreEqual(3, IceOfHis);

            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(CarriableSupplyBag.Create(def, _player.position)));
            yield return BoardHer();
            Assert.IsNotNull(BagHeld, "aboard with it: " + Held());
            DeckIceBox box = _player.GetComponentInParent<DeckIceBox>();
            var deck = _player.GetComponent<DeckWalkController>();
            Vector2 stands = box.GetComponent<ShipHold>().Hull.DeckContainerOffset;
            for (float ahead = 0.5f; ahead < 1.3f; ahead += 0.1f)
            {
                deck.SnapToDeckLocal(stands + new Vector2(-0.25f, ahead));
                yield return Frames(20);
                if (InteractVerb.CurrentCandidateId == box.Id) break;
            }
            Vector2 there = deck.DeckLocalPosition;
            Assert.AreEqual(def.PourLabel, InteractOffer.Current.Label);

            box.SetLid(true);
            yield return Press(2);
            yield return Frames(5);
            Assert.IsFalse(acts.IsReaching, "a shut box is not poured into");
            CollectionAssert.Contains(_said, def.LidOnNote);
            box.SetLid(false);

            // The light on the box is hidden by what hides the box.
            SpriteRenderer light = Object.FindFirstObjectByType<InteractAffordancePresenter>().GetComponentsInChildren<SpriteRenderer>().First(r => r.name == "Affordance_Lift");
            var block = new MaterialPropertyBlock();
            light.GetPropertyBlock(block);
            Assert.Greater(block.GetFloat("_HHDeckOccluderId"), 0f, "he stands before the light on the box, not under it");

            FilmClose("ice-pour-" + by);
            yield return Frames(15);
            CarriableSupplyBag bag = BagHeld;
            yield return Press(2);
            Assert.IsTrue(acts.IsReaching, "his arms go to the box");
            int tipping = 0;
            most = 0f;
            was = FromHisHands(bag);
            for (int i = 0; i < 120 && acts.IsReaching; i++)
            {
                bool met = acts.Run.Now == HandActRun.Stage.Rising;
                Assert.AreEqual(met ? 2 : 3, IceOfHis, "spent as it tips, not before");
                Assert.AreEqual(met, box.ProtectionActive, "the ice is there as it tips, not before");
                if (bag != null)
                {
                    Vector2 at = FromHisHands(bag);
                    most = Mathf.Max(most, (at - was).magnitude);
                    was = at;
                    if (met) tipping++;
                }
                yield return null;
            }
            Say($"  over the box: its longest step from his hands {most:0.000} m; seen tipping in {tipping} pictures");
            Assert.Less(most, 0.06f, "it goes with his hands");
            Assert.Greater(tipping, 10, "the bag is seen tipping");
            yield return Frames(10);
            Assert.IsTrue(bag == null, "and the empty bag is gone");
            Assert.IsFalse(_hands.IsCarrying, Held());
            CollectionAssert.Contains(_said, def.PouredNote);
            StopFilm();

            // With none in his arms the row says where his ice is, and nothing is taken.
            deck.SnapToDeckLocal(there);
            yield return Frames(20);
            yield return ListRow(def.PourLabel);
            yield return Press(2);
            yield return Frames(20);
            Assert.AreEqual(2, IceOfHis);
            CollectionAssert.Contains(_said, def.NotWithHimNote);

            // Set down on her deck and taken up again, then a full box.
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(CarriableSupplyBag.Create(def, _player.position)));
            bag = BagHeld;
            FilmClose("ice-deck-" + by);
            deck.SnapToDeckLocal(there + Vector2.up * 1.4f);
            yield return Frames(20);
            Assert.AreEqual(def.SetDownLabel, InteractOffer.Current.Label);
            yield return Press(2);
            for (int i = 0; i < 120 && acts.IsReaching; i++) yield return null;
            yield return Frames(15);
            Assert.IsFalse(_hands.IsCarrying, Held());
            Assert.IsTrue(bag != null && bag.transform.IsChildOf(box.transform), "it stands on her deck");
            Assert.AreEqual(def.PickUpLabel, InteractOffer.Current.Label);
            yield return Press(2);
            for (int i = 0; i < 120 && acts.IsReaching; i++) yield return null;
            Assert.AreSame(bag, BagHeld);
            yield return Frames(10);
            StopFilm();
            while (box.TryAddIce(1)) { }
            Assert.IsTrue(box.IsFull);
            GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + GameServices.Config.SecondsPerDay / 24f);
            yield return Frames(2);
            Assert.IsTrue(box.IsFull, "an hour's melting makes no room for a whole bag");
            deck.SnapToDeckLocal(there);
            yield return Frames(20);
            yield return Press(2);
            yield return Frames(20);
            Assert.AreEqual(2, IceOfHis, "a full box takes none");
            Assert.AreSame(bag, BagHeld);
            CollectionAssert.Contains(_said, def.FullNote);
        }
    }
}
