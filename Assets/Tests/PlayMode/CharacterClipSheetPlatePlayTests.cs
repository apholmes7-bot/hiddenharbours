using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Contact sheets of character clips from the game's own mesh figure</b>: a committed skin drawn by
    /// <see cref="IsoCharacterFigureRenderer"/> ashore in St Peters at noon, through the game's camera at one
    /// screen pixel per art pixel, every frame of a clip in all eight facings (one row per facing, yaw 0, 45,
    /// ... 315 degrees, one column per frame), and a 4x strip of the key frames (0, a quarter, half, three
    /// quarters, last) at two facings (yaw 180, to the camera, and 135).
    ///
    /// <para><b>Opt-in.</b> Runs only with <c>HH_CLIP_SHEETS=1</c> in the editor's launch shell (and a graphics
    /// device). <c>HH_CLIP_SHEETS_SET</c> names what to draw as <c>skin:clip,clip;skin:clip</c> (skins by their
    /// file name under <c>Data/Characters/Skin</c>); <c>HH_CLIP_SHEETS_OUT</c> is the folder, under the project,
    /// the sheets land in (default <c>Evidence~/clip-sheets</c>). Otherwise every case is ignored before its
    /// first yield, so CI pays nothing.</para>
    ///
    /// <para><b>What it measures</b> (from pixels, against the same frame with the figure hidden): per clip and
    /// facing, how far the lowest figure row (the soles) moves across the frames, and the most the figure's
    /// mask moves sideways at the sole row between neighbouring frames. Written to <c>measures.txt</c> beside
    /// the sheets. Nothing is asserted beyond the figure drawing each clip it was asked for.</para>
    ///
    /// <para>St Peters is the start scene, so the shell is cleared with <see cref="ShellFlow.Reset"/>, never
    /// <c>StartNewGame()</c>, which would write the save every worktree shares. No scene is saved.</para>
    /// </summary>
    public class CharacterClipSheetPlatePlayTests
    {
        private const string EnvGate = "HH_CLIP_SHEETS";
        private const string StPetersScene = "StPeters";
        private const float NoonHour = 12f;
        private const int Facings = 8;
        private const int TileW = 40, TileH = 60, FeetFromBottom = 6;
        private const int MaskThreshold = 24;
        private const int StripScale = 4;
        private static readonly float[] KeyFractions = { 0f, 0.25f, 0.5f, 0.75f, 1f };

        private WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Plate_ClipSheets_FromTheGameFigure_StPetersNoon()
        {
            if (System.Environment.GetEnvironmentVariable(EnvGate) != "1")
                Assert.Ignore($"opt-in plate: set {EnvGate}=1 in the editor's launch shell to take it");
            WharfNightStage.RequireAGraphicsDevice();

            string set = System.Environment.GetEnvironmentVariable("HH_CLIP_SHEETS_SET");
            if (string.IsNullOrEmpty(set)) set = "fisher:idleLook,idlePockets,idleSky";
            string outRel = System.Environment.GetEnvironmentVariable("HH_CLIP_SHEETS_OUT");
            if (string.IsNullOrEmpty(outRel)) outRel = "Evidence~/clip-sheets";
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outRel));
            Directory.CreateDirectory(outDir);

            _stage = new WharfNightStage(StPetersScene, "clip-sheets");
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();

            IGameClock clock = GameServices.Clock;
            GameConfig config = GameServices.Config;
            Assert.IsNotNull(clock, "harness: St Peters registered no clock");
            Assert.IsNotNull(config, "harness: St Peters registered no GameConfig");
            clock.SeekTo((1.0 + NoonHour / 24.0) * config.SecondsPerDay);
            clock.TimeScale = 0f;
            for (int i = 0; i < 30; i++) yield return null;

            var walk = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk, "harness: no player walking in St Peters");
            Vector2 at = walk.transform.position;
            foreach (Renderer r in walk.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;

            yield return _stage.FrameOn(at + Vector2.up * 0.9f);
            _stage.Camera.orthographicSize = _stage.Height / 64f;   // one screen pixel per art pixel
            yield return null;

            var log = new StringBuilder();
            log.AppendLine($"St Peters, {NoonHour:0} h, figure at {at}, camera {_stage.Camera.transform.position} size {_stage.Camera.orthographicSize:0.000}, plate {_stage.Width}x{_stage.Height}");
            log.AppendLine($"tile {TileW}x{TileH} art px, soles {FeetFromBottom} px up the tile; rows = facings yaw 0..315 by 45 (row 0 at the top), columns = frames");
            int drawn = 0;

            foreach (string group in set.Split(';'))
            {
                string[] parts = group.Split(':');
                if (parts.Length != 2) continue;
                string skinName = parts[0].Trim();
                CharacterSkinDef skin = null;
                CharacterVisualDef visual = null;
#if UNITY_EDITOR
                skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"Assets/_Project/Data/Characters/Skin/{skinName}.asset");
                visual = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>("Assets/_Project/Data/Characters/FisherIso.asset");
#endif
                Assert.IsNotNull(skin, $"no skin {skinName}");
                Assert.IsNotNull(visual, "no FisherIso visual for the sort body");

                var root = _stage.Track(new GameObject("ClipSheetFigure_" + skinName));
                root.transform.position = at;
                var body = root.AddComponent<SpriteRenderer>();
                body.sprite = visual.IdleSheet[0];
                body.sharedMaterial = Resources.Load<Material>("PlayerSubmerge");
                body.sortingOrder = 1200;
                var go = new GameObject("Figure");
                go.transform.SetParent(root.transform, false);
                var figure = go.AddComponent<IsoCharacterFigureRenderer>();
                figure.Configure(skin);
                Assert.IsTrue(figure.EnterAshore(body), $"{skinName}: the figure refused to go ashore");
                body.forceRenderingOff = true;

                Vector3 feet = _stage.Camera.WorldToScreenPoint(at);
                int x0 = Mathf.Clamp(Mathf.RoundToInt(feet.x) - TileW / 2, 0, _stage.Width - TileW);
                int y0 = Mathf.Clamp(Mathf.RoundToInt(feet.y) - FeetFromBottom, 0, _stage.Height - TileH);

                figure.Visible = false;
                yield return null;
                byte[] empty = Crop(_stage.Capture(), _stage.Width, x0, y0, TileW, TileH);

                foreach (string clipRaw in parts[1].Split(','))
                {
                    string clipKey = clipRaw.Trim();
                    Assert.IsTrue(skin.TryGetClip(clipKey, out CharacterSkinDef.SkinClip clip), $"{skinName} has no clip {clipKey}");
                    int n = clip.FrameCount;
                    var sheet = new byte[TileW * n * TileH * Facings * 4];
                    var keys = new Dictionary<int, byte[]>();
                    var keyFrames = new List<int>();
                    foreach (float f in KeyFractions)
                    {
                        int k = Mathf.Clamp(Mathf.RoundToInt(f * (n - 1)), 0, n - 1);
                        if (!keyFrames.Contains(k)) keyFrames.Add(k);
                    }
                    int[] stripFacings = { 4, 3 };   // yaw 180 (to the camera) and 135 (three-quarter)

                    for (int dir = 0; dir < Facings; dir++)
                    {
                        int soleMin = int.MaxValue, soleMax = int.MinValue, worstSide = 0, prevLeft = -1, prevRight = -1;
                        for (int frame = 0; frame < n; frame++)
                        {
                            Assert.IsTrue(figure.SetPose(clipKey, frame), $"{skinName} {clipKey} f{frame}: SetPose refused");
                            figure.SetAshoreYaw(skin.AzimuthCounterClockwise ? -45f * dir : 45f * dir);
                            figure.Visible = true;
                            body.forceRenderingOff = true;
                            yield return null;
                            byte[] tile = Crop(_stage.Capture(), _stage.Width, x0, y0, TileW, TileH);
                            Assert.AreEqual(clipKey, figure.DrawnStateKey, $"{skinName}: the figure is not drawing {clipKey}");

                            int sole = LowestMaskRow(tile, empty, out int left, out int right);
                            if (sole >= 0)
                            {
                                soleMin = Mathf.Min(soleMin, sole);
                                soleMax = Mathf.Max(soleMax, sole);
                                if (prevLeft >= 0) worstSide = Mathf.Max(worstSide, Mathf.Max(Mathf.Abs(left - prevLeft), Mathf.Abs(right - prevRight)));
                                prevLeft = left; prevRight = right;
                            }
                            int row = Facings - 1 - dir;   // row 0 (yaw 0) at the top of the PNG (bottom-left origin)
                            Blit(tile, TileW, TileH, sheet, TileW * n, frame * TileW, row * TileH);
                            if (keyFrames.Contains(frame) && System.Array.IndexOf(stripFacings, dir) >= 0) keys[dir * 1000 + frame] = tile;
                            drawn++;
                        }
                        log.AppendLine($"{skinName} {clipKey} yaw {dir * 45,3}: {n} frames, sole row {soleMin}..{soleMax} (spread {soleMax - soleMin} px), widest sideways step at the sole row between frames {worstSide} px");
                    }
                    string stem = $"{skinName}.{clipKey}";
                    SavePng(Path.Combine(outDir, stem + ".sheet-8-facings.png"), sheet, TileW * n, TileH * Facings);
                    // the strip: key frames in order, at the first strip facing then the second, at 4x
                    var ordered = new List<byte[]>();
                    foreach (int sd in stripFacings)
                        foreach (int k in keyFrames) ordered.Add(keys[sd * 1000 + k]);
                    byte[] strip = Concat(ordered, TileW, TileH);
                    int sw = TileW * ordered.Count;
                    SavePng(Path.Combine(outDir, stem + ".keys-4x.png"), Scale(strip, sw, TileH, StripScale), sw * StripScale, TileH * StripScale);
                    log.AppendLine($"{stem}: key frames {string.Join(", ", keyFrames)} at yaw {stripFacings[0] * 45} then {stripFacings[1] * 45}");
                }
                figure.Visible = false;
            }

            File.WriteAllText(Path.Combine(outDir, "measures.txt"), log.ToString());
            Debug.Log($"[clip-sheets] {drawn} cells drawn into {outDir}\n{log}");
            Assert.Greater(drawn, 0, "nothing was drawn");
        }

        /// <summary>The lowest tile row (from the bottom) where the frame differs from the empty frame, and the
        /// left and right ends of the figure on that row. -1 when the figure is not in the tile.</summary>
        private static int LowestMaskRow(byte[] tile, byte[] empty, out int left, out int right)
        {
            left = right = -1;
            for (int y = 0; y < TileH; y++)
            {
                for (int x = 0; x < TileW; x++)
                {
                    int i = (y * TileW + x) * 4;
                    int d = System.Math.Abs(tile[i] - empty[i]) + System.Math.Abs(tile[i + 1] - empty[i + 1]) + System.Math.Abs(tile[i + 2] - empty[i + 2]);
                    if (d < MaskThreshold) continue;
                    if (left < 0) left = x;
                    right = x;
                }
                if (left >= 0) return y;
            }
            return -1;
        }

        private static byte[] Crop(byte[] rgba, int width, int x0, int y0, int w, int h)
        {
            var o = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                System.Buffer.BlockCopy(rgba, ((y0 + y) * width + x0) * 4, o, y * w * 4, w * 4);
            return o;
        }

        private static void Blit(byte[] tile, int w, int h, byte[] dst, int dstW, int dx, int dy)
        {
            for (int y = 0; y < h; y++)
                System.Buffer.BlockCopy(tile, y * w * 4, dst, ((dy + y) * dstW + dx) * 4, w * 4);
        }

        private static byte[] Concat(List<byte[]> tiles, int w, int h)
        {
            int n = tiles.Count, rowBytes = w * n * 4;
            var o = new byte[rowBytes * h];
            for (int t = 0; t < n; t++)
                for (int y = 0; y < h; y++)
                    System.Buffer.BlockCopy(tiles[t], y * w * 4, o, y * rowBytes + t * w * 4, w * 4);
            return o;
        }

        private static byte[] Scale(byte[] rgba, int w, int h, int k)
        {
            var o = new byte[w * k * h * k * 4];
            for (int y = 0; y < h * k; y++)
                for (int x = 0; x < w * k; x++)
                    System.Buffer.BlockCopy(rgba, ((y / k) * w + x / k) * 4, o, (y * w * k + x) * 4, 4);
            return o;
        }

        private static void SavePng(string path, byte[] rgbaBottomLeft, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgbaBottomLeft);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[clip-sheets] written: {path}");
        }
    }
}
