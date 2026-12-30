using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public class SpareMorningPlatePlayTests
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
                GameServices.Clock.SeekTo(Current.GameTimeSeconds);
            }
        }

        static IEnumerator Settle()
        {
            for (int i = 0; i < 5; i++) yield return null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FromTheFirstLandingToGinnysWord()
        {
            var args = System.Environment.GetCommandLineArgs();
            int pos = System.Array.IndexOf(args, "-spareShots");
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
            save.SetFlag(IslandWeekFactRecorder.FishFromDoryKey, true);
            save.SetFlag(IslandWeekFactRecorder.ShellfishSoldKey, true);
            save.SetFlag(OnboardingFlags.OnboardedKey, true);
            save.Current.RepairedBoats.Add("boat.dory");
            save.Current.OwnedLicenses.Add("license.cod");
            GameServices.Save = save;
            _stage = new WharfNightStage("StPeters", "SpareMornings", 540);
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
            if (dir != null) yield return _stage.FrameOn(player.position);
            Object.FindAnyObjectByType<CameraFollow>().enabled = false;
            Time.timeScale = 1f;
            var cam = _stage.Camera;

            void Grab(string name)
            {
                if (dir == null) return;
                var tex = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                tex.LoadRawTextureData(_stage.Capture());
                File.WriteAllBytes(Path.Combine(dir.FullName, name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }

            var rose = Resources.Load<IslandErrandDef>("IslandErrands/RosePost");
            var basil = Resources.Load<IslandErrandDef>("IslandErrands/BasilPots");
            var eileen = Resources.Load<IslandErrandDef>("IslandErrands/EileenWaltz");
            clock.SeekTo((3 + 18d / 24) * clock.Config.SecondsPerDay);
            save.Reload();
            yield return Settle();

            IEnumerator Talk(int day, double hour, string id, string option, string invitation, string picture)
            {
                clock.SeekTo((day - 1 + hour / 24) * clock.Config.SecondsPerDay);
                yield return Settle();
                var npc = villagers.First(v => v.Npc != null && v.Npc.Id == id);
                save.SetFlag(npc.CompletionFlag, true);
                // The clock jumps hours here. Somebody caught in an overheard chat stays where it began until it ends.
                var held = npc.GetComponent<VillagerRoutine>();
                float until = Time.realtimeSinceStartup + 60f;
                while (held.HoldPhase != ConversationHoldPhase.Idle && Time.realtimeSinceStartup < until) yield return null;
                Assert.AreEqual(ConversationHoldPhase.Idle, held.HoldPhase, id + " is free to talk");
                yield return Settle();
                var at = npc.transform.position;
                Debug.Log($"Spare visit {npc.name} {at} {npc.isActiveAndEnabled} {clock.HourOfDay}");
                // A clock jump can leave the speaker hidden until the throttled interior check.
                // Approach from the aisle and let the regular doorway and physics checks run.
                foreach (var offset in new[] { id == "npc.eileen_doiron" ? Vector3.down : Vector3.right,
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
                foreach (var c in Object.FindObjectsByType<Canvas>())
                    if (dir != null && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        c.renderMode = RenderMode.ScreenSpaceCamera;
                        c.worldCamera = cam;
                        c.sortingOrder += 30000;
                        c.planeDistance = cam.nearClipPlane + 0.1f;
                    }
                yield return Settle();
                if (picture == "rose")
                {
                    var panel = Object.FindAnyObjectByType<QuestPanelPresenter>();
                    Debug.Log("Spare tasks " + panel.Text);
                    foreach (var job in new[] { rose, basil, eileen }) StringAssert.Contains(job.OfferNote, panel.Text);
                    Grab("tasks");
                }
                var routine = npc.GetComponent<VillagerRoutine>();
                Debug.Log($"Spare pose {id} enabled={npc.isActiveAndEnabled} walking={routine.Pose.Walking} block={routine.Pose.BlockIndex} varied={routine.IsVariedToday}");
                actor.Configure(player, presenter, new[] { npc }, 2, 360);
                Assert.IsTrue(actor.BeginInteract(), $"{npc.name}, player at {player.position}, enabled={npc.isActiveAndEnabled}, blocked={InteractionGate.IsBlocked}");
                yield return Settle();
                if (presenter.IsFilling) presenter.Advance();
                yield return Settle();
                Debug.Log("Spare words " + presenter.VisibleText);
                if (invitation != null)
                {
                    Grab(picture);
                    Assert.AreEqual(invitation, presenter.VisibleText, id);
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
                        if (invitation == null || picture == "rose") Grab("reply-" + picture);
                        Debug.Log("Spare reply " + presenter.VisibleText);
                    }
                }
                Assert.IsFalse(presenter.IsShowing);
                if (option != null) Assert.IsTrue(picked, id);
                yield return Settle();
            }

            yield return Talk(5, 7.8, rose.Offer.NpcId, rose.Offer.OptionId, rose.Invitation, "rose");
            Assert.IsTrue(save.GetFlag(rose.AcceptedFlag));
            yield return Talk(5, 10, basil.Offer.NpcId, basil.Arrangement.PotsOptionId, basil.Invitation, "basil");
            Assert.AreEqual(2, PotLocker.OwnedCount(save.Current, "trap.lobster"));
            yield return Talk(5, 11, eileen.Offer.NpcId, eileen.Offer.OptionId, eileen.Invitation, "eileen");
            save.Reload();
            Assert.IsTrue(save.GetFlag(rose.AcceptedFlag));
            Assert.IsTrue(save.GetFlag(eileen.AcceptedFlag));
            Assert.IsTrue(UnderLicence.Stands(basil.Arrangement, save.Current));
            Assert.IsFalse(basil.Available(save, 6));
            yield return Talk(6, 11, rose.Delivery.NpcId, rose.Delivery.OptionId, null, "dougie");
            Assert.AreEqual(rose.RewardMoney, GameServices.Wallet.Money);
            yield return Talk(6, 20.5, eileen.Delivery.NpcId, eileen.Delivery.OptionId, null, "waltz");
            save.Reload();
            foreach (var job in new[] { rose, eileen })
            {
                Assert.IsTrue(save.GetFlag(job.DoneFlag));
                Assert.IsFalse(job.Available(save, 6));
                Assert.IsNull(IslandErrands.Pick(job, true, save, GameServices.Wallet, true));
            }
            Assert.IsNull(UnderLicenceTalk.TakePots(basil.Arrangement, save, true));
            Assert.AreEqual(2, PotLocker.OwnedCount(save.Current, "trap.lobster"));
            Assert.AreEqual(rose.RewardMoney, save.Current.Money);
            Assert.IsFalse(save.GetFlag(DemoWeek.EndedKey));
            yield return Talk(7, 19, "npc.aunt_ginny", null, null, null);
            Assert.IsTrue(save.GetFlag(DemoWeek.EndedKey));
            Assert.IsTrue(DemoClosingCard.IsOpen);
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (_stage != null)
            {
                DemoClosingCard.CloseIfOpen();
                yield return _stage.TearDown();
                DemoBuild.Override = _demo;
                GameServices.Wallet = _wallet;
                GameServices.Save = _previous;
            }
        }
    }
}
