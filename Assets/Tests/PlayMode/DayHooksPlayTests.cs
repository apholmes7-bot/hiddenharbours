using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.Economy;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public class DayHooksPlayTests
    {
        WharfNightStage _stage;
        ISaveService _previous;
        bool? _demo;
        IWallet _wallet;

        sealed class Purse : IWallet
        {
            public int Money { get; private set; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount) => false;
        }

        sealed class WeekSave : ISaveService
        {
            public SaveData Current { get; private set; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => Current.OnboardingFlags.Any(f => f.Key == key && f.Value);
            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public void Save()
            {
                Current.GameTimeSeconds = GameServices.Clock.TotalSeconds;
                Current.DayIndex = GameServices.Clock.DayIndex;
                Current.Money = GameServices.Wallet.Money;
            }
            public void Reload()
            {
                Save();
                Current = SaveSerialization.FromJson(SaveSerialization.ToJson(Current));
                SaveRestore.ApplyToLiveServices(Current, GameServices.Clock, GameServices.Wallet, null);
            }
        }

        static IEnumerator Settle()
        {
            for (int i = 0; i < 5; i++) yield return null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TuesdayToSaturday()
        {
            var args = System.Environment.GetCommandLineArgs();
            int pos = System.Array.IndexOf(args, "-dayShots");
            var dir = pos < 0 ? null : Directory.CreateDirectory(args[pos + 1]);
            if (dir != null) WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath);
            _demo = DemoBuild.Override;
            DemoBuild.Override = true;
            _previous = GameServices.Save;
            _wallet = GameServices.Wallet;
            var save = new WeekSave();
            save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            save.SetFlag(IslandWeekStart.FirstWeekKey, true);
            GameServices.Save = save;
            _stage = new WharfNightStage("StPeters", "DayHooks", 540);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>())
                opening.enabled = false;
            GameServices.Save = save;
            GameServices.Wallet = new Purse();
            DemoWeek.Listen();
            DemoClosingCard.Listen();
            var clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            var player = GameServices.PlayerTransform;
            var body = player.GetComponent<Rigidbody2D>();
            var actor = Object.FindAnyObjectByType<WorldInteractor>();
            var presenter = Object.FindAnyObjectByType<DialoguePresenter>();
            var villagers = Object.FindObjectsByType<Interactable>();
            if (dir != null)
            {
                yield return _stage.FrameOn(player.position);
                HudScreen.Override(new Vector2Int(_stage.Width, _stage.Height));
            }
            Object.FindAnyObjectByType<CameraFollow>().enabled = false;
            Time.timeScale = 1f;
            var cam = _stage.Camera;

            void BindUI()
            {
                foreach (var c in Object.FindObjectsByType<Canvas>())
                    if (dir != null && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        c.renderMode = RenderMode.ScreenSpaceCamera;
                        c.worldCamera = cam;
                        // Match the overlay canvas in the game. The night veil sorts at 32760.
                        c.sortingOrder = c.sortingOrder == QuestPanelPresenter.SortingOrder ? short.MaxValue : 32761;
                        c.planeDistance = cam.nearClipPlane + 0.005f;
                    }
            }

            void Grab(string name)
            {
                if (dir == null) return;
                var tex = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                tex.LoadRawTextureData(_stage.Capture());
                File.WriteAllBytes(Path.Combine(dir.FullName, name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }

            IEnumerator Talk(int day, double hour, string id, string option, string invitation, string picture)
            {
                clock.SeekTo((day - 1 + hour / 24) * clock.Config.SecondsPerDay);
                yield return Settle();
                var npc = villagers.First(v => v.Npc != null && v.Npc.Id == id);
                save.SetFlag(npc.CompletionFlag, true);
                var at = npc.transform.position;
                Debug.Log($"Island visit {npc.name} {at} {npc.isActiveAndEnabled} {clock.HourOfDay}");
                // A clock jump can leave the speaker hidden until the throttled interior check.
                // Approach from the aisle and let the regular doorway and physics checks run.
                foreach (var offset in new[] { id == "npc.hubert_gaudet" ? Vector3.down : Vector3.right,
                                               Vector3.left, Vector3.right, Vector3.up })
                {
                    var stand = at + offset;
                    if (body != null) body.position = stand;
                    player.position = stand;
                    yield return Settle();
                    if (!npc.isActiveAndEnabled)
                        yield return new WaitForSecondsRealtime(VillagerRoutine.ShelterCheckSeconds * 2);
                    if (npc.isActiveAndEnabled && Vector2.Distance(player.position, at) < 1.8f) break;
                }
                if (dir != null) cam.transform.position = new Vector3(at.x, at.y + 1, cam.transform.position.z);
                BindUI();
                yield return Settle();
                var routine = npc.GetComponent<VillagerRoutine>();
                Debug.Log($"Island pose {id} enabled={npc.isActiveAndEnabled} walking={routine.Pose.Walking} block={routine.Pose.BlockIndex} varied={routine.IsVariedToday}");
                actor.Configure(player, presenter, new[] { npc }, 2, 360);
                Assert.IsTrue(actor.BeginInteract(), $"{npc.name}, player at {player.position}, enabled={npc.isActiveAndEnabled}, blocked={InteractionGate.IsBlocked}");
                yield return Settle();
                if (presenter.IsFilling) presenter.Advance();
                yield return Settle();
                Debug.Log("Island words " + presenter.VisibleText);
                if (picture == "rene" || picture == "hubert")
                {
                    Grab(picture);
                    if (invitation != null) StringAssert.Contains(invitation.Split(' ')[0], presenter.VisibleText);
                }
                bool picked = false;
                for (int i = 0; i < 80 && presenter.IsShowing; i++)
                {
                    if (presenter.IsChoosing)
                    {
                        int target = presenter.Options.ToList().FindIndex(o => o.Id == option);
                        Assert.GreaterOrEqual(target, 0, option + " at " + id);
                        if (target != presenter.SelectedOption)
                        {
                            presenter.MoveSelection(-1);
                            yield return null;
                            presenter.MoveSelection(0);
                            yield return null;
                            continue;
                        }
                        picked = true;
                    }
                    presenter.Advance();
                    yield return null;
                    if (picked && presenter.IsShowing && !presenter.IsChoosing)
                    {
                        if (presenter.IsFilling) presenter.Advance();
                        yield return Settle();
                        if (picture == "hubert") Grab("reply-" + picture);
                        Debug.Log("Island reply " + presenter.VisibleText);
                    }
                }
                Assert.IsFalse(presenter.IsShowing);
                if (option != null) Assert.IsTrue(picked, id);
                yield return Settle();
            }


            void Stand(Vector3 at)
            {
                if (body != null) body.position = at;
                player.position = at;
                if (dir != null) cam.transform.position = new Vector3(at.x, at.y, cam.transform.position.z);
            }

            var supper = Resources.Load<IslandErrandDef>("IslandErrands/ReneSupper");
            save.SetFlag(OnboardingFlags.OnboardedKey, true);
            double day = clock.Config.SecondsPerDay;
            clock.SeekTo((1 + 14.5 / 24) * day);
            yield return Settle();
            int thought = 0;
            void Remember(AmbientSpeechRequested e)
            {
                if (e.Kind == AmbientSpeechKind.InnerVoice) thought = e.Id;
            }
            EventBus.Subscribe<AmbientSpeechRequested>(Remember);
            try
            {
                Stand(new Vector3(-59.5f, -3f, 0));
                BindUI();
                yield return Settle();
                yield return new WaitForSecondsRealtime(0.5f);
                if (dir != null)
                {
                    var bubbles = Resources.FindObjectsOfTypeAll<AmbientSpeechPresenter>().First(v => v.isActiveAndEnabled);
                    for (int i = 0; i < 300 && bubbles.VisibleTextOf(thought) != bubbles.LineOf(thought); i++)
                        yield return null;
                    yield return Settle();
                    Grab("flood");
                    for (int i = 0; i < 600 && bubbles.IsShowing(thought); i++) yield return null;
                }
            }
            finally { EventBus.Unsubscribe<AmbientSpeechRequested>(Remember); }
            var voice = Resources.FindObjectsOfTypeAll<InnerVoiceDirector>().First(v => v.isActiveAndEnabled);
            Debug.Log("Flood voice " + voice.LastSpokenText);
            StringAssert.Contains("slip", voice.LastSpokenText);

            var rene = villagers.First(v => v.Npc != null && v.Npc.Id == supper.Offer.NpcId);
            Assert.IsFalse(supper.Offer.Matches(rene, 18));
            Assert.IsTrue(supper.Offer.Matches(rene, clock.HourOfDay));
            yield return Talk(2, 15, supper.Offer.NpcId, supper.Offer.OptionId, supper.Invitation, "rene");
            save.Reload();
            Assert.IsTrue(save.GetFlag(supper.AcceptedFlag));
            var hubert = villagers.First(v => v.Npc != null && v.Npc.Id == supper.Delivery.NpcId);
            Assert.IsFalse(supper.Delivery.Matches(hubert, 18));
            // Any time in his opening hours: at the bar, at the stove, and on the way between them.
            var keeper = hubert.GetComponent<VillagerRoutine>();
            var where = new System.Collections.Generic.HashSet<string>();
            bool walked = false;
            foreach (double at in Enumerable.Range(0, 180).Select(i => 12 + i / 60d)
                         .Concat(Enumerable.Range(0, 18).Select(i => 15 + i / 6d)))
            {
                clock.SeekTo((1 + at / 24) * clock.Config.SecondsPerDay);
                yield return null;
                yield return null;
                Assert.IsTrue(supper.Delivery.Matches(hubert, clock.HourOfDay),
                    $"Hubert at {clock.HourOfDay:0.00}: {keeper.Pose.Position}, walking={keeper.Pose.Walking}");
                walked |= keeper.Pose.Walking;
                if (!string.IsNullOrEmpty(keeper.StationNow)) where.Add(keeper.StationNow);
            }
            Assert.IsTrue(walked);
            Assert.Contains("station.st_peters.tavern_stove", where.ToList());
            yield return Talk(2, 13.2, supper.Delivery.NpcId, supper.Delivery.OptionId, null, "hubert");
            Assert.IsTrue(save.GetFlag(supper.DoneFlag));
            Assert.Zero(GameServices.Wallet.Money);
            Assert.AreEqual(1, ShoppingBagContents.InBag(save.Current, supper.RewardFood.ItemId));
            Assert.AreEqual(EatRefusal.None, GameServices.Food.TryEatFromBag(supper.RewardFood.ItemId));
            save.Reload();
            Assert.IsNull(IslandErrands.Pick(supper, true, save, GameServices.Wallet, true));
            Assert.Zero(SupplyLocker.Owned(save.Current, supper.RewardFood.ItemId));

            Stand(new Vector3(-59.5f, -3f, 0));
            yield return Settle();
            EventBus.Publish(new FishCaught(new CatchItem("fish.mackerel", "Mackerel",
                FishCategory.InshoreGroundfish, 0.6f, 10, 0.1f)));
            yield return Settle();
            Grab("catch");
            if (dir != null)
            {
                // The game's own arrangement: the HUD is laid over the finished picture, so the camera,
                // and the mirror in the water, must not see it.
                var laid = Object.FindObjectsByType<Canvas>()
                    .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceCamera).ToList();
                foreach (var c in laid) c.renderMode = RenderMode.ScreenSpaceOverlay;
                yield return Settle();
                Grab("catch-hud-as-in-game");
                foreach (var c in laid) c.renderMode = RenderMode.ScreenSpaceCamera;
                yield return Settle();
            }
            if (dir != null) yield return new WaitForSecondsRealtime(4);
            var panel = Object.FindAnyObjectByType<QuestPanelPresenter>();
            var bed = Object.FindObjectsByType<InteriorBed>(FindObjectsInactive.Include).First(b => b.IsPlayerBed);
            // Keep the downstairs stove lamp below the notebook in the camera pass.
            // In play the UI is a screen overlay, drawn after all scene lighting.
            var request = new RestSaveRequested("your bed at Ginny's");
            clock.SeekTo((1 + 18d / 24) * day);
            Stand(bed.transform.position);
            if (dir != null) cam.transform.position += Vector3.up * 4f;
            GameServices.Wallet.Add(54);
            yield return Settle();
            Assert.IsTrue(SleepFlow.Begin(request));
            yield return Settle();
            Grab("before-boat");
            Debug.Log("Bed " + panel.Text);
            StringAssert.Contains("26", panel.Text);
            StringAssert.Contains("Tue 21:", panel.Text);
            SleepFlow.Decline();
            if (dir != null) yield return new WaitForSecondsRealtime(5);
            clock.FastForwardTo((2 + 18d / 24) * day);
            EventBus.Publish(new MoneyChanged(134, 80));
            EventBus.Publish(new MoneyChanged(54, -80));
            save.Current.OwnedBoats.Add("boat.dory");
            yield return Settle();
            Assert.IsTrue(SleepFlow.Begin(request));
            yield return Settle();
            Grab("owned");
            StringAssert.Contains("Patch", panel.Text);
            StringAssert.Contains("₲80 in and ₲80 out", panel.Text);
            SleepFlow.Decline();
            save.Current.RepairedBoats.Add("boat.dory");
            save.Current.OwnedLicenses.Add("license.cod");
            save.SetFlag(IslandWeekFactRecorder.ShellfishSoldKey, true);
            save.SetFlag(IslandWeekFactRecorder.FishFromDoryKey, true);
            if (dir != null) yield return new WaitForSecondsRealtime(5);
            clock.SeekTo((4 + 16d / 24) * day);
            var basil = Resources.Load<IslandErrandDef>("IslandErrands/BasilPots");
            UnderLicenceTalk.TakePots(basil.Arrangement, save, true);
            yield return Settle();
            Grab("pots");
            StringAssert.Contains("2 pots", panel.Text);
            var traps = Object.FindAnyObjectByType<PlacedTrapService>();
            var kind = (TrapDef)basil.Pot;
            var bait = Resources.Load<BaitDef>("Catalog/Bait/Herring");
            save.Current.BaitStock.Add(new BaitStock(bait.Id, 2));
            string region = GameServices.CurrentRegionId;
            traps.PlaceTrap(kind, bait, new Vector2(240, 20), region);
            yield return Settle();
            StringAssert.Contains("1 pot", panel.Text);
            clock.SeekTo((4 + 21d / 24) * day);
            traps.PlaceTrap(kind, bait, new Vector2(241, 21), region);
            yield return Settle();
            clock.SeekTo((4 + 22d / 24) * day);
            var island = Resources.Load<StoryGateDef>("StoryGates/StPetersWeather").Opening;
            var stove = Object.FindObjectsByType<CookingStationFixture>(FindObjectsInactive.Include)
                .First(f => f.Id == island.Stove);
            SupplyLocker.Add(save.Current, "food.mackerel_cleaned", 1);
            Assert.AreEqual(CookRefusal.None, stove.Use());
            yield return Settle();
            if (dir != null) yield return new WaitForSecondsRealtime(5);
            Assert.IsTrue(SleepFlow.Begin(request));
            yield return Settle();
            Grab("overnight");
            Debug.Log("Friday " + panel.Text);
            StringAssert.Contains("Breakfast", panel.Text);
            StringAssert.Contains("Sat 04:00", panel.Text);
            StringAssert.Contains("Sat 09:00", panel.Text);
            SleepFlow.Confirm();
            clock.IsPaused = false;
            SleepFlow.Tick(60);
            clock.IsPaused = true;
            yield return Settle();
            Assert.AreEqual(6, clock.HourOfDay, 0.01);
            Assert.AreEqual(1, SupplyLocker.Owned(save.Current, "food.grilled_mackerel"));
            save.Reload();
            yield return Settle();
            Assert.AreEqual(2, traps.Live.Count);
            Assert.AreEqual(1, traps.Live.Count(t => t.IsReady(clock.TotalSeconds)));
            if (dir != null) yield return new WaitForSecondsRealtime(5);
            Assert.IsTrue(SleepFlow.Begin(request));
            yield return Settle();
            Grab("continue");
            StringAssert.Contains("Check now", panel.Text);
            StringAssert.Contains("Sat 09:00", panel.Text);
            StringAssert.Contains("54", panel.Text);
            if (dir != null)
            {
                string page = panel.Text;
                panel.ShowBook(island.BookTitle, "\u20B254   " + island.Launch);
                yield return Settle();
                Grab("book-one-line");
                panel.ShowBook(island.BookTitle, "\u20B254   Pier head. Hold Space, flick. Keep a fish from the dory.\n"
                    + string.Format(island.InOut, "\u20B280", "\u20B260") + "\n" + page.Substring(page.IndexOf('\n') + 1));
                yield return Settle();
                Grab("book-wrapped");
            }
            SleepFlow.Decline();
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (_stage != null)
            {
                HudScreen.Reset();
                SleepFlow.Abandon();
                DemoClosingCard.CloseIfOpen();
                yield return _stage.TearDown();
                DemoBuild.Override = _demo;
                GameServices.Wallet = _wallet;
                GameServices.Save = _previous;
            }
        }
    }
}
