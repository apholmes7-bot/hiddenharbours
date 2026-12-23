#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern's evening light, pass 1</b>: ONE named step on the tavern prefab
    /// (<see cref="StPetersTavern.PrefabPath"/>), dry run first, that stands four things and nothing else.
    /// <list type="bullet">
    /// <item><b>The hearth.</b> A warm indoor light at the foot of the barroom's stone hearth on the west wall
    /// (<see cref="TavernDef.HearthGlowOffset"/>), on the Lantern preset so it carries the one live flame's flicker
    /// (<see cref="LightPresets.Kind.Lantern"/>), its ground pool flickering with it
    /// (<see cref="SceneLight.PoolFlickers"/>) and no drawn bloom (<see cref="PreconfiguredLight.PoolOnly"/>): there is
    /// no fire art, so the light is on the floor and not a floating dot. Mounted on the west wall
    /// (Resources/LampMounts, <see cref="HearthName"/>), so it lights the floor in front of the stone and not the
    /// ground outside the wall. It stands in the barroom's furniture (shown only while someone is inside) and is
    /// switched with the barroom's lamps (<see cref="TavernLamps"/>).</item>
    /// <item><b>The windows' light on the ground outside.</b> Each lit ground-floor window of the shell throws a
    /// steady window spill (<see cref="LightPresets.Kind.WindowGlow"/>, a wall lamp facing the camera) on the
    /// ground at the foot of the wall below it, found the way Nine Mile Creek finds its window spills
    /// (<see cref="WindowSpillSites"/>) in the shell's own emitter sheet: only the ground floor's sources
    /// (<see cref="EmitterSourceGains.ForStoreys"/>, ground lit, upper not), and not the window the backroom's
    /// delivery door is drawn over. Switched with the lamps, so they are dark by day and while the bar is shut.</item>
    /// <item><b>The post lantern by the step.</b> The lantern on its post beside the door step is painted with the house,
    /// its pane lit by the shell's porch light; it stands a light of its own at its painted foot, as the island's lantern
    /// posts do (<see cref="PostLanternGlass"/>, <see cref="StandThePostLantern"/>), so the step, the door and the road
    /// round it are lit. Switched with the lamps, as its pane is.</item>
    /// <item><b>Chimney smoke</b> (<see cref="ChimneySmoke"/>, as Ginny's cottage) at the shell's chimney and
    /// stovepipe anchors for the facing the scene draws, read off the art drop's sidecar.</item>
    /// </list>
    /// <para>Every number is the tavern's data (<see cref="TavernDef"/>) or the art's. The scene is not touched: it
    /// holds an instance of the prefab. Applying twice writes nothing the second time.</para>
    /// </summary>
    public static class StPetersTavernLight
    {
        public const string StepName = "TavernLight";
        const string Log = "[TavernLight]";

        /// <summary>The hearth light's object, named as its placement id (Resources/LampMounts mounts it on the west wall).</summary>
        public const string HearthName = "light.st_peters.tavern_hearth";

        /// <summary>The window spills' parent on the tavern root, and each spill's name before its index.</summary>
        public const string WindowPoolsName = "window pools", WindowPoolPrefix = "light.st_peters.tavern_window_pool_";

        /// <summary>The post lantern's light on the tavern root, named as its placement id (no mount: it stands free).</summary>
        public const string PostLanternName = "light.st_peters.tavern_post_lantern";

        /// <summary>The smoke objects at the sidecar's chimney anchors and its stovepipe anchor.</summary>
        public const string ChimneySmokePrefix = "chimney smoke ", StovepipeSmokeName = "stovepipe smoke";

        public enum Change { Unchanged, Added, Updated, Removed }

        // ---- the hearth -------------------------------------------------------------------------------------

        /// <summary>Stand the hearth light under the barroom's furniture root <paramref name="ground"/>. Found by its
        /// name among the root's direct children; written only where it differs; with <paramref name="apply"/> false
        /// nothing is touched.</summary>
        public static (Change change, GameObject go) StandTheHearth(Transform ground, TavernDef def, bool apply)
        {
            List<Transform> found = ground.Cast<Transform>().Where(t => t.name == HearthName).ToList();
            if (found.Count > 1) throw new Refusal($"{StepName}: the barroom has {found.Count} '{HearthName}'s.");
            GameObject go = found.Count == 1 ? found[0].gameObject : null;
            Change change = go == null ? Change.Added : HearthMatches(go, def) ? Change.Unchanged : Change.Updated;
            if (!apply || change == Change.Unchanged) return (change, go);
            if (go == null)
            {
                go = new GameObject(HearthName);
                go.transform.SetParent(ground, false);
                go.SetActive(false);   // TavernLamps lights it with the lamps
            }
            go.transform.localPosition = new Vector3(def.HearthGlowOffset.x, def.HearthGlowOffset.y, 0f);
            SceneLight light = go.GetComponent<SceneLight>() ?? go.AddComponent<SceneLight>();
            PreconfiguredLight preset = go.GetComponent<PreconfiguredLight>() ?? go.AddComponent<PreconfiguredLight>();
            var so = new SerializedObject(light);
            so.FindProperty("_indoor").boolValue = true;
            so.FindProperty("_castsShadows").boolValue = def.HearthCastsShadows;
            so.FindProperty("_lampHeightMeters").floatValue = def.HearthGlowHeightMetres;
            so.FindProperty("_bloomLiftMetres").floatValue = 0f;
            so.FindProperty("_poolFlickers").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            var po = new SerializedObject(preset);
            po.FindProperty("_preset").intValue = (int)LightPresets.Kind.Lantern;
            po.FindProperty("_intensityScale").floatValue = def.HearthGlowIntensityScale;
            po.FindProperty("_reachOverrideMetres").floatValue = def.HearthGlowReachMetres;
            po.FindProperty("_fittingWidthMetres").floatValue = 0f;
            po.FindProperty("_poolOnly").boolValue = true;
            po.ApplyModifiedPropertiesWithoutUndo();
            return (change, go);
        }

        static bool HearthMatches(GameObject go, TavernDef def)
        {
            if (((Vector2)go.transform.localPosition - def.HearthGlowOffset).sqrMagnitude > 1e-8f) return false;
            var light = go.GetComponent<SceneLight>();
            var preset = go.GetComponent<PreconfiguredLight>();
            if (light == null || preset == null) return false;
            var so = new SerializedObject(light);
            var po = new SerializedObject(preset);
            return so.FindProperty("_indoor").boolValue
                   && so.FindProperty("_castsShadows").boolValue == def.HearthCastsShadows
                   && Mathf.Approximately(so.FindProperty("_lampHeightMeters").floatValue, def.HearthGlowHeightMetres)
                   && Mathf.Approximately(so.FindProperty("_bloomLiftMetres").floatValue, 0f)
                   && so.FindProperty("_poolFlickers").boolValue
                   && po.FindProperty("_preset").intValue == (int)LightPresets.Kind.Lantern
                   && Mathf.Approximately(po.FindProperty("_intensityScale").floatValue, def.HearthGlowIntensityScale)
                   && Mathf.Approximately(po.FindProperty("_reachOverrideMetres").floatValue, def.HearthGlowReachMetres)
                   && Mathf.Approximately(po.FindProperty("_fittingWidthMetres").floatValue, 0f)
                   && po.FindProperty("_poolOnly").boolValue;
        }

        // ---- the windows' light on the ground ---------------------------------------------------------------

        /// <summary>
        /// The window spills of the shell drawn by <paramref name="shell"/>: the lit texels of its emitter sheet whose
        /// source is lit with the ground floor and dark with the flat (<see cref="GroundFloorSource"/>), less any the
        /// delivery door's picture covers, joined into windows and stood at the foot of the shell's silhouette below
        /// each (<see cref="WindowSpillSites.Sites"/>). Metres from the shell's pivot, which is the building's origin.
        /// </summary>
        public static List<WindowSpillSites.GlowSite> WindowPoolSites(Sprite shell, TavernDef def)
        {
            if (shell == null) throw new Refusal($"{StepName}: the tavern has no shell picture.");
            string stem = VillageBuildingKit.StemFor(StPetersTavern.RoomKey);
            string shellPath = AssetDatabase.GetAssetPath(shell);
            string emitPath = $"{StPetersTavern.ArtFolder}/{VillageBuildingKit.StemFor(StPetersTavern.RoomKey, VillageBuildingKit.Channel.Emit)}.png";
            var sheet = Picture(shellPath);
            var emit = Picture(emitPath);
            var door = Picture(StPetersTavern.DeliveryDoorPath);
            if (emit.w != sheet.w || emit.h != sheet.h)
                throw new Refusal($"{StepName}: {emitPath} is not the shell sheet's size ({stem}).");
            Rect r = shell.rect;
            int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y), w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
            if (door.w != w || door.h != h)
                throw new Refusal($"{StepName}: {StPetersTavern.DeliveryDoorPath} is not the shell's cell size ({w} x {h}).");
            byte cut = (byte)Mathf.Clamp(Mathf.RoundToInt(def.WindowPoolAlphaThreshold * 255f), 1, 255);
            var lit = new bool[w * h];
            var drawn = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, s = (y0 + y) * sheet.w + x0 + x;
                    drawn[i] = sheet.px[s].a >= cut;
                    float texel = EmitByteOf(emit, s) / 255f;
                    lit[i] = SpriteLightMath.EmitLevel(texel) > 0f
                             && GroundFloorSource(Mathf.RoundToInt(SpriteLightMath.EmitSource(texel)))
                             && door.px[i].a < cut;
                }
            return WindowSpillSites.Sites(lit, drawn, w, h, shell.pivot, shell.pixelsPerUnit,
                WindowSpillSites.CellPixels(def.WindowPoolMergeMetres, shell.pixelsPerUnit),
                def.WindowPoolMinPixels, def.WindowPoolMaxCount);
        }

        /// <summary>Is an emitter source one that is lit with the ground floor and dark while only the flat is lit
        /// (the tavern's own split of its windows, <see cref="TavernLamps"/>)? Pure.</summary>
        public static bool GroundFloorSource(int source)
        {
            if (source <= EmitterSourceGains.None) return false;
            EmitterSourceGains.ForStoreys(1f, 0f, out Vector4 lo, out Vector4 hi);
            return EmitterSourceGains.GainOf(source, lo, hi) > 0f;
        }

        /// <summary>Stand one window spill per site under <see cref="WindowPoolsName"/> on the tavern root, each where
        /// its site says and lit as the tavern's data says; extra spills this step stood earlier go. Returns the change
        /// per spill and the spills in order.</summary>
        public static (List<Change> changes, List<GameObject> pools) StandTheWindowPools(Transform building,
            IReadOnlyList<WindowSpillSites.GlowSite> sites, TavernDef def, bool apply)
        {
            var changes = new List<Change>();
            var pools = new List<GameObject>();
            List<Transform> roots = building.Cast<Transform>().Where(t => t.name == WindowPoolsName).ToList();
            if (roots.Count > 1) throw new Refusal($"{StepName}: the tavern has {roots.Count} '{WindowPoolsName}'.");
            Transform root = roots.Count == 1 ? roots[0] : null;
            if (root == null && apply)
            {
                root = new GameObject(WindowPoolsName).transform;
                root.SetParent(building, false);
            }
            for (int i = 0; i < sites.Count; i++)
            {
                string name = WindowPoolPrefix + i;
                Transform t = root != null ? root.Cast<Transform>().FirstOrDefault(c => c.name == name) : null;
                GameObject go = t != null ? t.gameObject : null;
                Change change = go == null ? Change.Added : PoolMatches(go, sites[i], def) ? Change.Unchanged : Change.Updated;
                changes.Add(change);
                if (apply && change != Change.Unchanged)
                {
                    if (go == null)
                    {
                        go = new GameObject(name);
                        go.transform.SetParent(root, false);
                        go.SetActive(false);   // TavernLamps lights it with the lamps
                    }
                    WritePool(go, sites[i], def);
                }
                pools.Add(go);
            }
            if (root != null)
                foreach (Transform extra in root.Cast<Transform>().ToList())
                {
                    if (!extra.name.StartsWith(WindowPoolPrefix, StringComparison.Ordinal)) continue;
                    if (int.TryParse(extra.name.Substring(WindowPoolPrefix.Length), out int k) && k >= 0 && k < sites.Count) continue;
                    changes.Add(Change.Removed);
                    if (apply) Object.DestroyImmediate(extra.gameObject);
                }
            return (changes, pools);
        }

        static void WritePool(GameObject go, WindowSpillSites.GlowSite site, TavernDef def)
        {
            go.transform.localPosition = new Vector3(site.Foot.x, site.Foot.y, 0f);
            SceneLight light = go.GetComponent<SceneLight>() ?? go.AddComponent<SceneLight>();
            PreconfiguredLight preset = go.GetComponent<PreconfiguredLight>() ?? go.AddComponent<PreconfiguredLight>();
            var so = new SerializedObject(light);
            so.FindProperty("_indoor").boolValue = false;
            so.FindProperty("_castsShadows").boolValue = def.WindowPoolsCastShadows;
            so.FindProperty("_lampHeightMeters").floatValue = PoolHeight(site);
            so.FindProperty("_bloomLiftMetres").floatValue = site.Rise;
            so.FindProperty("_poolFlickers").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            var po = new SerializedObject(preset);
            po.FindProperty("_preset").intValue = (int)LightPresets.Kind.WindowGlow;
            po.FindProperty("_intensityScale").floatValue = def.WindowPoolIntensityScale;
            po.FindProperty("_reachOverrideMetres").floatValue = def.WindowPoolReachMetres;
            po.FindProperty("_fittingWidthMetres").floatValue = 0f;
            po.FindProperty("_poolOnly").boolValue = true;
            po.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The spill's height over the ground: the glass's rise on screen over the ground's foreshortening,
        /// as Nine Mile Creek's spills (<see cref="IsoGround.HeightScale"/>).</summary>
        public static float PoolHeight(WindowSpillSites.GlowSite site) => site.Rise / IsoGround.HeightScale;

        static bool PoolMatches(GameObject go, WindowSpillSites.GlowSite site, TavernDef def)
        {
            if (((Vector2)go.transform.localPosition - site.Foot).sqrMagnitude > 1e-8f) return false;
            var light = go.GetComponent<SceneLight>();
            var preset = go.GetComponent<PreconfiguredLight>();
            if (light == null || preset == null) return false;
            var so = new SerializedObject(light);
            var po = new SerializedObject(preset);
            return !so.FindProperty("_indoor").boolValue
                   && so.FindProperty("_castsShadows").boolValue == def.WindowPoolsCastShadows
                   && Mathf.Approximately(so.FindProperty("_lampHeightMeters").floatValue, PoolHeight(site))
                   && Mathf.Approximately(so.FindProperty("_bloomLiftMetres").floatValue, site.Rise)
                   && !so.FindProperty("_poolFlickers").boolValue
                   && po.FindProperty("_preset").intValue == (int)LightPresets.Kind.WindowGlow
                   && Mathf.Approximately(po.FindProperty("_intensityScale").floatValue, def.WindowPoolIntensityScale)
                   && Mathf.Approximately(po.FindProperty("_reachOverrideMetres").floatValue, def.WindowPoolReachMetres)
                   && Mathf.Approximately(po.FindProperty("_fittingWidthMetres").floatValue, 0f)
                   && po.FindProperty("_poolOnly").boolValue;
        }

        // ---- the post lantern by the step -----------------------------------------------------------------------

        /// <summary>Where the post lantern painted with the house has its lit glass, read off the shell's emitter sheet:
        /// its foot (<see cref="StPetersTavern.PostLanternOffset"/>), how far up the screen the glass's centre stands over
        /// that foot and how wide the glass is (metres), and how many lit texels it has.</summary>
        public readonly struct LanternGlass
        {
            public readonly Vector2 Foot;
            public readonly float Rise, Width;
            public readonly int Texels;
            public LanternGlass(Vector2 foot, float rise, float width, int texels) { Foot = foot; Rise = rise; Width = width; Texels = texels; }
        }

        /// <summary>
        /// The post lantern's glass on the shell drawn by <paramref name="shell"/>: every lit texel of the emitter sheet
        /// whose source is the porch light (<see cref="EmitterSourceGains.Porch"/>, lit with the ground floor, so with
        /// the bar's hours). On the tavern that is the lantern's pane and nothing else; it is too small to pass as a
        /// window (<see cref="TavernDef.WindowPoolMinPixels"/>), which is why the window step never lit the ground
        /// under it. Refused when there is no porch glass, or when it does not stand over the lantern's painted foot.
        /// </summary>
        public static LanternGlass PostLanternGlass(Sprite shell)
        {
            if (shell == null) throw new Refusal($"{StepName}: the tavern has no shell picture.");
            string emitPath = $"{StPetersTavern.ArtFolder}/{VillageBuildingKit.StemFor(StPetersTavern.RoomKey, VillageBuildingKit.Channel.Emit)}.png";
            var emit = Picture(emitPath);
            Rect r = shell.rect;
            int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y), w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
            int n = 0, minX = int.MaxValue, maxX = int.MinValue;
            double sx = 0, sy = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float texel = EmitByteOf(emit, (y0 + y) * emit.w + x0 + x) / 255f;
                    if (SpriteLightMath.EmitLevel(texel) <= 0f) continue;
                    if (Mathf.RoundToInt(SpriteLightMath.EmitSource(texel)) != EmitterSourceGains.Porch) continue;
                    n++;
                    sx += x + 0.5;
                    sy += y + 0.5;
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                }
            if (n == 0) throw new Refusal($"{StepName}: the shell's emitter sheet has no porch glass for the post lantern.");
            float ppu = shell.pixelsPerUnit;
            var centre = new Vector2(((float)(sx / n) - shell.pivot.x) / ppu, ((float)(sy / n) - shell.pivot.y) / ppu);
            Vector2 foot = StPetersTavern.PostLanternOffset;
            if (Mathf.Abs(centre.x - foot.x) > StPetersTavern.PostLanternFootRadiusMetres || centre.y <= foot.y)
                throw new Refusal($"{StepName}: the porch glass at {centre.x:0.###}, {centre.y:0.###} does not stand over the " +
                                  $"post lantern's foot at {foot.x:0.###}, {foot.y:0.###}.");
            return new LanternGlass(foot, centre.y - foot.y, (maxX - minX + 1) / ppu, n);
        }

        /// <summary>The lantern's height over the ground: the glass's rise on screen over the ground's foreshortening,
        /// as the window spills' (<see cref="PoolHeight(WindowSpillSites.GlowSite)"/>).</summary>
        public static float PoolHeight(LanternGlass glass) => glass.Rise / IsoGround.HeightScale;

        /// <summary>Stand the post lantern's light on the tavern root at its painted foot, as the island's lantern posts
        /// stand theirs (<see cref="StPetersVillageLights.Configure"/>: the Hung Lantern preset, the glow at the glass, the
        /// pool from the glass's height) with the tavern's reach, strength and shadows. Found by its name among the root's
        /// direct children; written only where it differs; with <paramref name="apply"/> false nothing is touched.</summary>
        public static (Change change, GameObject go) StandThePostLantern(Transform building, LanternGlass glass, TavernDef def, bool apply)
        {
            List<Transform> found = building.Cast<Transform>().Where(t => t.name == PostLanternName).ToList();
            if (found.Count > 1) throw new Refusal($"{StepName}: the tavern has {found.Count} '{PostLanternName}'s.");
            GameObject go = found.Count == 1 ? found[0].gameObject : null;
            Change change = go == null ? Change.Added : PostLanternMatches(go, glass, def) ? Change.Unchanged : Change.Updated;
            if (!apply || change == Change.Unchanged) return (change, go);
            if (go == null)
            {
                go = new GameObject(PostLanternName);
                go.transform.SetParent(building, false);
                go.SetActive(false);   // TavernLamps lights it with the lamps
            }
            go.transform.localPosition = new Vector3(glass.Foot.x, glass.Foot.y, 0f);
            SceneLight light = go.GetComponent<SceneLight>() ?? go.AddComponent<SceneLight>();
            PreconfiguredLight preset = go.GetComponent<PreconfiguredLight>() ?? go.AddComponent<PreconfiguredLight>();
            var so = new SerializedObject(light);
            so.FindProperty("_indoor").boolValue = false;
            so.FindProperty("_castsShadows").boolValue = def.PostLanternCastsShadows;
            so.FindProperty("_lampHeightMeters").floatValue = PoolHeight(glass);
            so.FindProperty("_bloomLiftMetres").floatValue = glass.Rise;
            so.FindProperty("_poolFlickers").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            var po = new SerializedObject(preset);
            po.FindProperty("_preset").intValue = (int)PostLanternPreset;
            po.FindProperty("_intensityScale").floatValue = def.PostLanternIntensityScale;
            po.FindProperty("_reachOverrideMetres").floatValue = def.PostLanternReachMetres;
            po.FindProperty("_fittingWidthMetres").floatValue = glass.Width;
            po.FindProperty("_poolOnly").boolValue = false;
            po.ApplyModifiedPropertiesWithoutUndo();
            return (change, go);
        }

        /// <summary>The preset the island's lantern posts burn (<see cref="LampPosts.PresetFor"/>), which this one is.</summary>
        public static LightPresets.Kind PostLanternPreset => LampPosts.PresetFor(LampPosts.LanternPost);

        static bool PostLanternMatches(GameObject go, LanternGlass glass, TavernDef def)
        {
            if (((Vector2)go.transform.localPosition - glass.Foot).sqrMagnitude > 1e-8f) return false;
            var light = go.GetComponent<SceneLight>();
            var preset = go.GetComponent<PreconfiguredLight>();
            if (light == null || preset == null) return false;
            var so = new SerializedObject(light);
            var po = new SerializedObject(preset);
            return !so.FindProperty("_indoor").boolValue
                   && so.FindProperty("_castsShadows").boolValue == def.PostLanternCastsShadows
                   && Mathf.Approximately(so.FindProperty("_lampHeightMeters").floatValue, PoolHeight(glass))
                   && Mathf.Approximately(so.FindProperty("_bloomLiftMetres").floatValue, glass.Rise)
                   && !so.FindProperty("_poolFlickers").boolValue
                   && po.FindProperty("_preset").intValue == (int)PostLanternPreset
                   && Mathf.Approximately(po.FindProperty("_intensityScale").floatValue, def.PostLanternIntensityScale)
                   && Mathf.Approximately(po.FindProperty("_reachOverrideMetres").floatValue, def.PostLanternReachMetres)
                   && Mathf.Approximately(po.FindProperty("_fittingWidthMetres").floatValue, glass.Width)
                   && !po.FindProperty("_poolOnly").boolValue;
        }

        // ---- the chimney smoke ----------------------------------------------------------------------------

        /// <summary>The smoke's flue mouths on the shell drawn by <paramref name="shell"/>, metres from its pivot: each
        /// chimney anchor and the stovepipe anchor the art drop's sidecar records for the facing the scene draws
        /// (<see cref="StPetersTavern.ExteriorFacing"/>). Named as their objects are.</summary>
        public static List<(string name, Vector2 top)> SmokeTops(Sprite shell)
        {
            string path = StPetersTavernShell.SidecarPath;
            string abs = Path.Combine(Directory.GetCurrentDirectory(), path);
            if (!File.Exists(abs)) throw new Refusal($"{StepName}: no tavern sidecar at {path}.");
            Json root = Json.Parse(File.ReadAllText(abs), path);
            Json anchors = root.Get("anchors") ?? throw new Refusal($"{StepName}: {path} has no anchors.");
            Json cell = anchors.Items?.FirstOrDefault(a => a.Get("cell") != null && a.Get("cell").Int("cell") == StPetersTavern.ExteriorFacing)
                        ?? throw new Refusal($"{StepName}: {path} has no anchors for cell {StPetersTavern.ExteriorFacing}.");
            float ppu = shell.pixelsPerUnit, cellH = shell.rect.height;
            Vector2 pivot = shell.pivot;
            // The sidecar's anchors are cell pixels from the cell's TOP-left (its pivotNote); the sprite's pivot is from the bottom.
            Vector2 Local(Json p, string what) =>
                new Vector2((p.Get("x").Float(what + " x") - pivot.x) / ppu, (cellH - p.Get("y").Float(what + " y") - pivot.y) / ppu);
            var tops = new List<(string, Vector2)>();
            Json chimneys = cell.Get("chimneys");
            if (chimneys?.Items != null)
                for (int i = 0; i < chimneys.Items.Count; i++) tops.Add((ChimneySmokePrefix + i, Local(chimneys.Items[i], "chimney " + i)));
            Json pipe = cell.Get("stovepipe");
            if (pipe != null) tops.Add((StovepipeSmokeName, Local(pipe, "stovepipe")));
            if (tops.Count == 0) throw new Refusal($"{StepName}: {path} names no chimney or stovepipe for cell {StPetersTavern.ExteriorFacing}.");
            return tops;
        }

        /// <summary>Stand a <see cref="ChimneySmoke"/> under the tavern root at each top, its object as far below the
        /// top as the plume's own flue offset lifts it (as Ginny's cottage stands hers).</summary>
        public static List<Change> StandTheSmoke(Transform building, IReadOnlyList<(string name, Vector2 top)> tops, bool apply)
        {
            var changes = new List<Change>();
            Vector2 lift = FlueOffset();
            foreach ((string name, Vector2 top) in tops)
            {
                List<Transform> found = building.Cast<Transform>().Where(t => t.name == name).ToList();
                if (found.Count > 1) throw new Refusal($"{StepName}: the tavern has {found.Count} '{name}'.");
                GameObject go = found.Count == 1 ? found[0].gameObject : null;
                Vector2 at = top - lift;
                Change change = go == null ? Change.Added
                    : go.GetComponent<ChimneySmoke>() != null && ((Vector2)go.transform.localPosition - at).sqrMagnitude <= 1e-8f
                        ? Change.Unchanged : Change.Updated;
                changes.Add(change);
                if (!apply || change == Change.Unchanged) continue;
                if (go == null)
                {
                    go = new GameObject(name);
                    go.transform.SetParent(building, false);
                }
                go.transform.localPosition = new Vector3(at.x, at.y, 0f);
                if (go.GetComponent<ChimneySmoke>() == null) go.AddComponent<ChimneySmoke>();
            }
            return changes;
        }

        /// <summary>How far above its object a plume leaves: <see cref="ChimneySmoke"/>'s own serialized default.</summary>
        public static Vector2 FlueOffset()
        {
            var probe = new GameObject("flue offset") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                probe.SetActive(false);
                var smoke = probe.AddComponent<ChimneySmoke>();
                return new SerializedObject(smoke).FindProperty("_chimneyOffset").vector2Value;
            }
            finally { Object.DestroyImmediate(probe); }
        }

        // ---- switched with the lamps --------------------------------------------------------------------------

        /// <summary>Add each of <paramref name="objects"/> to what <see cref="TavernLamps"/> switches with the barroom's
        /// lamps, after what is there, where it is missing. Returns how many were (or would be) added.</summary>
        public static int SwitchWithTheLamps(TavernLamps lamps, IReadOnlyList<GameObject> objects, bool apply)
        {
            var so = new SerializedObject(lamps);
            SerializedProperty lit = so.FindProperty("_lit");
            var have = new HashSet<Object>();
            for (int i = 0; i < lit.arraySize; i++) have.Add(lit.GetArrayElementAtIndex(i).objectReferenceValue);
            int added = 0;
            foreach (GameObject go in objects)
            {
                if (go == null || have.Contains(go)) continue;
                added++;
                if (!apply) continue;
                lit.arraySize++;
                lit.GetArrayElementAtIndex(lit.arraySize - 1).objectReferenceValue = go;
                have.Add(go);
            }
            if (apply && added > 0) so.ApplyModifiedPropertiesWithoutUndo();
            return added;
        }

        // ---- the whole step -------------------------------------------------------------------------------------

        /// <summary>
        /// Stand all three in the tavern rooted at <paramref name="building"/> (the prefab being built by
        /// <see cref="StPetersTavern.BuildPrefab"/>, or the prefab on disk). Returns how many things were (or would be)
        /// written, and appends one line each to <paramref name="log"/>.
        /// </summary>
        public static int Stand(GameObject building, TavernDef def, bool apply, StringBuilder log)
        {
            Transform ground = building.transform.Find(BuildingInteriorStander.PropsChildName)
                               ?? throw new Refusal($"{StepName}: the tavern has no {BuildingInteriorStander.PropsChildName}.");
            var shell = building.GetComponent<SpriteRenderer>() ?? throw new Refusal($"{StepName}: the tavern root has no shell.");
            var lamps = building.GetComponent<TavernLamps>() ?? throw new Refusal($"{StepName}: the tavern has no TavernLamps.");
            int n = 0;

            (Change hearth, GameObject hearthGo) = StandTheHearth(ground, def, apply);
            log.Append($"{Log}   {hearth,-9} the hearth light {HearthName} at {def.HearthGlowOffset.x:0.###}, {def.HearthGlowOffset.y:0.###} " +
                       $"(Lantern, reach {def.HearthGlowReachMetres:0.##} m, x{def.HearthGlowIntensityScale:0.##}, no bloom, pool flickers)\n");
            if (hearth != Change.Unchanged) n++;

            List<WindowSpillSites.GlowSite> sites = WindowPoolSites(shell.sprite, def);
            (List<Change> poolChanges, List<GameObject> pools) = StandTheWindowPools(building.transform, sites, def, apply);
            for (int i = 0; i < sites.Count; i++)
                log.Append($"{Log}   {poolChanges[i],-9} window pool {i} at {sites[i].Foot.x:0.###}, {sites[i].Foot.y:0.###} " +
                           $"(glass {sites[i].Rise:0.##} m up, {sites[i].Pixels} lit texels, reach {def.WindowPoolReachMetres:0.##} m)\n");
            for (int i = sites.Count; i < poolChanges.Count; i++) log.Append($"{Log}   Removed   a window pool past the {sites.Count} the shell has\n");
            n += poolChanges.Count(c => c != Change.Unchanged);

            LanternGlass glass = PostLanternGlass(shell.sprite);
            (Change lantern, GameObject lanternGo) = StandThePostLantern(building.transform, glass, def, apply);
            log.Append($"{Log}   {lantern,-9} the post lantern {PostLanternName} at {glass.Foot.x:0.###}, {glass.Foot.y:0.###} " +
                       $"(glass {glass.Rise:0.###} m up, {glass.Width:0.###} m wide, {glass.Texels} lit texels; {PostLanternPreset}, " +
                       $"reach {def.PostLanternReachMetres:0.##} m, x{def.PostLanternIntensityScale:0.##}, shadows {def.PostLanternCastsShadows})\n");
            if (lantern != Change.Unchanged) n++;

            List<(string name, Vector2 top)> tops = SmokeTops(shell.sprite);
            List<Change> smoke = StandTheSmoke(building.transform, tops, apply);
            for (int i = 0; i < tops.Count; i++)
                log.Append($"{Log}   {smoke[i],-9} {tops[i].name} under its flue at {tops[i].top.x:0.###}, {tops[i].top.y:0.###}\n");
            n += smoke.Count(c => c != Change.Unchanged);

            var switched = new List<GameObject> { hearthGo };
            switched.AddRange(pools);
            switched.Add(lanternGo);
            int added = apply ? SwitchWithTheLamps(lamps, switched, true)
                              : SwitchWithTheLamps(lamps, switched.Where(g => g != null).ToList(), false) + switched.Count(g => g == null);
            log.Append($"{Log}   {(added > 0 ? "Updated" : "Unchanged"),-9} TavernLamps: {added} object(s) added to what the lamps switch\n");
            if (added > 0) n++;
            return n;
        }

        /// <summary>Plan the step against the prefab on disk; with <paramref name="apply"/>, write exactly that and save
        /// the prefab only when something changed. Returns how many things were (or would be) written.</summary>
        public static int RunPrefab(bool apply, StringBuilder log)
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(StPetersTavern.DefPath)
                      ?? throw new Refusal($"{StepName}: no TavernDef at {StPetersTavern.DefPath}.");
            GameObject root = PrefabUtility.LoadPrefabContents(StPetersTavern.PrefabPath);
            try
            {
                int n = Stand(root, def, apply, log);
                if (apply && n > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, StPetersTavern.PrefabPath, out bool saved);
                    if (!saved) throw new Refusal($"{StepName}: could not save {StPetersTavern.PrefabPath}.");
                }
                return n;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Evening Light (dry run)")]
        public static void DryRun() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Evening Light (apply)")]
        public static void Apply() => Run(true);

        /// <summary>Plan; on <paramref name="apply"/>, write, then plan again on what was written and refuse unless that
        /// second plan is empty. Returns how many things were (or would be) written.</summary>
        public static int Run(bool apply)
        {
            var log = new StringBuilder();
            log.Append($"{Log} {StepName} {(apply ? "apply" : "dry run")} on {StPetersTavern.PrefabPath}\n");
            int n = RunPrefab(apply, log);
            if (apply)
            {
                AssetDatabase.SaveAssets();
                var again = new StringBuilder();
                int second = RunPrefab(false, again);
                log.Append($"{Log} second plan on what was written: {second} change(s)\n").Append(again);
                if (second != 0) throw new Refusal($"{StepName}: a second run would still write {second} thing(s); not idempotent.");
            }
            log.Append($"{Log} {n} thing(s) {(apply ? "written" : "would be written")}.");
            Debug.Log(log.ToString());
            return n;
        }

        /// <summary>Batch: the dry run. <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernLight.DryRunBatch</c></summary>
        public static void DryRunBatch() => Batch(false);

        /// <summary>Batch: the dry run, then apply, then plan again and fail if the second run would write anything.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernLight.ApplyBatch</c></summary>
        public static void ApplyBatch() => Batch(true);

        static void Batch(bool apply)
        {
            try
            {
                Run(false);
                if (apply) Run(true);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Log} FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        // ---- the pictures ---------------------------------------------------------------------------------------

        static (int w, int h, Color32[] px, TextureFormat format) Picture(string path)
        {
            string abs = Path.Combine(Directory.GetCurrentDirectory(), path);
            if (!File.Exists(abs)) throw new Refusal($"{StepName}: {path} is missing.");
            byte[] bytes = File.ReadAllBytes(abs);
            if (bytes.Length < 8 || bytes[0] != 0x89 || bytes[1] != (byte)'P') throw new Refusal($"{StepName}: {path} is not a picture (an LFS pointer?).");
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!t.LoadImage(bytes, false)) throw new Refusal($"{StepName}: {path} does not decode.");
                return (t.width, t.height, t.GetPixels32(), t.format);
            }
            finally { Object.DestroyImmediate(t); }
        }

        /// <summary>The emitter byte at <paramref name="i"/>: a one-channel sheet decodes grey into every colour
        /// channel (or into alpha alone, as Alpha8).</summary>
        static int EmitByteOf((int w, int h, Color32[] px, TextureFormat format) emit, int i) =>
            emit.format == TextureFormat.Alpha8 ? emit.px[i].a : emit.px[i].r;
    }
}
#endif
