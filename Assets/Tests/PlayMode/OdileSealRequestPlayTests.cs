using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Odile's seal picture through real conversations over real frames: the shipped Odile and her shipped
    /// request, a real <see cref="WorldInteractor"/> and <see cref="DialoguePresenter"/>. She asks; a picture
    /// goes into his album the way the shutter puts it there and the camera's message is sent; the notebook's
    /// step ticks without a talk; she thanks him and pays once; after that she only says good morning to the
    /// seals. The shutter and the framing on the real Whelps are the album plate test's
    /// (<c>ZzPhotoAlbumPolaroidPlatePlayTests</c>). Headless-safe: nothing renders or reads pixels.
    /// </summary>
    public class OdileSealRequestPlayTests
    {
        const string OdileAsset = "Assets/_Project/Data/NPCs/OdileMarchand.asset";
        const string RequestAsset = "Assets/_Project/Data/Resources/PhotoRequests/OdileGreySeals.asset";
        const string StPeters = "region.st_peters";
        const float Reach = 1.8f;
        const int MaxSteps = 200;
        const int AlbumCapacity = 120;

        sealed class MemorySave : ISaveService
        {
            public MemorySave(SaveData data) { Current = data; }
            public SaveData Current { get; set; }
            public bool GetFlag(string key)
            {
                foreach (var f in Current.OnboardingFlags) if (f.Key == key) return f.Value;
                return false;
            }
            public void SetFlag(string key, bool value)
            {
                for (int i = 0; i < Current.OnboardingFlags.Count; i++)
                    if (Current.OnboardingFlags[i].Key == key) { Current.OnboardingFlags[i] = new SaveFlag(key, value); return; }
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public void Save() { }
        }

        sealed class Purse : IWallet
        {
            public int Money { get; private set; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount) { if (amount > Money) return false; Money -= amount; return true; }
        }

        readonly List<Object> _spawned = new List<Object>();
        MemorySave _save;
        Purse _purse;
        PhotoRequestDef _req;
        Interactable _odile;
        DialoguePresenter _presenter;
        WorldInteractor _interactor;
        Transform _player;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractionGate.Reset();
            InteractActorProbe.Clear();
            SupplyRunTalk.RunsSource = null;
            PhotoRequestTalk.RequestsSource = null;

            Spawn("AudioListener").AddComponent<AudioListener>();
            var camGo = Spawn("TestCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            _req = AssetDatabase.LoadAssetAtPath<PhotoRequestDef>(RequestAsset);
            Assert.IsNotNull(_req, RequestAsset);
            var npc = AssetDatabase.LoadAssetAtPath<NpcDef>(OdileAsset);
            Assert.IsNotNull(npc, OdileAsset);
            Assert.AreEqual(npc.Id, _req.GiverNpcId, "the shipped request is Odile's");

            _save = new MemorySave(SaveMigration.NewGame());
            _purse = new Purse();
            GameServices.Save = _save;
            GameServices.Wallet = _purse;
            PhotoRequestWatcher.Install();

            var go = Spawn(npc.Id);
            _odile = go.AddComponent<Interactable>();
            _odile.Configure(npc);
            _player = Spawn("Player").transform;
            _presenter = Spawn("DialoguePresenter").AddComponent<DialoguePresenter>();
            _interactor = Spawn("WorldInteractor").AddComponent<WorldInteractor>();
            _interactor.Configure(_player, _presenter, new[] { _odile }, Reach);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            InteractionGate.Reset();
            InteractActorProbe.Clear();
            GameServices.Reset();
        }

        GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        static IEnumerator Settle()
        {
            yield return null;
            yield return null;
        }

        /// <summary>Walk up to Odile, press, and hear every line to its end (closing any rows she offers).
        /// Returns each line as it stood whole.</summary>
        IEnumerator Talk(List<string> heard)
        {
            _player.position = _odile.transform.position + new Vector3(1f, 0f, 0f);
            yield return Settle();
            Assert.IsTrue(_interactor.BeginInteract(), "Odile is not in reach");
            yield return Settle();
            int steps = 0;
            while (_presenter.IsShowing && steps++ < MaxSteps)
            {
                if (_presenter.IsChoosing)
                {
                    int close = _presenter.Options.ToList().FindIndex(o => o.Id == DialogueOption.CloseId);
                    Assert.GreaterOrEqual(close, 0, "she offers no way to say goodbye");
                    while (_presenter.SelectedOption != close && steps++ < MaxSteps)
                    {
                        _presenter.MoveSelection(-1f);
                        yield return null;
                        _presenter.MoveSelection(0f);
                        yield return null;
                    }
                    _presenter.Advance();
                    yield return null;
                    continue;
                }
                if (_presenter.IsFilling) { _presenter.Advance(); yield return null; }
                heard.Add(_presenter.VisibleText);
                _presenter.Advance();
                yield return null;
            }
            Assert.IsFalse(_presenter.IsShowing, "the talk never ended");
            yield return Settle();
        }

        static bool Said(List<string> heard, string line) => heard.Any(h => h.Contains(line));

        [UnityTest]
        public IEnumerator SheAsks_HePicturesTheSeals_SheThanksHimOnce()
        {
            var first = new List<string>();
            yield return Talk(first);
            Assert.IsTrue(Said(first, _req.AskLines[0]), "she asks: " + string.Join(" | ", first));
            Assert.IsTrue(_save.GetFlag(_req.AskedFlag), "a heard ask sets her asked flag");
            Assert.IsFalse(_save.GetFlag(_req.PicturedFlag));

            var waiting = new List<string>();
            yield return Talk(waiting);
            Assert.IsTrue(Said(waiting, _req.ReminderLines[0]), "with nothing in his album she reminds him");

            // The shutter's write, then its message: a picture of seals lying out, as many as she wants.
            var subjects = new[]
            {
                new PhotoSubjectResult { SubjectId = _req.SubjectId, Count = _req.MinCount + 1, Pose = WildlifePose.Resting, Score = 80 },
            };
            PhotoRecordDto row = PhotoAlbumRows.Add(_save.Current, SavePlayerKeys.Local, 3600d * 9, StPeters, subjects, 1, AlbumCapacity);
            Assert.IsNotNull(row);
            EventBus.Publish(new PhotoTaken(SavePlayerKeys.Local, row.Number));
            yield return Settle();
            Assert.IsTrue(_save.GetFlag(_req.PicturedFlag), "the notebook's step ticks the moment the picture is kept");

            var thanks = new List<string>();
            yield return Talk(thanks);
            Assert.IsTrue(Said(thanks, _req.ThanksLines[0]), "she thanks him: " + string.Join(" | ", thanks));
            Assert.IsTrue(_save.GetFlag(_req.DoneFlag));
            Assert.AreEqual(_req.RewardMoney, _purse.Money, "paid once");

            var after = new List<string>();
            yield return Talk(after);
            Assert.IsTrue(Said(after, _req.AfterLines[0]), "after, only her good mornings to the seals");
            Assert.IsFalse(Said(after, _req.ThanksLines[0]));
            Assert.AreEqual(_req.RewardMoney, _purse.Money, "never paid twice");
        }
    }
}
