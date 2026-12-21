using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Art
{
    /// <summary>Calendar samples only on the tree bridge's slow events. Summer always uses authored art.</summary>
    public static class PlantYear
    {
        // The order after Original is the bakeGardenYear.cjs page contract.
        public enum Picture { Original, Turning, Fall, Bare, Dust, Snow, Bud, Spring }

        [Serializable] public sealed class Index { public string[] states; public Sheet[] rows; }
        [Serializable] public sealed class Sheet { public string key, kind; public int w, h; public Cell[] cells; }
        [Serializable] public sealed class Cell { public int x, y; }

        public static Picture At(double day, int per, double number, float snow)
        {
            double year = TreeSeasonClock.YearDays(per);
            double phase = ((day % year + year) % year) * 4 / year;
            if (phase >= 1 && phase < 2) return Picture.Original;
            // First quarter of spring is leafless. Neighbouring plants can differ by one eighth season.
            double age = phase % 1 - number / 8;
            // Snow builds during The Turn and melts through spring. Open soil and bulbs
            // show through sooner than snow disappears from the evergreen crowns.
            if (phase < 1) snow *= Mathf.Clamp01(1f - (float)age * 2);
            if (snow > number * .35) return snow > .5 + number * .25 ? Picture.Snow : Picture.Dust;
            if (phase >= 2 && phase < 3)
            {
                if (age < 0) return Picture.Original;
                return age < .25 ? Picture.Turning : Picture.Fall;
            }
            if (phase >= 3 || age < .125) return Picture.Bare;
            return age < .375 ? Picture.Bud : Picture.Spring;
        }

        // A staged silhouette can switch on different days without a second renderer or alpha fade.
        public static int FieldSeason(int season, double age, double u)
        {
            if (season == (int)Season.HighSummer || age >= u / 8) return season;
            return (season + 3) % 4;
        }

        sealed class Placement
        {
            public SpriteRenderer Renderer;
            public Sprite Original, Presented;
            public string Key;
            public Sheet Sheet;
            public SeasonalGrove.Entry Tree;
            public Material SummerMaterial;
            public SpriteShadow Shadow;
            public Sprite SummerCaster;
            public MaterialPropertyBlock SummerBlock;
            public bool Changed;

            // An explicit crop stage can arrive between calendar samples. Its
            // real RGB must never be read as a palette address, even for a frame.
            public void OnCropChanged(SpriteRenderer renderer)
            {
                if (renderer.sprite == Presented) return;
                renderer.sharedMaterial = SummerMaterial;
                renderer.UnregisterSpriteChangeCallback(OnCropChanged);
                Changed = false;
            }
        }

        static readonly Dictionary<string, Sheet> Sheets = new Dictionary<string, Sheet>();
        static readonly Dictionary<string, SeasonalGrove.Entry> Trees = new Dictionary<string, SeasonalGrove.Entry>();
        static readonly Dictionary<(Sprite, int, int), Sprite> Cache = new Dictionary<(Sprite, int, int), Sprite>();
        static readonly Dictionary<(Picture, bool), Material> Colours = new Dictionary<(Picture, bool), Material>();
        static readonly List<Placement> Plants = new List<Placement>();
        static Texture2D _atlas;
        static SeasonalGrove _grove;
        static readonly int Climate = Shader.PropertyToID("_PlantYear");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
#if UNITY_EDITOR
            Baseline = false;
#endif
            Plants.Clear(); Sheets.Clear(); Trees.Clear(); Cache.Clear(); Colours.Clear();
            _atlas = null; _grove = null;
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            SceneManager.sceneUnloaded -= Unloaded;
            SceneManager.sceneUnloaded += Unloaded;
        }

        static void Unloaded(Scene _) => Plants.RemoveAll(p => p.Renderer == null);

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (Sheets.Count == 0)
            {
                var index = JsonUtility.FromJson<Index>(Resources.Load<TextAsset>("GardenYearIndex").text);
                foreach (var sheet in index.rows) Sheets.Add(sheet.key, sheet);
            }
            var renderers = new List<SpriteRenderer>();
            foreach (var root in scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, renderers);
                foreach (var sr in renderers) Register(sr);
            }
            Apply();
        }

        static void Register(SpriteRenderer sr)
        {
            var sprite = sr.sprite;
            if (sprite == null || sprite.texture == null || sr.hideFlags != HideFlags.None) return;
            SeasonalGrove.Entry entry = null;
            if (!Sheets.TryGetValue(sprite.texture.name, out var sheet))
            {
                if (!sr.TryGetComponent<TreeTrunkAnchor>(out _)) return;
                if (_grove == null)
                {
                    _grove = Resources.Load<SeasonalGrove>("SeasonalGrove");
                    if (_grove == null) return;
                    foreach (var e in _grove.Entries) Trees[e.Species.SpeciesKey + "_mature_summer_v" + e.Variant] = e;
                }
                if (!Trees.TryGetValue(sprite.name, out entry)) return;
            }
            Vector3 foot = sr.transform.position;
            Plants.Add(new Placement { Renderer = sr, Original = sprite, Presented = sprite, Sheet = sheet, Tree = entry,
                Key = TreeSeasonClock.PlacementKey(foot.x, foot.y) });
        }

        static Sprite Variant(Placement p, Picture picture)
        {
            if (picture == Picture.Original || p.Sheet.kind == "basket") return p.Original;
            var origin = p.Sheet.cells[(int)picture - 1];
            var key = (p.Original, origin.x, origin.y);
            if (Cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            if (_atlas == null) _atlas = Resources.Load<Texture2D>("GardenYear");
            Rect rect = p.Original.rect;
            Vector2 pivot = p.Original.pivot / rect.size;
            rect.position += new Vector2(origin.x, origin.y);
            sprite = Sprite.Create(_atlas, rect, pivot, p.Original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = p.Original.name + "_garden";
            Cache[key] = sprite;
            return sprite;
        }

        static Material Palette(Picture picture, bool basket)
        {
            var key = (picture, basket);
            if (Colours.TryGetValue(key, out var material) && material != null) return material;
            material = new Material(Resources.Load<Shader>("GardenYearSprite")) {
                name = "Garden " + picture + (basket ? " baskets" : ""), hideFlags = HideFlags.DontSave
            };
            material.SetTexture("_Palette", Resources.Load<Texture2D>("GardenPalette"));
            material.SetFloat("_Row", (int)picture - 1);
            material.SetFloat("_Basket", basket ? 1 : 0);
            Colours[key] = material;
            return material;
        }

        static void ApplyGarden(Placement p, Picture picture)
        {
            var sr = p.Renderer;
            if (sr.sprite != p.Presented) return;
            if (picture == Picture.Original)
            {
                if (!p.Changed) return;
                if (p.Sheet.kind == "kitchen") sr.UnregisterSpriteChangeCallback(p.OnCropChanged);
                sr.sharedMaterial = p.SummerMaterial;
                p.Changed = false;
            }
            else
            {
                if (!p.Changed)
                {
                    p.SummerMaterial = sr.sharedMaterial;
                    if (p.Sheet.kind == "kitchen") sr.RegisterSpriteChangeCallback(p.OnCropChanged);
                    p.Changed = true;
                }
                var material = Palette(picture, p.Sheet.kind == "basket");
                if (sr.sharedMaterial != material) sr.sharedMaterial = material;
            }
            p.Presented = Variant(p, picture);
            if (sr.sprite != p.Presented) sr.sprite = p.Presented;
        }

        static void ApplyTree(Placement p, bool original, double day, double number, int per)
        {
            var sr = p.Renderer;
            if (original)
            {
                if (!p.Changed) return;
                sr.sharedMaterial = p.SummerMaterial;
                sr.sprite = p.Original;
                sr.SetPropertyBlock(p.SummerBlock);
                if (p.Shadow != null) p.Shadow.SilhouetteOverride = p.SummerCaster;
                p.Changed = false;
                return;
            }
            var e = p.Tree;
            var look = TreeSeasonClock.LookAt(e.Species, day, number, TreeSeasonClock.YearDays(per));
            foreach (var sheets in e.Shapes)
            {
                if (sheets.Shape != look.Shape) continue;
                if (!p.Changed)
                {
                    p.SummerMaterial = sr.sharedMaterial;
                    p.SummerBlock ??= new MaterialPropertyBlock();
                    sr.GetPropertyBlock(p.SummerBlock);
                    p.Shadow = sr.GetComponent<SpriteShadow>();
                    if (p.Shadow != null) p.SummerCaster = p.Shadow.SilhouetteOverride;
                    sr.sharedMaterial = _grove.Material;
                    p.Changed = true;
                }
                TreeStateRenderer.Draw(sr, p.Shadow, sheets, e.Species, e.Ramps, e.Species.Stage("mature"), look, number);
                return;
            }
        }

#if UNITY_EDITOR
        public static bool Baseline;
        public static void RegisterForPlate(SpriteRenderer renderer) => Register(renderer);
#endif
        public static void Apply()
        {
            if (!Application.isPlaying) return;
            int per = Math.Max(1, TreeSeasonBridge.DaysPerSeason), seed = TreeSeasonBridge.WorldSeed;
            double day = TreeSeasonBridge.CurrentDayOfYear();
            double phase = (day / per) % 4;
            bool original = phase >= 1 && phase < 2;
#if UNITY_EDITOR
            original |= Baseline;
#endif
            Shader.SetGlobalVector(Climate, original ? Vector4.zero :
                new Vector4(phase < 1 ? 1 : 0, phase >= 2 && phase < 3 ? Mathf.Clamp01((float)(phase-2)*3) : 0,
                            phase >= 3 ? 1 : 0, (float)(phase % 1)));
            float snow = FoliageSnowBridge.Published;
            foreach (var p in Plants)
            {
                if (p.Renderer == null) continue;
                double u = TreeSeasonClock.TreeNumber(seed, p.Key);
                if (p.Tree != null) ApplyTree(p, original, day, u, per);
                else ApplyGarden(p, original ? Picture.Original : At(day, per, u, snow));
            }
        }
    }
}
