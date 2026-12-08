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
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The fish-tote pallet, seen</b>: an explicitly requested GPU evidence run
    /// (<c>-palletFishTotePlates &lt;folder&gt;</c>; CI has no graphics device and skips it). In St Peters at
    /// midday, read-only (nothing is saved, the scene is not edited): a pallet of bait set down on the wharf at
    /// all eight facings, full and half, and the shipped forklift carrying a full one on her forks, then setting
    /// it down. Each plate at the game's lens and a 3x crop of the pallets.
    /// </summary>
    public class PalletFishTotePlatePlayTests
    {
        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const string ForkliftPath = "Assets/_Project/Data/Vehicles/Forklift.asset";
        const string BaitPath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Bait.asset";
        // The art draft's two fish-tote loads: 300 kg of bait in 12 totes, 150 kg in 6.
        const float FullKg = 300f, HalfKg = 150f;
        // The St Peters wharf by the player is under four metres deep: two rows of pallets fill it, so the forklift
        // works on the same stretch once they are cleared, side-on (facing west), just west of the player.
        const float Spacing = 1.6f, RowGap = 2.0f, RowsAbovePlayer = 1.67f, ForkHeading = 90f, CarryLift = 0.6f;
        static readonly Vector2 ForkliftFromPlayer = new Vector2(-2.6f, 0.67f);
        const int Zoom = 3, Facings = 8;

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

        [UnityEngine.TestTools.UnityTest, Timeout(900000)]
        public IEnumerator FishTotes_set_down_at_eight_facings_and_carried_on_the_forklift()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-palletFishTotePlates");
            if (at < 0 || at + 1 >= args.Length)
                Assert.Ignore("Fish-tote pallet plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath);
            string output = args[at + 1];
            Directory.CreateDirectory(output);

            ISaveService previousSave = GameServices.Save;
            var save = new PlateSave();
            GameServices.Save = save;
            var stage = new WharfNightStage("StPeters", "PalletFishTotes");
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
                Vector2 origin = OriginFrom(args, feet);

                PalletDef kind = Load<PalletDef>(PalletPath);
                IslandGoodDef bait = Load<IslandGoodDef>(BaitPath);

                // ---- set down on the wharf: full above, half below, the eight facings left to right ----------
                var placed = new List<Pallet>();
                for (int line = 0; line < 2; line++)
                for (int d = 0; d < Facings; d++)
                {
                    Vector2 p = origin + new Vector2(d * Spacing, -line * RowGap);
                    Pallet pallet = Place(stage, kind, $"pallet.plate_totes_{(line == 0 ? "full" : "half")}_{d}", p, d * 45f);
                    Assert.IsTrue(pallet.TryLoad(bait, line == 0 ? FullKg : HalfKg));
                    placed.Add(pallet);
                }

                Vector2 centre = origin + new Vector2(Spacing * 3.5f + 1.0f, -RowGap * 0.5f + 0.4f);
                yield return stage.FrameOn(centre);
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

                var subjects = new List<Vector2>();
                foreach (Pallet p in placed) subjects.Add(p.Position);
                Shoot(stage, output, "fish-totes-set-down-eight-facings", subjects);
                log.AppendLine($"player={feet} origin={origin} hour={clock.HourOfDay:0.00}");
                foreach (Pallet p in placed) log.AppendLine(Describe(p));
                foreach (Pallet p in placed) Object.Destroy(p.gameObject);

                // ---- the forklift on the same stretch of wharf, a full pallet of totes on her forks -----------
                VehicleDef def = Load<VehicleDef>(ForkliftPath);
                Assert.IsNotNull(def.Forks, def.Id + " names no forks");
                Vector2 machineAt = feet + ForkliftFromPlayer;
                var go = stage.Track(new GameObject("Forklift@plate", typeof(Rigidbody2D)));
                go.SetActive(false);
                go.transform.SetPositionAndRotation(machineAt, Quaternion.Euler(0f, 0f, ForkHeading));
                go.GetComponent<Rigidbody2D>().gravityScale = 0f;
                var parked = go.AddComponent<ParkedVehicle>();
                parked.Configure(def, drivable: true);
                go.SetActive(true);
                for (int i = 0; i < 2; i++) yield return null;
                var forks = go.GetComponent<ForkCarrier>();
                Assert.IsNotNull(forks);
                Vector2 under = ForkMath.ToWorld(go.transform.position, ForkHeading,
                                                 def.ForkMountLocal + new Vector2(0f, kind.DepthMeters * 0.5f));
                Pallet carried = Place(stage, kind, "pallet.plate_totes_carried", under, ForkHeading);
                Assert.IsTrue(carried.TryLoad(bait, FullKg));
                forks.LiftDemand = 1f;
                for (int i = 0; i < 2000 && (forks.Load == null || forks.LiftMeters < CarryLift); i++) forks.Step(0.02f);
                forks.LiftDemand = 0f;
                Assert.That(forks.Load, Is.SameAs(carried), $"the forks never took the pallet (refusal {forks.LastRefusal})");
                for (int i = 0; i < 4; i++) yield return null;
                var forkSubjects = new List<Vector2> { machineAt, carried.Position, feet };
                Shoot(stage, output, "fish-totes-on-the-forklift", forkSubjects);
                log.AppendLine($"forklift={machineAt} heading={ForkHeading} lift={forks.LiftMeters:0.00} " + Describe(carried));

                // ---- the forklift lowers her forks and sets the pallet down ----------------------------------
                forks.LiftDemand = -1f;
                for (int i = 0; i < 2000 && forks.LiftMeters > 0f; i++) forks.Step(0.02f);
                forks.LiftDemand = 0f;
                Time.timeScale = 1f;
                for (int i = 0; i < 4; i++) yield return null;
                Time.timeScale = 0f;
                for (int i = 0; i < 2; i++) yield return null;
                Shoot(stage, output, "fish-totes-forklift-set-down", forkSubjects);
                log.AppendLine($"after set-down: lift={forks.LiftMeters:0.00} " + Describe(carried));
                File.WriteAllText(Path.Combine(output, "fish-tote-plates.txt"), log.ToString());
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

        /// <summary>The rows start left of the player unless <c>-palletFishToteOrigin x,y</c> names a wharf spot.</summary>
        static Vector2 OriginFrom(string[] args, Vector2 feet)
        {
            int at = System.Array.IndexOf(args, "-palletFishToteOrigin");
            if (at >= 0 && at + 1 < args.Length)
            {
                string[] xy = args[at + 1].Split(',');
                return new Vector2(float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture),
                                   float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture));
            }
            return feet + new Vector2(-1.5f - Spacing * (Facings - 1), RowsAbovePlayer);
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

        /// <summary>The plate at the game's lens, and a 3x nearest-neighbour crop around the subjects.</summary>
        static void Shoot(WharfNightStage stage, string dir, string name, List<Vector2> subjects)
        {
            byte[] rgba = stage.Capture();
            int w = stage.Width, h = stage.Height;
            WritePng(Path.Combine(dir, name + "-native.png"), rgba, w, h);

            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Vector2 s in subjects)
            {
                Vector3 sp = stage.Camera.WorldToScreenPoint(s);
                minX = Mathf.Min(minX, sp.x); maxX = Mathf.Max(maxX, sp.x);
                minY = Mathf.Min(minY, sp.y); maxY = Mathf.Max(maxY, sp.y);
            }
            const int pad = 48;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(minX) - pad, 0, w - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(minY) - pad / 2, 0, h - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(maxX) + pad, x0 + 1, w);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(maxY) + pad * 4, y0 + 1, h);   // the stacks stand tall above their ground point
            int cw = x1 - x0, ch = y1 - y0;
            var big = new byte[cw * Zoom * ch * Zoom * 4];
            for (int y = 0; y < ch * Zoom; y++)
            for (int x = 0; x < cw * Zoom; x++)
            {
                int src = ((y0 + y / Zoom) * w + x0 + x / Zoom) * 4;
                int dst = (y * cw * Zoom + x) * 4;
                big[dst] = rgba[src]; big[dst + 1] = rgba[src + 1]; big[dst + 2] = rgba[src + 2]; big[dst + 3] = 255;
            }
            WritePng(Path.Combine(dir, name + "-3x.png"), big, cw * Zoom, ch * Zoom);
        }

        static void WritePng(string path, byte[] rgba, int w, int h)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(rgba);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
    }
}
#endif
