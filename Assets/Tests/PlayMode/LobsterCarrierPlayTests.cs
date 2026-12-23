#if UNITY_EDITOR
using System.Collections;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.PlayMode
{
    public class LobsterCarrierPlayTests : WorkingBoatCameraStage
    {
        protected override string Subject => "LobsterCarrier";
        protected override string Neighbour => "MusselBoat";
        protected override string PhotoVariable => "HH_CARRIER_PHOTOS";

        protected override IEnumerator BelowDeck(GameObject player, BoatController boat)
        {
            var sw = Object.FindAnyObjectByType<ControlSwitcher>();
            var deck = player.GetComponent<DeckWalkController>();
            var presenter = player.GetComponent<DeckRiderMeshPresenter>();
            var installer = boat.GetComponent<BoatInteriorInstaller>();
            var cabin = installer.Interior;
            var camera = _stage.Camera;
            Time.timeScale = 1;
            boat.transform.rotation = Quaternion.identity;
            Assert.IsTrue(sw.BeginInteract());
            yield return null;
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);

            IEnumerator Photo(string name, Vector2 focus)
            {
                for (int i = 0; i < 5; i++) yield return null;
                camera.transform.position = new Vector3(focus.x, focus.y, camera.transform.position.z);
                for (int i = 0; i < 3; i++) yield return null;
                _stage.SavePlate(name + ".png", _stage.Capture());
                Assert.IsTrue(presenter.DrawsInsteadOfSprite, presenter.NotDrawingReason);
            }

            var first = installer.Bunks[0];
            int level = cabin.LevelIndexAtHeight(first.ReachPoint.z);
            Assert.IsTrue(cabin.IsInside ? cabin.TryGoToLevel(level) : cabin.TryEnter(level));
            yield return null;
            var wasPresent = SleepFlow.ChooserPresent;
            SleepFlow.ChooserPresent = true;
            try
            {
                foreach (BoatBunk bunk in installer.Bunks)
                {
                    deck.SnapToDeckLocal(bunk.ReachPoint);
                    yield return null;
                    for (int i = 0; i < 30; i++) yield return null;
                    yield return Photo("cuddy-" + bunk.Id, bunk.WorldPosition);
                    Assert.IsTrue(SleepFlow.Begin(bunk.RequestFor(bunk.WorldPosition, level)));
                    yield return Photo("sleep-" + bunk.Id, bunk.WorldPosition);
                    Assert.AreEqual("sleep", presenter.DrawnStateKey);
                    SleepFlow.Decline();
                }
            }
            finally
            {
                SleepFlow.Decline();
                SleepFlow.ChooserPresent = wasPresent;
            }
            Assert.IsTrue(cabin.TryExit());
            yield return null;
            deck.SnapToDeckLocal(new Vector2(0, -3));
            yield return null;
            yield return Photo("tank-aisle", player.transform.position);
            deck.SnapToDeckLocal(new Vector2(0, -4.94f));
            yield return null;
            yield return Photo("under-hook", player.transform.position);
            var original = presenter.EffectiveSkin;
            var broad = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(
                "Assets/_Project/Data/Characters/Skin/deckboss.asset");
            Assert.IsNotNull(broad);
            presenter.Configure(broad);
            var held = new HeldDeckIntents();
            deck.ConfigureDeckInput(held);
            foreach (int side in new[] { -1, 1 })
            {
                deck.SnapToDeckLocal(new Vector2(side * .55f, -3f));
                yield return null;
                Assert.IsTrue(sw.BeginInteract(), "step onto rail");
                Assert.IsTrue(sw.OnWashboard);
                for (int i = 0; i < 60; i++)
                {
                    held.Walk(Vector2.up);
                    yield return null;
                }
                held.Release();
                // The rail uses the deck envelope. Check she can get back from its
                // forward stop, even on a washboard narrower than this figure.
                Debug.Log($"[carrier rail] {side}: {deck.DeckLocalPosition:F3}");
                Assert.IsTrue(sw.OnWashboard);
                yield return Photo("deckboss-" + side, player.transform.position);
                Assert.AreSame(broad, presenter.EffectiveSkin);
                sw.ConfigureDeckFacing(() => side > 0 ? 270f : 90f);
                Assert.IsTrue(sw.BeginInteract(), "step back inboard");
                Assert.IsFalse(sw.OnWashboard);
                Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            }
            sw.ConfigureDeckFacing(null);
            deck.ConfigureDeckInput(null);
            presenter.Configure(original);
            player.transform.position = sw.HelmWorldPosition;
            Assert.IsTrue(sw.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            boat.enabled = false;
            boat.GetComponent<DevBoatInput>().enabled = false;
        }
    }
}
#endif
