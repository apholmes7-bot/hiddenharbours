using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Evidence plates of every lamp-bearing hull at night</b>: each hull spawned on open water off the
    /// St Peters wharf at 02:00, under way, searchlight lit, photographed at the game lens and at a tight
    /// lens from two facings, and composed into contact sheets. Also the island lobster boat from the
    /// owner's view (heading east, tight lens), and a measured table of where each searchlight's beam
    /// starts against where her lamp is.
    ///
    /// <para><b>Runs only when asked</b>: <c>-boatLampPlates &lt;dir&gt;</c> on the editor's command line.
    /// Without it the case is ignored, so a normal sweep pays nothing. Needs a GPU.</para>
    /// </summary>
    public class ZzBoatLampPlates
    {
        const string SceneName = "StPeters";
        const string CleanupSceneName = "ZzBoatLampPlatesCleanup";
        const string MeshFolder = "Assets/_Project/Data/Boats/HullMeshes";
        const string DoryMesh = MeshFolder + "/DoryIsoHullMesh.asset";
        const string IslandLobsterMesh = MeshFolder + "/LobsterInshoreHardtopNorthumberlandIsoHullMesh.asset";

        const int CellW = 960, CellH = 540;
        const int OwnerW = 1920, OwnerH = 1080;
        const int HullsPerSheet = 4;
        // The owner's picture: the island boat's 6 m from transom to wheelhouse front across ~1380 px of
        // a 1080-high frame, so about 4.7 m of world height.
        const float TightWorldHeight = 4.7f;
        const float HelmMargin = 1.2f;

        static readonly float[] Headings = { 90f, 225f };   // compass: bow to screen right; bow toward the camera, left

        readonly List<Object> _spawned = new List<Object>();
        Camera _cam;
        CameraFollow _follow;
        RenderTexture _rt;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            foreach (Object o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            Scene clean = SceneManager.GetSceneByName(CleanupSceneName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(CleanupSceneName);
            if (clean.IsValid()) SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == SceneName)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
        }

        static string OutDir()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-boatLampPlates") return args[i + 1];
            return null;
        }

        [UnityTest]
        public IEnumerator EveryLampedHull_AtNight_TwoFacings_TwoLenses()
        {
            string dir = OutDir();
            if (string.IsNullOrEmpty(dir)) { Assert.Ignore("evidence plates: pass -boatLampPlates <dir> to run"); yield break; }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { Assert.Ignore("no graphics device"); yield break; }
#if !UNITY_EDITOR
            Assert.Ignore("needs the AssetDatabase");
            yield break;
#else
            Directory.CreateDirectory(dir);

            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 6; i++) yield return null;

            Assert.IsTrue(GameServices.Clock != null && GameServices.Config != null, "St Peters registers a clock");
            Assert.IsTrue(TryOpenWater(out Vector2 water), "open water off the wharf");

            yield return SetNight(2f);

            _follow = Object.FindFirstObjectByType<CameraFollow>();
            float authored = _follow != null ? _follow.WorldHeightFor(CameraFraming.Boat) : 14f;
            if (_follow != null) _follow.enabled = false;
            _cam = Camera.main;
            Assert.IsNotNull(_cam, "a main camera");
            _rt = new RenderTexture(CellW, CellH, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            _cam.targetTexture = _rt;
            for (int i = 0; i < 6; i++) yield return null;

            var report = new StringBuilder();
            report.AppendLine("hull | heading | lamp | beam-origin vs lamp (m, world) | lamp world");

            var hulls = new List<(string Path, HullMeshDef Def)>();
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { MeshFolder }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var d = AssetDatabase.LoadAssetAtPath<HullMeshDef>(p);
                if (d != null && d.Lamps != null && d.Lamps.Length > 0) hulls.Add((p, d));
            }
            hulls.Sort((a, b) => string.CompareOrdinal(a.Path, b.Path));
            var dory = AssetDatabase.LoadAssetAtPath<HullMeshDef>(DoryMesh);
            if (dory != null) hulls.Add((DoryMesh, dory));
            Debug.Log($"[boat-lamp-plates] {hulls.Count} hulls; game lens authored {authored:0.0} m; water at {water}");

            int sheet = 0;
            for (int start = 0; start < hulls.Count; start += HullsPerSheet)
            {
                int rows = Mathf.Min(HullsPerSheet, hulls.Count - start);
                var sheetPx = new byte[CellW * 4 * CellH * rows * 4];
                var names = new List<string>();
                for (int r = 0; r < rows; r++)
                {
                    var (path, def) = hulls[start + r];
                    names.Add(Path.GetFileNameWithoutExtension(path).Replace("IsoHullMesh", ""));
                    float length = def.Mesh != null ? def.Mesh.bounds.size.y : 10f;
                    float game = CameraZoomPolicy.HelmWorldHeightMeters(authored, length, HelmMargin, def.ElevationDeg,
                                                                        (float)CellW / CellH);
                    for (int h = 0; h < Headings.Length; h++)
                    {
                        GameObject root = Spawn(def, water, Headings[h], path == DoryMesh, out BoatLamps lamps,
                                                out BoatSpotlight beam, out IsoFacetHullRenderer hull);
                        for (int i = 0; i < 8; i++) yield return null;
                        Measure(report, names[r], Headings[h], lamps, beam, hull);

                        Vector2 focus = FocusOf(def, hull, root);
                        yield return Frame(root.transform.position, game);
                        Blit(sheetPx, rows, h, r, Capture());
                        yield return Frame(focus, TightWorldHeight);
                        Blit(sheetPx, rows, 2 + h, r, Capture());

                        Object.Destroy(root);
                        _spawned.Remove(root);
                        yield return null;
                    }
                }
                string file = Path.Combine(dir, $"sheet-{sheet:00}-{string.Join("_", names)}.png");
                if (file.Length > 200) file = Path.Combine(dir, $"sheet-{sheet:00}.png");
                Save(file, sheetPx, CellW * 4, CellH * rows);
                File.AppendAllText(Path.Combine(dir, "sheets.txt"),
                    $"sheet-{sheet:00}: rows top to bottom = {string.Join(", ", names)}; columns = game lens E, game lens SW, tight E, tight SW\n");
                sheet++;
            }

            // The owner's view: the island lobster boat under way, bow to the right, tight lens.
            var island = AssetDatabase.LoadAssetAtPath<HullMeshDef>(IslandLobsterMesh);
            if (island != null)
            {
                _cam.targetTexture = null;
                _rt.Release(); Object.DestroyImmediate(_rt);
                _rt = new RenderTexture(OwnerW, OwnerH, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
                _cam.targetTexture = _rt;
                for (int i = 0; i < 4; i++) yield return null;
                GameObject root = Spawn(island, water, 90f, false, out _, out _, out IsoFacetHullRenderer hull);
                for (int i = 0; i < 8; i++) yield return null;
                // Centred where the owner's frame was: between the transom and the wheelhouse front.
                Vector2 c = (Vector2)root.transform.position + new Vector2(-0.6f, 1.2f);
                yield return Frame(c, TightWorldHeight);
                Save(Path.Combine(dir, "owner-view-island-lobster-east-tight.png"), Capture(), OwnerW, OwnerH);

                // The bodies themselves, where there is light to see them by: the same frame at dusk and
                // at midday, and a close frame on the wheelhouse roof and on the bow, at midday.
                Transform posed = hull.PosedMesh;
                Vector2 spot = Vector2.zero, bow = Vector2.zero;
                foreach (HullLamp l in island.Lamps)
                {
                    if (l.Kind == HullLampKind.Spotlight) spot = posed.TransformPoint(l.RigLocalMetres);
                    if (l.Kind == HullLampKind.PortSidelight) bow = posed.TransformPoint(l.RigLocalMetres);
                }
                foreach (var (tag, hour) in new[] { ("dusk", 20.6f), ("day", 13f) })
                {
                    yield return SetHour(hour);
                    yield return Frame(c, TightWorldHeight);
                    Save(Path.Combine(dir, $"owner-view-island-lobster-east-tight-{tag}.png"), Capture(), OwnerW, OwnerH);
                }
                yield return Frame(spot + new Vector2(-0.2f, -0.3f), CloseWorldHeight);
                Save(Path.Combine(dir, "close-island-lobster-roof-day.png"), Capture(), OwnerW, OwnerH);
                yield return Frame(bow + new Vector2(-0.2f, -0.3f), CloseWorldHeight);
                Save(Path.Combine(dir, "close-island-lobster-bow-day.png"), Capture(), OwnerW, OwnerH);
                yield return SetHour(26f);   // 02:00 the next night: the clock is only ever moved forward
                yield return Frame(spot + new Vector2(-0.2f, -0.3f), CloseWorldHeight);
                Save(Path.Combine(dir, "close-island-lobster-roof-night.png"), Capture(), OwnerW, OwnerH);
                yield return Frame(bow + new Vector2(-0.2f, -0.3f), CloseWorldHeight);
                Save(Path.Combine(dir, "close-island-lobster-bow-night.png"), Capture(), OwnerW, OwnerH);
            }

            File.WriteAllText(Path.Combine(dir, "beam-origins.txt"), report.ToString());
            Debug.Log("[boat-lamp-plates] done: " + dir);
#endif
        }

        // ---------------------------------------------------------------------------------------------

        GameObject Spawn(HullMeshDef def, Vector2 at, float headingDeg, bool playerBeam,
                         out BoatLamps lamps, out BoatSpotlight beam, out IsoFacetHullRenderer hull)
        {
            var root = new GameObject("PlateBoat_" + def.name);
            _spawned.Add(root);
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            root.transform.position = new Vector3(at.x, at.y, 0f);
            float rad = headingDeg * Mathf.Deg2Rad;
            Vector2 bow = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            root.transform.up = new Vector3(bow.x, bow.y, 0f);

            var host = new GameObject("FishingBoatVisual");
            host.transform.SetParent(root.transform, false);
            // The visual child is held at WORLD identity in the game (the driver stomps it each frame):
            // the heading is the renderer's, never an inherited yaw on top of it.
            host.transform.rotation = Quaternion.identity;
            IHullMeshRenderer installed = new IsoFacetHullPresentationService().Install(host, def);
            Assert.IsNotNull(installed, def.name + ": install refused");
            installed.SetSorting(SortingLayer.NameToID("Default"), 10);
            hull = host.GetComponent<IsoFacetHullRenderer>();
            hull.HeadingDirUnits = HullMeshMath.HeadingToDirUnits(headingDeg, 0f, def.AzimuthCounterClockwise);

            lamps = host.GetComponent<BoatLamps>();
            if (playerBeam && root.GetComponent<BoatSpotlight>() == null) root.AddComponent<BoatSpotlight>();
            beam = root.GetComponent<BoatSpotlight>();
            if (beam != null)
            {
                beam.KeyTogglesBeam = false;
                var dim = typeof(BoatSpotlight).GetField("_dimWhenStationary",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                dim?.SetValue(beam, false);
                beam.SetBeam(true);
            }
            return root;
        }

        static Vector2 FocusOf(HullMeshDef def, IsoFacetHullRenderer hull, GameObject root)
        {
            Transform posed = hull != null ? hull.PosedMesh : null;
            if (posed == null || def.Lamps == null) return root.transform.position;
            foreach (HullLampKind want in new[] { HullLampKind.Spotlight, HullLampKind.Masthead })
                foreach (HullLamp l in def.Lamps)
                    if (l.Kind == want)
                    {
                        Vector3 p = posed.TransformPoint(l.RigLocalMetres);
                        return new Vector2(p.x, p.y - 0.6f);
                    }
            return root.transform.position;
        }

        static void Measure(StringBuilder report, string name, float heading, BoatLamps lamps, BoatSpotlight beam,
                            IsoFacetHullRenderer hull)
        {
            Transform posed = hull != null ? hull.PosedMesh : null;
            // The fitting slot: is it there, drawn, and where.
            Transform slot = posed != null ? posed.Find("LampFittings") : null;
            var mr = slot != null ? slot.GetComponentInChildren<MeshRenderer>(true) : null;
            var mf = slot != null ? slot.GetComponentInChildren<MeshFilter>(true) : null;
            report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "{0} | {1:0} | fittings | slot={2} renderer={3} enabled={4} verts={5} bounds={6} layer={7} set={8}",
                name, heading, slot != null, mr != null, mr != null && mr.enabled && mr.gameObject.activeInHierarchy,
                mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : -1,
                mr != null ? mr.bounds.ToString() : "-", mr != null ? mr.gameObject.layer : -1,
                BoatLampFittingSet.Current != null));
            if (beam != null && beam.Light != null)
            {
                Vector2 origin = beam.Light.WorldOrigin;
                string lampAt = "(no searchlight row)";
                float off = float.NaN;
                if (posed != null && lamps != null)
                    foreach (HullLamp l in lamps.Lamps)
                        if (l.Kind == HullLampKind.Spotlight)
                        {
                            Vector3 p = posed.TransformPoint(l.RigLocalMetres);
                            off = Vector2.Distance(origin, p);
                            lampAt = $"({p.x:0.00}, {p.y:0.00})";
                        }
                report.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} | {1:0} | beam | {2:0.000} | {3}",
                    name, heading, off, lampAt));
            }
            if (lamps != null && lamps.Lights != null && posed != null)
            {
                HullLamp[] rows = lamps.Lamps;
                for (int i = 0; i < rows.Length && i < lamps.Lights.Length; i++)
                {
                    SceneLight l = lamps.Lights[i];
                    if (l == null) continue;
                    Vector3 p = posed.TransformPoint(rows[i].RigLocalMetres);
                    report.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} | {1:0} | {2} | {3:0.000} | ({4:0.00}, {5:0.00})",
                        name, heading, rows[i].Kind, Vector2.Distance(l.WorldOrigin, p), p.x, p.y));
                }
            }
        }

        IEnumerator Frame(Vector2 at, float worldHeight)
        {
            _cam.orthographicSize = worldHeight * 0.5f;
            Vector3 c = _cam.transform.position;
            _cam.transform.position = new Vector3(at.x, at.y, c.z);
            for (int i = 0; i < 4; i++) yield return null;
        }

        byte[] Capture()
        {
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(_rt.width, _rt.height, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, _rt.width, _rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            var bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b);
                c = c.gamma;
                bytes[i * 4] = (byte)Mathf.RoundToInt(c.r * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(c.g * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(c.b * 255f);
                bytes[i * 4 + 3] = 255;
            }
            Object.DestroyImmediate(tex);
            return bytes;
        }

        /// <summary>Copy one cell into the sheet. Both are bottom-up rows; row 0 of the sheet's hulls is at
        /// the TOP of the picture.</summary>
        static void Blit(byte[] sheet, int rows, int col, int row, byte[] cell)
        {
            int sheetW = CellW * 4;
            int yBase = (rows - 1 - row) * CellH;
            for (int y = 0; y < CellH; y++)
                Buffer.BlockCopy(cell, y * CellW * 4, sheet, ((yBase + y) * sheetW + col * CellW) * 4, CellW * 4);
        }

        static void Save(string path, byte[] rgba, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("[boat-lamp-plates] wrote " + path);
        }

        static bool TryOpenWater(out Vector2 water)
        {
            water = default;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            if (terrain == null) return false;
            Rect deck = StPetersWharf.DeckFootprint();
            float best = 0f;
            for (float d = 4f; d <= 80f; d += 1f)
            {
                var p = new Vector2(deck.center.x, deck.yMin - d);
                float e = terrain.ElevationAt(p);
                if (e < best) { best = e; water = p; }
            }
            return best < -2f;
        }

        const float CloseWorldHeight = 2.2f;

        static IEnumerator SetHour(float hour)
        {
            Time.timeScale = 1f;
            GameServices.Clock.TimeScale = 1f;
            double spd = GameServices.Config.SecondsPerDay;
            GameServices.Clock.SeekTo((2.0 + hour / 24.0) * spd);
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int still = 0;
            for (int frames = 0; frames < 600 && still < 6; frames++)
            {
                yield return null;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                float move = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b);
                still = move < 1e-4f ? still + 1 : 0;
                tint = now;
            }
            GameServices.Clock.TimeScale = 0f;
            Debug.Log($"[boat-lamp-plates] {hour:0.0}h settled, tint {tint}");
        }

        static IEnumerator SetNight(float hour)
        {
            Time.timeScale = 1f;
            double spd = GameServices.Config.SecondsPerDay;
            GameServices.Clock.SeekTo((1.0 + hour / 24.0) * spd);
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int still = 0, frames = 0;
            while (frames < 900)
            {
                yield return null;
                frames++;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                float move = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b);
                still = move < 1e-4f ? still + 1 : 0;
                tint = now;
                float lum = 0.299f * tint.r + 0.587f * tint.g + 0.114f * tint.b;
                if (still >= 4 && LightMath.NightGate(lum, 0.12f, 0.35f) > 0.5f) break;
            }
            GameServices.Clock.TimeScale = 0f;
            Debug.Log($"[boat-lamp-plates] night settled after {frames} frames, tint {tint}");
        }
    }
}
