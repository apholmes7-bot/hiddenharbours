#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using UnityEngine.SceneManagement;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    public static partial class StPetersLayerRefresh
    {
        /// <summary>The dry run of <see cref="ApplyYardBoundaries"/>, for <c>-executeMethod</c>: it logs what
        /// the step would write and leaves the scene alone.</summary>
        public static void PreviewYardBoundaries() => YardBoundariesStep(false);

        /// <summary>Restand every yard fence and its walls, and nothing else in the scene.</summary>
        public static void ApplyYardBoundaries() => YardBoundariesStep(true);

        static void YardBoundariesStep(bool write)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).path == ScenePath) throw new Refusal("Close St Peters first");
            string before = File.ReadAllText(ScenePath);
            var source = SceneYaml.Parse(before);
            // The washing line and basket are in the generated grounds prefab.
            // StandSquare emits that prefab. No square scene edits belong to this refresh.
            if (!StandSquare(source, new HallSquarePlan()).IsEmpty)
                throw new Refusal("Hall Square needs a separate update");
            string next = RefreshYards(source).Render();
            if (RefreshYards(SceneYaml.Parse(next)).Render() != next)
                throw new Refusal("Yard boundaries changed on the second run");
            if (File.ReadAllText(ScenePath) != before) throw new Refusal("St Peters changed during the patch");
            if (write && next != before) File.WriteAllText(ScenePath, next, new UTF8Encoding(false));
            Debug.Log($"Yard boundaries {(write ? "applied" : "dry run")}: changed={next != before}, " +
                      $"{Encoding.UTF8.GetByteCount(before)} to {Encoding.UTF8.GetByteCount(next)} bytes");
        }

        static SceneYaml RefreshYards(SceneYaml scene)
        {
            var assets = new EditorVillageBoundaryAssets();
            var yard = StPetersYards.Require(StPetersYards.GinnyPlotYard);
            var ginny = new VillageYard { Yard = yard, Plan = YardDressing.PlanOne(yard, YardKit.Load()) };
            scene = YardBoundaries(scene, new[] { ginny }, assets, "GinnyPlotYard").Apply(scene);
            scene = VillageYardBoundaries(scene, ReadVillageYards(), assets).Apply(scene);
            return HomesteadYardBoundaries(scene, ReadHomesteadYards(), assets).Apply(scene);
        }

        public sealed class VillageYard
        {
            public Yard Yard;
            public YardDressing.BoundaryPlan Plan;
        }

        public interface IVillageBoundaryAssets
        {
            SpriteRef SpriteFor(YardDressing.PlannedPiece piece);
            ObjRef Material { get; }
            ScriptRef ScriptFor(Type type);
        }

        public sealed class EditorVillageBoundaryAssets : IVillageBoundaryAssets
        {
            readonly YardKit.Contract _kit = YardKit.Load();
            readonly EditorVillageLightAssets _common = new EditorVillageLightAssets();
            public ObjRef Material => _common.Material;
            public ScriptRef ScriptFor(Type type) => _common.ScriptFor(type);
            public SpriteRef SpriteFor(YardDressing.PlannedPiece piece)
            {
                var sprite = YardCatalog.LoadFacing(YardCatalog.Find(_kit, piece.Key), piece.Facing);
                if (sprite == null) throw new Refusal("Missing yard boundary cell: " + piece.Key + "/" + piece.Facing);
                return EditorShoreRockSprites.RefOf(sprite);
            }
        }

        public static VillageYard[] ReadVillageYards()
        {
            var kit = YardKit.Load();
            if (!YardCatalog.HasMeasuredBearings(kit)) throw new Refusal("Yard boundary bearings are not baked.");
            return StPetersYards.Yards.Where(y => StPetersVillageYards.TryKey(y.Name, out _) && !HomesteadYardNames.Contains(y.Name))
                .Select(y => new VillageYard { Yard = y, Plan = YardDressing.PlanOne(y, kit) }).ToArray();
        }

        /// <summary>The two homesteads east of the green whose yards the table builds in code rather than
        /// from a YardDef: the red saltbox and the white farmhouse.</summary>
        public static readonly string[] HomesteadYardNames = { StPetersYards.RedSaltboxYard, StPetersYards.WhiteFarmhouseYard };

        public static VillageYard[] ReadHomesteadYards()
        {
            var kit = YardKit.Load();
            if (!YardCatalog.HasMeasuredBearings(kit)) throw new Refusal("Yard boundary bearings are not baked.");
            return StPetersYards.Yards.Where(y => HomesteadYardNames.Contains(y.Name))
                .Select(y => new VillageYard { Yard = y, Plan = YardDressing.PlanOne(y, kit) }).ToArray();
        }

        /// <summary>The homestead yards' boundaries, re-placed in the scene the same way the five active
        /// yards are, so their fences follow the table instead of the old full build.</summary>
        public static LayerPatch HomesteadYardBoundaries(SceneYaml scene, IReadOnlyList<VillageYard> rows, IVillageBoundaryAssets assets)
        {
            if (!rows.Select(r => r.Yard.Name).OrderBy(s => s, StringComparer.Ordinal).SequenceEqual(
                HomesteadYardNames.OrderBy(s => s, StringComparer.Ordinal)))
                throw new Refusal("Homestead boundary refresh needs exactly the two homestead yards.");
            return YardBoundaries(scene, rows, assets, "HomesteadYards");
        }

        public static LayerPatch VillageYardBoundaries(SceneYaml scene, IReadOnlyList<VillageYard> rows, IVillageBoundaryAssets assets)
        {
            if (!rows.Select(r => r.Yard.Name).OrderBy(s => s, StringComparer.Ordinal).SequenceEqual(
                new[] { "GeneralStore", "HarbourGable", "SageCottage", "School", "WhiteGable" }))
                throw new Refusal("Boundary refresh needs exactly the five active yards.");
            return YardBoundaries(scene, rows, assets, "VillageYards");
        }

        static LayerPatch YardBoundaries(SceneYaml scene, IReadOnlyList<VillageYard> rows, IVillageBoundaryAssets assets, string step)
        {
            var root = scene.RootNamed(YardDressing.RootName);
            var rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, YardDressing.RootName);
            var owned = new HashSet<long>();
            // Each group keeps its place among its siblings, so a refresh in any order leaves the same scene.
            var order = rootTr.FieldRefs("m_Children");
            var standing = new Dictionary<string, long>();
            foreach (var row in rows)
            {
                if (row.Plan.YardName != row.Yard.Name || row.Plan.Fence != row.Yard.Fence ||
                    row.Plan.Fenced != (row.Yard.Fence != YardFence.None) || row.Plan.MissingPieces.Count != 0)
                    throw new Refusal("Incomplete yard boundary plan: " + row.Yard.Name);
                var children = rootTr.FieldRefs("m_Children").Select(scene.Get).Select(t => scene.Get(t.FieldRef("m_GameObject")))
                    .Where(g => g.Field("m_Name") == row.Yard.Name).ToArray();
                if (children.Length > 1) throw new Refusal("Duplicate yard boundary group: " + row.Yard.Name);
                foreach (var child in children)
                {
                    owned.UnionWith(scene.SubtreeOf(child.FileId));
                    standing[row.Yard.Name] = scene.TransformOf(child).FileId;
                }
            }
            var ids = new IdAllocator(scene, owned);
            var wanted = new List<Wanted>();
            foreach (var row in rows.OrderBy(r => r.Yard.Name, StringComparer.Ordinal))
            {
                string name = row.Yard.Name;
                int place = standing.TryGetValue(name, out long old) ? order.IndexOf(old) : -1;
                if (!row.Plan.Fenced)
                {
                    if (place >= 0) order.RemoveAt(place);
                    continue;
                }
                long Next(string part, string type) => ids.Next("VillageYards/" + name + "/" + part + "/" + type);
                long go = Next("", "GameObject"), tr = Next("", "Transform");
                var children = new List<long>();
                int index = 0;
                foreach (var planned in row.Plan.Pieces)
                {
                    var piece = planned;
                    if (planned.Role == YardKit.Role.Gate)
                    {
                        // Swing the leaf inward around its jamb. Keep the opening and the
                        // property boundary at their authored positions in every season.
                        var rad = planned.OutwardBearing * Mathf.Deg2Rad;
                        var inward = new Vector2(-Mathf.Sin(rad), -Mathf.Cos(rad));
                        var hinge = new Vector2(-inward.y, inward.x);
                        var kit = YardKit.Load();
                        float bearing = Mathf.Repeat(planned.OutwardBearing + 90f,360f);
                        var leafCentre = planned.Position + hinge * (row.Yard.GateWidthMetres / 2)
                            + new Vector2(inward.x,inward.y * IsoGround.GroundDepthScale) * (kit.Find(planned.Key).footprintWidthMetres / 2);
                        piece = new YardDressing.PlannedPiece(planned.Key,planned.Role,leafCentre,
                            YardCatalog.FacingFor(kit,bearing),bearing);
                    }
                    string part = piece.Key + "_" + (index++).ToString("000", System.Globalization.CultureInfo.InvariantCulture);
                    var sprite = assets.SpriteFor(piece);
                    if (sprite.Sprite.FileId == 0 || string.IsNullOrEmpty(sprite.Sprite.Guid)) throw new Refusal("Missing yard sprite: " + part);
                    long pg = Next(part, "GameObject"), pt = Next(part, "Transform"), sr = Next(part, "SpriteRenderer"), sort = Next(part, "YSortSprite");
                    children.Add(pt);
                    wanted.Add(Want(GameObjectYaml(pg, part, new[] { pt, sr, sort }), name + "/" + part, "GameObject"));
                    wanted.Add(Want(TransformYaml(pt, pg, piece.Position, new List<long>(), tr), name + "/" + part, "Transform"));
                    int sortOrder = YSortSprite.OrderFor(piece.Position.y, SortingBands.DecorBase, SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
                    wanted.Add(Want(SpriteRendererYaml(sr, pg, assets.Material, sprite, sortOrder), name + "/" + part, "SpriteRenderer"));
                    wanted.Add(Want(MonoBehaviourYaml(sort, pg, assets.ScriptFor(typeof(YSortSprite)), new[]
                    {
                        "  _dynamic: 0", "  _baseOrder: " + F(SortingBands.DecorBase), "  _orderPerUnit: " + F(SortingBands.OrdersPerMetre),
                        "  _minOrder: " + Int(SortingBands.DecorFloor), "  _maxOrder: " + Int(SortingBands.DecorCeiling), "  _pivotYOffset: 0",
                    }), name + "/" + part, "YSortSprite"));
                }
                long bg = Next("Boundary", "GameObject"), bt = Next("Boundary", "Transform"), bc = Next("Boundary", "PropertyBoundary");
                long wg = Next("Walls", "GameObject"), wt = Next("Walls", "Transform");
                Vector2 centre = row.Yard.Polygon.Centre;
                var localRuns = row.Plan.Runs.Where(r => r != null && r.Length >= 2).Select(r => r.Select(p => p - centre).ToArray()).ToArray();
                var fields = new List<string> { localRuns.Length == 0 ? "  _runs: []" : "  _runs:" };
                var colliders = new List<long>();
                foreach (var run in localRuns)
                {
                    fields.Add("  - Points:");
                    foreach (var p in run) fields.Add("    - " + Vec2Yaml(p));
                    for (int i = 0; i + 1 < run.Length; i++)
                    {
                        Vector2 along = run[i + 1] - run[i];
                        float length = along.magnitude;
                        if (length <= .0001f) continue;
                        along /= length;
                        float half = YardPlan.FenceThicknessMetres * .5f;
                        Vector2 side = new Vector2(-along.y, along.x) * half, ext = along * half;
                        var quad = new[] { run[i] - ext + side, run[i + 1] + ext + side, run[i + 1] + ext - side, run[i] - ext - side };
                        long id = Next("Walls/" + colliders.Count, "PolygonCollider2D");
                        colliders.Add(id);
                        wanted.Add(Want(PolygonColliderYaml(id, wg, new[] { quad }), name + "/Walls/" + colliders.Count, "PolygonCollider2D"));
                    }
                }
                fields.Add("  _thicknessMetres: " + F(YardPlan.FenceThicknessMetres));
                string reason = name + ": " + row.Yard.Fence + " fence \u2014 " + row.Yard.Reason;
                fields.Add("  _reason: \"" + reason.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t") + "\"");
                children.Add(bt);
                wanted.Add(Want(GameObjectYaml(bg, "Boundary", new[] { bt, bc }), name + "/Boundary", "GameObject"));
                wanted.Add(Want(TransformYaml(bt, bg, centre, localRuns.Length == 0 ? new List<long>() : new List<long> { wt }, tr), name + "/Boundary", "Transform"));
                wanted.Add(Want(MonoBehaviourYaml(bc, bg, assets.ScriptFor(typeof(PropertyBoundary)), fields), name + "/Boundary", "PropertyBoundary"));
                if (localRuns.Length != 0)
                {
                    wanted.Add(Want(GameObjectYaml(wg, "Walls", new[] { wt }.Concat(colliders).ToArray()), name + "/Walls", "GameObject"));
                    wanted.Add(Want(TransformYaml(wt, wg, Vector2.zero, new List<long>(), bt), name + "/Walls", "Transform"));
                }
                wanted.Add(Want(GameObjectYaml(go, name, new[] { tr }), name, "GameObject"));
                wanted.Add(Want(TransformYaml(tr, go, Vector2.zero, children, rootTr.FileId), name, "Transform"));
                if (place >= 0) order[place] = tr;
                else order.Add(tr);
            }
            var patch = new LayerPatch(step, YardDressing.RootName, root.FileId);
            patch.Edit(rootTr, SetRefList(rootTr.Text, "m_Children", order), "Yards active boundaries");
            var wantedIds = new HashSet<long>(wanted.Select(w => w.FileId));
            foreach (var doc in scene.Docs.Where(d => owned.Contains(d.FileId) && !wantedIds.Contains(d.FileId)))
                patch.Delete(doc, NameOfExisting(scene, doc));
            foreach (var want in wanted)
            {
                var doc = scene.Get(want.FileId);
                if (doc == null) patch.Add(want.Text, want.Name);
                else if (owned.Contains(doc.FileId)) patch.Edit(doc, want.Text, want.Name);
                else throw new Refusal("Yard boundary id belongs to another object: " + want.Name);
            }
            return patch.Seal(scene);
        }
    }
}
#endif
