using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>THE PASS-6 TREES BESIDE TODAY'S, ON TWO SHEETS THE OWNER CAN JUDGE.</b> A mixed grove of the ten species is
    /// planted twice on the same roots in a throwaway scene (created here, never saved): once as pass 6 draws it
    /// (<see cref="TreeStateRenderer"/> on the stepped-light shader) and once as the game draws trees today (pass 4,
    /// planted through <c>AcadianTreeCatalog.Configure</c>, the planters' path). Each frame is shot of one grove with
    /// the other hidden, from the same camera, and the two are laid side by side, NEW left and TODAY right.
    ///
    /// <para><b>The grove sheet</b> (game zoom, 64 px a metre): summer day, sunset, night, night with a boat lamp;
    /// the year (leaf-out, summer, peak colour, late fall, bare); snow at 0, 50 and 100 % on the bare-season day.
    /// Today's trees have no seasons (the game draws the summer sheet all year, with the calendar's snow), so the
    /// TODAY half of the year row is that one summer tree each time: that is what the game shows.</para>
    ///
    /// <para><b>The close sheet</b> (3 px an art pixel): a conifer, a broadleaf and the birch, in summer, at peak
    /// colour, and bare under full snow, NEW beside TODAY.</para>
    ///
    /// <para>The light is the game's: the sun globals and the day/night multiply quad from the day/night profile
    /// at the hour, and the boat lamp published through <see cref="DecorLampGlobals"/> with a searchlight's own
    /// defaults; the night tint carries a full moon's lift. Both groves throw the sun shadow a planted tree carries, on a plain grass ground, with no grade beyond the multiply quad.</para>
    ///
    /// <para>⚠ No GPU on CI: skips there. Plates land in <c>Application.temporaryCachePath/tree-pass-6/</c>, which
    /// every worktree shares, so a run reads its own plates by a floor file. The save is the test-run sandbox
    /// (<see cref="SaveStore.TestRunSaveVariable"/>), asserted before anything plays.</para>
    /// </summary>
    public class TreePass6GrovePlatePlayTests
    {
        const string PlateDir = "tree-pass-6";
        const string SceneName = "TreePass6GrovePlate";
        const string SheetsRoot = "Assets/_Project/Art/Foliage/Trees6/";
        const string DefsRoot = "Assets/_Project/Data/Trees6/";
        const string ShaderName = "HiddenHarbours/TreeStepped";
        const string ProfilePath = "Assets/_Project/Resources/DayNightProfile.asset";
        const string GroundMaterialPrefab = "Assets/_Project/Prefabs/Decor/IslandYard/IslandYard_DoryKeelUp.prefab";
        const string GrassPath = "Assets/_Project/Art/Terrain/Grass.png";

        const int ArtPpu = 32;
        const int GamePxPerMetre = 64;      // zoom 2 at the 1080 px design screen
        const int ClosePxPerMetre = 96;     // 3 px an art pixel
        const int MaxSheetSidePx = 8000;    // either side of a sheet, so it can be sent
        const float FramePadM = 0.25f;

        const float DayHours = 13f;         // the tree pass-4 plates' noon
        const float SunsetHours = 17.75f;   // the profile's orange sunset key (t 0.74)
        const float NightHours = 2f;
        // The night is lit as the game lights it: the moonlight lift folded into the tint. A full moon well up, the
        // kindest night the calendar gives, so the trees can be judged at all.
        const float MoonIllumination = 1f, MoonElevation = 0.7f;
        const float ShadowTickSeconds = 0.3f;   // the sun shadows re-cast at 10 Hz
        const float WindApartSeconds = 0.5f;    // more than one wind tick (6 Hz)
        // Mixel blocks a wind frame may have over the calm frame: a moved texel can only uncover or cover ground,
        // and the ground's own blocks (grass texels that are not 2 x 2 aligned) shift with what covers them.
        const int MixelSlack = 400;

        // Days of the table's year (0 = the first day of EarlySpring), read off the ten Defs' year tables: each
        // falls inside that state for the broadleaves (maple, oak, birch, aspen, tamarack).
        const double LeafOutDay = 17, SummerDay = 45, PeakDay = 70, LateFallDay = 76, BareDay = 105;

        // Back row tall, front row short, all roots on the 1/32 m grid.
        static readonly (string species, Vector2 root)[] Grove =
        {
            ("WhitePine", new Vector2(-7.5f, 4f)), ("RedOak", new Vector2(-2.5f, 4f)), ("RedSpruce", new Vector2(2.5f, 4f)),
            ("Tamarack", new Vector2(7.5f, 4f)), ("TremblingAspen", new Vector2(12.5f, 4f)),
            ("BalsamFir", new Vector2(-10f, 0f)), ("WhiteBirch", new Vector2(-5f, 0f)), ("RedMaple", new Vector2(0f, 0f)),
            ("WhiteCedar", new Vector2(5f, 0f)), ("BlackSpruce", new Vector2(10f, 0f)),
        };

        static readonly string[] CloseSpecies = { "RedSpruce", "RedMaple", "WhiteBirch" };

        readonly List<Object> _made = new List<Object>();
        readonly List<GameObject> _quieted = new List<GameObject>();
        Scene _scene;
        Vector4 _oldSun, _oldLampPos, _oldLampParams, _oldLampGate, _oldWind; float _oldElev, _oldStrength; Color _oldTint;
        DayNightProfile _profile;
        MaterialPropertyBlock _tintBlock;
        MeshRenderer _overlay;
        string _outDir;
        readonly StringBuilder _log = new StringBuilder();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED: no graphics device, so nothing rendered.");

            // The save: the launch shell's sandbox, never the owner's.
            string sandbox = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.IsFalse(string.IsNullOrEmpty(sandbox), $"{SaveStore.TestRunSaveVariable} is not set in the launch shell.");
            Assert.AreEqual(Path.GetFullPath(sandbox), Path.GetFullPath(SaveStore.ActivePath),
                "the save the game would open is not the launch shell's sandbox.");

            _outDir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(_outDir);

            _oldSun = Shader.GetGlobalVector("_SunDir");
            _oldElev = Shader.GetGlobalFloat("_SunElevation");
            _oldStrength = Shader.GetGlobalFloat("_ShadowStrength");
            _oldTint = Shader.GetGlobalColor("_DayNightTint");
            _oldLampPos = Shader.GetGlobalVector("_BoatLightPos");
            _oldLampParams = Shader.GetGlobalVector("_BoatLightParams");
            _oldLampGate = Shader.GetGlobalVector("_HHLampGate");
            _oldWind = Shader.GetGlobalVector("_WindWorld");
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                if (cycle.gameObject.activeSelf) { cycle.gameObject.SetActive(false); _quieted.Add(cycle.gameObject); }

            _scene = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(_scene);
            _profile = AssetDatabase.LoadAssetAtPath<DayNightProfile>(ProfilePath);
            Assert.IsNotNull(_profile, ProfilePath);
            // The shared lamp band, as the day/night controller publishes it.
            LightMath.SetLampBand(_profile.LampsOffDarkness, _profile.LampsOnDarkness);
            Shader.SetGlobalVector("_HHLampGate", new Vector4(_profile.LampsOffDarkness, _profile.LampsOnDarkness, 0f, 0f));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            TreeSeasonBridge.ClearOverride();
            FoliageSnowBridge.ClearOverride();
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            _newMats.Clear();
            Shader.SetGlobalVector("_SunDir", _oldSun);
            Shader.SetGlobalFloat("_SunElevation", _oldElev);
            Shader.SetGlobalFloat("_ShadowStrength", _oldStrength);
            Shader.SetGlobalColor("_DayNightTint", _oldTint);
            Shader.SetGlobalVector("_BoatLightPos", _oldLampPos);
            Shader.SetGlobalVector("_BoatLightParams", _oldLampParams);
            Shader.SetGlobalVector("_HHLampGate", _oldLampGate);
            Shader.SetGlobalVector("_WindWorld", _oldWind);
            foreach (var go in _quieted) if (go != null) go.SetActive(true);
            _quieted.Clear();
            if (_scene.IsValid() && _scene.isLoaded && SceneManager.sceneCount > 1)
                yield return SceneManager.UnloadSceneAsync(_scene);
            if (_log.Length > 0)
                File.AppendAllText(Path.Combine(_outDir ?? Application.temporaryCachePath, "tree-pass-6-numbers.txt"), _log.ToString());
        }

        // =========================================================================================================
        //  The cases
        // =========================================================================================================

        [UnityTest]
        public IEnumerator Grove_NewBesideToday_LightYearAndSnow()
        {
            var (newGrove, newTrees) = PlantNewGrove("NewGrove", Grove);
            var (todayGrove, todayTrees) = PlantTodayGrove("TodayGrove", Grove);
            BuildOverlay();
            yield return null;

            Bounds frame = Union(newTrees.Concat(todayTrees));
            Rect world = SnapFrame(frame, FramePadM);
            Camera cam = MakeCamera(world, GamePxPerMetre, out int w, out int h);
            var ground = MakeGround(world);

            var cells = new List<(string label, Texture2D left, Texture2D right)>();
            IEnumerator Shoot(string label, double day, float hour, float snow, bool lamp)
            {
                TreeSeasonBridge.OverrideDay(day);
                FoliageSnowBridge.OverrideCoverage(snow);
                SetHour(hour);
                _lampOn = lamp; _lampAt = new Vector2(0f, -3f);
                PublishLamp(lamp, _lampAt);
                yield return null;
                newGrove.SetActive(true); todayGrove.SetActive(false);
                TreeSeasonBridge.ApplyAll();
                yield return new WaitForSeconds(ShadowTickSeconds);
                Texture2D left = Render(cam, w, h);
                newGrove.SetActive(false); todayGrove.SetActive(true);
                yield return new WaitForSeconds(ShadowTickSeconds);
                Texture2D right = Render(cam, w, h);
                cells.Add((label, left, right));
                if (lamp) Note($"lamp globals at the shot: pos {Shader.GetGlobalVector("_BoatLightPos")}, params {Shader.GetGlobalVector("_BoatLightParams")}, gate {Shader.GetGlobalVector("_BoatLightParams2")}, tint {Shader.GetGlobalColor("_DayNightTint")}");
                Note($"{label}: day {day}, {hour:0.00} h, snow {snow:P0}, lamp {lamp}; new {Describe(left)}; today {Describe(right)}; " +
                     $"new dots {IsolatedDots(left, GamePxPerMetre / ArtPpu)}, today dots {IsolatedDots(right, GamePxPerMetre / ArtPpu)}; " +
                     $"new mixel blocks {MixelBlocks(left, GamePxPerMetre / ArtPpu)}, today {MixelBlocks(right, GamePxPerMetre / ArtPpu)}");
            }

            yield return Shoot("SUMMER DAY", SummerDay, DayHours, 0f, false);
            yield return Shoot("SUNSET", SummerDay, SunsetHours, 0f, false);
            yield return Shoot("NIGHT", SummerDay, NightHours, 0f, false);
            yield return Shoot("NIGHT BOAT LAMP", SummerDay, NightHours, 0f, true);
            yield return Shoot("LEAF-OUT", LeafOutDay, DayHours, 0f, false);
            yield return Shoot("SUMMER", SummerDay, DayHours, 0f, false);
            yield return Shoot("PEAK COLOUR", PeakDay, DayHours, 0f, false);
            yield return Shoot("LATE FALL", LateFallDay, DayHours, 0f, false);
            yield return Shoot("BARE", BareDay, DayHours, 0f, false);
            yield return Shoot("SNOW 0%", BareDay, DayHours, 0f, false);
            yield return Shoot("SNOW 50%", BareDay, DayHours, 0.5f, false);
            yield return Shoot("SNOW 100%", BareDay, DayHours, 1f, false);

            // Which state each new tree drew on each season day, for the report.
            newGrove.SetActive(true); todayGrove.SetActive(false);
            foreach (double d in new[] { LeafOutDay, SummerDay, PeakDay, LateFallDay, BareDay })
            {
                TreeSeasonBridge.OverrideDay(d);
                Note($"day {d}: " + string.Join(", ", newTrees.Select(r => r.GetComponent<TreeStateRenderer>())
                    .Select(t => $"{t.Species.SpeciesKey} {t.Look.State}/{t.Look.Shape}{(t.Look.FromRow != t.Look.ToRow ? $" rows {t.Look.FromRow}->{t.Look.ToRow} {t.Look.Turn:0.00}" : "")}")));
            }

            string file = Path.Combine(_outDir, "trees-pass-6-grove.png");
            int sheetH = WriteSheet(file, cells, columns: 2, w, h, out int sheetW);
            Note($"grove sheet {file}: {sheetW} x {sheetH} px, frame {world.width} x {world.height} m at {GamePxPerMetre} px/m");

            // The wind: the new grove in full summer leaf, calm and in a full wind, two ticks apart. Whole-texel
            // motion adds no mixel block beyond the calm frame's (the grass baseline), whatever the frame.
            newGrove.SetActive(true); todayGrove.SetActive(false);
            TreeSeasonBridge.OverrideDay(SummerDay);
            FoliageSnowBridge.OverrideCoverage(0f);
            SetHour(DayHours); _lampOn = false; PublishLamp(false, Vector2.zero);
            TreeSeasonBridge.ApplyAll();
            var windCells = new List<(string label, Texture2D left, Texture2D right)>();
            int scale = GamePxPerMetre / ArtPpu;
            _wind = Vector4.zero;
            SetNewWind(true);
            yield return new WaitForSeconds(ShadowTickSeconds);
            Texture2D calm = Render(cam, w, h);
            _wind = new Vector4(1f, 0f, 0f, 0f);
            Texture2D gustA = Render(cam, w, h);
            yield return new WaitForSeconds(WindApartSeconds);
            Texture2D gustB = Render(cam, w, h);
            _wind = Vector4.zero;
            SetNewWind(false);
            int calmMix = MixelBlocks(calm, scale), aMix = MixelBlocks(gustA, scale), bMix = MixelBlocks(gustB, scale);
            Note($"wind: mixel blocks calm {calmMix}, full wind {aMix} then {bMix}; pixels moved calm to wind {Changed(calm, gustA)}, " +
                 $"wind tick to tick {Changed(gustA, gustB)}");
            windCells.Add(("CALM AND FULL WIND", calm, gustA));
            windCells.Add(("FULL WIND LATER", gustA, gustB));
            string windFile = Path.Combine(_outDir, "trees-pass-6-wind.png");
            WriteSheet(windFile, windCells, columns: 1, w, h, out _);
            Object.Destroy(calm); Object.Destroy(gustA); Object.Destroy(gustB);

            Assert.LessOrEqual(Mathf.Max(sheetW, sheetH), MaxSheetSidePx, "the grove sheet is over 8000 px on a side");
            Assert.LessOrEqual(Mathf.Max(aMix, bMix), calmMix + MixelSlack, "the wind made mixels");

            MeasureMemory(newTrees, todayTrees);
            foreach (var c in cells) { Object.Destroy(c.left); Object.Destroy(c.right); }
            Assert.IsTrue(newTrees.All(r => r.GetComponent<TreeStateRenderer>().HasLook), "a pass-6 tree drew no look");
        }

        [UnityTest]
        public IEnumerator Close_ThreeSpecies_SummerPeakAndBareUnderSnow()
        {
            BuildOverlay();
            var rows = new List<(string label, Texture2D left, Texture2D right)>();
            int cellW = 0, cellH = 0;
            var shots = new List<(string label, Texture2D left, Texture2D right, int w, int h)>();
            foreach (string species in CloseSpecies)
            {
                var one = new[] { (species, Vector2.zero) };
                var (newGo, newR) = PlantNewGrove("New_" + species, one);
                var (todayGo, todayR) = PlantTodayGrove("Today_" + species, one);
                yield return null;
                Rect world = SnapFrame(Union(newR.Concat(todayR)), 0.5f);
                Camera cam = MakeCamera(world, ClosePxPerMetre, out int w, out int h);
                MakeGround(world);
                foreach (var (label, day, snow) in new[] { ("SUMMER", SummerDay, 0f), ("PEAK", PeakDay, 0f), ("BARE SNOW", BareDay, 1f) })
                {
                    TreeSeasonBridge.OverrideDay(day);
                    FoliageSnowBridge.OverrideCoverage(snow);
                    SetHour(DayHours);
                    _lampOn = false;
                    PublishLamp(false, Vector2.zero);
                    newGo.SetActive(true); todayGo.SetActive(false);
                    TreeSeasonBridge.ApplyAll();
                    yield return new WaitForSeconds(ShadowTickSeconds);
                    Texture2D left = Render(cam, w, h);
                    newGo.SetActive(false); todayGo.SetActive(true);
                    yield return new WaitForSeconds(ShadowTickSeconds);
                    Texture2D right = Render(cam, w, h);
                    shots.Add(($"{species.ToUpperInvariant()} {label}", left, right, w, h));
                    Note($"close {species} {label}: new dots {IsolatedDots(left, ClosePxPerMetre / ArtPpu)}, today dots {IsolatedDots(right, ClosePxPerMetre / ArtPpu)}");
                }
                cellW = Mathf.Max(cellW, w); cellH = Mathf.Max(cellH, h);
                newGo.SetActive(false); todayGo.SetActive(false);
            }
            // Pad every shot to the largest so the grid lines up.
            foreach (var s in shots) rows.Add((s.label, PadTo(s.left, cellW, cellH), PadTo(s.right, cellW, cellH)));
            string file = Path.Combine(_outDir, "trees-pass-6-close.png");
            int sheetH = WriteSheet(file, rows, columns: 3, cellW, cellH, out int sheetW);
            Note($"close sheet {file}: {sheetW} x {sheetH} px at {ClosePxPerMetre} px/m");
            Assert.LessOrEqual(Mathf.Max(sheetW, sheetH), MaxSheetSidePx, "the close sheet is over 8000 px on a side");
            foreach (var r in rows) { Object.Destroy(r.left); Object.Destroy(r.right); }
        }

        // =========================================================================================================
        //  The apple beside its kin: one frame, one light, one zoom
        // =========================================================================================================

        // The old apple among the broadleaves it must look drawn by the same hand as (oak, maple, birch, all pass 6),
        // then three of the trees planted today (pass 4) at the same zoom, all on one ground in one frame.
        static readonly (string species, Vector2 root)[] Kin =
        {
            ("RedOak", new Vector2(-12f, 0f)), ("RedMaple", new Vector2(-4f, 0f)), ("AppleTree", new Vector2(1.5f, 0f)),
            ("WhiteBirch", new Vector2(6.5f, 0f)),
        };
        static readonly (string species, Vector2 root)[] KinToday =
        {
            ("RedMaple", new Vector2(12f, 0f)), ("WhiteBirch", new Vector2(17f, 0f)), ("RedSpruce", new Vector2(21.5f, 0f)),
        };

        /// <summary>The frame the apple is judged in: summer at 13:00 and 17:45, peak colour at 13:00, a boat lamp
        /// at night; each written whole and as a crop of oak, maple, apple and birch at 4 px an art pixel. Files go
        /// to HH_MEDIA_DIR (or the plate dir), tagged HH_TS_TAG.</summary>
        [UnityTest, Explicit("pictures for the eye; run alone")]
        public IEnumerator Zz_AppleBesideItsKin()
        {
            var (newGo, newR) = PlantNewGrove("Kin", Kin);
            var (todayGo, todayR) = PlantTodayGrove("KinToday", KinToday);
            todayGo.SetActive(true);
            BuildOverlay();
            yield return null;
            Rect world = SnapFrame(Union(newR.Concat(todayR)), FramePadM);
            Camera cam = MakeCamera(world, GamePxPerMetre, out int w, out int h);
            MakeGround(world);
            Rect kinWorld = SnapFrame(Union(newR), FramePadM);
            string dir = System.Environment.GetEnvironmentVariable("HH_MEDIA_DIR");
            if (string.IsNullOrEmpty(dir)) dir = _outDir;
            Directory.CreateDirectory(dir);
            string tag = System.Environment.GetEnvironmentVariable("HH_TS_TAG") ?? "run";
            var trees = newR.Select(r => r.GetComponent<TreeStateRenderer>()).ToList();
            TreeStateRenderer apple = trees.First(t => t.Species.SpeciesKey == "AppleTree");
            foreach (var (label, state, hour, lamp) in new[] { ("summer_1300", "summer", 13f, false), ("summer_1745", "summer", SunsetHours, false),
                         ("peak_1300", "peak", 13f, false), ("summer_2230_lamp", "summer", 22.5f, true) })
            {
                double day = DayAllIn(trees, apple, state);
                TreeSeasonBridge.OverrideDay(day);
                FoliageSnowBridge.OverrideCoverage(0f);
                SetHour(hour);
                _lampOn = lamp; _lampAt = new Vector2(1.5f, -2.5f);
                PublishLamp(lamp, _lampAt);
                yield return null;
                TreeSeasonBridge.ApplyAll();
                yield return new WaitForSeconds(ShadowTickSeconds);
                Texture2D shot = Render(cam, w, h);
                File.WriteAllBytes(Path.Combine(dir, $"kin-{label}_{tag}.png"), shot.EncodeToPNG());
                int cx = Mathf.RoundToInt((kinWorld.xMin - world.xMin) * GamePxPerMetre), cy = Mathf.RoundToInt((kinWorld.yMin - world.yMin) * GamePxPerMetre);
                int cw = Mathf.Min(w - cx, Mathf.RoundToInt(kinWorld.width * GamePxPerMetre)), ch = Mathf.Min(h - cy, Mathf.RoundToInt(kinWorld.height * GamePxPerMetre));
                Color32[] src = shot.GetPixels(cx, cy, cw, ch).Select(c => (Color32)c).ToArray();
                var big = new Texture2D(cw * 2, ch * 2, TextureFormat.RGBA32, false);
                var px = new Color32[cw * 2 * ch * 2];
                for (int y = 0; y < ch * 2; y++) for (int x = 0; x < cw * 2; x++) px[y * cw * 2 + x] = src[(y / 2) * cw + x / 2];
                big.SetPixels32(px); big.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"kin-{label}-4x_{tag}.png"), big.EncodeToPNG());
                Note($"kin {label}: day {day}, {hour:0.00} h; " + string.Join(", ", trees.Select(t => $"{t.Species.SpeciesKey} {t.Look.State}/{t.Look.Shape}")) +
                     $"; frame {w}x{h}, crop {cw * 2}x{ch * 2}");
                Object.Destroy(shot); Object.Destroy(big);
            }
            File.WriteAllText(Path.Combine(dir, $"kin-log_{tag}.txt"), _log.ToString());
            Assert.IsTrue(trees.All(t => t.HasLook), "a pass-6 tree drew no look");
        }

        /// <summary>The middle of the longest run of days on which every tree is wholly in <paramref name="state"/>
        /// (not turning); if they never share one, the apple's own run.</summary>
        static double DayAllIn(List<TreeStateRenderer> trees, TreeStateRenderer apple, string state)
        {
            int year = TreeSeasonClock.YearDays(TreeSeasonBridge.DaysPerSeason);
            bool In(TreeStateRenderer t, double d)
            {
                var look = TreeSeasonClock.LookAt(t.Species, d, TreeSeasonClock.TreeNumber(TreeSeasonBridge.WorldSeed, t.PlacementKey), year);
                return look.State == state && look.FromRow == look.ToRow;
            }
            foreach (var who in new[] { trees, new List<TreeStateRenderer> { apple } })
            {
                var days = new List<double>();
                for (double d = 0.5; d < year; d += 0.25) if (who.All(t => In(t, d))) days.Add(d);
                if (days.Count == 0) continue;
                int bestAt = 0, bestLen = 0;
                for (int i = 0; i < days.Count;)
                {
                    int j = i;
                    while (j + 1 < days.Count && days[j + 1] - days[j] < 0.3) j++;
                    if (j - i + 1 > bestLen) { bestLen = j - i + 1; bestAt = i; }
                    i = j + 1;
                }
                return days[bestAt + bestLen / 2];
            }
            Assert.Fail($"the apple is never wholly {state}");
            return 0;
        }

        // =========================================================================================================
        //  Planting
        // =========================================================================================================

        (GameObject root, List<SpriteRenderer> trees) PlantNewGrove(string name, IEnumerable<(string species, Vector2 root)> where)
        {
            var shader = Shader.Find(ShaderName);
            Assert.IsNotNull(shader, $"no shader {ShaderName}");
            var mat = new Material(shader) { name = "TreeStepped (plate)" };
            _made.Add(mat);
            _newMats.Add(mat);
            SetNewWind(mat, false);
            var parent = new GameObject(name);
            _made.Add(parent);
            var list = new List<SpriteRenderer>();
            int i = 0;
            foreach (var (species, root) in where)
            {
                var def = AssetDatabase.LoadAssetAtPath<TreeSpeciesDef>(DefsRoot + species + ".asset");
                Assert.IsNotNull(def, $"no Def for {species}");
                int variant = i++ % Mathf.Max(1, def.Variants);
                var go = new GameObject(species);
                go.SetActive(false);
                go.transform.SetParent(parent.transform, false);
                go.transform.position = new Vector3(root.x, root.y, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = mat;
                sr.sortingOrder = SortingBands.DecorBase - Mathf.RoundToInt(root.y * SortingBands.OrdersPerMetre);
                var t = go.AddComponent<TreeStateRenderer>();
                t.Species = def;
                t.Stage = "mature";
                t.Variant = variant;
                t.Ramps = AssetDatabase.LoadAssetAtPath<Texture2D>(SheetsRoot + def.SpeciesKey + "_ramps.png");
                Assert.IsNotNull(t.Ramps, $"{species} has no ramps sheet");
                var shapes = new List<TreeStateRenderer.ShapeSheets>();
                foreach (string shape in def.Shapes)
                {
                    string stem = $"{SheetsRoot}{def.SpeciesKey}_mature_{shape}";
                    Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(stem + ".png").OfType<Sprite>()
                        .FirstOrDefault(s => s.name.EndsWith("_v" + variant, StringComparison.Ordinal));
                    Assert.IsNotNull(sprite, $"{stem}.png has no variant {variant}");
                    shapes.Add(new TreeStateRenderer.ShapeSheets
                    {
                        Shape = shape,
                        Sprite = sprite,
                        Form = AssetDatabase.LoadAssetAtPath<Texture2D>(stem + "_form.png"),
                        Normal = AssetDatabase.LoadAssetAtPath<Texture2D>(stem + "_normal.png"),
                        Shadow = AssetDatabase.LoadAllAssetsAtPath(stem + "_shadow.png").OfType<Sprite>()
                            .FirstOrDefault(s => s.name.EndsWith("_v" + variant, StringComparison.Ordinal)),
                        LowestMassTrueM = LowestMass(stem + "_form.png"),
                    });
                }
                t.Shapes = shapes.ToArray();
                Assert.IsTrue(shapes.All(s => s.Shadow != null), $"{species} variant {variant} lacks a shadow caster sprite");
                // the sun shadow a planted tree carries, set as the sun-caster rules' tree class sets it (no round
                // pool, the trunk-foot shade), before the bridge draws it for the pinned day and binds the caster
                SpriteShadow caster = SpriteShadow.Attach(sr);
                caster.CastsGroundContact = false;
                caster.CastsTrunkFoot = true;
                go.SetActive(true);
                list.Add(sr);
            }
            return (parent, list);
        }

        /// <summary>The lowest foliage mass of a shape, in true metres: the least form G over leaf pixels.</summary>
        static float LowestMass(string formPath)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(formPath)), formPath);
            Color32[] px = tex.GetPixels32();
            Object.DestroyImmediate(tex);
            int least = int.MaxValue;
            foreach (Color32 c in px)
            {
                int material = c.b >> 4;
                if (c.a > 0 && (material == 1 || material == 2) && c.g < least) least = c.g;
            }
            return least == int.MaxValue ? 0f : least / 8f;
        }

        (GameObject root, List<SpriteRenderer> trees) PlantTodayGrove(string name, IEnumerable<(string species, Vector2 root)> where)
        {
            Type catalog = Type.GetType("HiddenHarbours.Art.Editor.AcadianTreeCatalog, HiddenHarbours.Art.Editor");
            Assert.IsNotNull(catalog, "no AcadianTreeCatalog in the Art editor assembly");
            const BindingFlags S = BindingFlags.Public | BindingFlags.Static;
            MethodInfo scan = catalog.GetMethod("Scan", S, null, Type.EmptyTypes, null);
            MethodInfo loadMaterial = catalog.GetMethod("LoadMaterial", S, null, Type.EmptyTypes, null);
            MethodInfo loadVariant = catalog.GetMethods(S).First(m => m.Name == "LoadVariant" && m.GetParameters().Length == 2);
            MethodInfo configure = catalog.GetMethods(S).First(m => m.Name == "Configure" && m.GetParameters().Length == 5);
            var placements = ((IEnumerable)scan.Invoke(null, null)).Cast<object>().ToList();
            var material = (Material)loadMaterial.Invoke(null, null);
            Assert.IsNotNull(material, "today's tree material did not load");

            var parent = new GameObject(name);
            _made.Add(parent);
            var list = new List<SpriteRenderer>();
            int i = 0;
            foreach (var (species, root) in where)
            {
                object placement = placements.FirstOrDefault(p =>
                {
                    object entry = p.GetType().GetField("Entry")?.GetValue(p);
                    return entry?.GetType().GetField("species")?.GetValue(entry) as string == species
                           && p.GetType().GetField("Season")?.GetValue(p) as string == "summer";
                });
                Assert.IsNotNull(placement, $"today's kit has no summer {species}");
                int variant = i++ % 4;
                var sprite = (Sprite)loadVariant.Invoke(null, new[] { placement, (object)variant })
                             ?? (Sprite)loadVariant.Invoke(null, new[] { placement, (object)0 });
                var go = new GameObject(species);
                go.transform.SetParent(parent.transform, false);
                go.transform.position = new Vector3(root.x, root.y, 0f);
                object order = configure.GetParameters()[4].DefaultValue;
                var sr = (SpriteRenderer)configure.Invoke(null, new[] { go, placement, sprite, material, order });
                sr.sortingOrder = SortingBands.DecorBase - Mathf.RoundToInt(root.y * SortingBands.OrdersPerMetre);
                list.Add(sr);
            }
            parent.SetActive(false);
            return (parent, list);
        }

        // =========================================================================================================
        //  Light, frame, camera
        // =========================================================================================================

        float _hour = DayHours;

        void SetHour(float hour)
        {
            _hour = hour;
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                if (cycle.gameObject.activeSelf) { cycle.gameObject.SetActive(false); _quieted.Add(cycle.gameObject); }
            Vector2 sun = DayNightMath.SunDirection(hour, _profile.SunriseHour, _profile.SunsetHour, _profile.ShadowSouthBias, _profile.ShadowNoonLift);
            Shader.SetGlobalVector("_SunDir", new Vector4(sun.x, sun.y, 0f, 0f));
            Shader.SetGlobalFloat("_SunElevation", DayNightMath.SunElevation(hour, _profile.SunriseHour, _profile.SunsetHour));
            Shader.SetGlobalFloat("_ShadowStrength", DayNightMath.ShadowStrength(hour, _profile.SunriseHour, _profile.SunsetHour, 0f, _profile.OvercastFadesShadow));
            Color tint = DayNightMath.DayNightTint(hour, _profile, 1f, 0f, MoonIllumination, MoonElevation);
            Shader.SetGlobalColor("_DayNightTint", tint);
            _tintBlock ??= new MaterialPropertyBlock();
            _tintBlock.SetColor("_DayNightTint", tint);
            if (_overlay != null) _overlay.SetPropertyBlock(_tintBlock);
        }

        /// <summary>A boat's searchlight with its own defaults (read off the component, never copied), standing
        /// <paramref name="at"/> and pointing north into the grove; or no lamp.</summary>
        void PublishLamp(bool on, Vector2 at, bool quiet = false)
        {
            var host = new GameObject("lamp-defaults");
            host.SetActive(false);
            var spot = host.AddComponent<BoatSpotlight>();
            float F(string field) => (float)typeof(BoatSpotlight).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(spot);
            Color color = (Color)typeof(BoatSpotlight).GetField("_color", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(spot);
            float half = F("_coneHalfAngle");
            float inner = half * (1f - F("_angularSoftness"));
            DecorLampGlobals.Publish(at, on ? F("_lampHeightMeters") : 0f, Vector2.up, color,
                on ? F("_intensity") : 0f, F("_range"), LightMath.CosFromHalfAngleDeg(half), LightMath.CosFromHalfAngleDeg(inner),
                F("_edgeSoftness"), F("_gateThreshold"), F("_gateSoftness"), F("_gateFallback"));
            if (on && !quiet) Note($"lamp at {at} h {F("_lampHeightMeters")} m, intensity {F("_intensity")}, range {F("_range")} m, cone {half} deg");
            Object.DestroyImmediate(host);
        }

        void BuildOverlay()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _made.Add(quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "PlateDayNightOverlay";
            quad.transform.position = new Vector3(0f, 6f, -5f);
            quad.transform.localScale = new Vector3(80f, 80f, 1f);
            _overlay = quad.GetComponent<MeshRenderer>();
            _overlay.sharedMaterial = Resources.Load<Material>("DayNight");
            Assert.IsNotNull(_overlay.sharedMaterial, "Resources/DayNight.mat");
            _overlay.sortingOrder = SortingBands.WorldTint;
        }

        GameObject MakeGround(Rect world)
        {
            var grass = AssetDatabase.LoadAssetAtPath<Texture2D>(GrassPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GroundMaterialPrefab);
            Assert.IsNotNull(grass, GrassPath);
            var go = new GameObject("PlateGrass");
            _made.Add(go);
            go.transform.position = new Vector3(world.center.x, world.center.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            int side = Mathf.Min(grass.width, grass.height);
            var sprite = Sprite.Create(grass, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f), ArtPpu, 0, SpriteMeshType.FullRect);
            _made.Add(sprite);
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = world.size;
            sr.sortingOrder = SortingBands.UnderHulls;
            if (prefab != null) sr.sharedMaterial = prefab.GetComponent<SpriteRenderer>().sharedMaterial;
            return go;
        }

        static Bounds Union(IEnumerable<SpriteRenderer> rs)
        {
            bool any = false; Bounds b = default;
            foreach (var r in rs)
            {
                bool parentWas = r.transform.parent.gameObject.activeSelf;
                r.transform.parent.gameObject.SetActive(true);
                Bounds rb = r.bounds;
                r.transform.parent.gameObject.SetActive(parentWas);
                if (r.sprite == null) continue;
                if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
            }
            Assert.IsTrue(any, "no tree has a sprite to frame");
            return b;
        }

        /// <summary>A frame on the 1/32 m grid with an even pixel count at every scale used.</summary>
        static Rect SnapFrame(Bounds b, float pad)
        {
            float x0 = Mathf.Floor((b.min.x - pad) * 2f) / 2f, y0 = Mathf.Floor((b.min.y - pad) * 2f) / 2f;
            float x1 = Mathf.Ceil((b.max.x + pad) * 2f) / 2f, y1 = Mathf.Ceil((b.max.y + pad) * 2f) / 2f;
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        Camera MakeCamera(Rect world, int pxPerMetre, out int w, out int h)
        {
            w = Mathf.RoundToInt(world.width * pxPerMetre);
            h = Mathf.RoundToInt(world.height * pxPerMetre);
            var go = new GameObject("TreePass6PlateCamera");
            _made.Add(go);
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = world.height / 2f;
            cam.aspect = world.width / world.height;
            cam.transform.position = new Vector3(world.center.x, world.center.y, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.25f, 0.3f, 0.25f, 1f);
            return cam;
        }

        bool _lampOn; Vector2 _lampAt;
        Vector4 _wind;   // the shared wind each shot is drawn in (calm unless a case says)
        readonly List<Material> _newMats = new List<Material>();

        // The new trees stand still for the season and light shots, so two runs give the same picture (the
        // sway follows the clock); the wind check turns it on.
        static readonly string[] WindAmplitudes = { "_TreeWindLeanPx", "_TreeWindIdlePx", "_TreeWindGustPx", "_TreeWindFlutterPx" };

        static void SetNewWind(Material m, bool on)
        {
            foreach (string name in WindAmplitudes)
            {
                int i = m.shader.FindPropertyIndex(name);
                Assert.GreaterOrEqual(i, 0, $"the shader has no {name}");
                m.SetFloat(name, on ? m.shader.GetPropertyDefaultFloatValue(i) : 0f);
            }
        }

        void SetNewWind(bool on) { foreach (var m in _newMats) if (m != null) SetNewWind(m, on); }

        /// <summary>Shoot one frame. The lamp is re-published first: a self-installed light bridge rewrites the
        /// one decor lamp every frame, so a lamp published frames earlier is gone by the time the camera draws.</summary>
        Texture2D Render(Camera cam, int w, int h)
        {
            // Something self-installed republishes the day/night globals between frames: set them again here,
            // with the lamp, so the shot is lit by exactly the hour it names.
            SetHour(_hour);
            PublishLamp(_lampOn, _lampAt, quiet: true);
            Shader.SetGlobalVector("_WindWorld", _wind);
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

        // =========================================================================================================
        //  What a picture can say
        // =========================================================================================================

        /// <summary>Pixels that differ between two shots of one frame.</summary>
        static int Changed(Texture2D a, Texture2D b)
        {
            Color32[] pa = a.GetPixels32(), pb = b.GetPixels32();
            int n = 0;
            for (int i = 0; i < pa.Length; i++)
                if (pa[i].r != pb[i].r || pa[i].g != pb[i].g || pa[i].b != pb[i].b) n++;
            return n;
        }

        static string Describe(Texture2D t)
        {
            Color32[] px = t.GetPixels32();
            var colours = new HashSet<int>();
            long r = 0, g = 0, b = 0;
            foreach (var c in px) { colours.Add(c.r << 16 | c.g << 8 | c.b); r += c.r; g += c.g; b += c.b; }
            int n = px.Length;
            return $"mean ({r / n}, {g / n}, {b / n}), {colours.Count} colours";
        }

        /// <summary>Art pixels (blocks of <paramref name="scale"/>) whose four neighbours are one colour and it is
        /// another: a lone dot.</summary>
        static int IsolatedDots(Texture2D t, int scale)
        {
            int w = t.width / scale, h = t.height / scale;
            Color32[] px = t.GetPixels32();
            int At(int x, int y) { var c = px[(y * scale) * t.width + x * scale]; return c.r << 16 | c.g << 8 | c.b; }
            int dots = 0;
            for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int c = At(x, y), l = At(x - 1, y);
                if (c != l && l == At(x + 1, y) && l == At(x, y - 1) && l == At(x, y + 1)) dots++;
            }
            return dots;
        }

        /// <summary>Grid blocks of <paramref name="scale"/> x <paramref name="scale"/> that are not one colour.</summary>
        static int MixelBlocks(Texture2D t, int scale)
        {
            if (scale < 2) return 0;
            Color32[] px = t.GetPixels32();
            int bad = 0;
            for (int by = 0; by + scale <= t.height; by += scale)
            for (int bx = 0; bx + scale <= t.width; bx += scale)
            {
                Color32 a = px[by * t.width + bx];
                bool same = true;
                for (int y = 0; y < scale && same; y++)
                for (int x = 0; x < scale && same; x++)
                {
                    Color32 c = px[(by + y) * t.width + bx + x];
                    same = c.r == a.r && c.g == a.g && c.b == a.b;
                }
                if (!same) bad++;
            }
            return bad;
        }

        void MeasureMemory(List<SpriteRenderer> newTrees, List<SpriteRenderer> todayTrees)
        {
            var newTex = new HashSet<Texture>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SheetsRoot.TrimEnd('/') }))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
                if (tex != null) newTex.Add(tex);
            }
            var todayTex = new HashSet<Texture>();
            var block = new MaterialPropertyBlock();
            foreach (var r in todayTrees)
            {
                r.transform.parent.gameObject.SetActive(true);
                if (r.sprite != null) todayTex.Add(r.sprite.texture);
                r.GetPropertyBlock(block);
                foreach (int id in r.sharedMaterial.GetTexturePropertyNameIDs())
                {
                    Texture t = block.GetTexture(id) ?? r.sharedMaterial.GetTexture(id);
                    if (t != null && t is Texture2D && t.width > 16) todayTex.Add(t);
                }
            }
            long Runtime(IEnumerable<Texture> ts) => ts.Sum(t => Profiler.GetRuntimeMemorySizeLong(t));
            long Gpu(IEnumerable<Texture> ts) => ts.OfType<Texture2D>().Sum(t => (long)t.width * t.height * BytesPerTexel(t.format));
            Note($"memory NEW (all {newTex.Count} pass-6 sheets, every species, every shape): {Runtime(newTex) / 1e6:F2} MB by the profiler, " +
                 $"{Gpu(newTex) / 1e6:F2} MB from size and format; formats " +
                 string.Join(", ", newTex.OfType<Texture2D>().GroupBy(t => t.format).Select(g => $"{g.Key} x{g.Count()}")));
            Note($"memory TODAY (the {todayTex.Count} textures the ten planted pass-4 trees bind): {Runtime(todayTex) / 1e6:F2} MB by the profiler, " +
                 $"{Gpu(todayTex) / 1e6:F2} MB from size and format; formats " +
                 string.Join(", ", todayTex.OfType<Texture2D>().GroupBy(t => t.format).Select(g => $"{g.Key} x{g.Count()}")));
        }

        static int BytesPerTexel(TextureFormat f)
        {
            switch (f)
            {
                case TextureFormat.R8: case TextureFormat.Alpha8: return 1;
                case TextureFormat.RG16: case TextureFormat.R16: return 2;
                case TextureFormat.RGB24: return 3;
                default: return 4;
            }
        }

        void Note(string line)
        {
            Debug.Log("[tree-pass-6] " + line);
            _log.AppendLine(DateTime.UtcNow.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " " + line);
        }

        // =========================================================================================================
        //  The sheet: pairs NEW | TODAY in a grid, each with a label
        // =========================================================================================================

        const int Gap = 8, LabelScale = 4, LabelRows = 5 * LabelScale + 2 * Gap;

        static int WriteSheet(string file, List<(string label, Texture2D left, Texture2D right)> cells, int columns, int w, int h,
                              out int sheetW)
        {
            int pairW = 2 * w + Gap, cellH = h + LabelRows;
            int rows = (cells.Count + columns - 1) / columns;
            sheetW = columns * pairW + (columns + 1) * Gap * 2;
            int sheetH = rows * cellH + (rows + 1) * Gap;
            var sheet = new Texture2D(sheetW, sheetH, TextureFormat.RGBA32, false);
            var fill = new Color32[sheetW * sheetH];
            var bg = new Color32(24, 24, 28, 255);
            for (int i = 0; i < fill.Length; i++) fill[i] = bg;
            sheet.SetPixels32(fill);
            var ink = new Color32(235, 235, 235, 255);
            for (int i = 0; i < cells.Count; i++)
            {
                int col = i % columns, row = i / columns;
                int x0 = Gap * 2 + col * (pairW + Gap * 2);
                int top = sheetH - Gap - row * (cellH + Gap);       // texture rows count up from the bottom
                int y0 = top - cellH;
                sheet.SetPixels32(x0, y0, w, h, cells[i].left.GetPixels32());
                sheet.SetPixels32(x0 + w + Gap, y0, w, h, cells[i].right.GetPixels32());
                DrawText(sheet, cells[i].label + " NEW", x0, top - Gap - 5 * LabelScale, ink);
                DrawText(sheet, "TODAY", x0 + w + Gap, top - Gap - 5 * LabelScale, ink);
            }
            sheet.Apply();
            File.WriteAllBytes(file, sheet.EncodeToPNG());
            Object.Destroy(sheet);
            return sheetH;
        }

        static Texture2D PadTo(Texture2D t, int w, int h)
        {
            if (t.width == w && t.height == h) return t;
            var o = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var fill = new Color32[w * h];
            for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(24, 24, 28, 255);
            o.SetPixels32(fill);
            o.SetPixels32((w - t.width) / 2, 0, t.width, t.height, t.GetPixels32());
            o.Apply();
            Object.Destroy(t);
            return o;
        }

        // A 3 x 5 pixel font, rows top to bottom.
        static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            ['A'] = "010101111101101", ['B'] = "110101110101110", ['C'] = "011100100100011", ['D'] = "110101101101110",
            ['E'] = "111100110100111", ['F'] = "111100110100100", ['G'] = "011100101101011", ['H'] = "101101111101101",
            ['I'] = "111010010010111", ['J'] = "001001001101010", ['K'] = "101101110101101", ['L'] = "100100100100111",
            ['M'] = "101111111101101", ['N'] = "110101101101101", ['O'] = "010101101101010", ['P'] = "110101110100100",
            ['Q'] = "010101101110011", ['R'] = "110101110101101", ['S'] = "011100010001110", ['T'] = "111010010010010",
            ['U'] = "101101101101111", ['V'] = "101101101101010", ['W'] = "101101111111101", ['X'] = "101101010101101",
            ['Y'] = "101101010010010", ['Z'] = "111001010100111", ['0'] = "111101101101111", ['1'] = "010110010010111",
            ['2'] = "110001010100111", ['3'] = "110001010001110", ['4'] = "101101111001001", ['5'] = "111100110001110",
            ['6'] = "011100111101111", ['7'] = "111001010010010", ['8'] = "111101111101111", ['9'] = "111101111001110",
            ['%'] = "101001010100101", ['-'] = "000000111000000", ['/'] = "001001010100100", [' '] = "000000000000000",
        };

        static void DrawText(Texture2D t, string text, int x, int yBottom, Color32 ink)
        {
            foreach (char ch in text.ToUpperInvariant())
            {
                if (Glyphs.TryGetValue(ch, out string g))
                    for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                        if (g[row * 3 + col] == '1')
                            for (int dy = 0; dy < LabelScale; dy++)
                            for (int dx = 0; dx < LabelScale; dx++)
                            {
                                int px = x + col * LabelScale + dx, py = yBottom + (4 - row) * LabelScale + dy;
                                if (px >= 0 && py >= 0 && px < t.width && py < t.height) t.SetPixel(px, py, ink);
                            }
                x += 4 * LabelScale;
            }
        }
    }
}
