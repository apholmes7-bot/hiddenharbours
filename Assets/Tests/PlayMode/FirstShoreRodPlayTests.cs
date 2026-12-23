#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.World;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Fishing;
using HiddenHarbours.Economy;
using G = HiddenHarbours.Core.GameServices;

namespace HiddenHarbours.Tests.PlayMode
{
    public class FirstShoreRodPlayTests
    {
        private string _originalSave;
        private bool _registryWasEmpty;

        private static void Move(Vector2 point)
        {
            var player = G.PlayerTransform;
            player.position = point;
            player.GetComponent<Rigidbody2D>().position = point;
            Physics2D.SyncTransforms();
        }

        private static IEnumerator Picture(string label)
        {
            string prefix = System.Environment.GetEnvironmentVariable("HH_SHORE_SHOTS");
            if (string.IsNullOrEmpty(prefix) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                yield break;
            var cam = Camera.main;
            var rt = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32);
            var old = cam.targetTexture;
            var canvases = Object.FindObjectsByType<Canvas>()
                .Where(x => x.isRootCanvas && x.renderMode == RenderMode.ScreenSpaceOverlay && x.enabled).ToArray();
            var layers = canvases.Select(x => x.sortingLayerID).ToArray();
            int top = SortingLayer.layers.Last().id;
            cam.targetTexture = rt;
            foreach (var x in canvases)
            {
                x.renderMode = RenderMode.ScreenSpaceCamera;
                x.worldCamera = cam;
                x.sortingLayerID = top;
                x.planeDistance = cam.nearClipPlane + 0.05f;
            }
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            tex.Apply();
            File.WriteAllBytes(prefix + "-" + label + ".png", tex.EncodeToPNG());
            Object.Destroy(tex);
            RenderTexture.active = prev;
            cam.targetTexture = old;
            for (int i = 0; i < canvases.Length; i++)
                if (canvases[i])
                {
                    canvases[i].sortingLayerID = layers[i];
                    canvases[i].worldCamera = null;
                    canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
                }
            RenderTexture.ReleaseTemporary(rt);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FirstDayAtTheWharf()
        {
            // BeforeSceneLoad runs once per PlayMode session. Earlier fixtures can clear the
            // registry, so publish the same shipped species the game loads before St Peters.
            _registryWasEmpty = FishSpeciesRegistry.Count == 0;
            var species = Resources.Load<FishSpeciesLibrary>(FishSpeciesRegistrar.ResourcesPath);
            Assert.IsNotNull(species, "The wharf needs the shipped fish species library.");
            species.RegisterAll();
            LogAssert.ignoreFailingMessages = true;
            yield return Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            for (int i = 0; i < 8; i++) yield return null;
            var save = Object.FindAnyObjectByType<SaveService>();
            Assert.IsNotEmpty(System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable));
            Assert.AreEqual(SaveStore.ActivePath, save.SavePath);
            _originalSave = save.SavePath;
            save.Open(Path.Combine(Path.GetDirectoryName(_originalSave), "first-shore-rod.json"));
            G.Save = save;
            Object.FindAnyObjectByType<ArrivalOpening>().enabled = false;
            ShellFlow.StartNewGame();
            save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            G.Clock.SeekTo(G.Config.SecondsPerDay * 0.45);
            EventBus.Publish(new GameLoaded());
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(Season.HighSummer, G.Clock.Season);
            Debug.Log($"SHORE: setup {G.CurrentRegionId} gate {InteractionGate.IsBlocked} {G.Clock.Season} {G.Clock.HourOfDay} {G.PlayerTransform} {Camera.main}");
            var rod = Object.FindObjectsByType<CarriableTool>().First(r => r.DefId == ToolDef.RodId);
            Move(rod.transform.position);
            for (int i = 0; i < 35; i++) yield return null;
            yield return Picture("grass");
            rod.Interact(default);
            Assert.IsTrue(rod.IsCarried);
            var spot = Resources.Load<ShoreSpotLibrary>("ShoreSpotLibrary").Spots.First();
            for (int i = 0; i < 90; i++) yield return null;
            Move(spot.StandPosition);
            for (int i = 0; i < 40; i++) yield return null;
            Debug.Log($"SHORE: {G.CurrentRegionId} pos {G.PlayerTransform.position} time {G.Clock.HourOfDay} gate {InteractionGate.IsBlocked} save {save.SavePath} gear {string.Join(",", save.Current.OwnedGear)}");
            yield return Picture("wharf");
            var presenter = Object.FindAnyObjectByType<DialoguePresenter>();
            var basil = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcDef>(
                "Assets/_Project/Data/NPCs/BasilSamson.asset");
            presenter.Play(new[] { new DialogueLine(basil.DisplayName, basil.Dialogue.FirstLines.Last()) });
            if (presenter.IsFilling) presenter.Advance();
            yield return Picture("basil");
            presenter.Close();
            var input = Object.FindAnyObjectByType<DevFishingInput>();
            Assert.IsNotNull(input, "the sailing boat is withheld, but the rod still takes input");
            Assert.IsTrue(input.FishingLive);
            var fishing = input.GetComponent<FishingController>();
            input.enabled = false; // Drive the same input samples independently of rendering speed.
            Assert.IsTrue(SlipDoryStory.WithholdsPlayersBoat(save));
            Assert.IsFalse(PlayerGear.CanRodFish());
            Assert.IsTrue(fishing.HasSomethingOnTheHook);
            Assert.IsTrue(FishSpeciesRegistry.Has("fish.mackerel"), "The wharf must resolve mackerel by id.");
            Assert.Greater(G.PlayerHold.CapacityUnits, 0);

            var building = new object();
            PlayerStorey.Report(building, true, 0);
            try { Flick(input); Assert.AreEqual(FishingPhase.Idle, fishing.Phase); }
            finally { PlayerStorey.Report(building, false, 0); }
            Move(Vector2.zero);
            Flick(input);
            Assert.AreEqual(FishingPhase.Idle, fishing.Phase, "inland");
            // The exposed bank just north of the wharf also lets the rod reach water.
            Move(new Vector2(203f, 11f));
            Flick(input, Vector2.right);
            Assert.AreEqual(FishingPhase.Cast, fishing.Phase, "east from the bank");
            input.TickFishing(0.24f, false);
            for (int i = 0; i < 30; i++) yield return null;
            yield return Picture("bank");
            for (int i = 0; i < 1600 && fishing.Phase != FishingPhase.Idle; i++)
                input.TickFishing(0.05f, false);
            Assert.AreEqual(FishingPhase.Idle, fishing.Phase);
            Move(spot.StandPosition);
            double morning = G.Config.SecondsPerDay * 0.45;
            G.Clock.IsPaused = true;
            bool hooked = false;
            var hands = (CarryHands)G.Hands;
            for (int attempt = 0; attempt < 16 && !hands.TryPeekHand(out _); attempt++)
            {
                G.Clock.SeekTo(morning + attempt * 20);
                for (int settle = 0; settle < 3; settle++) yield return null;
                Flick(input);
                Assert.AreEqual(FishingPhase.Cast, fishing.Phase, $"wharf cast {attempt} at {G.PlayerTransform.position}");
                Assert.LessOrEqual(fishing.LastCast.DistanceMetres, 6.01f);
                if (attempt == 0)
                {
                    input.TickFishing(0.24f, false);
                    yield return Picture("cast");
                }
                bool pulling = false;
                for (int tick = 0; tick < 2400; tick++)
                {
                    var state = fishing.State;
                    if (state.Phase == FishingPhase.Idle || state.Phase == FishingPhase.Landed) break;
                    bool fighting = state.Phase == FishingPhase.FightDeep || state.Phase == FishingPhase.FightSurface
                        || state.Phase == FishingPhase.Fighting;
                    if (fighting && !hooked)
                    {
                        hooked = true;
                        yield return Picture("fight");
                    }
                    pulling = fighting && state.Tension01 < (pulling ? 0.62f : 0.24f);
                    input.TickFishing(0.025f, pulling || state.Phase == FishingPhase.Bite);
                }
                Debug.Log($"SHORE: attempt {attempt} {fishing.Phase} {fishing.State.FishId}");
            }
            Assert.IsTrue(hooked);
            Assert.IsTrue(hands.TryPeekHand(out var fish));
            Assert.AreEqual("fish.mackerel", fish.SpeciesId);
            Assert.IsFalse(save.GetFlag(IslandWeekFactRecorder.FishFromDoryKey));
            yield return Picture("landed");
            var bucket = (ClamBucket)G.PlayerHold;
            Assert.IsTrue(bucket.IsAvailable);
            bucket.Interact(default);
            Assert.AreEqual(1, bucket.UsedUnits);
            input.TickFishing(3f, false);
            var counter = CounterSellDesk.CounterFor("seller.leblancs");
            Assert.IsNotNull(counter);
            Move(counter.transform.position + Vector3.down);
            for (int i = 0; i < 90; i++) yield return null;
            int before = G.Wallet.Money;
            var shop = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcDef>(
                "Assets/_Project/Data/NPCs/MargueriteLeBlanc.asset");
            var sell = shop.Dialogue.Options.Single(x => x.SellsAtCounter);
            var request = new DialogueRequest(new[] { new DialogueLine(shop.DisplayName, shop.Dialogue.RepeatLines[0]) },
                null, Vector3.zero, DialogueVoice.Default, new[] { sell }, shop.Dialogue.Id, shop.Id);
            presenter.Play(request);
            if (presenter.IsFilling) presenter.Advance();
            presenter.Advance();
            presenter.Advance();
            if (presenter.IsFilling) presenter.Advance();
            Assert.That(presenter.VisibleText, Does.Contain(counter.LastPayout.ToString()));
            Debug.Log($"SHORE: reply {presenter.VisibleText} at {presenter.BubblePosition}, showing {presenter.BubbleIsVisible}");
            yield return Picture("sale");
            Debug.Log($"SHORE: sale {before} + {counter.LastPayout} = {G.Wallet.Money}");
            Assert.Greater(counter.LastPayout, 0);
            Assert.AreEqual(before + counter.LastPayout, G.Wallet.Money);
            Assert.AreEqual(0, bucket.UsedUnits);
            presenter.Close();
            save.Save();
            save.Open(save.SavePath);
            Assert.IsTrue(save.LoadedExistingSave);
            Assert.AreEqual(before + counter.LastPayout, save.Current.Money);
            Assert.IsEmpty(save.Current.BucketCatch);
            Assert.IsTrue(SlipDoryStory.WithholdsPlayersBoat(save));
            Assert.IsFalse(save.GetFlag(IslandWeekFactRecorder.FishFromDoryKey));

            // Fund only this independent upgrade check, after the sale and disk assertions.
            var offer = UnityEditor.AssetDatabase.LoadAssetAtPath<GearOffer>(
                "Assets/_Project/Data/Resources/Catalog/Gear/Rod.asset");
            G.Wallet.Add(offer.Price);
            Assert.IsTrue(counter.GetComponent<GearShop>().TryBuy(offer));
            Assert.AreEqual("tool.rod_coast", rod.RodKey);
            Move(spot.StandPosition);
            for (int i = 0; i < 35; i++) yield return null;
            Flick(input);
            Assert.AreEqual(FishingPhase.Cast, fishing.Phase);
            Assert.Greater(fishing.LastCast.DistanceMetres, 6f);
            input.TickFishing(0.32f, false);
            yield return Picture("coast");
            input.enabled = true;
            G.Clock.IsPaused = false;
        }

        private static void Flick(DevFishingInput input, Vector2 direction = default)
        {
            if (direction == default) direction = Vector2.up;
            Vector2 p = G.PlayerTransform.position;
            input.TickFishing(0.02f, true, p - direction * 4f, true);
            input.TickFishing(0.08f, true, p + direction * 4f, true);
            input.TickFishing(0.02f, false, p + direction * 4f, true);
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (_originalSave != null && G.Save is SaveService save) save.Open(_originalSave);
            ShellRestart.DestroyPersistentCore();
            yield return null;
            var island = SceneManager.GetSceneByName("StPeters");
            if (island.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("AfterShoreRod"));
                yield return Support.SceneSettle.Unload(island);
            }
            G.Reset();
            if (_registryWasEmpty) FishSpeciesRegistry.Reset();
            LogAssert.ignoreFailingMessages = false;
        }
    }
}
#endif
