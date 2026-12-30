#if UNITY_EDITOR
using System.Collections;
using HiddenHarbours.App;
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

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator CompanionwayFromTheWheelhouse()
        {
            yield return BoardAtWheel("HH_STAIR_PHOTOS");
            var boat = Object.FindAnyObjectByType<DevBoatPicker>().transform;
            var sw = Object.FindAnyObjectByType<ControlSwitcher>();
            var deck = Object.FindAnyObjectByType<PlayerWalkController>().GetComponent<DeckWalkController>();
            var cabin = boat.GetComponent<BoatInteriorInstaller>().Interior;
            var camera = _stage.Camera;
            var follow = camera.GetComponent<CameraFollow>();
            follow.FramingHeld = true;
            follow.SetFraming(5f, false);
            follow.enabled = false;
            Time.timeScale = 1;
            Assert.IsTrue(sw.BeginInteract());
            yield return null;
            Assert.IsTrue(cabin.IsInside);
            var def = cabin.Def;
            var route = def.Routes[0];
            var input = new HeldDeckIntents();
            deck.ConfigureDeckInput(input);
            deck.SnapToDeckLocal(new Vector2(.25f, 1.15f));

            var presenter = deck.GetComponent<DeckRiderMeshPresenter>();
            yield return null;
            while (presenter.HelmMove.Active) yield return null;

            IEnumerator Plate(string file, bool overlay, bool original = false, bool foot = false)
            {
                for (int f = 0; f < 15; f++) yield return null;
                Assert.IsTrue(presenter.DrawsInsteadOfSprite, presenter.NotDrawingReason);
                Vector3 focus = presenter.PresentationRoot.position;
                camera.transform.position = new Vector3(boat.position.x, focus.y + .5f, camera.transform.position.z);
                for (int f = 0; f < 3; f++) yield return null;
                var pixels = _stage.Capture();
                if (overlay)
                {
                    var (centre, radius) = original ? (foot ? route.ToPoint : route.FromPoint, def.RouteEndReach)
                        : route.CatchAt(!foot, def);
                    // Project the floor through the same lens as the rider. Tint only walkable pixels.
                    Vector2 Screen(Vector2 local) => camera.WorldToScreenPoint(presenter.PresentationRoot.position +
                        (Vector3)DeckAreaMath.DeckToWorld(local - deck.DeckLocalPosition, 0f,
                            DeckWalkController.DrawnHeadingDegreesOf(boat), DeckWalkController.BakeElevationDegreesOf(boat)));
                    Vector2 origin = Screen(Vector2.zero);
                    Vector2 x = Screen(Vector2.right) - origin, y = Screen(Vector2.up) - origin;
                    for (int row = 0; row < _stage.Height; row++)
                    for (int col = 0; col < _stage.Width; col++)
                    {
                        Vector2 v = new Vector2(col, row) - origin;
                        Vector2 local = new Vector2(Vector2.Dot(x, v) / x.sqrMagnitude, Vector2.Dot(y, v) / y.sqrMagnitude);
                        if (!BoatCabinWalkMath.IsStandable(def.Levels[cabin.Level], local)) continue;
                        float distance = Vector2.Distance(local, centre);
                        bool caught = distance <= radius;
                        float alpha = caught ? (distance > radius - .025f ? 1f : .65f) : .23f;
                        int i = 4 * (row * _stage.Width + col);
                        pixels[i] = (byte)Mathf.Lerp(pixels[i], caught ? 255 : 20, alpha);
                        pixels[i + 1] = (byte)Mathf.Lerp(pixels[i + 1], caught ? 185 : 240, alpha);
                        pixels[i + 2] = (byte)Mathf.Lerp(pixels[i + 2], caught ? 22 : 255, alpha);
                    }
                }
                _stage.SavePlate(file + ".png", pixels);
            }
            // Match the pose and roll for both projections. The old catch used the hull
            // default at the imported point, with no offset.
            Time.timeScale = 0;
            try
            {
                yield return Plate("wheelhouse-before", true, true);
                yield return Plate("wheelhouse-after", true);
            }
            finally { Time.timeScale = 1; }
            float previous = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 60;
                int bridge = cabin.Level;
                deck.SnapToDeckLocal(new Vector2(.75f, .8f));
                yield return null;
                for (int f = 0; f < 60 && cabin.Level == bridge; f++)
                {
                    input.Walk(Vector2.up);
                    yield return null;
                }
                input.Release();
                Assert.AreNotEqual(bridge, cabin.Level);
                yield return Plate("below", false);
                Time.timeScale = 0;
                try
                {
                    yield return Plate("foot-before", true, true, true);
                    yield return Plate("foot-after", true, false, true);
                }
                finally { Time.timeScale = 1; }
                for (int f = 0; f < 8; f++)
                {
                    input.Walk(Vector2.down);
                    yield return null;
                }
                for (int f = 0; f < 30 && cabin.Level != bridge; f++)
                {
                    input.Walk(Vector2.up);
                    yield return null;
                }
                input.Release();
                Assert.AreEqual(bridge, cabin.Level);
                yield return Plate("back-up", false);
            }
            finally
            {
                deck.ConfigureDeckInput(null);
                Time.captureDeltaTime = previous;
            }
        }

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
