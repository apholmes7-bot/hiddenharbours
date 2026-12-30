#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.World;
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
    /// <para><b>Replacing, not doubling.</b> The kit's back bar stands where the tavern's plain back shelf stood,
    /// and its two booths stood where the two round tables along the back wall stood with their stools: those
    /// pieces are out of <see cref="StPetersTavern.Furniture"/>, and the step takes them out of a prefab that still
    /// has them (<see cref="Retired"/>). The booths themselves gave way to the stage (<see cref="RetiredKit"/>). The kit's pub table and pub stool double the bar's own and are not placed.
    /// Three of the tavern's own pieces stand somewhere new to make room (<see cref="Moved"/>); the step moves
    /// them in the prefab to where <see cref="StPetersTavern.Furniture"/> now says.</para>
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

        /// <summary>The line the back wall's foot is drawn on in the room picture, from the storey's ground
        /// centre (measured off the barroom and flat plates, 2026-12-11): a piece backed onto the back wall
        /// stands with its back on it.</summary>
        public const float BackWallFootY = 2.80f;

        /// <summary>How the piece stands: on the floor, on the floor and walked over, hung on the back wall, or
        /// stood on another piece's top.</summary>
        public enum Mount { Floor, FloorLayer, Wall, OnTop }

        /// <summary>Where a floor piece is ranked among the figures: at its pivot (the floor centre), at its
        /// front edge (its sidecar's rule for a piece backed onto a wall: anyone in front of it draws over it), or
        /// just inside its back edge (a booth: the people sat on its benches, inside its footprint, draw over
        /// it).</summary>
        public enum Rank { Pivot, Front, Back }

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
            /// <summary>For a floor piece: where it is ranked.</summary>
            public readonly Rank RankAt;
            /// <summary>For a wall piece: its hook's height, metres, when not its Def's (hung higher, over
            /// something standing against the wall); NaN for the Def's own.</summary>
            public readonly float HookZ;
            /// <summary>For a wall piece: the kit piece it is drawn over (ranked just in front of that piece's front
            /// edge), or null to rank at the wall's foot.</summary>
            public readonly string Over;
            /// <summary>The tavern's seats (station ids) that are this piece's own (a booth's benches): they stand
            /// inside its footprint, so the clearance check does not hold them to it.</summary>
            public readonly string[] Seats;

            public KitPiece(string name, string key, int rigDir, Vector2 offset, StPetersTavern.TavernRoom room,
                            Mount how = Mount.Floor, string on = null, string onAnchor = null, Rank rank = Rank.Pivot,
                            float hookZ = float.NaN, string over = null, string[] seats = null)
            {
                Name = name; Key = key; RigDir = rigDir; Offset = offset; Room = room; How = how; On = on; OnAnchor = onAnchor;
                RankAt = rank; HookZ = hookZ; Over = over; Seats = seats ?? Array.Empty<string>();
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
        /// <para><b>The bar.</b> Its back wall is six windows (sills 0.87 m, heads 2.22 m) with piers about 0.9 m
        /// wide between them and a lamp on most piers. The back bar stands behind the counter where the plain shelf
        /// stood, its east end as far east as leaves him room to turn into the staff door and short of the fifth
        /// window, so it stands in front of the fourth window (the shelf had covered most of it). The back wall
        /// west of it is the stage (the two booths that stood there are retired, <see cref="RetiredKit"/>). The clock keeps its pier; the east
        /// lamp moved into the west half of its pier, clear of the back bar. Above the back bar the wall is clear
        /// of windows to its top (3.4 m): the chalkboard stands on the back bar's top against the wall, drawn over
        /// its cornice, and the harbour picture hangs beside it, above the bar's top. The open dartboard (1.25 m)
        /// fits no pier and no wall at a height it can be thrown at (the side walls are drawn edge on, the
        /// partition is cut to a wall base), and is not hung. A high table with two high stools in the front-west
        /// corner by the window; the wood box at the foot of the stove.</para>
        ///
        /// <para><b>The backroom.</b> The schooner picture on the back wall west of the tool shelf.</para>
        ///
        /// <para><b>The flat.</b> Its back wall is a knee wall under the roof, so nothing is hung on it, and a tall
        /// piece stands a little forward of it, as far as keeps its top under the wall's cap. A dining table for
        /// two on the braided rug in the open middle with a jar lamp; along the north wall from the closet: the
        /// dresser, the wardrobe, the bookshelf, the writing desk with a brass lamp on it and a chair at it, then
        /// the kitchen; the floor lamp beside the west armchair; the coat stand in the front-west corner.</para>
        /// </summary>
        public static readonly KitPiece[] Furniture =
        {
            // ---- the bar
            new KitPiece("wall clock", "wallClock", FacingCamera, new Vector2(-1.95f, BackWallY), Bar, Mount.Wall),
            new KitPiece("back bar", "backBar", FacingCamera, new Vector2(1.15f, BackWallFootY - 0.16f), Bar, rank: Rank.Front),
            new KitPiece("picture harbour", "pictureHarbour", FacingCamera, new Vector2(0.23f, BackWallY), Bar, Mount.Wall,
                         hookZ: 2.95f),
            new KitPiece("chalkboard", "chalkboard", FacingCamera, new Vector2(1.48f, BackWallY), Bar, Mount.Wall,
                         hookZ: 3.6f, over: "back bar"),
            new KitPiece("high top", "highTop", FacingCamera, new Vector2(-5.2f, -2.35f), Bar),
            new KitPiece("high stool east", "highStool", FacingWest, new Vector2(-4.6f, -2.35f), Bar),
            new KitPiece("high stool north", "highStool", FacingCamera, new Vector2(-5.2f, -1.8f), Bar),
            new KitPiece("wood box", "woodBox", FacingCamera, new Vector2(-5.3f, -0.78f), Bar),

            // ---- the backroom
            new KitPiece("picture schooner", "pictureSchooner", FacingCamera, new Vector2(3.87f, BackWallY), Back, Mount.Wall, hookZ: 3.6f),

            // ---- the flat
            new KitPiece("braided rug", "braidedRug", FacingCamera, new Vector2(-1.0f, -0.5f), Flat, Mount.FloorLayer),
            new KitPiece("dining table", "diningTable", FacingCamera, new Vector2(-1.0f, -0.5f), Flat),
            new KitPiece("dining chair west", "diningChair", FacingEast, new Vector2(-1.88f, -0.5f), Flat),
            new KitPiece("dining chair east", "diningChair", FacingWest, new Vector2(-0.12f, -0.5f), Flat),
            new KitPiece("table lamp jar", "tableLampJar", FacingCamera, Vector2.zero, Flat, Mount.OnTop, "dining table", "tabletop"),
            new KitPiece("wardrobe", "wardrobe", FacingCamera, new Vector2(-2.33f, 2.31f), Flat),
            new KitPiece("bookshelf", "bookshelf", FacingCamera, new Vector2(-1.21f, 2.45f), Flat),
            new KitPiece("writing desk", "writingDesk", FacingCamera, new Vector2(0.1f, 2.45f), Flat),
            new KitPiece("desk chair", "diningChair", FacingNorth, new Vector2(0.1f, 2.07f), Flat),
            new KitPiece("table lamp brass", "tableLampBrass", FacingCamera, Vector2.zero, Flat, Mount.OnTop, "writing desk", "desktop"),
            new KitPiece("floor lamp", "floorLamp", FacingCamera, new Vector2(1.12f, -1.45f), Flat),
            new KitPiece("flat coat stand", "coatStand", FacingCamera, new Vector2(-5.4f, -2.35f), Flat),
        };

        /// <summary>The tavern's own pieces the kit's replace (the back shelf by the back bar, the two back tables
        /// and their stools by the booths): no longer in <see cref="StPetersTavern.Furniture"/>, and taken out of
        /// the ground floor's furniture root by the step where a prefab still has them.</summary>
        public static readonly string[] Retired =
        {
            "back shelf",
            "round table by the stove", "stove table stool west", "stove table stool east",
            "round table at the back", "back table stool west", "back table stool east",
        };

        /// <summary>The kit's own pieces taken out again: the two booths on the barroom's back wall, whose place is the
        /// stage now (TavernStage). Found by their placement ids (<see cref="KitPiece.PlacementId"/> of these names)
        /// and taken out of a prefab that still has them; never placed again under these names.</summary>
        public static readonly string[] RetiredKit = { "booth west", "booth east" };

        /// <summary>The placement id a retired kit piece was stood under.</summary>
        public static string RetiredPlacementId(string name) => PlacementPrefix + name.Replace(' ', '_');

        /// <summary>The tavern's own pieces stood somewhere new to make room for the kit's: the bar's east back
        /// lamp (clear of the back bar), the flat's dresser and its back lamp (clear of the wardrobe and
        /// bookshelf). The step moves each to where <see cref="StPetersTavern.Furniture"/> says.</summary>
        public static readonly string[] Moved = { "wall lamp east", "dresser", "wall lamp flat back" };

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

        /// <summary>How far in front of the piece it is drawn over a wall piece with <see cref="KitPiece.Over"/> is
        /// ranked: one whole step of the Y-sort (it sorts in quarter metres, <see cref="HiddenHarbours.Core.SortingBands.OrdersPerMetre"/>),
        /// or the two round to one order and either may draw on top. And how far inside its back edge a
        /// <see cref="Rank.Back"/> piece is ranked: a hair, so it is never ranked on the wall behind it.</summary>
        public const float OverRankMetres = 1f / HiddenHarbours.Core.SortingBands.OrdersPerMetre, BackRankInsetMetres = 0.02f;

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
                        float up = ScreenLift(def, float.IsNaN(p.HookZ) ? HangZ(def) : p.HookZ, p.RigDir);
                        s.Local = p.Offset + storey + new Vector2(0f, up);
                        if (p.Over == null)
                            s.SortPivotYOffset = -up;   // ranked at the wall's foot: behind everything in the room
                        else
                        {
                            // drawn over the piece it stands above, still behind anyone in front of that piece
                            if (!byName.TryGetValue(p.Over, out Stood under)) throw new Refusal($"{p.Name} is drawn over '{p.Over}', which is not placed before it.");
                            s.SortPivotYOffset = (under.FootMin.y + storey.y - OverRankMetres) - s.Local.y;
                        }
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
                if (p.How == Mount.Floor && p.RankAt != Rank.Pivot)
                {
                    if (s.Walls.Count == 0) throw new Refusal($"{p.Name} is ranked by its footprint but has none.");
                    s.SortPivotYOffset = p.RankAt == Rank.Front ? s.FootMin.y - p.Offset.y : s.FootMax.y - BackRankInsetMetres - p.Offset.y;
                }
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

        /// <summary>What the step does to one of the tavern's own pieces: nothing, takes it out
        /// (<see cref="Retired"/>), or moves it (<see cref="Moved"/>).</summary>
        public enum OwnChange { Unchanged, Removed, Moved }

        /// <summary>Take the <see cref="Retired"/> pieces out of the furniture roots and move the
        /// <see cref="Moved"/> ones to where <see cref="StPetersTavern.Furniture"/> says (the flat's lifted by
        /// <paramref name="lift"/>). A piece is found by its name among the roots' direct children that are not a
        /// kit piece. With <paramref name="apply"/> false nothing is touched. Refuses a moved piece that is missing
        /// or not in the furniture list, or a retired one that still is.</summary>
        public static List<(string name, OwnChange change)> Tidy(Transform ground, Transform upper, Vector2 lift, bool apply)
        {
            var result = new List<(string, OwnChange)>();
            foreach (string name in Retired)
            {
                if (StPetersTavern.Furniture.Any(p => p.Name == name))
                    throw new Refusal($"'{name}' is retired but still in the tavern's furniture list.");
                List<Transform> found = OwnChildren(ground, name).Concat(OwnChildren(upper, name)).ToList();
                result.Add((name, found.Count == 0 ? OwnChange.Unchanged : OwnChange.Removed));
                if (apply) foreach (Transform t in found) Object.DestroyImmediate(t.gameObject);
            }
            foreach (string name in RetiredKit)
            {
                if (Furniture.Any(p => p.Name == name)) throw new Refusal($"the kit's '{name}' is retired but still in its list.");
                List<Transform> found = RetiredKitChildren(ground, name).Concat(RetiredKitChildren(upper, name)).ToList();
                result.Add(("kit " + name, found.Count == 0 ? OwnChange.Unchanged : OwnChange.Removed));
                if (apply) foreach (Transform t in found) Object.DestroyImmediate(t.gameObject);
            }
            foreach (string name in Moved)
            {
                StPetersTavern.Piece own = StPetersTavern.Furniture.FirstOrDefault(p => p.Name == name);
                if (own.Name != name) throw new Refusal($"'{name}' is to be moved but is not in the tavern's furniture list.");
                Transform root = own.Level == 1 ? upper : ground;
                Transform t = OwnChildren(root, name).SingleOrDefault()
                              ?? throw new Refusal($"the prefab has no single '{name}' under {root.name} to move.");
                Vector2 want = own.Offset + (own.Level == 1 ? lift : Vector2.zero);
                bool same = ((Vector2)t.localPosition - want).sqrMagnitude <= Tolerance * Tolerance;
                result.Add((name, same ? OwnChange.Unchanged : OwnChange.Moved));
                if (apply && !same) t.localPosition = new Vector3(want.x, want.y, t.localPosition.z);
            }
            return result;
        }

        /// <summary>A retired kit piece under <paramref name="root"/>, by its placement id.</summary>
        public static IEnumerable<Transform> RetiredKitChildren(Transform root, string name)
        {
            string id = RetiredPlacementId(name);
            foreach (Transform t in root)
            {
                var placement = t.GetComponent<SetPiecePlacement>();
                if (placement != null && placement.PlacementId == id) yield return t;
            }
        }

        static IEnumerable<Transform> OwnChildren(Transform root, string name)
        {
            foreach (Transform t in root)
                if (t.name == name && t.GetComponent<SetPiecePlacement>() == null) yield return t;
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
        const string RoomArt = StPetersTavern.InteriorArtFolder + "/SetPiece_tavern_";
        // The west chimney takes half a metre of the stock platform. Keep the end of
        // the nosing and cut whole pixels from the boards, leaving the east end fixed.
        const int ChimneyCutPx = 16;

        // Import only the displayed cell. Keep pivots in the source's top-left pixel convention.
        [Serializable] sealed class Manifest { public Cell[] pieces; }
        [Serializable] sealed class Cell { public string key; public string sheet; public int[] cell; }

        internal static void ImportRoomSprites()
        {
            const string source = "docs/art/rigs/tavern-stage-and-kitchen-kit/sheets/";
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(source + "TavernStageKitchen.json"));
            foreach (var piece in manifest.pieces)
            {
                if (piece.key is "stageStep" or "stageSmall") continue;
                var sheet = new Texture2D(2, 2);
                int w = piece.cell[0], h = piece.cell[1];
                int cut = piece.key == "stage" ? ChimneyCutPx : 0;
                var face = new Texture2D(w - cut, h, TextureFormat.RGBA32, false);
                string path = RoomArt + piece.key + ".png";
                try
                {
                    if (!sheet.LoadImage(File.ReadAllBytes(source + piece.sheet)) || sheet.width != 8 * w || sheet.height != h)
                        throw new Refusal("Bad sheet: " + piece.sheet);
                    int cell = piece.key == "prepCounter" ? 2 : FacingCamera;
                    face.SetPixels(sheet.GetPixels(cell * w + cut, 0, w - cut, h));
                    if (cut > 0) face.SetPixels(0, 0, 2, h, sheet.GetPixels(cell * w, 0, 2, h));
                    face.Apply();
                    var bytes = face.EncodeToPNG();
                    if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes)) File.WriteAllBytes(path, bytes);
                }
                finally { Object.DestroyImmediate(face); Object.DestroyImmediate(sheet); }
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
        }

        internal static int DressRoom(Transform ground, bool apply)
        {
            // Rehang the schooner above the stovepipe, using its original kit placement.
            var picture = Plan(new EditorKitAssets(), Vector2.zero).Single(s => s.Piece.Name == "picture schooner");
            int edits = Stand(ground, null, new[] { picture }, apply).Count(p => p.change != Change.Unchanged);
            var band = StPetersTavern.LoadBand();
            var (lo, hi) = StPetersTavern.StageBox(band);
            var stage = Picture("stage", "band platform", (lo + hi) * .5f, 86 - ChimneyCutPx / 2, 63, hi.y);
            if (stage)
            {
                var stop = stage.GetComponent<BoxCollider2D>();
                if (!stop || stop.size != hi - lo || stop.offset != (lo + hi) * .5f - (Vector2)stage.localPosition)
                {
                    edits++;
                    if (apply)
                    {
                        stop = Ensure<BoxCollider2D>(stage.gameObject);
                        stop.size = hi - lo;
                        stop.offset = (lo + hi) * .5f - (Vector2)stage.localPosition;
                    }
                }
            }
            foreach (string name in StPetersTavern.StageStoolNames)
            {
                var seat = ground.Find(name);
                if (!seat) { if (apply) throw new Refusal(name); continue; }
                Replace(seat);
                Picture("stageChair", name + " chair", (Vector2)seat.localPosition + Vector2.up * band.StageLift,
                        10, 27, seat.localPosition.y + OverRankMetres);
            }
            var board = Picture("musicBoard", "music tonight", new Vector2(hi.x - .68f, hi.y + 3.24f * IsoGround.HeightScale),
                                18, 12, hi.y - OverRankMetres);
            var lamps = new SerializedObject(ground.GetComponentInParent<TavernLamps>(true));
            Reference("_band", band);
            if (board) Reference("_musicBoard", board.gameObject);
            if (apply) lamps.ApplyModifiedPropertiesWithoutUndo();

            // Keep the existing fixture, its interaction id and the walking clearances.
            // The slimmer counter faces across the room on the old bench's north/south axis.
            var bench = ground.Find("workbench");
            Replace(bench);
            Picture("prepCounter", "prep counter", bench.localPosition, 21, 36, bench.localPosition.y);
            var shelf = ground.Find("tool shelf");
            Replace(shelf);
            Picture("storesShelf", "kitchen stores", (Vector2)shelf.localPosition + Vector2.left * .18f,
                    26, 63, shelf.localPosition.y);
            var stove = ground.Find(StPetersTavern.StoveName);
            foreach (var sr in stove.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.forceRenderingOff || !sr.enabled) continue;
                edits++;
                if (apply) sr.enabled = false;
            }
            var at = StPetersTavern.StoveOffset + Vector2.right * .13f;
            var range = Picture("kitchenRange", "kitchen range", at, 21, 70, at.y);
            // The kit's x points to the cook's left, y out into the room.
            Vector2 Top(float x, float y) => at + new Vector2(-x, .82f * IsoGround.HeightScale - y * IsoGround.GroundDepthScale);
            var pot = Picture("cookPot", "chowder pot", Top(-.27f, .04f), 7, 9, at.y - OverRankMetres);
            Picture("kettle", "kettle", Top(.27f, -.02f), 5, 8, at.y - OverRankMetres);
            if (pot && !pot.GetComponent<ChimneySmoke>())
            {
                edits++;
                if (apply)
                {
                    var steam = new SerializedObject(pot.gameObject.AddComponent<ChimneySmoke>());
                    steam.FindProperty("_chimneyOffset").vector2Value = Top(-.27f, .04f) +
                        Vector2.up * (.2f * IsoGround.HeightScale) - (Vector2)pot.localPosition;
                    var config = steam.FindProperty("_config");
                    config.FindPropertyRelative("MaxPuffs").intValue = 5;
                    config.FindPropertyRelative("Lifetime").floatValue = 1.1f;
                    config.FindPropertyRelative("StartSize").floatValue = .12f;
                    config.FindPropertyRelative("RiseSpeed").floatValue = .55f;
                    config.FindPropertyRelative("WindResponse").floatValue = 0f;
                    config.FindPropertyRelative("SwayAmp").floatValue = .025f;
                    config.FindPropertyRelative("Color").colorValue = Color.white;
                    steam.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            if (range && !range.Find("oven glow"))
            {
                edits++;
                if (apply)
                {
                    var glow = new GameObject("oven glow");
                    glow.transform.SetParent(range, false);
                    glow.transform.localPosition = at + new Vector2(.2f, -.2f) - (Vector2)range.localPosition;
                    var light = glow.AddComponent<SceneLight>();
                    light.Indoor = true;
                    light.PoolFlickers = true;
                    light.LampHeightMeters = .36f;
                    var preset = glow.AddComponent<PreconfiguredLight>();
                    preset.Preset = LightPresets.Kind.Lantern;
                    preset.ReachOverrideMetres = 1.1f;
                    var settings = new SerializedObject(preset);
                    settings.FindProperty("_poolOnly").boolValue = true;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            return edits;

            void Reference(string field, Object target)
            {
                var property = lamps.FindProperty(field);
                if (property.objectReferenceValue == target) return;
                edits++;
                if (apply) property.objectReferenceValue = target;
            }

            void Replace(Transform old)
            {
                var renderer = old.GetComponent<SpriteRenderer>();
                if (!renderer.enabled) return;
                edits++;
                if (apply) renderer.enabled = false;
            }

            Transform Picture(string key, string name, Vector2 foot, int px, int py, float sortY)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoomArt + key + ".png");
                if (!sprite) throw new Refusal("Missing tavern art: " + key);
                Vector2 centre = foot + (sprite.pivot - new Vector2(px, sprite.rect.height - py)) / sprite.pixelsPerUnit;
                var at = ground.Find(name);
                if (at && at.GetComponent<SpriteRenderer>().sprite == sprite &&
                    ((Vector2)at.localPosition - centre).sqrMagnitude < 1e-8f &&
                    Mathf.Abs(at.GetComponent<YSortSprite>().SortPivotYOffset - (sortY - centre.y)) < 1e-4f) return at;
                edits++;
                if (!apply) return at;
                if (!at)
                {
                    at = new GameObject(name).transform;
                    at.SetParent(ground, false);
                }
                at.localPosition = centre;
                Ensure<SpriteRenderer>(at.gameObject).sprite = sprite;
                Ensure<YSortSprite>(at.gameObject).SortPivotYOffset = sortY - centre.y;
                return at;
            }
        }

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
        public static int StandInBuild(Transform ground, Transform upper, Vector2 lift)
        {
            Tidy(ground, upper, lift, apply: true);
            return Stand(ground, upper, Plan(new EditorKitAssets(), lift), apply: true).Count;
        }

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
                Vector2 lift = StPetersTavern.UpperLift(interior);
                List<Stood> plan = Plan(new EditorKitAssets(), lift);
                string clear = CheckClearances(plan);
                var tidy = Tidy(ground, upper, lift, apply);
                var stood = Stand(ground, upper, plan, apply);
                int tidied = tidy.Count(x => x.change != OwnChange.Unchanged);
                int written = stood.Count(x => x.change != Change.Unchanged) + tidied;
                var log = new StringBuilder();
                log.Append($"{LogPrefix} {StepName} {(apply ? "applied" : "dry run")}: {written - tidied} of {stood.Count} piece(s) " +
                           $"to write, {tidied} of the tavern's own to take out or move; {clear}\n");
                foreach (var (name, change) in tidy)
                    log.Append($"{LogPrefix}   {change,-9} the tavern's own {name}\n");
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

        /// <summary>Batch: <see cref="ApplyBatch"/>, then the tavern's own scene step (dry run, then applied), so
        /// the seats the booth now holds are laid where the villagers' days send them.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernKit.ApplyWithSeatsBatch</c></summary>
        public static void ApplyWithSeatsBatch() => Batch(true, seats: true);

        static void Batch(bool apply, bool seats = false)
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
                if (seats)
                {
                    AssetDatabase.Refresh();
                    StPetersTavern.Run(false);
                    StPetersTavern.Run(true);
                    AssetDatabase.SaveAssets();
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

        /// <summary>How far below the player's pivot his foot circle is (PersistentCoreBuilder's foot collider, and
        /// StairLandingTests'): a piece must clear his FEET where a stair sets him down, not only his pivot.</summary>
        public const float WalkerFootBelowPivotMetres = 0.7f;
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
                    // a booth's own benches are inside its footprint; the sitter is on them, not in its way
                    if (s.Piece.Seats.Contains(what)) continue;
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
