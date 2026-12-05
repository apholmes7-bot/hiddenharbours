using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>THE PICTURE OF A BUCKET AND A SHOVEL SET DOWN ON A DECK</b> — the dory and the lobster boat (a
    /// wheelhouse boat), skinned by the real <see cref="BoatHullSkinner"/> (which publishes the deck host),
    /// with the shipped bucket and shovel set down through <see cref="IDeckSetDown"/>, the hull level and
    /// heeled, at two headings (bow away from the camera, bow toward it: the second puts the wheelhouse in
    /// front of the cockpit), at 32 px per metre and as a 4x crop.
    ///
    /// <para><b>Opt-in and GPU-only</b>: needs a graphics device and an output folder in
    /// <c>HH_DECK_SET_DOWN_PLATES</c>; skipped otherwise. The behaviour is pinned headless in
    /// <c>DeckSetDownTests</c> and <c>DeckSetDownPlayTests</c>; this is for looking at.</para>
    /// </summary>
    public class DeckSetDownPlatePlayTests
    {
        private const string EnvOutput = "HH_DECK_SET_DOWN_PLATES";
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private const string ShovelPath = "Assets/_Project/Data/Tools/Shovel.asset";
        private const int PxPerMetre = 32;
        private const int CropScale = 4;

        private static readonly (string name, string path, float frameMetres)[] Boats =
        {
            ("dory", "Assets/_Project/Data/Boats/Visuals/DoryIso.asset", 8f),
            ("lobster", "Assets/_Project/Data/Boats/Visuals/LobsterBoatIso.asset", 14f),
        };

        private static readonly (string name, float heading)[] Headings = { ("bow-away", 20f), ("bow-toward", 200f) };
        private static readonly (string name, float tilt)[] Heels = { ("level", 0f), ("heeled", 12f) };

        private readonly List<Object> _spawned = new List<Object>();
        private IHullMeshPresentationService _previousService;
        private string _out;

        [SetUp]
        public void SetUp()
        {
            _previousService = HullMeshPresentation.Service;
            GameServices.Reset();
            Interactables.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            HullMeshPresentation.Service = _previousService;
            for (int i = _spawned.Count - 1; i >= 0; i--) if (_spawned[i] != null) Object.DestroyImmediate(_spawned[i]);
            _spawned.Clear();
            Interactables.Clear();
            GameServices.Reset();
        }

        private sealed class FrozenClock : IGameClock
        {
            public double TotalSeconds { get; set; } = 1000.0;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float HourOfDay => 12f;
            public float DayFraction => 0.5f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class SeedEnv : IEnvironmentService
        {
            public int WorldSeed => 1337;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(
                Vector2.zero, Vector2.zero, tideHeight: 0f, HiddenHarbours.Core.SeaState.Calm, visibility: 1f, seaState01: 0f);
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        /// <summary>The real facet renderer; fittings through the shipping service (see the mesh presenter plate).</summary>
        private sealed class FacetService : IHullMeshPresentationService
        {
            private readonly IsoFacetHullPresentationService _fittings = new IsoFacetHullPresentationService();
            public IHullMeshRenderer Install(GameObject host, HullMeshDef def, HullPaintSchemeDef scheme = null)
            {
                if (host == null || def == null || !def.IsUsable()) return null;
                var r = host.GetComponent<IsoFacetHullRenderer>();
                if (r == null) r = host.AddComponent<IsoFacetHullRenderer>();
                r.Configure(IsoFacetHullPresentationService.ToSetup(def, scheme));
                return r;
            }
            public IHullPropRenderer AttachProp(GameObject host, HullPropMeshDef def, string slot) => _fittings.AttachProp(host, def, slot);
            public void DetachProps(GameObject host) => _fittings.DetachProps(host);
            public void DetachProp(GameObject host, string slot) => _fittings.DetachProp(host, slot);
            public void Remove(GameObject host) => _fittings.Remove(host);
        }

        private static T Load<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            var a = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Assert.Ignore($"SKIPPED, NOT VERIFIED — {path} is not in this tree.");
            return a;
#else
            Assert.Ignore("SKIPPED, NOT VERIFIED — needs the editor's asset database.");
            return null;
#endif
        }

        [UnityTest]
        public IEnumerator Plate_BucketAndShovel_OnTheDoryAndTheLobsterBoat_LevelAndHeeled_TwoHeadings()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED — the deck set-down plate needs a graphics device.");
            _out = System.Environment.GetEnvironmentVariable(EnvOutput);
            if (string.IsNullOrEmpty(_out)) Assert.Ignore($"opt-in plate: set {EnvOutput} to an output folder");
            Directory.CreateDirectory(_out);

            GameConfig config = Object.Instantiate(Load<GameConfig>(ConfigPath)); _spawned.Add(config);
            GameServices.Config = config;
            GameServices.Clock = new FrozenClock();
            GameServices.Environment = new SeedEnv();
            HullMeshPresentation.Service = new FacetService();
            var notes = new List<string>();

            foreach ((string boatName, string path, float frame) in Boats)
            {
                var visual = Load<BoatVisualDef>(path);
                var root = new GameObject($"Boat({boatName})"); _spawned.Add(root);
                BoatHullSkinner.Apply(root, visual, boat: null,
                                      new BoatHullSkinner.Options { SkipWaveMotion = true, SkipOars = true });
                var deck = root.GetComponent<IDeckSetDown>() as DeckSetDownHost;
                Assert.IsNotNull(deck, $"{boatName}: the skinner published a deck host");
                BoatDeckDef deckDef = BoatDeckAreas.Resolve(root);
                Assert.IsNotNull(deckDef, $"{boatName}: the hull carries deck data");
                yield return null;

#if UNITY_EDITOR
                GameObject bucketGo = HiddenHarbours.App.Editor.DevBucketBuilder.Place(null, new Vector2(3f, 3f),
                                                                                    $"container.bucket#plate-{boatName}");
                _spawned.Add(bucketGo);
                var bucket = bucketGo.GetComponent<CarriableBucket>();
#else
                CarriableBucket bucket = null;
#endif
                ToolDef shovelDef = Load<ToolDef>(ShovelPath);
                var shovelGo = new GameObject("Shovel"); _spawned.Add(shovelGo);
                var shovelSr = shovelGo.AddComponent<SpriteRenderer>();
                shovelSr.sprite = LoadSprite(ShovelSpritePath);   // the sprite the region builder gives the shovel
                shovelGo.AddComponent<YSortSprite>();
                var shovel = shovelGo.AddComponent<CarriableTool>();
                shovel.Configure(shovelDef, shovelSr, $"tool.shovel#plate-{boatName}");

                // Two spots on her aft-most deck area, as near the house as the rule allows (so the wheelhouse is
                // in front of them with her bow toward the camera).
                List<Vector3> spots = Candidates(deckDef);
                int placed = 0;
                var refusals = new System.Text.StringBuilder();
                foreach (Vector3 s in spots)
                {
                    IDeckSetDownItem item = placed == 0 ? bucket : (IDeckSetDownItem)shovel;
                    DeckSetDownRefusal r = deck.TryPlace(item, s, placed == 0 ? 30f : -60f, null);
                    if (r != DeckSetDownRefusal.None)
                    {
                        if (refusals.Length < 600) refusals.Append($"{s}:{r} ");
                        continue;
                    }
                    notes.Add($"{boatName}: {item.DefId} at rig {s} slot {deck.SlotOf(item)}");
                    if (++placed == 2) break;
                }
                notes.Add($"{boatName}: {spots.Count} candidates; refused {refusals}");
                Assert.AreEqual(2, placed, $"{boatName}: both things went down on the deck " +
                                           $"({spots.Count} candidates; {refusals})");

                foreach ((string hName, float heading) in Headings)
                foreach ((string tName, float tilt) in Heels)
                {
                    root.transform.rotation = Quaternion.Euler(0f, 0f, -heading);
                    IBoatHullPresenter hull = root.GetComponent<BoatHullPresenterHost>().Presenter;
                    hull.VisualTiltDegrees = tilt;
                    for (int i = 0; i < 4; i++) yield return null;
                    string name = $"{boatName}-{hName}-{tName}";
                    notes.Add($"{name}: hull heading {hull.DrawnHeadingDegrees():0.#} roll {hull.AppliedRollDegrees:0.#} " +
                              $"bucket {bucket.transform.position} order {bucket.DeckRenderer.sortingOrder} " +
                              $"shovel {shovel.transform.position} order {shovel.DeckRenderer.sortingOrder} " +
                              $"refused {deck.RefusedClaims} | {Describe(bucket.DeckRenderer)} | {Describe(shovel.DeckRenderer)}");
                    Shoot(root.transform.position, frame, name);
                    // And close on the two things, so they can be judged at the game's own pixel size.
                    Vector3 mid = (bucket.transform.position + shovel.transform.position) * 0.5f;
                    Shoot(mid - new Vector3(0f, 0.6f, 0f), 3f, name + "-close");
                }
                root.SetActive(false);
            }
            File.WriteAllLines(Path.Combine(_out, "notes.txt"), notes);
        }

        private const string ShovelSpritePath = "Assets/_Project/Art/Sprites/Gear/Shovel.png";

        private static Sprite LoadSprite(string path)
        {
#if UNITY_EDITOR
            foreach (Object o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Sprite s) return s;
            Assert.Ignore($"SKIPPED, NOT VERIFIED — no sprite at {path}.");
#endif
            return null;
        }

        private static string Describe(SpriteRenderer sr)
        {
            if (sr == null) return "no renderer";
            var block = new MaterialPropertyBlock();
            sr.GetPropertyBlock(block);
            var group = sr.GetComponentInParent<SortingGroup>();
            return $"{sr.name}: sprite {(sr.sprite != null ? sr.sprite.name : "NULL")} enabled {sr.enabled} " +
                   $"active {sr.gameObject.activeInHierarchy} off {sr.forceRenderingOff} " +
                   $"shader {(sr.sharedMaterial != null ? sr.sharedMaterial.shader.name : "none")} " +
                   $"layer {SortingLayer.IDToName(sr.sortingLayerID)} order {sr.sortingOrder} " +
                   $"ids {block.GetFloat("_HHDeckOccluderId") * 255f:0.#}-{block.GetFloat("_HHDeckOccluderIdTop") * 255f:0.#} " +
                   $"group {(group != null ? group.name + ":" + SortingLayer.IDToName(group.sortingLayerID) + "/" + group.sortingOrder : "none")} " +
                   $"bounds {sr.bounds.center}/{sr.bounds.size}";
        }

        /// <summary>Points on the deck areas, the aft-most area first, on a 0.25 m grid, each area's
        /// forward-most row first, clamped through the hull's own walkable clamp (so a hole in the sole is
        /// respected).</summary>
        private static List<Vector3> Candidates(BoatDeckDef def)
        {
            var areas = new List<DeckArea>();
            foreach (DeckArea a in def.Areas)
                if (a != null && a.Kind == DeckAreaKind.Deck && a.IsUsable()) areas.Add(a);
            areas.Sort((p, q) => (p.Bounds.y + p.Bounds.w).CompareTo(q.Bounds.y + q.Bounds.w));
            var list = new List<Vector3>();
            // A metre aft of the area's forward edge first: clear of the house roof's overhang, still close
            // enough to the wheelhouse that it stands in front of the things with her bow toward the camera.
            foreach (DeckArea a in areas)
                for (int pass = 0; pass < 2; pass++)
                for (float y = pass == 0 ? a.Bounds.w - 1.0f : a.Bounds.w - 0.2f;
                     y >= (pass == 0 ? a.Bounds.y + 0.2f : a.Bounds.w - 1.0f); y -= 0.25f)
                    for (float x = 0.5f; x >= -0.75f; x -= 0.25f)
                    {
                        var p = new Vector2(x, y);
                        if (!DeckAreaMath.Contains(a, p)) continue;
                        int hint = -1;
                        Vector2 q = def.ClampToWalkable(p, ref hint, out float h);
                        if ((q - p).sqrMagnitude > 1e-6f) continue;
                        list.Add(new Vector3(p.x, p.y, h));
                    }
            return list;
        }

        private void Shoot(Vector3 centre, float frameMetres, string name)
        {
            int px = Mathf.RoundToInt(frameMetres * PxPerMetre);
            var rt = new RenderTexture(px, px, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            var camGo = new GameObject("PlateCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = frameMetres * 0.5f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.20f, 0.32f, 0.38f, 1f);
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.targetTexture = rt;
            cam.transform.position = new Vector3(centre.x, centre.y + 0.6f, -100f);
            cam.Render();

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, px, px), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                Color[] c = tex.GetPixels();
                for (int i = 0; i < c.Length; i++)
                {
                    Color k = c[i];
                    k.r = Mathf.Clamp01(k.r); k.g = Mathf.Clamp01(k.g); k.b = Mathf.Clamp01(k.b); k.a = 1f;
                    c[i] = k.gamma;
                }
                tex.SetPixels(c);
                tex.Apply();
            }
            File.WriteAllBytes(Path.Combine(_out, name + ".png"), tex.EncodeToPNG());

            var big = new Texture2D(px * CropScale, px * CropScale, TextureFormat.RGBA32, false);
            Color32[] src = tex.GetPixels32();
            var dst = new Color32[big.width * big.height];
            for (int y = 0; y < big.height; y++)
                for (int x = 0; x < big.width; x++)
                    dst[y * big.width + x] = src[(y / CropScale) * px + x / CropScale];
            big.SetPixels32(dst);
            big.Apply();
            File.WriteAllBytes(Path.Combine(_out, name + "-4x.png"), big.EncodeToPNG());

            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(big);
            Object.DestroyImmediate(camGo);
        }
    }
}
