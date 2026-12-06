using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.App.Editor;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>THE PICTURE OF THE HAND TOOLS LYING FLAT</b>: the shovel, the cane rod, the bucket and the 20 L gas can
    /// set down on the St Peters wharf beside the player at midday (first standing as they were drawn before,
    /// then lying flat at two sets of bearings), and on the deck of the boat moored nearest the ladder. Written as
    /// the frame and a 4x crop of the tools.
    ///
    /// <para><b>Opt-in and GPU-only</b>: needs a graphics device and an output folder in
    /// <c>HH_LAID_TOOLS_PLATES</c>; skipped otherwise. The behaviour is pinned headless in
    /// <c>LaidFlatToolsTests</c> and <c>LaidFlatToolsPlayTests</c>; this is for looking at.</para>
    /// </summary>
    public class LaidFlatToolsPlatePlayTests
    {
        private const string EnvOutput = "HH_LAID_TOOLS_PLATES";
        private const string Scene = "StPeters";
        private const float Noon = 12f;
        private const float SouthDegrees = 180f;
        private const int CropScale = 4;
        private const int PxPerMetre = 32;

        private WharfNightStage _stage;
        private string _out;
        private readonly List<string> _notes = new List<string>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_out != null && _notes.Count > 0)
                File.WriteAllLines(Path.Combine(_out, TestContext.CurrentContext.Test.Name + "-notes.txt"), _notes);
            _notes.Clear();
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            GameServices.Reset();
        }

        private static T Load<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            var a = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Assert.Ignore($"SKIPPED, NOT VERIFIED: {path} is not in this tree.");
            return a;
#else
            Assert.Ignore("SKIPPED, NOT VERIFIED: needs the editor's asset database.");
            return null;
#endif
        }

        private static Sprite LoadSprite(string path)
        {
#if UNITY_EDITOR
            foreach (Object o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Sprite s) return s;
#endif
            Assert.Ignore($"SKIPPED, NOT VERIFIED: no sprite at {path}.");
            return null;
        }

        [UnityTest]
        public IEnumerator Plate_ToolsLyingFlat_OnTheWharfAtNoon_AndOnADeck()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _out = System.Environment.GetEnvironmentVariable(EnvOutput);
            if (string.IsNullOrEmpty(_out)) Assert.Ignore($"opt-in plate: set {EnvOutput} to an output folder");
            Directory.CreateDirectory(_out);
            ToolDef shovelDef = Load<ToolDef>("Assets/_Project/Data/Tools/Shovel.asset");
            ToolDef rodDef = Load<ToolDef>("Assets/_Project/Data/Tools/Rod.asset");
            var canDef = Load<FuelContainerDef>("Assets/_Project/Data/FuelContainers/jerry_s20_gas.asset");
            Sprite shovelSprite = LoadSprite("Assets/_Project/Art/Sprites/Gear/Shovel.png");
            Sprite rodSprite = LoadSprite("Assets/_Project/Art/Sprites/Gear/Rod.png");

            _stage = new WharfNightStage(Scene, "LaidFlatToolsPlates");
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();   // never StartNewGame: it writes the save
            InteractionGate.Reset();
            yield return _stage.SetNight(Noon);

            // Him: the region's own player, stood on the wharf in from the south lip, facing the camera.
            PlayerWalkController player = null;
            IsoCharacterSprite iso = null;
            for (int f = 0; f < 240 && player == null; f++)
            {
                foreach (PlayerWalkController p in Object.FindObjectsByType<PlayerWalkController>(FindObjectsSortMode.None))
                {
                    var i = p.GetComponent<IsoCharacterSprite>();
                    if (i == null) continue;
                    player = p; iso = i; break;
                }
                if (player == null) yield return null;
            }
            Assert.IsNotNull(player, "the region has no player with an iso skin");
            Vector2 ladder = StPetersWharf.LadderPosition();
            var at = new Vector2(ladder.x - 3f, StPetersWharf.MooringFaceY + 2.2f);
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.linearVelocity = Vector2.zero; body.position = at; body.simulated = false; }
            player.transform.position = new Vector3(at.x, at.y, player.transform.position.z);
            iso.HoldHeading(SouthDegrees);

            // The four tools, standing where the builders stand them, with the builders' Y-sort.
            var shovel = Tool("Shovel", shovelDef, shovelSprite, at + new Vector2(1.1f, -0.3f));
            var rod = Tool("Rod", rodDef, rodSprite, at + new Vector2(-1.5f, 0.1f));
