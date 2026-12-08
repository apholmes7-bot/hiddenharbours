#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>THE HOUSES FOR SALE GET THEIR YARDS.</b> Each of Nine Mile Creek's three houses for sale
    /// (<see cref="NmcSaleHouses"/>) is dressed from its <see cref="HouseYardDef"/> (one asset per house in
    /// <see cref="Folder"/>): its fence or hedge from the yard kit with the blocking wall behind it, its beds and
    /// planters from the same kit, and a plank walk from the front step to the nearest lane laid from St Peters'
    /// light-piece kit. All of it goes under the prefab's outside root, so the yard travels with the house.
    ///
    /// <para>The region scene is touched only by named clearing steps (<see cref="ClearPlanners"/>, run with the
    /// buildings patch): the tufts under each walk and bed are struck, and the trees and shrubs standing on a run,
    /// a walk, a bed or one of the yard's own clear rectangles are retired. The grass of the yard is kept.</para>
    /// </summary>
    public static class NmcSaleHouseYards
    {
        public const string Folder = "Assets/_Project/Data/Regions/NineMileCreek/Yards";
        /// <summary>The yard's root under the prefab's outside root, and its three groups.</summary>
        public const string RootName = "Yard", FenceName = "Fence", DressingName = "Dressing", WalksName = "Walks";
        public const string BoundaryName = YardDressing.BoundaryChildName;
        /// <summary>How far either side of a walk the meadow steps off (metres): the planks' half width and a hand.</summary>
        public const float MeadowClearMetres = 0.6f;
        /// <summary>How far either side of a run or a walk trees and shrubs step off (metres).</summary>
        public const float PlantingClearMetres = 0.75f;
        /// <summary>Beyond a bed's footprint radius, the ground the meadow and planting step off (metres).</summary>
        public const float BedClearMetres = 0.3f;
        /// <summary>How far about a ground patch's middle the meadow steps off (metres): a one-metre gravel tile.</summary>
        public const float PatchClearMetres = 0.6f;
        /// <summary>A ground patch lies one order under the decor band's floor, so the planks lie on it.</summary>
        public const int PatchSortingOrder = SortingBands.DecorFloor - 1;
        /// <summary>The roots the clearing steps retire planting from: the creek's planter's four.</summary>
        public static readonly string[] PlantingRoots = { "CreekHedgerows", "CreekTrees", "CreekUnderstorey", "CreekMarsh" };

        // ---- the data ---------------------------------------------------------------------------------

        public static List<HouseYardDef> All() =>
            AssetDatabase.FindAssets("t:" + nameof(HouseYardDef), new[] { Folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<HouseYardDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null)
                .OrderBy(d => d.Id, StringComparer.Ordinal)
                .ToList();

        /// <summary>The yard of the building with this prefab name, or null.</summary>
        public static HouseYardDef For(string buildingName) => All().SingleOrDefault(d => d.BuildingName == buildingName);

        public static PropPieceKitDef WalkKit(HouseYardDef def) =>
            AssetDatabase.FindAssets("t:" + nameof(PropPieceKitDef))
                .Select(g => AssetDatabase.LoadAssetAtPath<PropPieceKitDef>(AssetDatabase.GUIDToAssetPath(g)))
                .SingleOrDefault(k => k != null && k.Id == def.WalkKitId)
            ?? throw new Refusal($"{def.Id}: no prop-piece kit {def.WalkKitId}.");

        // ---- the fence, pure ------------------------------------------------------------------------------

        /// <summary>One piece of a yard's fence: which kit piece, where (metres from the building's ground point),
        /// and which baked cell it shows.</summary>
        public readonly struct FencePiece
        {
            public readonly string Key;
            public readonly YardKit.Role Role;
            public readonly Vector2 At;
            public readonly int Facing;
            public readonly float OutwardBearing;

            public FencePiece(string key, YardKit.Role role, Vector2 at, int facing, float outwardBearing)
            {
                Key = key; Role = role; At = at; Facing = facing; OutwardBearing = outwardBearing;
            }
        }

        /// <summary>A yard as the yard tools' own shape: its outline is what decides which way is out.</summary>
        public static Yard AsYard(HouseYardDef def) =>
            new Yard(def.Id, Vector2.zero, 0f, new GroundPolygon(def.Outline), def.Fence, null, def.Why);

        /// <summary>
        /// The fence's pieces, pure: each run's segments tiled with ⌈L/w⌉ panels (a diagonal cell counted on the
        /// ground, as <see cref="YardDressing"/> tiles a village yard), a post at every vertex of a style with posts,
        /// and a leaf at every gate of a style with one. A segment shorter than one panel is counted, not drawn.
        /// </summary>
        public static List<FencePiece> PlanFence(HouseYardDef def, YardKit.Contract contract, List<string> missing, out int offcuts)
        {
            offcuts = 0;
            var pieces = new List<FencePiece>();
            YardDressing.Style style = YardDressing.StyleFor(def.Fence);
            if (!style.Builds) return pieces;
            YardKit.Entry panel = contract?.Find(style.PanelKey);
            if (panel == null || panel.footprintWidthMetres <= 0f) { missing.Add(style.PanelKey); return pieces; }
            YardKit.Entry post = string.IsNullOrEmpty(style.PostKey) ? null : contract.Find(style.PostKey);
            if (post == null && !string.IsNullOrEmpty(style.PostKey)) missing.Add(style.PostKey);
            YardKit.Entry gate = string.IsNullOrEmpty(style.GateKey) ? null : contract.Find(style.GateKey);
            if (gate == null && !string.IsNullOrEmpty(style.GateKey) && def.Gates.Length > 0) missing.Add(style.GateKey);
            Yard yard = AsYard(def);

            foreach (HouseYardRun run in def.FenceRuns)
            {
                Vector2[] p = run.Path;
                for (int s = 0; s + 1 < p.Length; s++)
                {
                    Vector2 a = p[s], b = p[s + 1], along = b - a;
                    float length = along.magnitude;
                    if (length <= 1e-4f) continue;
                    float bearing = YardCatalog.BearingOf(YardDressing.OutwardOf(yard, a, b));
                    int facing = YardCatalog.FacingFor(contract, bearing);
                    float tiled = YardDressing.IsDiagonalCell(contract, facing) ? IsoGround.ToGround(along).magnitude : length;
                    if (tiled < panel.footprintWidthMetres - 1e-4f) { offcuts++; continue; }
                    int count = Mathf.CeilToInt(tiled / panel.footprintWidthMetres - 1e-4f);
                    for (int i = 0; i < count; i++)
                        pieces.Add(new FencePiece(panel.key, YardKit.Role.Panel, a + along * ((i + 0.5f) / count), facing, bearing));
                }
                if (post == null) continue;
                for (int v = 0; v < p.Length; v++)
                {
                    Vector2 outward = Vector2.zero;
                    if (v > 0) outward += YardDressing.OutwardOf(yard, p[v - 1], p[v]);
                    if (v + 1 < p.Length) outward += YardDressing.OutwardOf(yard, p[v], p[v + 1]);
                    float bearing = YardCatalog.BearingOf(outward);
                    pieces.Add(new FencePiece(post.key, YardKit.Role.Post, p[v], YardCatalog.FacingFor(contract, bearing), bearing));
                }
            }

            if (gate != null)
                foreach (Vector2 g in def.Gates)
                {
                    if (!NearestRunSegment(def, g, out Vector2 a, out Vector2 b)) continue;
                    float bearing = YardCatalog.BearingOf(YardDressing.OutwardOf(yard, a, b));
                    pieces.Add(new FencePiece(gate.key, YardKit.Role.Gate, g, YardCatalog.FacingFor(contract, bearing), bearing));
                }
            return pieces;
        }

        /// <summary>The run segment nearest a point (a gate takes the facing of the line it stands in).</summary>
        public static bool NearestRunSegment(HouseYardDef def, Vector2 at, out Vector2 a, out Vector2 b)
        {
            a = b = Vector2.zero;
            float best = float.MaxValue;
            foreach (HouseYardRun run in def.FenceRuns)
                for (int s = 0; s + 1 < run.Path.Length; s++)
                {
                    float d = DistanceToSegment(at, run.Path[s], run.Path[s + 1]);
                    if (d >= best) continue;
                    best = d; a = run.Path[s]; b = run.Path[s + 1];
                }
            return best < float.MaxValue;
        }

        /// <summary>The fence runs as blocking lines, metres from the building's ground point.</summary>
        public static List<Vector2[]> BlockingRuns(HouseYardDef def) =>
            def.Fence == YardFence.None ? new List<Vector2[]>() : def.FenceRuns.Select(r => (Vector2[])r.Path.Clone()).ToList();

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-12f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        // ---- the walk, pure -------------------------------------------------------------------------------

        /// <summary>One plank of a walk: its picture's def, where (metres from the building's ground point), its flips.</summary>
        public readonly struct WalkPart
        {
            public readonly string Name;
            public readonly PropPieceDef Def;
            public readonly Sprite Sprite;
            public readonly Vector2 At;
            public readonly bool FlipX, FlipY;

            public WalkPart(string name, PropPieceDef def, Sprite sprite, Vector2 at, bool flipX, bool flipY)
            {
                Name = name; Def = def; Sprite = sprite; At = at; FlipX = flipX; FlipY = flipY;
            }
        }

        /// <summary>A walk laid as the St Peters plank runs are (<see cref="PropRunLayout.Walk"/>): pieces end to end,
        /// a bend where it turns, an end piece at each end facing out. A walk with a step spacing is laid as stepping
        /// planks instead (<see cref="PropRunLayout.Stepped"/>): single main pieces with the grass between them.</summary>
        public static List<WalkPart> LayWalk(HouseYardWalk walk, PropPieceKitEntry e)
        {
            if (e?.Main == null || !e.Main.IsFloor) throw new Refusal($"{walk.Id}: the walk piece is not a floor run.");
            PropRunLayout.Layout layout;
            if (walk.StepEveryMetres > 0f)
            {
                if (walk.StepEveryMetres <= e.Main.PlanLengthMetres)
                    throw new Refusal($"{walk.Id}: a step of {walk.StepEveryMetres} m leaves no grass between {e.Main.PlanLengthMetres} m pieces.");
                layout = PropRunLayout.Stepped(walk.Path, walk.StepEveryMetres);
            }
            else
            {
                var runs = new List<Vector2[]>();
                for (int i = 0; i + 1 < walk.Path.Length; i++) runs.Add(new[] { walk.Path[i], walk.Path[i + 1] });
                layout = PropRunLayout.Walk(runs, e.Main.PlanLengthMetres, e.End != null ? e.End.PlanLengthMetres : 0f,
                                            e.CornerTurnDegrees, e.Bend != null, e.End != null);
            }
            var parts = new List<WalkPart>();
            int index = 0;
            foreach (PropRunLayout.Part part in layout.Parts)
            {
                PropPieceDef def = part.Role switch
                {
                    PropRunLayout.Role.Bay => e.Main,
                    PropRunLayout.Role.End => e.End,
                    PropRunLayout.Role.Bend => e.Bend,
                    _ => null,
                };
                if (def == null || def.Sprites == null || def.Sprites.Length == 0)
                    throw new Refusal($"{walk.Id}: the walk piece has no {part.Role} picture.");
                bool oriented = def.IsFloor && part.Role == PropRunLayout.Role.End;
                int i = PropRunLayout.PictureFor(part.Direction, def.DirectionStepDegrees, def.Sprites.Length, oriented,
                                                 out bool flipX, out bool flipY);
                Sprite sprite = def.Sprites[i] ?? throw new Refusal($"{walk.Id}: '{def.Id}' has no picture {i}.");
                parts.Add(new WalkPart($"{walk.Id}#{index++:00}", def, sprite, Snap(part.At), flipX, flipY));
            }
            return parts;
        }

        /// <summary>A point on the 32-to-the-metre grid, so no plank sits between pixels.</summary>
        public static Vector2 Snap(Vector2 p) => new Vector2(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f);

        // ---- the ground the yard takes, pure --------------------------------------------------------------

        /// <summary>Is this point (metres from the building's ground point) under a walk or a bed, where no tuft grows?</summary>
        public static bool TakesMeadow(HouseYardDef def, YardKit.Contract contract, Vector2 p)
        {
            foreach (HouseYardWalk w in def.Walks)
                for (int s = 0; s + 1 < w.Path.Length; s++)
                    if (DistanceToSegment(p, w.Path[s], w.Path[s + 1]) <= MeadowClearMetres) return true;
            foreach (HouseYardPatch patch in def.Patches)
                if ((p - patch.At).magnitude <= PatchClearMetres) return true;
            return UnderABed(def, contract, p);
        }

        /// <summary>Is this point on a run, a walk, a bed or a clear rectangle, where no tree or shrub stands?</summary>
        public static bool TakesPlanting(HouseYardDef def, YardKit.Contract contract, Vector2 p)
        {
            foreach (HouseYardWalk w in def.Walks)
                for (int s = 0; s + 1 < w.Path.Length; s++)
                    if (DistanceToSegment(p, w.Path[s], w.Path[s + 1]) <= PlantingClearMetres) return true;
            foreach (HouseYardRun r in def.FenceRuns)
                for (int s = 0; s + 1 < r.Path.Length; s++)
                    if (DistanceToSegment(p, r.Path[s], r.Path[s + 1]) <= PlantingClearMetres) return true;
            foreach (Rect c in def.ClearPlanting) if (c.Contains(p)) return true;
            return UnderABed(def, contract, p);
        }

        static bool UnderABed(HouseYardDef def, YardKit.Contract contract, Vector2 p)
        {
            foreach (HouseYardPiece piece in def.Dressing)
            {
                float r = YardCatalog.FootprintRadiusMetres(YardCatalog.Find(contract, piece.Kind)) + BedClearMetres;
                if ((p - piece.At).magnitude <= r) return true;
            }
            return false;
        }

        /// <summary>Everything the yard draws or clears, as a box about the building's ground point.</summary>
        public static Rect Bounds(HouseYardDef def, float grow)
        {
            IEnumerable<Vector2> pts = def.Outline
                .Concat(def.FenceRuns.SelectMany(r => r.Path))
                .Concat(def.Walks.SelectMany(w => w.Path))
                .Concat(def.Dressing.Select(d => d.At))
                .Concat(def.Patches.Select(d => d.At))
                .Concat(def.ClearPlanting.SelectMany(c => new[] { c.min, c.max }));
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = -lo;
            foreach (Vector2 q in pts) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            return Rect.MinMaxRect(lo.x - grow, lo.y - grow, hi.x + grow, hi.y + grow);
        }

        /// <summary>
        /// The named steps that clear the region scene for a house's yard: the meadow off its walks and beds, the
        /// planting off its runs, walks, beds and clear rectangles. Empty for a building with no yard. Each is a
        /// pure function of the scene, and a second plan over its own output changes nothing.
        /// </summary>
        public static IEnumerable<Func<SceneYaml, LayerPatch>> ClearPlanners(NmcBuildingShells.Shell s)
        {
            HouseYardDef def = For(s.Name);
            if (def == null) yield break;
            YardKit.Contract contract = YardKit.Load() ?? throw new Refusal("no yard kit contract: bake the yard kit.");
            string step = StepOf(s);
            Vector2 at = s.Centre;
            Rect bounds = Bounds(def, PlantingClearMetres + 2f);
            bounds.position += at;
            string why = "in " + def.Id;
            yield return scene => NineMileCreekGroundSteps.PadMeadow(scene, bounds, p => TakesMeadow(def, contract, p - at), step);
            foreach (string root in PlantingRoots)
                yield return scene => NineMileCreekGroundSteps.PadPlanting(scene, root, p => TakesPlanting(def, contract, p - at), step, why);
        }

        public static string StepOf(NmcBuildingShells.Shell s) => s.Step + "-yard";

        // ---- the prefab -----------------------------------------------------------------------------------

        /// <summary>
        /// Dress the yard under <paramref name="outside"/> (the prefab's outside root), replacing whatever yard it
        /// had. Points are metres from the building's ground point, so the yard's root undoes the outside root's
        /// own offset.
        /// </summary>
        public static string Dress(Transform outside, HouseYardDef def)
        {
            List<string> problems = def.Problems();
            if (problems.Count > 0) throw new Refusal(string.Join("\n", problems));
            Transform old = outside.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject, true);
            Transform root = NewChild(outside, RootName);
            root.localPosition = -outside.localPosition;

            YardKit.Contract contract = YardKit.Load() ?? throw new Refusal("no yard kit contract: bake the yard kit.");
            if (!YardCatalog.HasMeasuredBearings(contract)) throw new Refusal("the yard kit carries no measured facings; re-bake it.");

            // the fence or hedge, and its wall
            var missing = new List<string>();
            List<FencePiece> fence = PlanFence(def, contract, missing, out int offcuts);
            if (missing.Count > 0) throw new Refusal($"{def.Id}: the yard kit lacks {string.Join(", ", missing)}.");
            if (offcuts > 0) throw new Refusal($"{def.Id}: {offcuts} fence segment(s) shorter than one panel.");
            Transform fenceRoot = NewChild(root, FenceName);
            int n = 0;
            foreach (FencePiece piece in fence)
            {
                Sprite sprite = YardCatalog.LoadFacing(YardCatalog.Find(contract, piece.Key), piece.Facing)
                                ?? throw new Refusal($"{def.Id}: no picture for {piece.Key} d{piece.Facing}.");
                Transform t = NewChild(fenceRoot, $"{piece.Key}_{n++:000}");
                t.localPosition = Snap(piece.At);
                YardCatalog.Configure(t.gameObject, YardCatalog.Find(contract, piece.Key), sprite);
            }
            List<Vector2[]> runs = BlockingRuns(def);
            if (runs.Count > 0)
            {
                Transform wall = NewChild(fenceRoot, BoundaryName);
                Vector2 middle = runs.SelectMany(r => r).Aggregate(Vector2.zero, (sum, q) => sum + q) / runs.Sum(r => r.Length);
                wall.localPosition = middle;
                var boundary = wall.gameObject.AddComponent<PropertyBoundary>();
                boundary.Configure(runs.Select(r => (IReadOnlyList<Vector2>)r.Select(q => (Vector2)root.TransformPoint(q)).ToArray()),
                                   YardPlan.FenceThicknessMetres, $"{def.Id}: {def.Fence} — {def.Why}");
            }

            // the beds and planters
            Transform dressing = NewChild(root, DressingName);
            foreach (HouseYardPiece piece in def.Dressing)
            {
                YardCatalog.Placement placement = YardCatalog.Find(contract, piece.Kind);
                if (!placement.IsValid) throw new Refusal($"{def.Id}: the yard kit has no {piece.Kind}.");
                int facing = YardCatalog.FacingFor(contract, piece.FacesDegrees);
                Sprite sprite = YardCatalog.LoadFacing(placement, facing)
                                ?? throw new Refusal($"{def.Id}: no picture for {piece.Kind} d{facing}.");
                Transform t = NewChild(dressing, piece.Id);
                t.localPosition = Snap(piece.At);
                YardCatalog.Configure(t.gameObject, placement, sprite);
            }

            // the walks, on the floor under everything that stands, and the ground patches under the walks
            Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(NmcBuildingArt.VillagePropsMaterialGuid));
            Transform walks = NewChild(root, WalksName);
            foreach (HouseYardPatch patch in def.Patches)
            {
                Sprite sprite = PatchPicture(patch) ?? throw new Refusal($"{def.Id}: no picture '{patch.Picture}' on {patch.Sheet}.");
                Transform t = NewChild(walks, patch.Id);
                t.localPosition = Snap(patch.At);
                var r = t.gameObject.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.sortingOrder = PatchSortingOrder;
                if (material != null) r.sharedMaterial = material;
            }
            int planks = 0;
            if (def.Walks.Length > 0)
            {
                PropPieceKitEntry e = WalkKit(def).EntryFor(def.WalkPiece) ?? throw new Refusal($"{def.Id}: the kit has no '{def.WalkPiece}'.");
                foreach (HouseYardWalk walk in def.Walks)
                foreach (WalkPart part in LayWalk(walk, e))
                {
                    Transform t = NewChild(walks, part.Name);
                    t.localPosition = part.At;
                    var r = t.gameObject.AddComponent<SpriteRenderer>();
                    r.sprite = part.Sprite;
                    r.flipX = part.FlipX;
                    r.flipY = part.FlipY;
                    r.sortingOrder = SortingBands.DecorFloor;
                    if (material != null) r.sharedMaterial = material;
                    planks++;
                }
            }
            return $"{def.Id}: {fence.Count} fence piece(s), {def.Dressing.Length} bed(s) and planter(s), {planks} plank(s), " +
                   $"{def.Patches.Length} ground patch(es)";
        }

        /// <summary>A patch's picture: the named sprite on its sheet, or null.</summary>
        public static Sprite PatchPicture(HouseYardPatch patch) =>
            AssetDatabase.LoadAllAssetsAtPath(patch.Sheet).OfType<Sprite>().FirstOrDefault(s => s.name == patch.Picture);

        static Transform NewChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
#endif
