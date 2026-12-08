using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The keel-up dory where her site Def stands her.</b> An explicitly requested GPU evidence run (environment
    /// <c>HH_KEEL_UP_DORY_PLATES</c> = an output folder; skipped otherwise): St Peters loads as it is on disk. If
    /// the scene already carries her (the step applied in a working tree) that instance is used; otherwise the
    /// prefab is stood in memory at the site (the scene file is never written). The player stands beside her, and
    /// the game camera captures her at native size and at 3x, at noon, at dusk and at night, and once wide with the cottage.
    ///
    /// <para>Optional comparison (<c>HH_KEEL_UP_DORY_COMPARE</c> = a folder of <c>name.png</c> +
    /// <c>name.pivot.json</c>, e.g. the first drawing's sprite): at each hour her renderer is given each of those
    /// pictures in turn (a runtime sprite at 32 px a metre with its own pivot, at the same spot) and the captures
    /// are laid side by side, labelled by file name in the index. The index names the solid colliders her
    /// footprint overlaps and the meadow plants inside her drawn rectangle. Nothing is asserted about pictures.</para>
    /// </summary>
    public class KeelUpDoryPlatePlayTests
    {
        const string EnvOutput = "HH_KEEL_UP_DORY_PLATES";
        const string EnvCompare = "HH_KEEL_UP_DORY_COMPARE";
        /// <summary>A file to write a site search to instead of shooting plates: every spot on a grid round the site,
        /// with what her footprint and drawn box would meet there.</summary>
        const string EnvSearch = "HH_KEEL_UP_DORY_SEARCH";
        /// <summary>Set: the stand-in (never a scene instance) carries the scene props' projected sun shadow, for a
        /// side-by-side look. Nothing is written to the prefab.</summary>
        const string EnvShadowTrial = "HH_KEEL_UP_DORY_SHADOW_TRIAL";
        /// <summary>"x,y": stand the in-memory stand-in there instead of at the site (a candidate spot; never a
        /// scene instance, and the site Def is not changed).</summary>
        const string EnvAt = "HH_KEEL_UP_DORY_AT";
        const float SearchReach = 5f, SearchStep = 0.125f, GroundMargin = 0.3f;
        const float GameLensSize = 7.03125f;
        const int WideReferenceHeight = 900;
        const int ZoomFactor = 3;
        static readonly (string name, float hour)[] Hours = { ("noon", 12f), ("dusk", 19.5f), ("night", 23f) };
        /// <summary>Where the player stands, from her pivot: off her stern end and a little toward the camera.</summary>
        static readonly Vector2 PlayerFromDory = new Vector2(3.0f, -0.6f);
        /// <summary>The sorting pair, from her pivot: the player just in front of her near side (drawn over her) and
        /// just behind her far side (drawn under her), each clear of her footprint, amidships-aft.</summary>
        static readonly (string name, Vector2 from)[] SortStands = { ("front", new Vector2(0.6f, -1.0f)), ("behind", new Vector2(0.6f, 1.0f)) };
        static readonly Vector2 WideCentre = new Vector2(161f, -31f);

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _loaded;
        CameraFollow _pinnedFollow;
        Behaviour _pinnedLens;
        int _previousRefX, _previousRefY;
        object _previousCrop;
        bool _previousLensEnabled;
        GameObject _dory;
        GameObject _placed;
        readonly List<Object> _made = new List<Object>();

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator KeelUpDory_Plates()
        {
            string output = System.Environment.GetEnvironmentVariable(EnvOutput);
            if (string.IsNullOrEmpty(output)) Assert.Ignore($"opt-in plate: set {EnvOutput} to an output folder");
            WharfNightStage.RequireAGraphicsDevice();
#if UNITY_EDITOR
            var site = UnityEditor.AssetDatabase.LoadAssetAtPath<IslandYardSiteDef>(App.Editor.StPetersKeelUpDoryBuilder.SitePath);
#else
            IslandYardSiteDef site = null;
            Assert.Ignore("needs the editor's asset database");
#endif
            Assert.IsNotNull(site, "the keel-up dory's site Def");
            Assert.IsNotNull(site.Prefab, "its prefab");
            Directory.CreateDirectory(output);

            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "never the real save");
            _loaded = true;
            _previousSave = GameServices.Save;
            var save = new PlateSave();
            GameServices.Save = save;
            _stage = new WharfNightStage("StPeters", "KeelUpDoryPlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.Save = save;

            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;

            GameObject placed = GameObject.Find(site.ObjectName);
            bool inScene = placed != null;
            if (inScene) _placed = placed;
            else
            {
                Vector2 standAt = site.Position;
                string over = System.Environment.GetEnvironmentVariable(EnvAt);
                if (!string.IsNullOrEmpty(over))
                {
                    string[] xy = over.Split(',');
                    standAt = new Vector2(float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture),
                                          float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture));
                }
                _dory = Object.Instantiate(site.Prefab, new Vector3(standAt.x, standAt.y, 0f), Quaternion.identity);
                _dory.name = site.ObjectName;
                placed = _dory;
            }

            var walk = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk);
            var body = walk.GetComponent<Rigidbody2D>();

            string search = System.Environment.GetEnvironmentVariable(EnvSearch);
            if (!string.IsNullOrEmpty(search))
            {
                yield return null;
                File.WriteAllText(search, SearchSites(placed.transform, walk.transform.root, site.Position));
                Debug.Log("[KeelUpDoryPlates] site search written to " + search);
                yield break;
            }
            if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(EnvShadowTrial)) && !inScene &&
                placed.GetComponent<SpriteShadow>() == null)
                placed.AddComponent<SpriteShadow>();

            yield return _stage.FrameOn(site.Position);
            _pinnedFollow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(_pinnedFollow);
            _pinnedFollow.enabled = false;
            _pinnedLens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_pinnedLens);
            _previousRefX = ReadLens<int>("refResolutionX");
            _previousRefY = ReadLens<int>("refResolutionY");
            _previousCrop = ReadLens<object>("cropFrame");
            _previousLensEnabled = _pinnedLens.enabled;
            WriteLens("cropFrame", System.Enum.Parse(_previousCrop.GetType(), "Letterbox"));
            _pinnedLens.enabled = true;
            int native = Mathf.RoundToInt(GameLensSize * 2f * ReadLens<int>("assetsPPU"));
            float cameraZ = _stage.Camera.transform.position.z;

            var sr = placed.GetComponent<SpriteRenderer>();
            Sprite own = sr.sprite;
            var compare = LoadCompare(System.Environment.GetEnvironmentVariable(EnvCompare));
            var index = new StringBuilder();
            index.AppendLine(inScene ? "her instance: the one the scene carries (the step applied in this working tree)"
                                     : "her instance: the prefab stood in memory at the site (the scene does not carry her)");
            Vector2 at = (Vector2)placed.transform.position;
            Vector2 zoomAt = at + PlayerFromDory * 0.4f;
            double day0 = clock.DayIndex + 1;
            foreach (var (hourName, hour) in Hours)
            {
                yield return Settle(clock, day0 * clock.Config.SecondsPerDay + hour / 24.0 * clock.Config.SecondsPerDay);
                Place(walk, body, at + PlayerFromDory);
                for (int i = 0; i < 3; i++) yield return null;
                index.AppendLine($"[{hourName}] worldSeed={GameServices.Environment?.WorldSeed} nativeReferenceHeight={native} plate={_stage.Width}x{_stage.Height} hour={clock.HourOfDay:0.00}");
                yield return Lens(native, at, cameraZ);
                Write(output, $"dory-{hourName}-native", _stage.Capture(), _stage.Width);
                yield return Lens(native / ZoomFactor, zoomAt, cameraZ);
                Write(output, $"dory-{hourName}-{ZoomFactor}x", _stage.Capture(), _stage.Width);
                yield return Lens(WideReferenceHeight, WideCentre, cameraZ);
                Write(output, $"dory-{hourName}-wide-cottage", _stage.Capture(), _stage.Width);
                foreach (var (standName, from) in SortStands)
                {
                    Place(walk, body, at + from);
                    for (int i = 0; i < 3; i++) yield return null;
                    var psr = walk.GetComponentInChildren<SpriteRenderer>();
                    index.AppendLine($"[{hourName}] player {standName} at {(Vector2)walk.transform.position} order={psr?.sortingOrder} dory order={sr.sortingOrder}");
                    yield return Lens(native / ZoomFactor, at + new Vector2(from.x * 0.5f, from.y * 0.3f), cameraZ);
                    Write(output, $"dory-{hourName}-{ZoomFactor}x-player-{standName}", _stage.Capture(), _stage.Width);
                }
                Place(walk, body, at + PlayerFromDory);
                for (int i = 0; i < 3; i++) yield return null;

                if (compare.Count == 0) continue;
                foreach (var (lens, label) in new[] { (native, "native"), (native / ZoomFactor, ZoomFactor + "x") })
                {
                    yield return Lens(lens, label == "native" ? at : zoomAt, cameraZ);
                    var strips = new List<byte[]>();
                    var names = new List<string>();
                    foreach (var (name, sprite) in compare)
                    {
                        sr.sprite = sprite;
                        for (int i = 0; i < 3; i++) yield return null;
                        strips.Add(_stage.Capture());
                        names.Add(name);
                    }
                    sr.sprite = own;
                    for (int i = 0; i < 3; i++) yield return null;
                    string file = $"compare-{hourName}-{label}";
                    Write(output, file, SideBySide(strips, _stage.Width, _stage.Height), _stage.Width * strips.Count);
                    index.AppendLine($"{file}.png left to right: {string.Join(" | ", names)}");
                }
            }

            index.AppendLine($"{site.Id} '{site.ObjectName}' site {site.Position} stood at {(Vector2)placed.transform.position} prefab order={sr.sortingOrder} sprite={sr.sprite?.name} " +
                             $"bounds={sr.bounds.min}..{sr.bounds.max}");
            index.AppendLine($"player at {(Vector2)walk.transform.position} order={walk.GetComponentInChildren<SpriteRenderer>()?.sortingOrder}");
            index.AppendLine(Overlaps(placed.transform, walk.transform.root));
            File.WriteAllText(Path.Combine(output, "index.txt"), index.ToString());
            Debug.Log("[KeelUpDoryPlates] " + index);
        }

        /// <summary>The solid colliders the footprint overlaps, the renderers whose drawn box it touches, and the
        /// meadow plants rooted inside her drawn rectangle.</summary>
        static string Overlaps(Transform piece, Transform player)
        {
            Physics2D.SyncTransforms();
            var hits = new SortedSet<string>();
            var found = new List<Collider2D>();
            var filter = new ContactFilter2D { useTriggers = false };
            foreach (Collider2D own in piece.GetComponentsInChildren<Collider2D>())
            {
                found.Clear();
                own.Overlap(filter, found);
                foreach (Collider2D c in found)
                    if (c != null && !c.transform.IsChildOf(piece) && c.transform.root != player) hits.Add(NameOf(c.transform));
            }
            var triggers = new SortedSet<string>();
            var trig = new ContactFilter2D { useTriggers = true };
            foreach (Collider2D own in piece.GetComponentsInChildren<Collider2D>())
            {
                found.Clear();
                own.Overlap(trig, found);
                foreach (Collider2D c in found)
                    if (c != null && c.isTrigger && !c.transform.IsChildOf(piece) && c.transform.root != player) triggers.Add(NameOf(c.transform));
            }
            Bounds mine = piece.GetComponent<SpriteRenderer>().bounds;
            var drawn = new SortedSet<string>();
            foreach (SpriteRenderer other in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (other == null || !other.enabled || other.sprite == null || other.transform.IsChildOf(piece) || other.transform.root == player) continue;
                Bounds b = other.bounds;
                if (b.size.x > 40f || b.size.y > 40f) continue;   // ground sheets and the sea, not things
                if (b.Intersects(mine)) drawn.Add($"{NameOf(other.transform)} (order {other.sortingOrder})");
            }
            int plants = 0;
            Rect rect = Rect.MinMaxRect(mine.min.x, mine.min.y, mine.max.x, mine.min.y + mine.size.y * 0.75f);
            foreach (var field in Object.FindObjectsByType<PlantField>(FindObjectsSortMode.None))
                if (field.Definition != null)
                    foreach (var row in field.Definition.Authored)
                        if (row != null && rect.Contains(row.At)) plants++;
            return "overlapping solid colliders: " + (hits.Count == 0 ? "none" : string.Join(", ", hits)) +
                   "\noverlapping triggers: " + (triggers.Count == 0 ? "none" : string.Join(", ", triggers)) +
                   "\nsprites whose drawn box touches hers: " + (drawn.Count == 0 ? "none" : string.Join(", ", drawn)) +
                   "\nmeadow plants inside her drawn footprint: " + plants;
        }

        /// <summary>A plant as drawn: its root and its drawn rectangle (world units), and its family.</summary>
        struct DrawnPlant { public Vector2 Root; public Rect Drawn; public string Family, Species; }

        static object Member(object o, string name)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var t = o.GetType();
            FieldInfo f = t.GetField(name, all);
            if (f != null) return f.GetValue(o);
            PropertyInfo p = t.GetProperty(name, all);
            return p?.GetValue(o);
        }

        /// <summary>Every built plant site (scattered and authored) near a point, as the field draws it.</summary>
        static List<DrawnPlant> PlantsNear(Vector2 at, float reach)
        {
            var list = new List<DrawnPlant>();
            foreach (var field in Object.FindObjectsByType<PlantField>(FindObjectsSortMode.None))
            {
                object hp = Member(field, "HeightProjection");
                float heightProjection = hp is float h ? h : 0f;
                if (!(Member(field, "_sites") is IList sites)) continue;
                foreach (object s in sites)
                {
                    float x = (float)Member(s, "X"), y = (float)Member(s, "Y"), z = (float)Member(s, "Z");
                    if (Mathf.Abs(x - at.x) > reach || Mathf.Abs(y - at.y) > reach) continue;
                    object cell = Member(s, "Cell");
                    object def = Member(s, "Def");
                    var p = new DrawnPlant { Root = new Vector2(x, y), Family = def != null ? Member(def, "Family") as string : null,
                                             Species = def != null ? (def as Object)?.name : null };
                    float rootY = y + z * heightProjection;
                    if (cell != null && Member(cell, "Rect") is Rect r && Member(cell, "Pivot") is Vector2 pv)
                        p.Drawn = Rect.MinMaxRect(x - pv.x / 32f, rootY - pv.y / 32f, x + (r.width - pv.x) / 32f, rootY + (r.height - pv.y) / 32f);
                    else p.Drawn = new Rect(x, rootY, 0f, 0f);
                    list.Add(p);
                }
            }
            return list;
        }

        /// <summary>Stands her at every grid spot round <paramref name="origin"/> and lists, nearest first, what she
        /// would meet: solid colliders and triggers under her footprint, ground under her (with a margin) that is not
        /// the site's own zone, plants rooted inside her drawn box, plants rooted in front of her sort line whose
        /// drawing crosses hers, and other sprites whose drawn box touches hers.</summary>
        static string SearchSites(Transform piece, Transform player, Vector2 origin)
        {
            var sr = piece.GetComponent<SpriteRenderer>();
            var poly = piece.GetComponent<PolygonCollider2D>();
            Vector3 home = piece.position;
            IPlantFieldGround groundSource = null;
            foreach (var field in Object.FindObjectsByType<PlantField>(FindObjectsSortMode.None))
                if (field.GroundSource is IPlantFieldGround g && origin.x >= field.Origin.x && origin.y >= field.Origin.y &&
                    origin.x < field.Origin.x + field.Width * field.CellSize && origin.y < field.Origin.y + field.Height * field.CellSize)
                { groundSource = g; break; }
            Assert.IsNotNull(groundSource, "the plant field's painted ground");
            string ZoneAt(Vector2 p) { PlantGroundSample s = groundSource.Sample(p.x, p.y); return s.Excluded ? "excluded" : $"r{s.Recipe}m{s.Material}"; }
            string zoneHome = ZoneAt(origin);
            var plants = PlantsNear(origin, SearchReach + 5f);
            var sprites = new List<SpriteRenderer>();
            foreach (SpriteRenderer other in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (other == null || !other.enabled || other.sprite == null || other.transform.IsChildOf(piece) || other.transform.root == player) continue;
                Bounds b = other.bounds;
                if (b.size.x > 40f || b.size.y > 40f) continue;
                if (Mathf.Abs(b.center.x - origin.x) > SearchReach + 30f || Mathf.Abs(b.center.y - origin.y) > SearchReach + 30f) continue;
                sprites.Add(other);
            }
            var paths = new List<(string id, float half, Vector2[] pts)>();
#if UNITY_EDITOR
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:PathDef"))
            {
                var path = UnityEditor.AssetDatabase.LoadAssetAtPath<PathDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (path == null || path.Weight <= 0f || path.Material == "grass" || path.Points == null || path.Points.Length < 2) continue;
                paths.Add((path.Id, path.Width * 0.5f, path.Points));
            }
#endif
            var rows = new List<(float dist, int fails, string line)>();
            var found = new List<Collider2D>();
            for (float dx = -SearchReach; dx <= SearchReach + 1e-3f; dx += SearchStep)
            for (float dy = -SearchReach; dy <= SearchReach + 1e-3f; dy += SearchStep)
            {
                Vector2 at = origin + new Vector2(dx, dy);
                piece.position = new Vector3(at.x, at.y, home.z);
                Physics2D.SyncTransforms();
                var colliders = new SortedSet<string>();
                found.Clear();
                poly.Overlap(new ContactFilter2D { useTriggers = true }, found);
                foreach (Collider2D c in found)
                    if (c != null && !c.transform.IsChildOf(piece) && c.transform.root != player)
                        colliders.Add((c.isTrigger ? "trigger " : "") + NameOf(c.transform));
                Bounds mine = sr.bounds;
                Rect drawn = Rect.MinMaxRect(mine.min.x, mine.min.y, mine.max.x, mine.max.y);
                Bounds pb = poly.bounds;
                var ground = new SortedSet<string>();
                for (float gx = mine.min.x; gx <= mine.max.x + 1e-3f; gx += 0.25f)
                for (float gy = pb.min.y - GroundMargin; gy <= pb.max.y + GroundMargin + 1e-3f; gy += 0.25f)
                {
                    string z = ZoneAt(new Vector2(gx, gy));
                    if (z != zoneHome) ground.Add(z);
                }
                var onPaths = new SortedSet<string>();
                Rect groundRect = Rect.MinMaxRect(mine.min.x, pb.min.y - GroundMargin, mine.max.x, pb.max.y + GroundMargin);
                foreach (var (id, half, pts) in paths)
                    for (int i = 0; i + 1 < pts.Length; i++)
                        if (SegmentToRect(pts[i], pts[i + 1], groundRect) < half) { onPaths.Add(id); break; }
                int rootedIn = 0, grassIn = 0;
                var rootedNames = new SortedSet<string>();
                var over = new SortedSet<string>();
                foreach (DrawnPlant p in plants)
                {
                    bool grass = p.Family == "grass";
                    if (drawn.Contains(p.Root))
                    {
                        if (grass) grassIn++; else rootedIn++;
                        rootedNames.Add($"{p.Species}@({p.Root.x:0.0},{p.Root.y:0.0}){(p.Root.y < at.y ? " front" : " behind")}");
                    }
                    else if (!grass && p.Root.y < at.y && p.Drawn.Overlaps(drawn)) over.Add($"{p.Species}@({p.Root.x:0.0},{p.Root.y:0.0})");
                }
                var touching = new SortedSet<string>();
                foreach (SpriteRenderer other in sprites)
                    if (other.bounds.Intersects(mine)) touching.Add(NameOf(other.transform));
                int fails = colliders.Count + ground.Count + onPaths.Count + rootedIn + grassIn + over.Count + touching.Count;
                rows.Add((dx * dx + dy * dy, fails,
                    $"({at.x:0.00},{at.y:0.00}) d={Mathf.Sqrt(dx * dx + dy * dy):0.00} fails={fails} colliders=[{string.Join("; ", colliders)}] " +
                    $"ground=[{string.Join(",", ground)}] paths=[{string.Join(",", onPaths)}] rootedIn={rootedIn} grassIn={grassIn} [{string.Join("; ", rootedNames)}] drawsOver=[{string.Join("; ", over)}] " +
                    $"sprites=[{string.Join("; ", touching)}]"));
            }
            piece.position = home;
            Physics2D.SyncTransforms();
            rows.Sort((a, b) => a.fails != b.fails ? a.fails.CompareTo(b.fails) : a.dist.CompareTo(b.dist));
            var text = new StringBuilder();
            text.AppendLine($"site {origin} zone '{zoneHome}' plants near {plants.Count} sprites near {sprites.Count} " +
                            $"grid +-{SearchReach} step {SearchStep}; sorted by fails then distance");
            foreach (var r in rows) text.AppendLine(r.line);
            return text.ToString();
        }

        /// <summary>Shortest distance from a segment to a rectangle (0 if they meet), by sampling the segment.</summary>
        static float SegmentToRect(Vector2 a, Vector2 b, Rect r)
        {
            float best = float.MaxValue;
            int n = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.05f));
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
            }
            return best;
        }

        static string NameOf(Transform t)
        {
            var parts = new List<string>();
            for (; t != null && parts.Count < 4; t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        static void Place(PlayerWalkController walk, Rigidbody2D body, Vector2 at)
        {
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            walk.transform.position = new Vector3(at.x, at.y, walk.transform.position.z);
        }

        /// <summary>Seek, let the world wear the hour, then stop it (the island yard plates' recipe).</summary>
        static IEnumerator Settle(HiddenHarbours.Environment.GameClock clock, double seconds)
        {
            Time.timeScale = 1f;
            clock.SeekTo(seconds);
            yield return null;
            yield return null;
            yield return new WaitForSeconds(1f);
            Time.timeScale = 0f;
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(cycle, null);
            FoliageSnowBridge.PublishFromClock();
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
            for (int i = 0; i < 4; i++) yield return null;
        }

        IEnumerator Lens(int referenceHeight, Vector2 at, float z)
        {
            WriteLens("refResolutionY", referenceHeight);
            WriteLens("refResolutionX", Mathf.RoundToInt(referenceHeight * _stage.Camera.aspect));
            _stage.Camera.transform.position = new Vector3(at.x, at.y, z);
            for (int i = 0; i < 4; i++) yield return null;
        }

        [System.Serializable] sealed class PivotFile { public int w, h; public int[] pivotPx; }

        /// <summary>The comparison pictures: each <c>name.png</c> with a <c>name.pivot.json</c> (pixel pivot from the
        /// top-left), as runtime sprites at 32 px a metre, point filtered, in file-name order.</summary>
        List<(string, Sprite)> LoadCompare(string folder)
        {
            var list = new List<(string, Sprite)>();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return list;
            var files = new List<string>(Directory.GetFiles(folder, "*.pivot.json"));
            files.Sort(System.StringComparer.Ordinal);
            foreach (string json in files)
            {
                string png = json.Substring(0, json.Length - ".pivot.json".Length) + ".png";
                if (!File.Exists(png)) continue;
                var pv = JsonUtility.FromJson<PivotFile>(File.ReadAllText(json));
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.LoadImage(File.ReadAllBytes(png));
                Assert.AreEqual(pv.w, tex.width, png);
                Assert.AreEqual(pv.h, tex.height, png);
                var pivot = new Vector2(pv.pivotPx[0] / (float)pv.w, 1f - pv.pivotPx[1] / (float)pv.h);
                Sprite s = Sprite.Create(tex, new Rect(0, 0, pv.w, pv.h), pivot, 32f, 0, SpriteMeshType.FullRect);
                _made.Add(tex);
                _made.Add(s);
                list.Add((Path.GetFileNameWithoutExtension(png), s));
            }
            return list;
        }

        static byte[] SideBySide(List<byte[]> strips, int w, int h)
        {
            int n = strips.Count, row = w * 4;
            var all = new byte[row * n * h];
            for (int k = 0; k < n; k++)
                for (int y = 0; y < h; y++)
                    System.Buffer.BlockCopy(strips[k], y * row, all, (y * n + k) * row, row);
            return all;
        }

        void Write(string folder, string name, byte[] rgba, int width)
        {
            var texture = new Texture2D(width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(rgba);
            texture.Apply();
            File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        T ReadLens<T>(string property) => (T)_pinnedLens.GetType().GetProperty(property).GetValue(_pinnedLens);
        void WriteLens(string property, object value) => _pinnedLens.GetType().GetProperty(property).SetValue(_pinnedLens, value);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_loaded) yield break;
            if (_dory != null) Object.Destroy(_dory);
            _dory = null;
            _placed = null;
            foreach (Object o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            if (_pinnedLens != null)
            {
                WriteLens("refResolutionX", _previousRefX);
                WriteLens("refResolutionY", _previousRefY);
                WriteLens("cropFrame", _previousCrop);
                _pinnedLens.enabled = _previousLensEnabled;
                _pinnedLens = null;
            }
            if (_pinnedFollow != null) _pinnedFollow.enabled = true;
            _pinnedFollow = null;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _loaded = false;
            yield return null;
        }
    }
}
