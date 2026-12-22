#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The round pool at the trunk, on the real region scenes. Each scene's tree casters are baked without
    /// the ground-contact field, so they read the component default (on) and every tree drew a soft round
    /// pool at its foot. The class rules now name the trees and the installer applies a class's flag to a
    /// baked caster. This plate loads St Peters and Nine Mile Creek (read only, nothing saved), frames the
    /// densest group of trees, and shoots BEFORE (the former tree pool, with today's other rules) and
    /// AFTER (the flags the rules set) at 09:00, 13:00 and 18:00, at 1x and 3x, under the scene's own day
    /// cycle. St Peters also frames a lamp post among shrubs, a non-tree, which must not change by a pixel.
    /// Game time and the engine clock are held for each pair, so the only difference is the pool.
    /// </summary>
    public class TreeTrunkShadePlatePlayTests
    {
        const string OutDir = "Evidence~/trees-no-round-shadow";
        const float Ppu = 32f;
        const int W = 512, H = 352;   // 16 m x 11 m at 32 px a metre
        const float GroupRadius = 5f, CrownLift = 3f, PostClearOfTrees = 9f;
        static readonly (string Key, float Hour)[] Hours = { ("0900", 9f), ("1300", 13f), ("1800", 18f) };

        bool _oldIgnore;
        float _oldTimeScale;
        SunCasterRules _rules;

        [SetUp]
        public void SetUp()
        {
            _oldIgnore = LogAssert.ignoreFailingMessages;
            _oldTimeScale = Time.timeScale;
            _rules = Resources.Load<SunCasterRules>(nameof(SunCasterRules));
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _oldTimeScale;
            LogAssert.ignoreFailingMessages = _oldIgnore;
            if (SunCasterInstaller.Instance != null) SunCasterInstaller.Instance.enabled = true;
        }

        [UnityTest] public IEnumerator StPeters_TreesLoseTheRoundPool_ALampPostAmongShrubsIsUnchanged()
            => Plates("StPeters", true);

        [UnityTest] public IEnumerator NineMileCreek_TreesLoseTheRoundPool()
            => Plates("NineMileCreek", false);

        bool IsTree(SpriteShadow s)
        {
            var rule = _rules.ClassFor(s.GetComponent<SpriteRenderer>());
            return rule != null && (rule.Id == "tree" || rule.Id == "legacy_tree");
        }

        /// <summary>Whether a caster with these flags draws the round pool: the flag, and the profile's height gate.</summary>
        static bool Draws(SpriteShadow s, (bool Contact, bool Foot) flags)
        {
            var look = SpriteShadow.SharedProfile;
            var sr = s.GetComponent<SpriteRenderer>();
            float height = sr != null && sr.sprite != null ? sr.sprite.bounds.size.y * Mathf.Abs(s.transform.lossyScale.y) : 0f;
            return flags.Contact && !flags.Foot && look.GroundContactRadius > 0f && height >= look.GroundContactMinHeight;
        }

        IEnumerator Plates(string sceneName, bool nonTreeFrame)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED: no graphics device, so nothing rendered.");
            Assert.IsNotNull(_rules);
            Directory.CreateDirectory(OutDir);
            LogAssert.ignoreFailingMessages = true;   // existing decor-import errors, as the other region fixtures
            Time.timeScale = 1f;

            // ── load with the installer paused, so the casters keep the flags the scene bakes ──
            var installer = SunCasterInstaller.Instance;
            Assert.IsNotNull(installer, "the runtime sun-caster installer");
            installer.enabled = false;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(sceneName, LoadSceneMode.Single);
            var scene = SceneManager.GetSceneByName(sceneName);
            Assert.IsTrue(scene.isLoaded, sceneName);
            for (int i = 0; i < 8; i++) yield return null;

            var clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock, "the scene's game clock");
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.TimeScale = 0;

            var baked = new Dictionary<SpriteShadow, (bool Contact, bool Foot)>();
            foreach (var s in Object.FindObjectsByType<SpriteShadow>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s.gameObject.scene != scene) continue;
                // Some casters already have the trunk rule at load. Recreate the former pool
                // on every tree so the installer still has to move every one of them.
                if (IsTree(s))
                {
                    s.CastsGroundContact = true;
                    s.CastsTrunkFoot = false;
                }
                else
                {
                    // Keep unrelated class rules identical on both sides of the tree comparison.
                    var rule = _rules.ClassFor(s.GetComponent<SpriteRenderer>());
                    if (rule != null)
                    {
                        s.CastsGroundContact = rule.CastsGroundContact;
                        s.CastsTrunkFoot = rule.CastsTrunkFoot;
                    }
                }
                baked[s] = (s.CastsGroundContact, s.CastsTrunkFoot);
            }

            // ── the rules, applied by the installer as the game does ──
            installer.enabled = true;
            installer.ScanLoadedScenes();
            var ruled = new Dictionary<SpriteShadow, (bool Contact, bool Foot)>();
            int treeChanged = 0, treeCount = 0, otherChanged = 0, otherCount = 0, otherDrawChanged = 0;
            foreach (var pair in baked)
            {
                (bool Contact, bool Foot) now = (pair.Key.CastsGroundContact, pair.Key.CastsTrunkFoot);
                ruled[pair.Key] = now;
                if (IsTree(pair.Key)) { treeCount++; if (now != pair.Value) treeChanged++; }
                else
                {
                    otherCount++;
                    if (now != pair.Value)
                    {
                        // A class that names it may set its flag (the player's class says no pool); what must not
                        // change is what it DRAWS: a pool only clears the profile's height gate, and no foot.
                        otherChanged++;
                        bool draws = Draws(pair.Key, pair.Value), drawsNow = Draws(pair.Key, now);
                        if (draws != drawsNow || now.Foot != pair.Value.Foot) otherDrawChanged++;
                        Debug.Log($"[tree-pool] {sceneName}: non-tree {pair.Key.name} flags {pair.Value} -> {now}, draws a pool {draws} -> {drawsNow}");
                    }
                }
            }
            Debug.Log($"[tree-pool] {sceneName}: baked casters {baked.Count}: trees {treeCount} ({treeChanged} moved from the round pool to the trunk foot), " +
                      $"others {otherCount} ({otherChanged} flags changed, {otherDrawChanged} drawn changes)");
            Assert.Greater(treeCount, 0, $"{sceneName}: no baked tree casters found");
            Assert.AreEqual(treeCount, treeChanged, $"{sceneName}: the rule moves every tree from the default pool to the trunk foot");
            Assert.AreEqual(0, otherDrawChanged, $"{sceneName}: what a non-tree caster draws changed");
            Assert.IsTrue(ruled.Where(p => IsTree(p.Key)).All(p => !p.Value.Contact && p.Value.Foot), "every tree: no round pool, a trunk foot");

            // ── frames ──
            var trees = baked.Keys.Where(IsTree).Select(s => (Vector2)s.transform.position).ToList();
            Vector2 seed = trees.OrderByDescending(t => trees.Count(u => (u - t).sqrMagnitude <= GroupRadius * GroupRadius))
                .ThenBy(t => t.x).ThenBy(t => t.y).First();   // ties broken by place, so every run frames the same group
            var group = trees.Where(u => (u - seed).sqrMagnitude <= GroupRadius * GroupRadius).ToList();
            // The rules with the trunk foot held off, so the plate can say what the foot alone draws.
            var footless = ruled.ToDictionary(p => p.Key, p => (p.Value.Contact, false));
            var frames = new List<(string Key, Vector2 Centre, bool MustMatch)>
            {
                ("trees", new Vector2(group.Average(g => g.x), group.Average(g => g.y) + CrownLift), false)
            };
            Debug.Log($"[tree-pool] {sceneName}: tree group of {group.Count} near ({seed.x:F1}, {seed.y:F1})");
            if (nonTreeFrame)
            {
                var plants = baked.Keys.Where(s => _rules.ClassFor(s.GetComponent<SpriteRenderer>())?.Id == "plant")
                    .Select(s => (Vector2)s.transform.position).ToList();
                var post = baked.Keys
                    .Where(s => _rules.ClassFor(s.GetComponent<SpriteRenderer>())?.Id == "thin_post")
                    .Select(s => (Vector2)s.transform.position)
                    .Where(p => trees.All(t => (t - p).sqrMagnitude > PostClearOfTrees * PostClearOfTrees))
                    .OrderByDescending(p => plants.Count(q => (q - p).sqrMagnitude <= 36f))
                    .ThenBy(p => p.x).ThenBy(p => p.y)
                    .ToList();
                Assert.IsNotEmpty(post, $"{sceneName}: no lamp post stands clear of the trees");
                frames.Add(("post", post[0] + new Vector2(0f, 1.5f), true));
                Debug.Log($"[tree-pool] {sceneName}: lamp post at ({post[0].x:F1}, {post[0].y:F1}), " +
                          $"{plants.Count(q => (q - post[0]).sqrMagnitude <= 36f)} shrub casters within 6 m");
            }

            // ── the scene's own camera, so its day/night cover and caster culling follow the frame ──
            var cam = Camera.main;
            Assert.IsNotNull(cam, "the scene's main camera");
            // Its follow and pixel-perfect drivers would move and re-zoom it; URP's own camera data stays on.
            foreach (var b in cam.GetComponents<MonoBehaviour>())
                if ((b.GetType().Namespace ?? "").StartsWith("HiddenHarbours") || b.GetType().Name.Contains("PixelPerfect")) b.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = H / (2f * Ppu);

            double day = System.Math.Floor(clock.TotalSeconds / clock.Config.SecondsPerDay) * clock.Config.SecondsPerDay;
            foreach (var (frameKey, centre, mustMatch) in frames)
            {
                Vector2 snapped = new Vector2(Mathf.Round(centre.x * Ppu) / Ppu, Mathf.Round(centre.y * Ppu) / Ppu);
                cam.transform.position = new Vector3(snapped.x, snapped.y, cam.transform.position.z);
                installer.ScanLoadedScenes();   // distance culling follows the camera
                foreach (var (hourKey, hour) in Hours)
                {
                    Time.timeScale = 1f;
                    clock.SeekTo(day + hour / 24.0 * clock.Config.SecondsPerDay);
                    yield return new WaitForSeconds(0.5f);             // the day cycle and the casters tick (10 Hz)
                    Time.timeScale = 0f;                               // water and wind hold still for the pair
                    yield return null;
                    Debug.Log($"[tree-pool] {sceneName} {frameKey} {hourKey}: hour {clock.HourOfDay:F2} " +
                              $"sun {Shader.GetGlobalVector("_SunDir")} elev {Shader.GetGlobalFloat("_SunElevation"):F3} " +
                              $"strength {Shader.GetGlobalFloat("_ShadowStrength"):F3}");
                    foreach (int scale in new[] { 1, 3 })
                    {
                        yield return Apply(baked);
                        var before = Shoot(cam, scale);
                        yield return Apply(ruled);
                        var after = Shoot(cam, scale);
                        var again = Shoot(cam, scale);
                        int footPixels = 0;
                        if (!mustMatch)
                        {
                            yield return Apply(footless);
                            var noFoot = Shoot(cam, scale);
                            footPixels = Changed(after, noFoot);
                            Object.Destroy(noFoot);
                            yield return Apply(ruled);
                            Debug.Log($"[tree-pool] {sceneName} {frameKey} {hourKey} {scale}x: the trunk foot alone draws {footPixels} pixels");
                            Assert.Greater(footPixels, 0, $"{sceneName} {hourKey} {scale}x: the trunk foot drew nothing");
                        }
                        int changed = Changed(before, after), noise = Changed(after, again);
                        SideBySide(before, after, $"{sceneName}-{frameKey}-{hourKey}-{scale}x.png");
                        Debug.Log($"[tree-pool] {sceneName} {frameKey} {hourKey} {scale}x: {changed} pixels changed, {noise} between two identical shots");
                        Assert.AreEqual(0, noise, "two shots of the same state differ: the pair is not held still");
                        if (mustMatch) Assert.AreEqual(0, changed, $"{sceneName} {frameKey} {hourKey} {scale}x: the non-tree frame changed");
                        Object.Destroy(before); Object.Destroy(after); Object.Destroy(again);
                    }
                }
            }
            Time.timeScale = 1f;
        }

        /// <summary>Set every caster's flag and re-tick the ones that moved (the engine clock is held, so
        /// their throttled tick would not run; enabling a caster ticks it at once).</summary>
        static IEnumerator Apply(Dictionary<SpriteShadow, (bool Contact, bool Foot)> flags)
        {
            foreach (var pair in flags)
            {
                var s = pair.Key;
                if (s == null || (s.CastsGroundContact == pair.Value.Contact && s.CastsTrunkFoot == pair.Value.Foot)) continue;
                s.CastsGroundContact = pair.Value.Contact;
                s.CastsTrunkFoot = pair.Value.Foot;
                if (s.enabled) { s.enabled = false; s.enabled = true; }
            }
            yield return null;
        }

        static Texture2D Shoot(Camera cam, int scale)
        {
            int w = W * scale, h = H * scale;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Point };
            var prev = RenderTexture.active;
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = prevTarget;
            rt.Release(); Object.Destroy(rt);
            return tex;
        }

        static int Changed(Texture2D a, Texture2D b)
        {
            Color32[] pa = a.GetPixels32(), pb = b.GetPixels32();
            int n = 0;
            for (int i = 0; i < pa.Length; i++) if (!pa[i].Equals(pb[i])) n++;
            return n;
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
    }
}
#endif
