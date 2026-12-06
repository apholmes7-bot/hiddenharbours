#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The pallet pictures, seen</b>: an explicitly requested GPU evidence run
    /// (<c>-palletLoadPlates &lt;folder&gt;</c>; CI has no graphics device and skips it). In St Peters at
    /// midday, read-only (nothing is saved, the scene is not edited): a row of pallets on the ground beside
    /// the player (bare, groceries half and full, propane half and full, a mixed load in the wrapped
    /// fallback, and the full loads at a diagonal), and a full propane pallet raised on the stand-in fork
    /// machine (the utility quad's body wearing the shipped tractor forks at a hand-placed heel).
    /// </summary>
    public class PalletLoadPlatePlayTests
    {
        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const string ForksPath = "Assets/_Project/Data/Vehicles/Implements/TractorForks.asset";
        const string QuadPath = "Assets/_Project/Data/Vehicles/UtilityQuad.asset";
        const string GoodsRoot = "Assets/_Project/Data/Resources/IslandSupply/Goods/";
        static readonly Vector2 ForkHeel = new Vector2(0f, 1.0f);

        private sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        static T Load<T>(string path) where T : Object
        {
            var t = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(t, path);
            return t;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Pallet_loads_on_the_ground_and_on_the_forks()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-palletLoadPlates");
            if (at < 0 || at + 1 >= args.Length)
                Assert.Ignore("Pallet plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath);
            string output = args[at + 1];
            Directory.CreateDirectory(output);

            ISaveService previousSave = GameServices.Save;
            var save = new PlateSave();
            GameServices.Save = save;
            var stage = new WharfNightStage("StPeters", "PalletLoads");
            Behaviour lens = null;
            CameraFollow follow = null;
            int refX = 0, refY = 0;
            var log = new StringBuilder();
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
                foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                    typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(cycle, null);
                if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();

                var walk = Object.FindAnyObjectByType<PlayerWalkController>();
                Assert.IsNotNull(walk);
                Vector2 feet = walk.transform.position;

                PalletDef kind = Load<PalletDef>(PalletPath);
                IslandGoodDef groceries = Load<IslandGoodDef>(GoodsRoot + "Groceries.asset");
                IslandGoodDef propane = Load<IslandGoodDef>(GoodsRoot + "Propane.asset");

                // ---- on the ground beside the player ---------------------------------------------------
                var row = new (string name, IslandGoodDef a, float ua, IslandGoodDef b, float ub, float heading)[]
                {
                    ("bare", null, 0f, null, 0f, 180f),
                    ("groceries_half", groceries, 214f, null, 0f, 180f),
                    ("groceries_full", groceries, 428f, null, 0f, 180f),
                    ("propane_half", propane, 90.7f, null, 0f, 180f),
                    ("propane_full", propane, 181.4f, null, 0f, 180f),
                    ("mixed_wrapped", groceries, 200f, propane, 60f, 180f),
                    ("groceries_full_se", groceries, 428f, null, 0f, 135f),
                    ("propane_full_sw", propane, 181.4f, null, 0f, 225f),
                };
                var placed = new List<Pallet>();
                for (int i = 0; i < row.Length; i++)
                {
                    int col = i % 4, line = i / 4;
                    Vector2 p = feet + new Vector2(-1.5f - col * 1.5f, 0.2f - line * 2.0f);
                    Pallet pallet = Place(stage, kind, "pallet.plate_" + row[i].name, p, row[i].heading);
                    if (row[i].a != null) Assert.IsTrue(pallet.TryLoad(row[i].a, row[i].ua), row[i].name);
                    if (row[i].b != null) Assert.IsTrue(pallet.TryLoad(row[i].b, row[i].ub), row[i].name);
                    placed.Add(pallet);
                }

                yield return stage.FrameOn(feet + new Vector2(-3.2f, -0.8f));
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
                for (int i = 0; i < 4; i++) yield return null;
                Write(stage, Path.Combine(output, "pallets-beside-player-native.png"));
                log.AppendLine($"player={feet} hour={clock.HourOfDay:0.00}");
                foreach (Pallet p in placed) log.AppendLine(Describe(p));
                foreach (Pallet p in placed) Object.Destroy(p.gameObject);

                // ---- raised on the stand-in fork machine ---------------------------------------------
                Time.timeScale = 1f;
                Vector2 machineAt = feet + new Vector2(-2.5f, -1.0f);
                const float machineHeading = 90f;   // facing west: the load beside her, side-on to the camera
                var def = Object.Instantiate(Load<VehicleDef>(QuadPath));
                stage.Track(def);
                def.Forks = Load<ForkImplementDef>(ForksPath);
                def.ForkMountLocal = ForkHeel;
                var machineGo = stage.Track(new GameObject("StandInForkMachine"));
                machineGo.SetActive(false);
                machineGo.transform.SetPositionAndRotation(machineAt, Quaternion.Euler(0f, 0f, machineHeading));
                var rb = machineGo.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
                VehicleController controller = machineGo.AddComponent<VehicleController>();
                controller.SetVehicle(def);
                ForkCarrier forks = machineGo.AddComponent<ForkCarrier>();
                machineGo.SetActive(true);
                VehicleSkinner.Apply(machineGo, def, controller);

                Vector2 under = machineAt + (Vector2)(Quaternion.Euler(0f, 0f, machineHeading)
                                * new Vector3(0f, ForkHeel.y + kind.DepthMeters * 0.5f, 0f));
                Pallet raised = Place(stage, kind, "pallet.plate_raised", under, machineHeading);
                Assert.IsTrue(raised.TryLoad(propane, 181.4f));
                forks.LiftDemand = 1f;
                int steps = 0;
                while (forks.Load == null || forks.LiftMeters < 1.2f)
                {
                    Assert.Less(steps++, 3000, $"the forks never took the pallet up (refusal {forks.LastRefusal}).");
                    yield return new WaitForFixedUpdate();
                }
                forks.LiftDemand = 0f;
                for (int i = 0; i < 4; i++) yield return null;
                Time.timeScale = 0f;
                for (int i = 0; i < 2; i++) yield return null;
                Write(stage, Path.Combine(output, "pallet-raised-on-forks-native.png"));
                log.AppendLine($"machine={machineAt} heading={machineHeading} forksLift={forks.LiftMeters:0.00} " + Describe(raised));
                File.WriteAllText(Path.Combine(output, "pallet-plates.txt"), log.ToString());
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

        static Pallet Place(WharfNightStage stage, PalletDef kind, string key, Vector2 at, float heading)
        {
            var go = stage.Track(new GameObject(key));
            go.SetActive(false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, heading));
            Pallet pallet = go.AddComponent<Pallet>();
            pallet.Configure(kind, key);
            go.SetActive(true);
            return pallet;
        }

        static string Describe(Pallet p)
        {
            var pic = p.GetComponent<PalletPicture>();
            Sprite s = pic != null ? pic.Shown : null;
            return $"{p.LiftableId}@{p.Position} heading={p.HeadingDegrees:0} lift={p.LiftMeters:0.00} " +
                   $"support={p.Support} gross={p.GrossMassKg:0}kg sprite={(s != null ? s.name : "none")} " +
                   $"order={(pic != null ? pic.Renderer.sortingOrder : 0)}";
        }

        static void Write(WharfNightStage stage, string path)
        {
            byte[] rgba = stage.Capture();
            var texture = new Texture2D(stage.Width, stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(rgba);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
    }
}
#endif
