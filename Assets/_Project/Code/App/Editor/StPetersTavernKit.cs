#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern furniture kit, placed</b> (<c>docs/art/rigs/tavern-flat-and-bar-kit</c>): the kit's
    /// <see cref="SetPieceDef"/> pieces stood in the Dory &amp; Lantern's rooms beside the furniture
    /// <see cref="StPetersTavern.Furniture"/> already stands, the same way: children of the storey's furniture root
    /// in <see cref="StPetersTavern.PrefabPath"/>, offsets from the storey's ground centre (world metres, y at the
    /// ground's depth scale), Y-sorted props with their footprints as walk-blocking colliders.
    ///
    /// <para><b>One named step, dry run first.</b> <see cref="StepName"/> plans every piece against the prefab as it
    /// is on disk and prints what it would add or change; applied, it writes only those, and a second run finds
    /// nothing to do. The scene is not touched: it holds an instance of the prefab. <see cref="StPetersTavern.BuildPrefab"/>
    /// stands the same pieces, so a rebuilt prefab keeps them.</para>
    ///
    /// <para><b>Complementing, not duplicating.</b> The bar keeps its counter, back shelf, round tables and stools.
    /// The kit's back bar, pub table and pub stool are alternatives to those and are not placed here.</para>
    /// </summary>
    public static class StPetersTavernKit
    {
        public const string StepName = "TavernKitFurniture";
        public const string LogPrefix = "[TavernKit]";

        /// <summary>The kit's Defs, one asset per piece: <c>SetPiece_tavern_&lt;key&gt;.asset</c>.</summary>
        public const string SetPieceFolder = "Assets/_Project/Data/SetPieces";

        /// <summary>The prefix of every placed piece's scene row id.</summary>
        public const string PlacementPrefix = "st_peters.tavern.kit.";

        /// <summary>The rig dir that shows a piece's show face to the camera, its back to the north wall.</summary>
        public const int FacingCamera = 4;
        /// <summary>The rig dirs whose show face points east and west (a chair at a table's west and east end).</summary>
        public const int FacingEast = 6, FacingWest = 2;
        /// <summary>The rig dir whose show face points north (a chair at a desk on the north wall).</summary>
        public const int FacingNorth = 0;

        /// <summary>The line a back-wall piece's wall stands on, from the storey's ground centre: the line the
        /// tavern's own back-wall lamps stand on (their foot), so a hung piece and a lamp share one wall.</summary>
        public const float BackWallY = 2.62f;

        /// <summary>How the piece stands: on the floor, on the floor and walked over, hung on the back wall, or
        /// stood on another piece's top.</summary>
        public enum Mount { Floor, FloorLayer, Wall, OnTop }

        /// <summary>One kit piece in the tavern.</summary>
        public readonly struct KitPiece
        {
            public readonly string Name, Key;
            public readonly int RigDir;
            public readonly Vector2 Offset;
            public readonly StPetersTavern.TavernRoom Room;
            public readonly Mount How;
            /// <summary>For <see cref="Mount.OnTop"/>: the piece it stands on and that piece's anchor.</summary>
            public readonly string On, OnAnchor;

            public KitPiece(string name, string key, int rigDir, Vector2 offset, StPetersTavern.TavernRoom room,
                            Mount how = Mount.Floor, string on = null, string onAnchor = null)
            {
                Name = name; Key = key; RigDir = rigDir; Offset = offset; Room = room; How = how; On = on; OnAnchor = onAnchor;
            }

            public int Level => Room == StPetersTavern.TavernRoom.Flat ? 1 : 0;
            public string PlacementId => PlacementPrefix + Name.Replace(' ', '_');
            public string DefPath => $"{SetPieceFolder}/SetPiece_tavern_{Key}.asset";
        }

        const StPetersTavern.TavernRoom Bar = StPetersTavern.TavernRoom.Public, Back = StPetersTavern.TavernRoom.Backroom,
                                        Flat = StPetersTavern.TavernRoom.Flat;

        /// <summary>
        /// The pieces. Offsets from the storey's ground centre (the barroom's wall pieces: x along the back wall,
        /// y <see cref="BackWallY"/>; a piece stood on another: no offset of its own).
        ///
        /// <para><b>The bar.</b> Its back wall is six windows with a lamp between most of them, so only the two
        /// bays a window wide or less take a hung piece: the clock in the bay west of the middle window, the harbour
        /// picture in the bay east of it beside the east lamp. The chalkboard (1.75 m) and the open dartboard
        /// (1.25 m) fit no bay without covering a window and are not hung. A high table with two high stools in the
        /// front-west corner by the window (the booth is too deep for that corner: it would crowd the door table's
        /// west seat); the wood box at the foot of the stove.</para>
        ///
        /// <para><b>The backroom.</b> The schooner picture on the back wall west of the tool shelf.</para>
        ///
        /// <para><b>The flat.</b> Its back wall is a knee wall under the roof, so nothing is hung and nothing tall
        /// (the wardrobe, the bookshelf) stands against it. A dining table for two on the braided rug in the open
        /// middle with a jar lamp; the writing desk on the north wall between the dresser and the kitchen, a brass
        /// lamp on it and a chair at it; the floor lamp beside the west armchair; the coat stand in the front-west
        /// corner.</para>
        /// </summary>
        public static readonly KitPiece[] Furniture =
        {
            // ---- the bar
            new KitPiece("wall clock", "wallClock", FacingCamera, new Vector2(-1.95f, BackWallY), Bar, Mount.Wall),
            new KitPiece("picture harbour", "pictureHarbour", FacingCamera, new Vector2(-0.1f, BackWallY), Bar, Mount.Wall),
            new KitPiece("high top", "highTop", FacingCamera, new Vector2(-5.2f, -2.35f), Bar),
            new KitPiece("high stool east", "highStool", FacingWest, new Vector2(-4.6f, -2.35f), Bar),
            new KitPiece("high stool north", "highStool", FacingCamera, new Vector2(-5.2f, -1.8f), Bar),
            new KitPiece("wood box", "woodBox", FacingCamera, new Vector2(-5.3f, -0.78f), Bar),

            // ---- the backroom
            new KitPiece("picture schooner", "pictureSchooner", FacingCamera, new Vector2(3.55f, BackWallY), Back, Mount.Wall),

            // ---- the flat
            new KitPiece("braided rug", "braidedRug", FacingCamera, new Vector2(-1.0f, -0.5f), Flat, Mount.FloorLayer),
            new KitPiece("dining table", "diningTable", FacingCamera, new Vector2(-1.0f, -0.5f), Flat),
            new KitPiece("dining chair west", "diningChair", FacingEast, new Vector2(-1.88f, -0.5f), Flat),
            new KitPiece("dining chair east", "diningChair", FacingWest, new Vector2(-0.12f, -0.5f), Flat),
            new KitPiece("table lamp jar", "tableLampJar", FacingCamera, Vector2.zero, Flat, Mount.OnTop, "dining table", "tabletop"),
            new KitPiece("writing desk", "writingDesk", FacingCamera, new Vector2(0.1f, 2.45f), Flat),
            new KitPiece("desk chair", "diningChair", FacingNorth, new Vector2(0.1f, 2.07f), Flat),
            new KitPiece("table lamp brass", "tableLampBrass", FacingCamera, Vector2.zero, Flat, Mount.OnTop, "writing desk", "desktop"),
            new KitPiece("floor lamp", "floorLamp", FacingCamera, new Vector2(1.12f, -1.45f), Flat),
            new KitPiece("flat coat stand", "coatStand", FacingCamera, new Vector2(-5.4f, -2.35f), Flat),
        };

        // ---- the plan ------------------------------------------------------------------------------------

        /// <summary>Everything a placed piece is: what the step writes and what it compares.</summary>
        public sealed class Stood
        {
            public KitPiece Piece;
            public SetPieceDef Def;
            public Sprite Sprite;
            /// <summary>Local position under the storey's furniture root (the flat's already lifted).</summary>
            public Vector2 Local;
            /// <summary>The Y-sort point's offset from <see cref="Local"/>.</summary>
            public float SortPivotYOffset;
            /// <summary>The walk-blocking footprints, local to the piece, empty for a piece walked over or hung.</summary>
            public List<Vector2[]> Walls = new List<Vector2[]>();
            /// <summary>The footprint as a box (min, max) in storey offsets, for the clearance checks; zero size
            /// for a piece with no footprint of its own.</summary>
            public Vector2 FootMin, FootMax;
        }

        public interface IKitAssets
        {
            SetPieceDef Load(string path);
        }

        public sealed class EditorKitAssets : IKitAssets
        {
            public SetPieceDef Load(string path) => AssetDatabase.LoadAssetAtPath<SetPieceDef>(path);
        }

        /// <summary>How high a point at height <paramref name="z"/> draws over its foot, in screen metres, by the
        /// kit's own camera.</summary>
        public static float ScreenLift(SetPieceDef def, float z, int rigDir) =>
            def.ScreenOffsetPx(new Vector3(0f, 0f, z), rigDir).y / def.PixelsPerMetre;

        /// <summary>A Def's hook height for a wall piece, from its sidecar (<c>hangZ</c>).</summary>
        public static float HangZ(SetPieceDef def)
        {
            Match m = Regex.Match(def.GameplayJson ?? "", "\"hangZ\":([0-9.]+)");
            if (!m.Success) throw new Refusal($"{def.Id} is hung but its sidecar has no hangZ.");
            return float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        /// <summary>Resolve every piece: its Def, its frame for its facing, where it stands, how it sorts and
        /// what it blocks. Refuses a missing Def or picture, a piece mounted the way its Def says it cannot be, or
        /// a piece stood on one that is not in the list before it.</summary>
        public static List<Stood> Plan(IKitAssets assets, Vector2 lift)
        {
            var byName = new Dictionary<string, Stood>(StringComparer.Ordinal);
            var plan = new List<Stood>();
            float k = SpriteLightMath.GroundDepthScale;
            foreach (KitPiece p in Furniture)
            {
                if (byName.ContainsKey(p.Name)) throw new Refusal($"two kit pieces named '{p.Name}'.");
                SetPieceDef def = assets.Load(p.DefPath) ?? throw new Refusal($"no set piece at {p.DefPath}.");
                int frame = SetPieceDef.FrameForRigDir(p.RigDir);
                Sprite sprite = def.SpriteFor(frame) ?? throw new Refusal($"{p.DefPath} has no picture for rig dir {p.RigDir}.");
                var s = new Stood { Piece = p, Def = def, Sprite = sprite };
                Vector2 storey = p.Level == 1 ? lift : Vector2.zero;
                switch (p.How)
                {
                    case Mount.Wall:
                    {
                        if (def.Mount != "wall") throw new Refusal($"{def.Id} is not a wall piece (mount '{def.Mount}').");
                        if (p.RigDir != FacingCamera) throw new Refusal($"{p.Name}: a wall piece hangs on the back wall, facing the camera.");
                        float up = ScreenLift(def, HangZ(def), p.RigDir);
                        s.Local = p.Offset + storey + new Vector2(0f, up);
                        s.SortPivotYOffset = -up;   // ranked at the wall's foot: behind everything in the room
                        break;
                    }
                    case Mount.OnTop:
                    {
                        if (!byName.TryGetValue(p.On ?? "", out Stood under)) throw new Refusal($"{p.Name} stands on '{p.On}', which is not placed before it.");
                        if (!under.Def.TryGetAnchor(p.OnAnchor, out Vector3 top)) throw new Refusal($"{under.Def.Id} has no '{p.OnAnchor}' anchor.");
                        Vector2 across = SetPieceDef.ToWorld(new Vector2(top.x, top.y), under.Piece.RigDir);
                        float up = ScreenLift(under.Def, top.z, under.Piece.RigDir);
                        Vector2 foot = under.Local + new Vector2(across.x, across.y * k);
                        s.Local = foot + new Vector2(0f, up);
                        // ranked at the front edge of what it stands on, so it draws over its table and under
                        // anyone standing in front of the table
                        s.SortPivotYOffset = (under.FootMin.y + storey.y) - s.Local.y;
                        break;
                    }
                    default:
                    {
                        if (def.Mount != "ground") throw new Refusal($"{def.Id} does not stand on the floor (mount '{def.Mount}').");
                        s.Local = p.Offset + storey;
                        if (p.How == Mount.FloorLayer)
                        {
                            if (def.Walk != "on") throw new Refusal($"{def.Id} is laid on the floor but is not walked on.");
                            // under everything standing on the floor, as the tavern ranks its own rug
                            s.SortPivotYOffset = StPetersTavern.FloorPieceSortY - p.Offset.y;
                        }
                        else if (def.Walk == "solid")
                        {
                            foreach (Vector2[] wall in WallsOf(def.Colliders, frame, def.Id))
                                s.Walls.Add(wall.Select(q => new Vector2(q.x, q.y * k)).ToArray());
                        }
                        break;
                    }
                }
                if (s.Walls.Count > 0)
                {
                    IEnumerable<Vector2> all = s.Walls.SelectMany(w => w);
                    s.FootMin = p.Offset + new Vector2(all.Min(q => q.x), all.Min(q => q.y));
                    s.FootMax = p.Offset + new Vector2(all.Max(q => q.x), all.Max(q => q.y));
                }
                else s.FootMin = s.FootMax = p.Offset;
                byName[p.Name] = s;
                plan.Add(s);
            }
            return plan;
        }

        // ---- standing the pieces -----------------------------------------------------------------------

        /// <summary>What one piece needs: added, changed, or nothing.</summary>
        public enum Change { Unchanged, Added, Updated }

        /// <summary>Stand the plan under the two furniture roots. With <paramref name="apply"/> false nothing is
        /// touched and the lines say what would be. A piece is found by its placement id, never by its name, and
        /// is only written where it differs from the plan.</summary>
        public static List<(Stood stood, Change change)> Stand(Transform ground, Transform upper, IReadOnlyList<Stood> plan,
                                                               bool apply)
        {
            var result = new List<(Stood, Change)>();
            foreach (Stood s in plan)
            {
                Transform root = s.Piece.Level == 1 ? upper : ground;
                SetPiecePlacement found = root.GetComponentsInChildren<SetPiecePlacement>(true)
                                              .FirstOrDefault(x => x.PlacementId == s.Piece.PlacementId);
                Change change = found == null ? Change.Added : Matches(found.gameObject, s) ? Change.Unchanged : Change.Updated;
                result.Add((s, change));
                if (!apply || change == Change.Unchanged) continue;
                GameObject go = found != null ? found.gameObject : new GameObject(s.Piece.Name);
                Write(go, root, s);
            }
            return result;
        }

        static void Write(GameObject go, Transform root, Stood s)
        {
            go.name = s.Piece.Name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = s.Local;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var placement = Ensure<SetPiecePlacement>(go);
            placement.Configure(s.Def, s.Piece.PlacementId, s.Piece.RigDir);
            var sr = Ensure<SpriteRenderer>(go);
            sr.sprite = s.Sprite;
            sr.sortingOrder = InteriorCatalog.PropSortingOrder;
            var ysort = Ensure<YSortSprite>(go);
            ysort.SortPivotYOffset = s.SortPivotYOffset;
            var col = go.GetComponent<PolygonCollider2D>();
            if (s.Walls.Count == 0)
            {
                if (col != null) Object.DestroyImmediate(col);
                return;
            }
            if (col == null) col = go.AddComponent<PolygonCollider2D>();
            col.pathCount = s.Walls.Count;
            for (int i = 0; i < s.Walls.Count; i++) col.SetPath(i, s.Walls[i]);
        }

        /// <summary>The component, added when missing (a Unity object's missing component is not a C# null, so ?? cannot be used).</summary>
        static T Ensure<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        const float Tolerance = 1e-4f;

        static bool Matches(GameObject go, Stood s)
        {
            if (go.name != s.Piece.Name) return false;
            if (((Vector2)go.transform.localPosition - s.Local).sqrMagnitude > Tolerance * Tolerance) return false;
            var placement = go.GetComponent<SetPiecePlacement>();
            if (placement == null || placement.Def != s.Def || placement.DefinitionId != s.Def.Id ||
                placement.PlacementId != s.Piece.PlacementId || placement.RigDir != s.Piece.RigDir) return false;
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite != s.Sprite) return false;
            var ysort = go.GetComponent<YSortSprite>();
            if (ysort == null || Mathf.Abs(ysort.SortPivotYOffset - s.SortPivotYOffset) > Tolerance) return false;
            var col = go.GetComponent<PolygonCollider2D>();
            if (s.Walls.Count == 0) return col == null;
            if (col == null || col.pathCount != s.Walls.Count) return false;
            for (int i = 0; i < s.Walls.Count; i++)
            {
                Vector2[] have = col.GetPath(i);
                if (have.Length != s.Walls[i].Length) return false;
                for (int j = 0; j < have.Length; j++)
                    if ((have[j] - s.Walls[i][j]).sqrMagnitude > Tolerance * Tolerance) return false;
            }
            return true;
        }

        /// <summary>Stand the kit in a tavern being built (<see cref="StPetersTavern.BuildPrefab"/>).</summary>
        public static int StandInBuild(Transform ground, Transform upper, Vector2 lift) =>
            Stand(ground, upper, Plan(new EditorKitAssets(), lift), apply: true).Count;

        // ---- the step ------------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Place the Furniture Kit (dry run)")]
        public static void DryRun() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Place the Furniture Kit")]
        public static void Apply() => Run(true);

        /// <summary>Plan the kit against the prefab on disk; print what would be added or changed; with
        /// <paramref name="apply"/>, write exactly that and save the prefab only when something changed.
        /// Returns how many pieces were (or would be) written.</summary>
        public static int Run(bool apply)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(StPetersTavern.PrefabPath);
            try
            {
                Transform ground = root.transform.Find(BuildingInteriorStander.PropsChildName)
                                   ?? throw new Refusal($"{StPetersTavern.PrefabPath} has no {BuildingInteriorStander.PropsChildName}.");
                Transform upper = root.transform.Find(BuildingInteriorStander.UpperPropsChildName)
                                  ?? throw new Refusal($"{StPetersTavern.PrefabPath} has no {BuildingInteriorStander.UpperPropsChildName}.");
                var interior = root.GetComponent<HiddenHarbours.World.BuildingInterior>()
                               ?? throw new Refusal($"{StPetersTavern.PrefabPath} has no BuildingInterior.");
                List<Stood> plan = Plan(new EditorKitAssets(), StPetersTavern.UpperLift(interior));
                string clear = CheckClearances(plan);
                var stood = Stand(ground, upper, plan, apply);
                int written = stood.Count(x => x.change != Change.Unchanged);
                var log = new StringBuilder();
                log.Append($"{LogPrefix} {StepName} {(apply ? "applied" : "dry run")}: {written} of {stood.Count} piece(s) to write; {clear}\n");
                foreach (var (s, change) in stood)
                    log.Append(string.Format(CultureInfo.InvariantCulture, "{0}   {1,-9} {2} ({3}, dir {4}) at {5:0.###}, {6:0.###} in the {7}\n",
                        LogPrefix, change, s.Piece.Name, s.Def.Id, s.Piece.RigDir, s.Local.x, s.Local.y,
                        s.Piece.Room));
                if (apply && written > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, StPetersTavern.PrefabPath, out bool saved);
                    if (!saved) throw new Refusal($"could not save {StPetersTavern.PrefabPath}.");
                }
                Debug.Log(log.ToString());
                return written;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Batch: the dry run. <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernKit.DryRunBatch</c></summary>
        public static void DryRunBatch() => Batch(false);

        /// <summary>Batch: the dry run, then apply, then plan again and fail if the second run would write anything.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernKit.ApplyBatch</c></summary>
        public static void ApplyBatch() => Batch(true);

        static void Batch(bool apply)
        {
            try
            {
                Run(false);
                if (apply)
                {
                    Run(true);
                    AssetDatabase.SaveAssets();
                    int again = Run(true);
                    if (again != 0) throw new Refusal($"the second run would write {again} piece(s): the step is not idempotent.");
                    Debug.Log($"{LogPrefix} second run wrote nothing.");
                }
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogPrefix} FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        // ---- the clearances ------------------------------------------------------------------------------

        /// <summary>The walker's foot circle (the player's, PersistentCoreBuilder) and its contact skin: the
        /// narrowest gap a person passes.</summary>
        public const float WalkerFootRadiusMetres = 0.35f, WalkerSkinMetres = 0.1f;
        public const float WalkerPassMetres = 2f * WalkerFootRadiusMetres + WalkerSkinMetres;

        /// <summary>Every place a person is sent to or stands at in the tavern, by storey: the seats and posts,
        /// the door, the stair's foot and the partition's doorway.</summary>
        public static IEnumerable<(string what, Vector2 at, int level)> StandingPoints()
        {
            foreach (StPetersTavern.Seat s in StPetersTavern.AllStations) yield return (s.Id, s.Offset, s.Level);
            yield return ("the street door", new Vector2(0f, -StPetersTavern.Rooms.OuterHalfDepth), 0);
            yield return ("the partition doorway", StPetersTavern.PartitionDoorwayOffset, 0);
        }

        /// <summary>Refuses a solid kit piece whose footprint is less than <see cref="WalkerPassMetres"/> from a
        /// place a person stands, or that overlaps a solid piece of the tavern's own; checks every piece is inside
        /// its room. Returns a one-line summary.</summary>
        public static string CheckClearances(IReadOnlyList<Stood> plan)
        {
            float k = SpriteLightMath.GroundDepthScale;
            int checkedPieces = 0;
            foreach (Stood s in plan)
            {
                (float x0, float x1) = StPetersTavern.Rooms.Span(s.Piece.Room);
                float y0 = -StPetersTavern.Rooms.OuterHalfDepth, y1 = StPetersTavern.Rooms.OuterHalfDepth;
                Vector2 at = s.Piece.How == Mount.OnTop ? s.FootMin : s.Piece.Offset;
                if (at.x < x0 || at.x > x1 || at.y < y0 || at.y > y1)
                    throw new Refusal($"the kit's {s.Piece.Name} at {at} is not in the {s.Piece.Room} ({x0}..{x1}, {y0}..{y1}).");
                if (s.Walls.Count == 0) continue;
                checkedPieces++;
                if (s.FootMin.x < x0 || s.FootMax.x > x1 || s.FootMin.y < y0 || s.FootMax.y > y1)
                    throw new Refusal($"the kit's {s.Piece.Name} reaches out of the {s.Piece.Room}.");
                foreach (var (what, point, level) in StandingPoints())
                {
                    if (level != s.Piece.Level) continue;
                    float gap = GapToBox(point, s.FootMin, s.FootMax);
                    // a seat is a person's centre: his feet (half the pass) must clear the piece
                    if (gap < WalkerPassMetres * 0.5f)
                        throw new Refusal($"the kit's {s.Piece.Name} stands {gap:0.00} m from {what}: a person there would be in it.");
                }
                foreach (StPetersTavern.Piece own in StPetersTavern.Furniture)
                {
                    if (!own.Solid || own.Level != s.Piece.Level) continue;
                    bool across = own.Facing % 4 == 0;
                    float w = across ? own.Sheet.FootW : own.Sheet.FootD;
                    float d = (across ? own.Sheet.FootD : own.Sheet.FootW) * k;
                    Vector2 mn = own.Offset - new Vector2(w, d) * 0.5f, mx = own.Offset + new Vector2(w, d) * 0.5f;
                    if (s.FootMin.x < mx.x && s.FootMax.x > mn.x && s.FootMin.y < mx.y && s.FootMax.y > mn.y)
                        throw new Refusal($"the kit's {s.Piece.Name} overlaps the tavern's {own.Name}.");
                }
                foreach (Stood other in plan)
                {
                    if (ReferenceEquals(other, s) || other.Walls.Count == 0 || other.Piece.Level != s.Piece.Level) continue;
                    if (s.FootMin.x < other.FootMax.x && s.FootMax.x > other.FootMin.x &&
                        s.FootMin.y < other.FootMax.y && s.FootMax.y > other.FootMin.y)
                        throw new Refusal($"the kit's {s.Piece.Name} overlaps its {other.Piece.Name}.");
                }
            }
            return $"{checkedPieces} solid piece(s) clear of every seat, post, door and doorway and of the tavern's own furniture";
        }

        /// <summary>The distance from a point to a box (0 inside it).</summary>
        public static float GapToBox(Vector2 p, Vector2 min, Vector2 max)
        {
            float dx = Mathf.Max(min.x - p.x, 0f, p.x - max.x);
            float dy = Mathf.Max(min.y - p.y, 0f, p.y - max.y);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
#endif
