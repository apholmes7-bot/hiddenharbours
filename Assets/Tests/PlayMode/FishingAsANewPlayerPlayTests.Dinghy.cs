using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using Key = UnityEngine.InputSystem.Key;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The sailing dinghy by the slip, from an empty new game: her sign, the question, the sale, and a sail
    /// out and back. Every press is a real one, on the keys and on a pad.</summary>
    public partial class FishingAsANewPlayerPlayTests
    {
        private const string DinghyId = "boat.sailing_dinghy";

        /// <summary>Her sail with its boom, and her rudder with its tiller.</summary>
        internal static readonly string[] HerSail = { BoatHullSkinner.SailChildName, BoatHullSkinner.HelmBarChildName };

        private static BoatForSale DinghySign => Resources.FindObjectsOfTypeAll<BoatForSale>()
            .Single(s => s.Sale != null && s.Sale.BoatId == DinghyId);

        [UnityTest, Timeout(300_000)]
        public IEnumerator TheDinghy_IsBoughtAtHerSign([Values(false, true)] bool onAPad)
        {
            _wantsPad = onAPad;
            yield return Begin(onTheSlip: true);
            yield return BuyTheDinghy();
            if (onAPad) OnlyThePadWasTouched();
        }

        [UnityTest, Timeout(300_000)]
        public IEnumerator TheDinghy_WithTooLittleMoney_StaysWhereSheIs()
        {
            yield return Begin(onTheSlip: true);
            BoatForSale sign = DinghySign;
            HoldMoney(sign.Sale.Price - 1);
            yield return StandAt(sign.WorldPosition + new Vector2(-1f, 0f));
            yield return Tap(Key.E);
            Assert.IsFalse(InteractChooser.IsOpen, "no question he cannot answer with yes");
            Assert.AreEqual(sign.Sale.Price - 1, GameServices.Wallet.Money);
            Assert.IsFalse(BoatForSale.IsHis(sign.Sale, GameServices.Save));
            Assert.IsTrue(_said.Any(s => s.Contains(MoneyFormat.Balance(sign.Sale.Price)) && s.Contains(sign.Sale.DisplayName)),
                "he is told what she costs");
            Assert.IsTrue(sign.IsShown);
        }

        [UnityTest, Timeout(600_000)]
        public IEnumerator TheDinghy_SailsOutAndBack([Values(false, true)] bool atHighWater)
        {
            yield return Begin(onTheSlip: true);
            yield return BuyTheDinghy();
            yield return GoToWater(t => atHighWater ? GameServices.Environment.WaterLevelAt(t) > 1.5f
                                                    : GameServices.Environment.WaterLevelAt(t) < -1.5f);
            BoatHomeDef home = Resources.LoadAll<BoatHomeDef>(BoatHomeDef.ResourcesFolder).Single(h => h.BoatId == DinghyId);
            IEnvironmentService was = GameServices.Environment;
            // Across her way out and her way home, so that neither is a beat.
            GameServices.Environment = new HeldWind { Of = was, Wind = new Vector2(1f, 1f).normalized * SailDrive.ToMetresPerSecond(10f) };
            try
            {
                Transform boat = GameObject.Find("Dory").transform;
                Assert.AreEqual(DinghyId, boat.GetComponent<BoatController>().Hull.Id, "the boat he can board is she");
                yield return StandAt(home.TiedTo + new Vector2(0f, 1f));
                yield return Tap(Key.E);
                float until = Time.time + 60f;
                while (_switcher.Mode != ControlMode.OnDeck && Time.time < until) yield return null;
                Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, "one press beside her and he is aboard");
                yield return Frames(40);
                Assert.AreEqual(DinghyId, GameServices.Save.Current.ActiveHullId);
                for (int i = 0; i < 240 && !_switcher.TakesTheHelmOnThisPress(); i++)
                {
                    Vector2 to = (Vector2)_switcher.HelmWorldPosition - (Vector2)_player.position;
                    Hold(Mathf.Abs(to.x) > Mathf.Abs(to.y) ? (to.x > 0f ? Key.D : Key.A) : (to.y > 0f ? Key.W : Key.S));
                    yield return null;
                }
                Hold();
                yield return Frames(2);
                yield return Tap(Key.E);
                for (int i = 0; i < 90 && _switcher.Mode != ControlMode.Aboard; i++) yield return null;
                Assert.AreEqual(ControlMode.Aboard, _switcher.Mode, "he has the tiller");

                Vector2 left = boat.position, outside = home.Position + new Vector2(22f, -22f);
                yield return SailTo(boat, outside, 6f, 90f);
                Say($"out: {boat.position}, {Vector2.Distance(boat.position, left):0} m from where she lay");
                Assert.Less(Vector2.Distance(boat.position, outside), 6f, "she sails out");
                yield return SailTo(boat, home.Position + new Vector2(5f, -5f), 5f, 120f);
                Say($"back: {boat.position}");
                Assert.Less(Vector2.Distance(boat.position, home.Position + new Vector2(5f, -5f)), 5f, "and home again");
            }
            finally { GameServices.Environment = was; }
        }

        private IEnumerator SailTo(Transform boat, Vector2 to, float near, float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until && Vector2.Distance(boat.position, to) > near)
            {
                float off = Vector2.SignedAngle(boat.up, to - (Vector2)boat.position);   // positive: to her left
                if (off > 6f) Hold(Key.A);
                else if (off < -6f) Hold(Key.D);
                else Hold();
                yield return null;
            }
            Hold();
            yield return Frames(2);
        }

        private static void HoldMoney(int amount)
        {
            IWallet wallet = GameServices.Wallet;
            if (wallet.Money > amount) wallet.TrySpend(wallet.Money - amount);
            else wallet.Add(amount - wallet.Money);
            Assert.AreEqual(amount, wallet.Money);
        }

        // A fitting that does not carry its hull's number is left out of the picture: the sail showed in the water only.
        internal static void FittingsAreDrawn(GameObject boat, string when, params string[] with)
        {
            var hull = boat.GetComponentInChildren<IsoFacetHullRenderer>();
            Assert.IsNotNull(hull, when + ": she is drawn");
            Assert.Greater(hull.HullId, 0, when + ": she has a number");
            IsoFacetPropRenderer[] fittings = hull.GetComponentsInChildren<IsoFacetPropRenderer>();
            CollectionAssert.IsSubsetOf(with, fittings.Select(f => f.name).ToArray(), when);
            var block = new MaterialPropertyBlock();
            foreach (MeshRenderer part in fittings.SelectMany(f => f.GetComponentsInChildren<MeshRenderer>()))
            {
                part.GetPropertyBlock(block);
                Assert.AreEqual(hull.HullId / 255f, block.GetFloat("_HullId"), 1e-4f, $"{when}: {part.transform.parent.name} is drawn with her hull");
            }
        }

        private IEnumerator BuyTheDinghy()
        {
            BoatForSale sign = DinghySign;
            HoldMoney(sign.Sale.Price + 50);
            Assert.IsTrue(sign.IsShown, "her sign stands");
            var boats = Object.FindFirstObjectByType<PlayerBoats>();
            Assert.IsNotNull(boats.DrawingOf(DinghyId), "and she lies there");
            Vector2 lay = boats.DrawingOf(DinghyId).transform.position;
            yield return StandAt(sign.WorldPosition + new Vector2(-1f, 0f));

            string question = BoatForSale.QuestionFor(sign.Sale);
            yield return Tap(Key.E);
            Assert.IsTrue(InteractChooser.IsOpen, "the press asks, and does not answer itself");
            TheListAsks(question);
            Assert.AreEqual(0, InteractChooser.Rows.Selected, "no is chosen first");
            yield return Tap(Key.E);
            Assert.IsFalse(InteractChooser.IsOpen, "no puts it away");
            TheQuestionIsGone(question);
            yield return Tap(Key.E);
            Assert.IsTrue(InteractChooser.IsOpen);
            yield return Tap(Key.Escape);
            Assert.IsFalse(InteractChooser.IsOpen, "and so does backing out");
            Assert.AreEqual(sign.Sale.Price + 50, GameServices.Wallet.Money, "neither costs anything");

            yield return Tap(Key.E);
            yield return Tap(Key.DownArrow);
            yield return Tap(Key.E);
            Assert.IsTrue(BoatForSale.IsHis(sign.Sale, GameServices.Save), "yes buys her");
            Assert.AreEqual(50, GameServices.Wallet.Money);
            Assert.IsFalse(sign.IsShown, "the sign is down");
            yield return Frames(5);
            Assert.IsTrue(SlipDoryStory.IsOnTheSlip(GameServices.Save), "the dory still waits on the slip");
            GameObject boat = GameObject.Find("Dory");
            Assert.IsNotNull(boat, "and he has a boat now");
            Assert.AreEqual(DinghyId, boat.GetComponent<BoatController>().Hull.Id);
            Assert.Less(Vector2.Distance(boat.transform.position, lay), 0.3f, "who lies where she lay");
            FittingsAreDrawn(boat, "bought", HerSail);
        }
    }
}