#if UNITY_EDITOR
            GameObject bucketGo = DevBucketBuilder.Place(null, at + new Vector2(0.7f, -1.0f),
                                                                                "container.bucket#laid-plate");
            _stage.Track(bucketGo);
            var bucket = bucketGo.GetComponent<CarriableBucket>();
#else
            CarriableBucket bucket = null;
#endif
            var bucketFill = bucket.GetComponent<BucketFillPresenter>();
            var can = Can(canDef, at + new Vector2(-0.8f, -1.0f));
            var things = new ILaidFlatItem[] { shovel, rod, bucket, can };
            var names = new[] { "shovel", "rod", "bucket", "can" };

            yield return _stage.FrameOn(at + new Vector2(0f, 0.3f));
            _notes.Add($"camera ortho {_stage.Camera.orthographicSize:0.###}, plate {_stage.Width}x{_stage.Height}, " +
                       $"{_stage.Height / (2f * _stage.Camera.orthographicSize):0.##} px per metre; clock " +
                       $"{GameServices.Clock?.HourOfDay:0.00} h; player at {at}");
            Rect ground = new Rect(at.x - 3f, at.y - 2f, 6f, 4f);

            // 0: as drawn before this change (standing).
            Settle(bucketFill);
            Shoot("wharf-0-before-standing", ground, things, names);

            // 1: lying flat; shovel E, rod NE, bucket (with clams) S, can W.
            bucketFill.SetContents(new[] { "clam", "clam", "clam" }, 0.15f);
            float[] set1 = { 90f, 45f, 180f, 270f };
            for (int i = 0; i < things.Length; i++) things[i].LayFlat(set1[i]);
            Settle(bucketFill);
            Shoot("wharf-1-laid-E-NE-S-W", ground, things, names);

            // 2: three steps round; the bucket empty.
            bucketFill.SetContents(null, 0f);
            for (int i = 0; i < things.Length; i++) things[i].LayFlat(set1[i] + 135f);
            Settle(bucketFill);
            Shoot("wharf-2-laid-SW-S-NW-NE-empty", ground, things, names);

            // 3: on the deck of the boat moored nearest the ladder.
            DeckSetDownHost deck = null;
            float best = float.MaxValue;
            foreach (DeckSetDownHost h in Object.FindObjectsByType<DeckSetDownHost>(FindObjectsSortMode.None))
            {
                float d = Vector2.Distance(h.transform.position, ladder);
                if (BoatDeckAreas.Resolve(h.gameObject) != null && d < best) { best = d; deck = h; }
            }
            if (deck == null) { _notes.Add("deck: no boat with a deck host and deck data in the loaded scene"); yield break; }
            BoatDeckDef deckDef = BoatDeckAreas.Resolve(deck.gameObject);
            _notes.Add($"deck: {deck.name} at {(Vector2)deck.transform.position}, {best:0.0} m from the ladder");

            bucketFill.SetContents(new[] { "clam", "clam" }, 0.1f);
            float[] bearings = { 90f, 0f, -45f, 180f };
            int placed = 0;
            var refusals = new System.Text.StringBuilder();
            foreach (Vector3 s in Candidates(deckDef))
            {
                if (placed == things.Length) break;
                var item = (IDeckSetDownItem)things[placed];
                DeckSetDownRefusal r = deck.TryPlace(item, s, bearings[placed], null);
                if (r != DeckSetDownRefusal.None) { if (refusals.Length < 400) refusals.Append($"{s}:{r} "); continue; }
                _notes.Add($"deck: {names[placed]} at rig {s} bearing {bearings[placed]}");
                placed++;
            }
            _notes.Add($"deck: placed {placed} of {things.Length}; refused {refusals}");
            IBoatHullPresenter hull = deck.GetComponent<BoatHullPresenterHost>()?.Presenter;
            _notes.Add(hull != null
                ? $"deck: hull {hull.Variant} drawn heading {hull.DrawnHeadingDegrees():0.#} visual at " +
                  $"{(hull.Visual != null ? ((Vector2)hull.Visual.position).ToString() : "none")} continuous {hull.SupportsContinuousRock}"
                : "deck: no hull presenter on the deck host");
            // Framed on where the things are drawn (their mean), so the plate shows where they really went.
            Vector2 c = Vector2.zero;
            for (int i = 0; i < things.Length; i++) c += (Vector2)((Component)things[i]).transform.position;
            c /= things.Length;
            yield return _stage.ReFrameOn(c);
            Settle(bucketFill);
            Shoot("deck-0-laid", new Rect(c.x - 4f, c.y - 3f, 8f, 6f), things, names);
        }

        // ---- the four tools on a freshly skinned dory (the deck set-down plate's fixture) -----------------

        private readonly List<Object> _fixture = new List<Object>();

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
            public float HourOfDay => Noon;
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

        [UnityTest]
        public IEnumerator Plate_ToolsLyingFlat_OnAFreshDoryDeck_TwoHeadings()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _out = System.Environment.GetEnvironmentVariable(EnvOutput);
            if (string.IsNullOrEmpty(_out)) Assert.Ignore($"opt-in plate: set {EnvOutput} to an output folder");
            Directory.CreateDirectory(_out);
            ToolDef shovelDef = Load<ToolDef>("Assets/_Project/Data/Tools/Shovel.asset");
            ToolDef rodDef = Load<ToolDef>("Assets/_Project/Data/Tools/Rod.asset");
            var canDef = Load<FuelContainerDef>("Assets/_Project/Data/FuelContainers/jerry_s20_gas.asset");
            var visual = Load<BoatVisualDef>("Assets/_Project/Data/Boats/Visuals/DoryIso.asset");
            GameConfig config = Object.Instantiate(Load<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset"));
            _fixture.Add(config);
            Sprite shovelSprite = LoadSprite("Assets/_Project/Art/Sprites/Gear/Shovel.png");
            Sprite rodSprite = LoadSprite("Assets/_Project/Art/Sprites/Gear/Rod.png");

            IHullMeshPresentationService previous = HullMeshPresentation.Service;
            try
            {
                GameServices.Reset();
                GameServices.Config = config;
                GameServices.Clock = new FrozenClock();
                GameServices.Environment = new SeedEnv();
                HullMeshPresentation.Service = new FacetService();

                var root = new GameObject("Boat(dory)");
                _fixture.Add(root);
                BoatHullSkinner.Apply(root, visual, boat: null,
                                      new BoatHullSkinner.Options { SkipWaveMotion = true, SkipOars = true });
                var deck = root.GetComponent<IDeckSetDown>() as DeckSetDownHost;
                Assert.IsNotNull(deck, "the skinner published a deck host");
                BoatDeckDef deckDef = BoatDeckAreas.Resolve(root);
                Assert.IsNotNull(deckDef, "the dory carries deck data");
                yield return null;

                var things = new List<IDeckSetDownItem>
                {
                    FixtureTool("Shovel", shovelDef, shovelSprite),
                    FixtureTool("Rod", rodDef, rodSprite),
                };
#if UNITY_EDITOR
                GameObject bucketGo = DevBucketBuilder.Place(null, new Vector2(3f, 3f), "container.bucket#laid-dory");
                _fixture.Add(bucketGo);
                var bucket = bucketGo.GetComponent<CarriableBucket>();
                var fill = bucket.GetComponent<BucketFillPresenter>();
                fill.SetContents(new[] { "clam", "clam", "clam" }, 0.15f);
                things.Add(bucket);
#else
                BucketFillPresenter fill = null;
#endif
                var canGo = new GameObject("GasCan");
                _fixture.Add(canGo);
                canGo.AddComponent<SpriteRenderer>();
                var canFill = canGo.AddComponent<FuelLevelPresenter>();
                canFill.Container = canDef;
                canFill.Fill = 1f;
                things.Add(canGo.AddComponent<CarriableFuelContainer>());

                float[] bearings = { 90f, 0f, -45f, 180f };
                int placed = 0;
                foreach (Vector3 s in Candidates(deckDef))
                {
                    if (placed == things.Count) break;
                    if (deck.TryPlace(things[placed], s, bearings[placed], null) != DeckSetDownRefusal.None) continue;
                    _notes.Add($"dory: {things[placed].DefId} at rig {s} bearing {bearings[placed]}");
                    placed++;
                }
                _notes.Add($"dory: placed {placed} of {things.Count}");

                IBoatHullPresenter hull = root.GetComponent<BoatHullPresenterHost>().Presenter;
                foreach (float heading in new[] { 20f, 200f })
                {
                    root.transform.rotation = Quaternion.Euler(0f, 0f, -heading);
                    for (int i = 0; i < 4; i++) yield return null;
                    if (fill != null) fill.RebuildNow();
                    var line = new System.Text.StringBuilder($"dory heading {hull.DrawnHeadingDegrees():0.#}:");
                    Vector3 mid = Vector3.zero;
                    foreach (IDeckSetDownItem t in things)
                    {
                        SpriteRenderer sr = t.DeckRenderer;
                        mid += t.Transform.position;
                        line.Append($" {t.DefId} {(sr.sprite != null ? sr.sprite.name : "NULL")} order {sr.sortingOrder};");
                    }
                    _notes.Add(line.ToString());
                    mid /= things.Count;
                    ShootFixture(root.transform.position, 8f, $"dory-heading-{heading:0}");
                    ShootFixture(mid, 4f, $"dory-heading-{heading:0}-close");
                }
            }
            finally
            {
                HullMeshPresentation.Service = previous;
                for (int i = _fixture.Count - 1; i >= 0; i--) if (_fixture[i] != null) Object.DestroyImmediate(_fixture[i]);
                _fixture.Clear();
            }
        }

        private CarriableTool FixtureTool(string name, ToolDef def, Sprite sprite)
        {
            var go = new GameObject(name);
            _fixture.Add(go);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            go.AddComponent<YSortSprite>();
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, sr, $"{def.Id}#laid-dory");
            return tool;
        }

        private void ShootFixture(Vector3 centre, float frameMetres, string name)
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
            cam.transform.position = new Vector3(centre.x, centre.y, -100f);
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

        private CarriableTool Tool(string name, ToolDef def, Sprite sprite, Vector2 at)
        {
            var go = _stage.Track(new GameObject(name));
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            go.AddComponent<YSortSprite>();
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, sr, $"{def.Id}#laid-plate");
            return tool;
        }

        private CarriableFuelContainer Can(FuelContainerDef def, Vector2 at)
        {
            var go = _stage.Track(new GameObject("GasCan"));
            go.transform.position = at;
            go.AddComponent<SpriteRenderer>();
            var fill = go.AddComponent<FuelLevelPresenter>();
            fill.Container = def;
            fill.Fill = 1f;
            go.AddComponent<YSortSprite>();
            return go.AddComponent<CarriableFuelContainer>();
        }

        private static void Settle(BucketFillPresenter fill)
        {
            if (fill != null) fill.RebuildNow();
        }

        private void Shoot(string name, Rect world, ILaidFlatItem[] things, string[] names)
        {
            var line = new System.Text.StringBuilder(name + ":");
            for (int i = 0; i < things.Length; i++)
            {
                var sr = ((Component)things[i]).GetComponent<SpriteRenderer>();
                line.Append($" {names[i]} sprite {(sr.sprite != null ? sr.sprite.name : "NULL")} order {sr.sortingOrder} " +
                            $"layer {SortingLayer.IDToName(sr.sortingLayerID)} at {(Vector2)sr.transform.position};");
            }
            _notes.Add(line.ToString());

            byte[] frame = _stage.Capture();
            int w = _stage.Width, h = _stage.Height;
            Camera cam = _stage.Camera;
            Vector3 a = cam.WorldToViewportPoint(new Vector3(world.xMin, world.yMin, 0f));
            Vector3 b = cam.WorldToViewportPoint(new Vector3(world.xMax, world.yMax, 0f));
            int x0 = Mathf.Clamp(Mathf.RoundToInt(a.x * w), 0, w - 1), y0 = Mathf.Clamp(Mathf.RoundToInt(a.y * h), 0, h - 1);
            int x1 = Mathf.Clamp(Mathf.RoundToInt(b.x * w), x0 + 1, w), y1 = Mathf.Clamp(Mathf.RoundToInt(b.y * h), y0 + 1, h);
            int cw = x1 - x0, ch = y1 - y0;

            var full = new Texture2D(w, h, TextureFormat.RGBA32, false);
            full.LoadRawTextureData(frame);
            full.Apply();
            File.WriteAllBytes(Path.Combine(_out, name + "-frame.png"), full.EncodeToPNG());

            Color32[] src = full.GetPixels32();
            var crop = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            var cpx = new Color32[cw * ch];
            for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) cpx[y * cw + x] = src[(y0 + y) * w + x0 + x];
            crop.SetPixels32(cpx);
            crop.Apply();
            File.WriteAllBytes(Path.Combine(_out, name + ".png"), crop.EncodeToPNG());

            var big = new Texture2D(cw * CropScale, ch * CropScale, TextureFormat.RGBA32, false);
            var bpx = new Color32[big.width * big.height];
            for (int y = 0; y < big.height; y++)
                for (int x = 0; x < big.width; x++)
                    bpx[y * big.width + x] = cpx[(y / CropScale) * cw + x / CropScale];
            big.SetPixels32(bpx);
            big.Apply();
            File.WriteAllBytes(Path.Combine(_out, name + "-4x.png"), big.EncodeToPNG());
            _notes.Add($"{name}: crop {cw}x{ch} px for {world.width:0.#}x{world.height:0.#} m " +
                       $"({cw / world.width:0.#} px per metre; the art is {PxPerMetre})");

            Object.DestroyImmediate(full);
            Object.DestroyImmediate(crop);
            Object.DestroyImmediate(big);
        }

        /// <summary>Points on the deck areas on a 0.4 m grid, kept only where the hull's walkable clamp leaves
        /// them where they are.</summary>
        private static List<Vector3> Candidates(BoatDeckDef def)
        {
            var list = new List<Vector3>();
            if (def == null || def.Areas == null) return list;
            foreach (DeckArea a in def.Areas)
            {
                if (a == null || a.Kind != DeckAreaKind.Deck || !a.IsUsable()) continue;
                for (float y = a.Bounds.w - 0.3f; y >= a.Bounds.y + 0.3f; y -= 0.4f)
                    for (float x = a.Bounds.x + 0.2f; x <= a.Bounds.z - 0.2f; x += 0.4f)
                    {
                        var p = new Vector2(x, y);
                        if (!DeckAreaMath.Contains(a, p)) continue;
                        int hint = -1;
                        Vector2 q = def.ClampToWalkable(p, ref hint, out float hgt);
                        if ((q - p).sqrMagnitude > 1e-6f) continue;
                        list.Add(new Vector3(p.x, p.y, hgt));
                    }
            }
            return list;
        }
    }
}
