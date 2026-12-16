using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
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
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Evidence pictures and cost numbers for the boat lights</b>: the island lobster boat at night from the
    /// owner's two views, her bow from port and from starboard, her stern and working deck with a skipper on it,
    /// a large ship, a skiff, the dory, the harbour at night at the game lens, one by day, a heeled hull and a
    /// cut-away roof; and the frame time and draw calls of one boat and of a full harbour at night.
    ///
    /// <para><b>Runs only when asked</b>: <c>-boatLampLooks &lt;dir&gt;</c> on the editor's command line (and
    /// <c>-boatLampLooksTag &lt;tag&gt;</c> to name the files, e.g. before / after). Without it the case is
    /// ignored, so a normal sweep pays nothing. Needs a GPU.</para>
    /// </summary>
    public partial class ZzBoatLampLooks
    {
        const string SceneName = "StPeters";
        const string CleanupSceneName = "ZzBoatLampLooksCleanup";
        const string MeshFolder = "Assets/_Project/Data/Boats/HullMeshes";
        const string IslandLobsterMesh = MeshFolder + "/LobsterInshoreHardtopNorthumberlandIsoHullMesh.asset";
        const string LargeShipMesh = MeshFolder + "/SternTrawlerIsoHullMesh.asset";
        const string SkiffMesh = MeshFolder + "/LobsterInshoreOpenFundyIsoHullMesh.asset";
        const string DoryMesh = MeshFolder + "/DoryIsoHullMesh.asset";
        const string SkipperOwnerPath = "Assets/_Project/Data/Boats/Owners/ArsenaultLeo.asset";
        const string StandInSkinPath = "Assets/_Project/Data/Characters/Skin/fisher.asset";

        const int W = 1920, H = 1080;
        const float TightWorldHeight = 4.7f;    // the owner's picture
        const float CloseWorldHeight = 2.2f;
        const float HelmMargin = 1.2f;
        const int CostFrames = 90;
        const int HarbourBoats = 20;
        const float SkipperTowardStern = 0.5f;
        const string SkipperHullMesh = MeshFolder + "/LobsterStandardHardtopNorthumberlandIsoHullMesh.asset";

        readonly List<Object> _spawned = new List<Object>();
        Camera _cam;
        RenderTexture _rt;
        GameConfig _configBefore;
        string _dir, _tag;
        float _gameLens;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Restore();
            if (_configBefore != null) GameServices.Config = _configBefore;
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

        static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        // Hooks the branch fills in (ZzBoatLampLooks.Branch.cs); absent, they are no-ops, so this file runs on
        // a tree that predates them (the "before" pictures).
        partial void Restore();
        partial void SetGlow(bool on);
        partial void UseMount(HullMeshDef def, string mount);
        partial void Diag(string label, GameObject boat);
        partial void GlowOnly(string field);

        // The sidelights that stand on a rack or arch leg, 2 to 7 m aft of their nav points: each is shot at
        // the game lens from both sides, on its rack and on the other mounts the boat has.
        static readonly string[] RackHulls =
        {
            "hullmesh.lobster_inshore_hardtop_newfoundland_iso", "hullmesh.lobster_inshore_open_northumberland_iso",
            "hullmesh.lobster_offshore_hardtop_newfoundland_iso", "hullmesh.lobster_offshore_hardtop_northumberland_iso",
            "hullmesh.lobster_offshore_open_northumberland_iso", "hullmesh.lobster_standard_hardtop_newfoundland_iso",
            "hullmesh.lobster_standard_hardtop_northumberland_iso", "hullmesh.lobster_standard_open_northumberland_iso",
        };

        // -boatLampLooksOnly island,mounts,skipper,ships,rack,harbour,day (default: all).
        static bool Want(string section)
        {
            string only = Arg("-boatLampLooksOnly");
            if (string.IsNullOrEmpty(only)) return true;
            foreach (string s in only.Split(',')) if (s.Trim() == section) return true;
            return false;
        }
        partial void Notes(StringBuilder report);

        [UnityTest]
        public IEnumerator BoatLights_Looks_And_Cost()
        {
            _dir = Arg("-boatLampLooks");
            _tag = Arg("-boatLampLooksTag") ?? "run";
            if (string.IsNullOrEmpty(_dir)) { Assert.Ignore("evidence: pass -boatLampLooks <dir> to run"); yield break; }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { Assert.Ignore("no graphics device"); yield break; }
#if !UNITY_EDITOR
            Assert.Ignore("needs the AssetDatabase");
            yield break;
#else
            Directory.CreateDirectory(_dir);
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.IsTrue(GameServices.Clock != null && GameServices.Config != null, "St Peters registers a clock");
            Assert.IsTrue(TryOpenWater(out Vector2 water), "open water off the wharf");

            // A figure draws as its mesh only with the mesh cast on: a clone of the config, never the asset.
            _configBefore = GameServices.Config;
            var config = Object.Instantiate(_configBefore);
            config.MeshCast = true;
            _spawned.Add(config);
            GameServices.Config = config;

            var follow = Object.FindFirstObjectByType<CameraFollow>();
            float authored = follow != null ? follow.WorldHeightFor(CameraFraming.Boat) : 14f;
            if (follow != null) follow.enabled = false;
            _cam = Camera.main;
            Assert.IsNotNull(_cam, "a main camera");
            _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            _cam.targetTexture = _rt;

            var report = new StringBuilder();
            report.AppendLine($"tag {_tag}; {System.DateTime.UtcNow:u}; GPU {SystemInfo.graphicsDeviceName}; {W}x{H}");

            yield return SetNight(2f);

            var island = AssetDatabase.LoadAssetAtPath<HullMeshDef>(IslandLobsterMesh);
            Assert.IsNotNull(island);
            _gameLens = CameraZoomPolicy.HelmWorldHeightMeters(authored, island.Mesh.bounds.size.y, HelmMargin,
                                                               island.ElevationDeg, (float)W / H);

            // ---- the island lobster boat: the owner's two views, her bow from each side, heel, cutaway ----
            if (Want("island")) yield return IslandSet(water, "");
            if (Want("mounts"))
                foreach (string mount in new[] { "Hull", "Rack" })
                {
                    UseMount(island, mount);
                    yield return IslandSet(water, "-mount-" + mount.ToLowerInvariant());
                    Restore();
                }

            // ---- the stern and working deck, with a skipper standing on it --------------------------------
            if (Want("skipper")) yield return SternWithSkipper(water);

            // ---- the rack-mounted sidelights, at the game lens ----------------------------------------------
            if (Want("rack")) yield return RackSet(water);

            // ---- a large ship, a skiff, the dory ---------------------------------------------------------
            foreach (var (path, name) in new[] { (LargeShipMesh, "large-ship-stern-trawler"), (SkiffMesh, "small-open-lobster"),
                                                 (DoryMesh, "dory") })
            {
                if (!Want("ships")) break;
                var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(path);
                if (def == null) continue;
                float lens = CameraZoomPolicy.HelmWorldHeightMeters(authored, def.Mesh.bounds.size.y, HelmMargin, def.ElevationDeg, (float)W / H);
                foreach (float heading in new[] { 90f, 225f })
                {
                    GameObject root = Spawn(def, water, heading, path == DoryMesh, out _, out IsoFacetHullRenderer hull);
                    for (int i = 0; i < 8; i++) yield return null;
                    yield return Frame(root.transform.position, lens);
                    Save($"{name}-h{heading:0}-game-night");
                    yield return Frame(Focus(def, hull, root), Mathf.Min(lens, def.Mesh.bounds.size.y * 0.7f));
                    Save($"{name}-h{heading:0}-close-night");
                    Kill(root);
                }
            }

            // ---- the harbour at night at the game lens, and the cost of one boat and of a full harbour ----
            if (Want("harbour")) yield return Harbour(water, report);

            // ---- one by day ----------------------------------------------------------------------------
            if (Want("day"))
            {
                yield return SetHour(13f + 24f);
                GameObject root = Spawn(island, water, 90f, false, out _, out IsoFacetHullRenderer hull);
                for (int i = 0; i < 8; i++) yield return null;
                yield return Frame((Vector2)root.transform.position + new Vector2(-0.6f, 1.2f), TightWorldHeight);
                Save("island-lobster-owner-view-day");
                yield return Frame(Focus(island, hull, root), _gameLens);
                Save("island-lobster-game-day");
                Kill(root);
            }

            Notes(report);
            File.WriteAllText(Path.Combine(_dir, $"report-{_tag}.txt"), report.ToString());
            Debug.Log("[boat-lamp-looks] done: " + _dir);
#endif
        }

#if UNITY_EDITOR
        IEnumerator IslandSet(Vector2 water, string variant)
        {
            var island = AssetDatabase.LoadAssetAtPath<HullMeshDef>(IslandLobsterMesh);
            // The owner's view (heading east, bow to the right, tight lens) and his close roof frame.
            GameObject root = Spawn(island, water, 90f, false, out _, out IsoFacetHullRenderer hull);
            for (int i = 0; i < 8; i++) yield return null;
            Vector2 c = (Vector2)root.transform.position + new Vector2(-0.6f, 1.2f);
            yield return Frame(c, TightWorldHeight);
            Save($"island-lobster-owner-view-night{variant}");
            if (variant == "")
            {
                Diag("island lobster h90", root);
                foreach (string only in new[] { "_deckLight", "_sternLight", "_masthead", "_sidelight" })
                {
                    GlowOnly(only);
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return Frame(c, TightWorldHeight);
                    Save($"island-lobster-owner-view-night-only{only}");
                }
                Restore();
                for (int i = 0; i < 3; i++) yield return null;
            }
            Vector2 spot = Point(island, hull, HullLampKind.Spotlight);
            yield return Frame(spot + new Vector2(-0.2f, -0.3f), CloseWorldHeight);
            Save($"island-lobster-roof-close-night{variant}");
            yield return Frame(c, _gameLens);
            Save($"island-lobster-game-night{variant}");
            // Starboard bow toward the camera (heading east), the starboard light.
            Vector2 star = Point(island, hull, HullLampKind.StarboardSidelight);
            yield return Frame(star + new Vector2(-0.3f, 0.1f), CloseWorldHeight * 1.4f);
            Save($"island-lobster-bow-starboard-night{variant}");
            if (variant == "")
            {
                // Heeled 12 degrees, and the roof cut away (her house level shown).
                hull.RollDegrees = 12f;
                for (int i = 0; i < 4; i++) yield return null;
                yield return Frame(c, TightWorldHeight);
                Save("island-lobster-heel12-night");
                hull.RollDegrees = 0f;
                hull.ShowCutaway(island.CutawayForDeck("house_sole"));
                for (int i = 0; i < 4; i++) yield return null;
                yield return Frame(c, TightWorldHeight);
                Save("island-lobster-roof-cutaway-night");
                hull.ShowCutaway(HullMeshDef.Cut.None);
            }
            Kill(root);
            // Port bow toward the camera: heading west.
            root = Spawn(island, water, 270f, false, out _, out hull);
            for (int i = 0; i < 8; i++) yield return null;
            Vector2 port = Point(island, hull, HullLampKind.PortSidelight);
            yield return Frame(port + new Vector2(0.3f, 0.1f), CloseWorldHeight * 1.4f);
            Save($"island-lobster-bow-port-night{variant}");
            Kill(root);
        }

        IEnumerator SternWithSkipper(Vector2 water)
        {
            BoatOwnerDef committed = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(SkipperOwnerPath);
            if (committed == null || committed.Skipper == null) { Debug.LogWarning("[boat-lamp-looks] no skipper owner"); yield break; }
            var visual = Object.Instantiate(committed.Skipper);
            visual.name = committed.Skipper.name;
            if (visual.Skin == null) visual.Skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(StandInSkinPath);
            _spawned.Add(visual);
            var owner = Object.Instantiate(committed);
            owner.name = committed.name;
            owner.Skipper = visual;
            _spawned.Add(owner);
            foreach (float heading in new[] { 90f, 270f })
            {
                var go = new GameObject("LooksMoored");
                go.SetActive(false);
                _spawned.Add(go);
                go.transform.position = new Vector3(water.x, water.y, 0f);
                var moored = go.AddComponent<MooredBoat>();
                moored.Configure(owner, heading);
                go.SetActive(true);
                for (int i = 0; i < 12; i++) yield return null;
                var lamps = go.GetComponentInChildren<BoatLamps>();
                var hull = go.GetComponentInChildren<IsoFacetHullRenderer>();

                // Moored with her skipper on deck: the deck light is on by the occupancy rule.
                for (int i = 0; i < 6; i++) yield return null;
                Diag($"stern-deck-skipper-h{heading:0} moored", go);
                // Stand him out on the working deck, halfway from her own stand point (the middle of her measured
                // deck, up against the house on this hull) to her stern light, on the centreline.
                Vector3 standRig = moored.OccupantStandRigMeters;
                var leoHull = AssetDatabase.LoadAssetAtPath<HullMeshDef>(SkipperHullMesh);
                if (leoHull != null)
                    foreach (HullLamp l in leoHull.Lamps)
                        if (l.Kind == HullLampKind.SternLight)
                            standRig = new Vector3(0f, Mathf.Lerp(standRig.y, l.RigLocalMetres.y, SkipperTowardStern), standRig.z);
                moored.StandTheSkipperAt(standRig);
                for (int i = 0; i < 4; i++) yield return null;
                Vector2 stern = hull != null && hull.PosedMesh != null
                    ? (Vector2)hull.PosedMesh.TransformPoint(standRig) : (Vector2)go.transform.position;
                yield return Frame(stern, _gameLens);
                Save($"stern-deck-skipper-h{heading:0}-game-night");
                yield return Frame(stern + new Vector2(0f, 0.4f), TightWorldHeight * 0.8f);
                Save($"stern-deck-skipper-h{heading:0}-night");
                // The same skipper with her under way (working the gear): every running light burns too.
                moored.SetWay(VesselWay.UnderWay);
                for (int i = 0; i < 6; i++) yield return null;
                Diag($"stern-deck-skipper-h{heading:0} under way", go);
                yield return Frame(stern, _gameLens);
                Save($"stern-deck-skipper-h{heading:0}-underway-game-night");
                yield return Frame(stern + new Vector2(0f, 0.4f), TightWorldHeight * 0.8f);
                Save($"stern-deck-skipper-h{heading:0}-underway-night");
                Kill(go);
            }
        }

        IEnumerator RackSet(Vector2 water)
        {
            var authoredFollow = Object.FindFirstObjectByType<CameraFollow>();
            float authored = authoredFollow != null ? authoredFollow.WorldHeightFor(CameraFraming.Boat) : 14f;
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { MeshFolder }))
            {
                var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null || System.Array.IndexOf(RackHulls, def.Id) < 0) continue;
                string name = def.Id.Replace("hullmesh.", "").Replace("_iso", "").Replace('_', '-');
                float lens = CameraZoomPolicy.HelmWorldHeightMeters(authored, def.Mesh.bounds.size.y, HelmMargin, def.ElevationDeg, (float)W / H);
                foreach (string mount in new[] { "", "Hull", "House" })
                {
                    if (mount != "") UseMount(def, mount);
                    foreach (float heading in new[] { 90f, 270f })
                    {
                        GameObject root = Spawn(def, water, heading, false, out _, out IsoFacetHullRenderer hull);
                        for (int i = 0; i < 8; i++) yield return null;
                        yield return Frame(root.transform.position, lens);
                        Save($"rack-{name}-h{heading:0}{(mount == "" ? "" : "-as-" + mount.ToLowerInvariant())}-game-night");
                        Kill(root);
                    }
                    if (mount != "") Restore();
                }
            }
        }

        IEnumerator Harbour(Vector2 water, StringBuilder report)
        {
            var defs = new List<HullMeshDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { MeshFolder }))
            {
                var d = AssetDatabase.LoadAssetAtPath<HullMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null && d.Lamps != null && d.Lamps.Length > 0 && d.Mesh != null && d.Mesh.bounds.size.y < 20f) defs.Add(d);
            }
            defs.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var island = AssetDatabase.LoadAssetAtPath<HullMeshDef>(IslandLobsterMesh);

            // One boat.
            GameObject one = Spawn(island, water, 90f, false, out _, out _);
            for (int i = 0; i < 8; i++) yield return null;
            yield return Frame(one.transform.position, _gameLens);
            yield return Cost(report, "one boat, game lens");
            Kill(one);

            // A full harbour: twenty lamped working boats moored close in a block, framed together.
            var roots = new List<GameObject>();
            for (int k = 0; k < HarbourBoats; k++)
            {
                HullMeshDef d = defs[k % defs.Count];
                var at = water + new Vector2((k % 5 - 2) * 7f, (k / 5 - 1.5f) * 9f);
                roots.Add(Spawn(d, at, k % 2 == 0 ? 90f : 225f, false, out _, out _));
            }
            for (int i = 0; i < 12; i++) yield return null;
            yield return Frame(water, 40f);
            Save("harbour-20-boats-night");
            yield return Cost(report, $"harbour of {HarbourBoats} boats, 40 m lens");
            yield return Frame(water, _gameLens);
            Save("harbour-game-lens-night");
            yield return Cost(report, $"harbour of {HarbourBoats} boats, game lens");
            foreach (GameObject r in roots) Kill(r);
        }

        IEnumerator Cost(StringBuilder report, string what)
        {
            foreach (bool glow in new[] { true, false })
            {
                SetGlow(glow);
                for (int i = 0; i < 4; i++) yield return null;
                var px = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true);
                var sw = new Stopwatch();
                int calls = 0, batches = 0;
                double frameMs = 0;
                for (int f = 0; f < CostFrames; f++)
                {
                    yield return null;
                    sw.Restart();
                    _cam.Render();
                    RenderTexture prev = RenderTexture.active;
                    RenderTexture.active = _rt;
                    px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);   // waits for the GPU
                    RenderTexture.active = prev;
                    sw.Stop();
                    frameMs += sw.Elapsed.TotalMilliseconds;
                    calls += UnityStats.drawCalls;
                    batches += UnityStats.setPassCalls;
                }
                Object.DestroyImmediate(px);
                int live = BoatLampGlowCount();
                report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0} | glow {1} | camera render + GPU wait {2:0.000} ms mean over {3} | draw calls (UnityStats, last-frame mean) {4:0.0} | set-pass calls {5:0.0} | glow lamps live {6}",
                    what, glow ? "on" : "off", frameMs / CostFrames, CostFrames, calls / (float)CostFrames,
                    batches / (float)CostFrames, live));
            }
            SetGlow(true);
        }

        static int BoatLampGlowCount() => (int)Shader.GetGlobalFloat("_HHBoatGlowCount");

        GameObject Spawn(HullMeshDef def, Vector2 at, float headingDeg, bool playerBeam, out BoatLamps lamps,
                         out IsoFacetHullRenderer hull)
        {
            var root = new GameObject("LooksBoat_" + def.name);
            _spawned.Add(root);
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            root.transform.position = new Vector3(at.x, at.y, 0f);
            float rad = headingDeg * Mathf.Deg2Rad;
            root.transform.up = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
            var host = new GameObject("FishingBoatVisual");
            host.transform.SetParent(root.transform, false);
            host.transform.rotation = Quaternion.identity;
            IHullMeshRenderer installed = new IsoFacetHullPresentationService().Install(host, def);
            Assert.IsNotNull(installed, def.name + ": install refused");
            installed.SetSorting(SortingLayer.NameToID("Default"), 10);
            hull = host.GetComponent<IsoFacetHullRenderer>();
            hull.HeadingDirUnits = HullMeshMath.HeadingToDirUnits(headingDeg, 0f, def.AzimuthCounterClockwise);
            lamps = host.GetComponent<BoatLamps>();
            if (playerBeam && root.GetComponent<BoatSpotlight>() == null) root.AddComponent<BoatSpotlight>();
            var beam = root.GetComponent<BoatSpotlight>();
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

        void Kill(GameObject root)
        {
            if (root == null) return;
            _spawned.Remove(root);
            Object.Destroy(root);
        }

        static Vector2 Point(HullMeshDef def, IsoFacetHullRenderer hull, HullLampKind kind)
        {
            for (int i = 0; i < def.Lamps.Length; i++)
                if (def.Lamps[i].Kind == kind) return hull.PosedMesh.TransformPoint(def.Lamps[i].RigLocalMetres);
            return hull.transform.position;
        }

        static Vector2 Focus(HullMeshDef def, IsoFacetHullRenderer hull, GameObject root)
        {
            if (hull == null || hull.PosedMesh == null || def.Lamps == null || def.Lamps.Length == 0) return root.transform.position;
            foreach (HullLampKind want in new[] { HullLampKind.Spotlight, HullLampKind.Masthead })
                foreach (HullLamp l in def.Lamps)
                    if (l.Kind == want)
                    {
                        Vector3 p = hull.PosedMesh.TransformPoint(l.RigLocalMetres);
                        return new Vector2(p.x, p.y - 0.6f);
                    }
            return root.transform.position;
        }
#endif

        IEnumerator Frame(Vector2 at, float worldHeight)
        {
            _cam.orthographicSize = worldHeight * 0.5f;
            Vector3 c = _cam.transform.position;
            _cam.transform.position = new Vector3(at.x, at.y, c.z);
            for (int i = 0; i < 4; i++) yield return null;
        }

        void Save(string name)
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
            var png = new Texture2D(W, H, TextureFormat.RGBA32, false);
            png.LoadRawTextureData(bytes);
            png.Apply();
            string path = Path.Combine(_dir, $"{name}-{_tag}.png");
            File.WriteAllBytes(path, png.EncodeToPNG());
            Object.DestroyImmediate(png);
            Debug.Log("[boat-lamp-looks] wrote " + path);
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
        }
    }
}
