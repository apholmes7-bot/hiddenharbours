using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The prop contact shade, on a plate: a few real props (the keel-up dory, a fuel tote, a trap bench, a
    /// barrel planter, sawhorses, a henhouse) standing on grass, sand and wharf planks, each with the sun
    /// shadow it gets in the game, shot BEFORE (no contact shade) and AFTER at noon, dusk and night, at the
    /// game's 1x and at 3x. Writes the plates under <c>Evidence~/prop-contact-shade/</c> and checks what a
    /// picture can check: the shade darkens the ground beside each prop's base, it is weaker at night, and
    /// at 3x every pixel it changed is part of a whole 3x3 art pixel (no mixels).
    /// </summary>
    public class ContactShadePlatePlayTests
    {
        const string OutDir = "Evidence~/prop-contact-shade";
        const float Ppu = 32f;
        const int W = 512, H = 352;   // 16 m x 11 m at 32 px a metre

        readonly List<Object> _made = new();
        Vector4 _oldSun; float _oldElev, _oldStrength; Color _oldTint;
        readonly List<GameObject> _quietedCycles = new();

        struct Prop { public string Name; public GameObject Go; public ContactShade Shade; public Vector2 Base; }

        [SetUp]
        public void SetUp()
        {
            _oldSun = Shader.GetGlobalVector("_SunDir");
            _oldElev = Shader.GetGlobalFloat("_SunElevation");
            _oldStrength = Shader.GetGlobalFloat("_ShadowStrength");
            _oldTint = Shader.GetGlobalColor("_DayNightTint");
            // A live day cycle would re-publish the sun globals every tick over the ones this plate sets.
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                if (cycle.gameObject.activeSelf) { cycle.gameObject.SetActive(false); _quietedCycles.Add(cycle.gameObject); }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            Shader.SetGlobalVector("_SunDir", _oldSun);
            Shader.SetGlobalFloat("_SunElevation", _oldElev);
            Shader.SetGlobalFloat("_ShadowStrength", _oldStrength);
            Shader.SetGlobalColor("_DayNightTint", _oldTint);
            foreach (var go in _quietedCycles) if (go != null) go.SetActive(true);
            _quietedCycles.Clear();
        }

        static Sprite FirstSprite(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();

        GameObject Ground(string name, Texture2D tex, Rect rect, Vector2 centre, Vector2 size, int order, Material mat)
        {
            var go = new GameObject(name);
            _made.Add(go);
            go.transform.position = centre;
            var sr = go.AddComponent<SpriteRenderer>();
            var sprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
            _made.Add(sprite);
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = order;
            if (mat != null) sr.sharedMaterial = mat;
            return go;
        }

        Prop FromPrefab(string name, string path, Vector2 at, float weight)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            var go = Object.Instantiate(prefab);
            go.name = name;
            _made.Add(go);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sortingOrder = SortingBands.DecorBase - Mathf.RoundToInt(at.y * SortingBands.OrdersPerMetre);
            return Finish(name, go, sr, weight);
        }

        Prop FromSprite(string name, string path, Vector2 at, float weight, Material mat)
        {
            var sprite = FirstSprite(path);
            Assert.IsNotNull(sprite, path);
            var go = new GameObject(name);
            _made.Add(go);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;
            sr.sortingOrder = SortingBands.DecorBase - Mathf.RoundToInt(at.y * SortingBands.OrdersPerMetre);
            return Finish(name, go, sr, weight);
        }

        Prop Finish(string name, GameObject go, SpriteRenderer sr, float weight)
        {
            SpriteShadow.Attach(sr);   // the sun shadow it carries in the game
            if (!go.TryGetComponent(out ContactShade cs)) cs = go.AddComponent<ContactShade>();
            cs.Weight = weight;
            return new Prop { Name = name, Go = go, Shade = cs, Base = new Vector2(sr.bounds.center.x, sr.bounds.min.y) };
        }

        static void SetHour(float hour, DayNightProfile profile, bool cycle)
        {
            if (!cycle)
            {
                Shader.SetGlobalVector("_SunDir", Vector4.zero);
                Shader.SetGlobalFloat("_SunElevation", 0f);
                return;
            }
            Vector2 sun = DayNightMath.SunDirection(hour, profile.SunriseHour, profile.SunsetHour, profile.ShadowSouthBias, profile.ShadowNoonLift);
            Shader.SetGlobalVector("_SunDir", new Vector4(sun.x, sun.y, 0f, 0f));
            Shader.SetGlobalFloat("_SunElevation", DayNightMath.SunElevation(hour, profile.SunriseHour, profile.SunsetHour));
            Shader.SetGlobalFloat("_ShadowStrength", DayNightMath.ShadowStrength(hour, profile.SunriseHour, profile.SunsetHour, 0f, profile.OvercastFadesShadow));
            Shader.SetGlobalColor("_DayNightTint", DayNightMath.DayNightTint(hour, profile, 1f, 0f));
        }

        static Texture2D Shoot(Camera cam, int scale)
        {
            int w = W * scale, h = H * scale;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Point };
            var prev = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release(); Object.Destroy(rt);
            return tex;
        }

        static void SideBySide(Texture2D before, Texture2D after, string file)
        {
            int w = before.width, h = before.height, gap = 4 * (w / W);
            var both = new Texture2D(2 * w + gap, h, TextureFormat.RGBA32, false);
            var fill = new Color32[(2 * w + gap) * h];
            for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(255, 0, 255, 255);
            both.SetPixels32(fill);
            both.SetPixels32(0, 0, w, h, before.GetPixels32());
            both.SetPixels32(w + gap, 0, w, h, after.GetPixels32());
            both.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, file), both.EncodeToPNG());
            Object.Destroy(both);
        }

        static float Luma(Color32 c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        /// <summary>Mean luma over a world rectangle of a plate (the shade's own quad).</summary>
        static float RegionLuma(Texture2D tex, Camera cam, Bounds world)
        {
            Vector3 lo = cam.WorldToViewportPoint(world.min), hi = cam.WorldToViewportPoint(world.max);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(lo.x * tex.width), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(hi.x * tex.width), 0, tex.width);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(lo.y * tex.height), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(hi.y * tex.height), 0, tex.height);
            float sum = 0f; int n = 0;
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++) { sum += Luma(tex.GetPixel(x, y)); n++; }
            return n > 0 ? sum / n : 0f;
        }
        [UnityTest]
        public IEnumerator PropsOnGrassSandAndPlanksAtNoonDuskAndNight()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED: no graphics device, so nothing rendered.");
            Directory.CreateDirectory(OutDir);
            var profile = AssetDatabase.LoadAssetAtPath<DayNightProfile>("Assets/_Project/Resources/DayNightProfile.asset");
            Assert.IsNotNull(profile);
            var doryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Decor/IslandYard/IslandYard_DoryKeelUp.prefab");
            Material spriteMat = doryPrefab.GetComponent<SpriteRenderer>().sharedMaterial;

            // ── ground: grass (top), sand (middle), wharf planks (bottom) ──
            var grass = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Terrain/Grass.png");
            var sand = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Terrain/Sand.png");
            var wharf = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Tilesets/Wharf/WharfAtlas.png");
            Assert.IsNotNull(grass); Assert.IsNotNull(sand); Assert.IsNotNull(wharf);
            int grassSide = Mathf.Min(grass.width, grass.height), sandSide = Mathf.Min(sand.width, sand.height);
            Ground("PlateGrass", grass, new Rect(0, 0, grassSide, grassSide), new Vector2(0f, 3.625f), new Vector2(16f, 3.75f), SortingBands.UnderHulls, spriteMat);
            Ground("PlateSand", sand, new Rect(0, 0, sandSide, sandSide), new Vector2(0f, 0f), new Vector2(16f, 3.5f), SortingBands.UnderHulls, spriteMat);
            // The brown deck row of the wharf atlas: its plank face, without the fascia under it.
            Ground("PlateDeck", wharf, new Rect(0, 304, 256, 32), new Vector2(0f, -3.625f), new Vector2(16f, 3.75f), SortingBands.WharfDeckMax, spriteMat);

            // ── props ──
            var props = new List<Prop>
            {
                FromPrefab("DoryKeelUp", "Assets/_Project/Prefabs/Decor/IslandYard/IslandYard_DoryKeelUp.prefab", new Vector2(-4.5f, 3.0f), 1f),
                FromSprite("Henhouse", "Assets/_Project/Art/Sprites/StPeters/Yards/IslandYard_henHouse.png", new Vector2(1.0f, 3.0f), 1f, spriteMat),
                FromSprite("TrapBench", "Assets/_Project/Art/Sprites/Yard/Yard_trapBench.png", new Vector2(4.5f, 3.0f), 0.6f, spriteMat),
                FromPrefab("ToteSand", "Assets/_Project/Prefabs/FuelStorage/tote_s600_diesel.prefab", new Vector2(-5.0f, -0.6f), 1f),
                FromSprite("Sawhorses", "Assets/_Project/Art/Sprites/Yard/Yard_sawhorses.png", new Vector2(-1.0f, -0.6f), 0.6f, spriteMat),
                FromSprite("OilTank", "Assets/_Project/Art/Sprites/Yard/Yard_oilTank.png", new Vector2(3.5f, -0.6f), 1f, spriteMat),
                FromPrefab("ToteDeck", "Assets/_Project/Prefabs/FuelStorage/tote_s600_diesel.prefab", new Vector2(-5.0f, -4.3f), 1f),
                FromSprite("BarrelPlanter", "Assets/_Project/Art/Sprites/Yard/Yard_barrelPlanter.png", new Vector2(-1.5f, -4.3f), 1f, spriteMat),
                FromSprite("TrapBenchDeck", "Assets/_Project/Art/Sprites/Yard/Yard_trapBench.png", new Vector2(3.0f, -4.3f), 0.6f, spriteMat),
            };
            props[0].Shade.Roundness = 1f;   // a hull: rounded ends
            foreach (var name in new[] { "ToteSand", "ToteDeck", "OilTank" })
                props.First(p => p.Name == name).Shade.Roundness = 0.3f;

            // ── the night tint, as the game draws it: one full-frame multiply quad at the WorldTint rung ──
            var overlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _made.Add(overlay);
            Object.Destroy(overlay.GetComponent<Collider>());
            overlay.name = "PlateDayNightOverlay";
            overlay.transform.position = new Vector3(0f, 0f, -5f);
            overlay.transform.localScale = new Vector3(40f, 40f, 1f);
            var ovr = overlay.GetComponent<MeshRenderer>();
            ovr.sharedMaterial = Resources.Load<Material>("DayNight");
            Assert.IsNotNull(ovr.sharedMaterial, "Resources/DayNight.mat");
            ovr.sortingOrder = SortingBands.WorldTint;

            // ── camera: orthographic, pixel-aligned, 32 px a metre at 1x ──
            var camGo = new GameObject("ContactShadePlateCamera");
            _made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = H / (2f * Ppu);
            cam.aspect = (float)W / H;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            var hours = new (string Key, float Hour)[] { ("noon", 12f), ("dusk", profile.SunsetHour - 0.75f), ("night", 23f) };
            var afterAt1x = new Dictionary<string, Texture2D>();
            var beforeAt1x = new Dictionary<string, Texture2D>();
            foreach (var (key, hour) in hours)
            {
                SetHour(hour, profile, true);
                var tintBlock = new MaterialPropertyBlock();
                tintBlock.SetColor("_DayNightTint", Shader.GetGlobalColor("_DayNightTint"));
                ovr.SetPropertyBlock(tintBlock);
                Debug.Log($"[contact-shade] {key} h={hour:F2} sun={Shader.GetGlobalVector("_SunDir")} elev={Shader.GetGlobalFloat("_SunElevation"):F3} strength={Shader.GetGlobalFloat("_ShadowStrength"):F3} tint={Shader.GetGlobalColor("_DayNightTint")}");
                foreach (int scale in new[] { 1, 3 })
                {
                    foreach (var p in props) p.Shade.enabled = false;
                    yield return new WaitForSeconds(0.25f);   // the sun shadows tick at 10 Hz
                    var before = Shoot(cam, scale);
                    foreach (var p in props) p.Shade.enabled = true;
                    yield return null;
                    var after = Shoot(cam, scale);
                    SideBySide(before, after, $"contact-shade-{key}-{scale}x.png");

                    if (scale == 3) AssertWholeArtPixels(before, after, 3, key);
                    if (scale == 1) { beforeAt1x[key] = before; afterAt1x[key] = after; }
                    else { Object.Destroy(before); Object.Destroy(after); }
                }
            }

            // ── what a picture can prove ──
            foreach (var p in props)
            {
                Bounds q = p.Shade.ShadeRenderer.bounds;
                float noonDrop = RegionLuma(beforeAt1x["noon"], cam, q) - RegionLuma(afterAt1x["noon"], cam, q);
                Assert.Greater(noonDrop, 0.1f, $"{p.Name}: the ground round its footprint is darker with the contact shade at noon");
                float nightDrop = RegionLuma(beforeAt1x["night"], cam, q) - RegionLuma(afterAt1x["night"], cam, q);
                Assert.Less(nightDrop, noonDrop, $"{p.Name}: the shade is weaker at night than at noon");
                Debug.Log($"[contact-shade] {p.Name}: mean luma drop over its shade, noon {noonDrop:F1}, night {nightDrop:F1}");
            }
            foreach (var t in beforeAt1x.Values) Object.Destroy(t);
            foreach (var t in afterAt1x.Values) Object.Destroy(t);
        }

        /// <summary>
        /// The GPU draws exactly the cells <see cref="ContactShadeMath.ShadeAlphaAt"/> says it does: one shade
        /// with rounded corners at an off-grid position, on white, compared cell by cell with the C# mirror.
        /// This is also what proves the per-prop roundness survives the vertex colour's trip through a
        /// linear-space project, and that the flat tones are the only colours drawn.
        /// </summary>
        [UnityTest]
        public IEnumerator TheShaderDrawsTheShapeTheMathDescribes()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED: no graphics device, so nothing rendered.");
            Shader.SetGlobalVector("_SunDir", Vector4.zero);   // no day cycle: full strength, no sun shift
            Shader.SetGlobalFloat("_SunElevation", 0f);
            var go = new GameObject("MirrorProp");
            _made.Add(go);
            go.transform.position = new Vector3(100.41f, 50.27f, 0f);
            var cs = go.AddComponent<ContactShade>();
            cs.FootprintSize = new Vector2(1.6f, 0.55f);
            cs.FootprintCentre = new Vector2(0.1f, 0.05f);
            cs.Roundness = 0.5f;
            cs.Weight = 1f;
            yield return null;   // Start poses it

            const int w = 96, h = 48;
            var camGo = new GameObject("MirrorCamera");
            _made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = h / (2f * Ppu);
            cam.aspect = (float)w / h;
            Vector3 c = cs.ShadeRenderer.transform.position;   // on a pixel corner, so the frame is grid-aligned
            cam.transform.position = new Vector3(c.x, c.y, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;

            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Point };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release(); Object.Destroy(rt);

            var p = ContactShade.SharedProfile;
            ContactShadeMath.SnapToGrid(new Vector2(go.transform.position.x + 0.1f, go.transform.position.y + 0.05f),
                                        cs.FootprintSize, Ppu, out Vector2 centre, out Vector2Int half);
            int left = Mathf.RoundToInt(c.x * Ppu) - w / 2, bottom = Mathf.RoundToInt(c.y * Ppu) - h / 2;
            int mismatches = 0, extra = 0, missing = 0;
            var colours = new HashSet<Color32>();
            var diff = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float expected = ContactShadeMath.ShadeAlphaAt(new Vector2Int(left + x, bottom + y), centre, half, cs.Roundness,
                    Vector2Int.zero, Ppu, p.SpreadPx, p.Tones, p.MaxAlpha, cs.Weight, 1f);
                Color32 got = tex.GetPixel(x, y);
                bool drawn = got.r < 250 || got.g < 250 || got.b < 250;
                if (drawn != (expected > 0f)) { mismatches++; if (drawn) extra++; else missing++; }
                if (drawn) colours.Add(got);
                diff.SetPixel(x, y, drawn == (expected > 0f) ? (drawn ? Color.grey : Color.white) : (drawn ? Color.red : Color.blue));
            }
            Directory.CreateDirectory(OutDir);
            File.WriteAllBytes(Path.Combine(OutDir, "mirror-gpu.png"), tex.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(OutDir, "mirror-diff.png"), diff.EncodeToPNG());
            Object.Destroy(tex); Object.Destroy(diff);
            Debug.Log($"[contact-shade] mirror: {mismatches} mismatched cells ({extra} drawn but not expected, {missing} expected but not drawn), {colours.Count} colours drawn, half {half}, centre {centre * Ppu}");
            Assert.AreEqual(0, mismatches, "the shader and ContactShadeMath disagree about which cells are shaded");
            Assert.AreEqual(p.Tones, colours.Count, "only the profile's flat tones are drawn");
        }

        /// <summary>Every pixel the contact shade changed at 3x belongs to a 3x3 block of one colour aligned
        /// to the art grid: the shade is drawn in whole art pixels, never in screen pixels.</summary>
        static void AssertWholeArtPixels(Texture2D before, Texture2D after, int scale, string key)
        {
            Color32[] b = before.GetPixels32(), a = after.GetPixels32();
            int w = before.width, h = before.height, changedBlocks = 0, broken = 0;
            for (int by = 0; by + scale <= h; by += scale)
            for (int bx = 0; bx + scale <= w; bx += scale)
            {
                bool changed = false;
                Color32 first = a[by * w + bx];
                bool uniform = true;
                for (int y = by; y < by + scale; y++)
                for (int x = bx; x < bx + scale; x++)
                {
                    int i = y * w + x;
                    if (!a[i].Equals(b[i])) changed = true;
                    if (!a[i].Equals(first)) uniform = false;
                }
                if (!changed) continue;
                changedBlocks++;
                bool wasUniform = true;
                Color32 bf = b[by * w + bx];
                for (int y = by; y < by + scale && wasUniform; y++)
                for (int x = bx; x < bx + scale; x++)
                    if (!b[y * w + x].Equals(bf)) { wasUniform = false; break; }
                if (wasUniform && !uniform) broken++;
            }
            Debug.Log($"[contact-shade] {key} 3x: {changedBlocks} art pixels changed, {broken} split inside");
            Assert.Greater(changedBlocks, 0, $"{key}: the contact shade drew nothing");
            Assert.AreEqual(0, broken, $"{key}: the shade split {broken} art pixels at 3x (mixels)");
        }
    }
}
