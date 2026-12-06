using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The two-handed containers, joined up</b>: a full fish tray, clam tote or lobster crate built from its
    /// shipped Def registers itself, is lifted with both hands by the interact press over real frames, rides the
    /// carrier, and is set down again; with a shovel in one hand the same press is refused and says so. The
    /// second test is an explicitly requested GPU picture (<c>-carryContainerPlates &lt;folder&gt;</c>; CI has no
    /// graphics device and skips it): the three containers full on the ground beside the player in St Peters.
    /// </summary>
    public class TwoHandContainerPlayTests
    {
        private const string Root = "Assets/_Project/Data/Boats/Containers/";

        private readonly List<Object> _spawned = new();
        private readonly List<string> _notices = new();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            EventBus.Clear<DevNotice>();
            EventBus.Subscribe<DevNotice>(OnNotice);
            _notices.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear<DevNotice>();
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
            Interactables.Clear();
            GameServices.Reset();
        }

        private void OnNotice(DevNotice n) => _notices.Add(n.Text);

        private static DeckContainerDef Load(string file)
        {
            var def = AssetDatabase.LoadAssetAtPath<DeckContainerDef>(Root + file + ".asset");
            Assert.IsNotNull(def, file);
            return def;
        }

        private static CatchItem Catch(string speciesId)
            => new CatchItem(speciesId, speciesId, FishCategory.Shellfish, 0.05f, 1, 0.5f, 1f, default);

        /// <summary>Fill to capacity with a catch the container takes (the first species its Def lists, or a
        /// clam for one that takes anything). Bounded: a refused catch fails the test instead of spinning.</summary>
        private static void Fill(CarriableBucket c)
        {
            string[] ok = c.Container != null ? c.Container.AcceptedSpeciesIds : null;
            string species = ok != null && ok.Length > 0 ? ok[0] : "fish.soft_shell_clam";
            for (int guard = 0; c.UsedUnits < c.CapacityUnits && guard <= c.CapacityUnits; guard++)
                Assert.IsTrue(c.TryAdd(Catch(species)), $"{c.DefId} refused {species}");
            Assert.AreEqual(c.CapacityUnits, c.UsedUnits);
        }

        private CarryHands Player(Vector2 at)
        {
            var go = new GameObject("Player");
            _spawned.Add(go);
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<PlayerWalkController>();
            go.AddComponent<IsoCharacterSprite>();
            var hands = go.AddComponent<CarryHands>();
            go.GetComponent<Rigidbody2D>().position = at;
            go.transform.position = at;
            return hands;
        }

        private static IInteractable Press(CarryHands hands)
        {
            InteractActor actor = InteractActor.For(hands.transform.position, Vector2.up, ControlMode.OnFoot);
            Assert.IsTrue(InteractResolver.TryResolveNow(actor, InteractResolver.DefaultFacingArcDegrees,
                                                         out IInteractable best), "nothing answered the press");
            best.Interact(actor);
            return best;
        }

        [UnityTest]
        public IEnumerator A_full_container_lifts_with_both_hands_and_is_refused_with_a_hand_busy(
            [Values("FishTray", "ClamTote", "LobsterCrate")] string file)
        {
            CarryHands hands = Player(new Vector2(40f, 0f));
            CarriableBucket c = CarriedContainerBuilder.Place(Load(file), null, new Vector2(40.4f, 0f), file + "#play");
            _spawned.Add(c.gameObject);
            Fill(c);
            yield return null;
            CollectionAssert.Contains(Interactables.Active, c, "it registered itself on enable");
            var presenter = c.GetComponent<CarriedContainerPresenter>();
            Assert.AreEqual(CarriedContainerFill.Full, presenter.Fill, "the presenter read the full hold on its own frame");

            Assert.AreSame(c, Press(hands));
            Assert.IsTrue(hands.Slots.SpansBoth, "lifted with both hands");
            Assert.AreSame(hands.transform, c.transform.parent, "it rides him");
            hands.GetComponent<Rigidbody2D>().position = new Vector2(44f, 2f);
            hands.transform.position = new Vector3(44f, 2f, 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(44f, c.transform.position.x, 1f, "it went with him");
            Assert.IsNotNull(c.GetComponent<SpriteRenderer>().sprite, "carried with the existing held presentation (no two-hand pose yet)");

            Assert.AreSame(c, Press(hands), "the same press sets it down");
            Assert.IsTrue(hands.Slots.IsEmpty);
            Assert.IsNull(c.transform.parent);
            yield return null;

            // A shovel in one hand: the full container is refused and says why; nothing moves.
            var def = ScriptableObject.CreateInstance<ToolDef>();
            def.Id = ToolDef.ShovelId;
            def.DisplayName = "shovel";
            _spawned.Add(def);
            var shovelGo = new GameObject("Shovel");
            _spawned.Add(shovelGo);
            shovelGo.transform.position = hands.transform.position;
            var shovel = shovelGo.AddComponent<CarriableTool>();
            shovel.Configure(def, shovelGo.AddComponent<SpriteRenderer>(), "tool.shovel#play");
            shovel.RefreshRegistration();
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            yield return null;

            Assert.AreSame(c, Press(hands), "the container claims the press so the refusal is spoken");
            Assert.IsFalse(CarriedItem.IsHeld(hands, c));
            Assert.IsTrue(CarriedItem.IsHeld(hands, shovel));
            Assert.AreEqual("That one needs both hands.", _notices[_notices.Count - 1]);
            yield return null;
            Assert.IsNull(c.transform.parent, "still on the ground");
        }

        // ---- the picture (GPU, on request) ----------------------------------------------------------

        private sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Containers_on_the_ground_beside_the_player()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-carryContainerPlates");
            if (at < 0 || at + 1 >= args.Length)
                Assert.Ignore("Container plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath);
            string output = args[at + 1];
            Directory.CreateDirectory(output);

            ISaveService previousSave = GameServices.Save;
            var save = new PlateSave();
            GameServices.Save = save;
            var stage = new WharfNightStage("StPeters", "CarryContainers");
            Behaviour lens = null;
            CameraFollow follow = null;
            int refX = 0, refY = 0;
            try
            {
                yield return stage.Load();
                ShellFlow.ContinueGame();
                foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                    opening.enabled = false;
                GameServices.Save = save;

                var clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
                Assert.IsNotNull(clock);
                clock.IsPaused = true;
                clock.IsHeld = false;
                double perDay = clock.Config.SecondsPerDay;
                Time.timeScale = 1f;
                clock.SeekTo((clock.DayIndex + 1) * perDay + perDay * 0.5);   // midday
                for (int i = 0; i < 6; i++) yield return null;
                yield return new WaitForSeconds(1f);
                Time.timeScale = 0f;
                foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                    typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(cycle, null);
                if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();

                var walk = Object.FindAnyObjectByType<PlayerWalkController>();
                Assert.IsNotNull(walk);
                Vector2 feet = walk.transform.position;
                string[] files = { "FishTray", "ClamTote", "LobsterCrate" };
                var placed = new List<CarriableBucket>();
                for (int i = 0; i < files.Length; i++)
                {
                    CarriableBucket c = CarriedContainerBuilder.Place(Load(files[i]), null,
                        feet + new Vector2(-0.9f - i * 0.95f, -0.2f), files[i] + "#plate");
                    Fill(c);
                    c.ShowFacing(4);   // facing south: frame 0, the long side to the camera
                    placed.Add(c);
                }

                yield return stage.FrameOn(feet + new Vector2(-1.4f, 0f));
                follow = Object.FindAnyObjectByType<CameraFollow>();
                if (follow != null) follow.enabled = false;
                lens = stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
                Assert.IsNotNull(lens);
                refX = (int)lens.GetType().GetProperty("refResolutionX").GetValue(lens);
                refY = (int)lens.GetType().GetProperty("refResolutionY").GetValue(lens);
                int ppu = (int)lens.GetType().GetProperty("assetsPPU").GetValue(lens);
                int height = Mathf.RoundToInt(7.03125f * 2f * ppu);   // the game lens
                lens.GetType().GetProperty("refResolutionY").SetValue(lens, height);
                lens.GetType().GetProperty("refResolutionX").SetValue(lens, Mathf.RoundToInt(height * stage.Camera.aspect));
                Vector3 cam = stage.Camera.transform.position;
                stage.Camera.transform.position = new Vector3(feet.x - 1.4f, feet.y, cam.z);
                for (int i = 0; i < 4; i++) yield return null;

                byte[] rgba = stage.Capture();
                var texture = new Texture2D(stage.Width, stage.Height, TextureFormat.RGBA32, false);
                texture.LoadRawTextureData(rgba);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(output, "containers-beside-player-native.png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                File.WriteAllText(Path.Combine(output, "containers-beside-player.txt"),
                    $"player={feet} hour={clock.HourOfDay:0.00} " + string.Join(" ", placed.ConvertAll(
                        c => $"{c.DefId}@{(Vector2)c.transform.position} {c.UsedUnits}/{c.CapacityUnits} {c.WeightKg:0.0}kg sprite={c.GetComponent<SpriteRenderer>().sprite.name}")));
                foreach (CarriableBucket c in placed) Object.Destroy(c.gameObject);
            }
            finally
            {
                if (lens != null)
                {
                    lens.GetType().GetProperty("refResolutionX").SetValue(lens, refX);
                    lens.GetType().GetProperty("refResolutionY").SetValue(lens, refY);
                }
                if (follow != null) follow.enabled = true;
                Time.timeScale = 1f;
                GameServices.Save = previousSave;
            }
            yield return stage.TearDown();
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
        }
    }
}
