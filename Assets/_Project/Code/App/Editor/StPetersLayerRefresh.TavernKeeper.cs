#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern's keeper in the scene</b> (owner 2026-12-03: "a new resident", who keeps The Dory &amp;
    /// Lantern and lives over it). Two named steps, the smallest patch that stands him:
    /// <list type="bullet">
    /// <item><see cref="TavernKeeperStep"/>: one villager under <see cref="StPetersInhabitants.RootName"/>, built
    /// the way every walking islander there is (sprite, iso body, Y sort, talk, routine, grass), his routine read
    /// from Data/Routines and his stations and lanes the island's own.</item>
    /// <item><see cref="TavernKeeperRegisterStep"/>: the region's interactor lists him once.</item>
    /// </list>
    /// Nothing else in the scene is touched; a second plan on the patched scene is empty.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string TavernKeeperStep = "TavernKeeper";
        public const string TavernKeeperRegisterStep = "TavernKeeperRegister";
        /// <summary>His GameObject's name: his NpcDef asset's, as every islander's is.</summary>
        public const string TavernKeeperName = "HubertGaudet";
        public const string TavernKeeperNpcPath = "Assets/_Project/Data/NPCs/" + TavernKeeperName + ".asset";
        public const string TavernKeeperRoutinePath = "Assets/_Project/Data/Routines/" + TavernKeeperName + "Routine.asset";
        const string TavernKeeperMaterialGuid = "a97c105638bdf8b4a8650670310a4cd3";
        /// <summary>The way he faces before his first step: the camera, as every islander does.</summary>
        const float TavernKeeperFirstHeading = 180f;

        /// <summary>What the keeper's patch reads from the asset database, behind a seam so a test can plan
        /// it with no editor assets.</summary>
        public interface ITavernKeeperAssets
        {
            ObjRef Asset(string path);
            SpriteRef FirstSpriteOf(string npcPath, out ObjRef visual);
            ScriptRef ScriptFor(Type type);
        }

        /// <summary>The editor's answer: the same lookups the light's keepers are stood with.</summary>
        public sealed class EditorTavernKeeperAssets : ITavernKeeperAssets
        {
            readonly EditorKeeperAssets _keepers = new EditorKeeperAssets();
            public ObjRef Asset(string path) => _keepers.Asset(path);
            public SpriteRef FirstSpriteOf(string npcPath, out ObjRef visual) => _keepers.FirstSpriteOf(npcPath, out visual);
            public ScriptRef ScriptFor(Type type) => _keepers.ScriptFor(type);
        }

        /// <summary>Stand the keeper under the inhabitants' root at <paramref name="at"/> (his door-yard: his
        /// routine walks him from there on the first frame).</summary>
        public static LayerPatch PlanTavernKeeper(SceneYaml scene, Vector2 at, ITavernKeeperAssets assets)
        {
            Doc root = scene.RootNamed(StPetersInhabitants.RootName);
            Doc rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, StPetersInhabitants.RootName);
            var patch = new LayerPatch(TavernKeeperStep, StPetersInhabitants.RootName, root.FileId);

            List<long> children = rootTr.FieldRefs("m_Children");
            Doc existing = null;
            foreach (long c in children)
            {
                Doc tr = scene.Get(c);
                Doc go = tr == null ? null : scene.Get(ObjRef.Parse(tr.Field("m_GameObject")).FileId);
                if (go != null && go.Field("m_Name") == TavernKeeperName) existing = go;
            }
            HashSet<long> owned = existing == null ? new HashSet<long>() : scene.SubtreeOf(existing.FileId);
            var ids = new IdAllocator(scene, owned);
            string key = StPetersInhabitants.RootName + "/" + TavernKeeperName + "/";
            long kg = ids.Next(key + "GameObject"), kt = ids.Next(key + "Transform"), sr = ids.Next(key + "SpriteRenderer");
            long iso = ids.Next(key + "IsoCharacterSprite"), sort = ids.Next(key + "YSortSprite");
            long talk = ids.Next(key + "Interactable"), walk = ids.Next(key + "VillagerRoutine");
            long grass = ids.Next(key + "GrassFootstep");
            if (existing != null && existing.FileId != kg) throw new Refusal($"{TavernKeeperStep}: {TavernKeeperName} has unexpected ids.");

            Doc stationGo = scene.ChildNamed(scene.TransformOf(scene.RootNamed(StPetersRoutines.RootName)), RoutineStations.ObjectName);
            long stations = scene.ComponentsOf(stationGo).Single(d => d.IsScript(typeof(RoutineStations).FullName)).FileId;
            Doc laneGo = scene.ChildNamed(scene.TransformOf(scene.RootNamed(StPetersRoutines.RootName)), RoutineLanes.ObjectName);
            long lanes = scene.ComponentsOf(laneGo).Single(d => d.IsScript(typeof(RoutineLanes).FullName)).FileId;

            SpriteRef cell = assets.FirstSpriteOf(TavernKeeperNpcPath, out ObjRef visual);
            int order = YSortSprite.OrderFor(at.y, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            var none = new List<long>();
            var wanted = new List<Wanted>
            {
                Want(GameObjectYaml(kg, TavernKeeperName, new[] { kt, sr, iso, sort, talk, walk, grass }), TavernKeeperName, "GameObject"),
                Want(TransformYaml(kt, kg, at, none, rootTr.FileId), TavernKeeperName, "Transform"),
                Want(SpriteRendererYaml(sr, kg, new ObjRef(2100000, TavernKeeperMaterialGuid, 2), cell, order), TavernKeeperName, "SpriteRenderer"),
                Want(MonoBehaviourYaml(iso, kg, assets.ScriptFor(typeof(IsoCharacterSprite)), new[]
                {
                    "  _visual: " + visual.Yaml, "  _initialHeadingDegrees: " + F(TavernKeeperFirstHeading),
                    "  _speedSmoothingSeconds: 0.08", "  _headingMinSpeed: 0.05",
                }), TavernKeeperName, "IsoCharacterSprite"),
                Want(MonoBehaviourYaml(sort, kg, assets.ScriptFor(typeof(YSortSprite)), new[]
                {
                    "  _dynamic: 1", "  _baseOrder: " + F(SortingBands.DecorBase),
                    "  _orderPerUnit: " + F(SortingBands.OrdersPerMetre), "  _minOrder: " + Int(SortingBands.DecorFloor),
                    "  _maxOrder: " + Int(SortingBands.DecorCeiling), "  _pivotYOffset: 0",
                }), TavernKeeperName, "YSortSprite"),
                Want(MonoBehaviourYaml(talk, kg, assets.ScriptFor(typeof(Interactable)), new[]
                {
                    "  _npc: " + assets.Asset(TavernKeeperNpcPath).Yaml, "  _bubbleAnchor: {fileID: 0}", "  _kind: 0",
                    "  _speaker: ", "  _conversationId: ", "  _completionFlag: ",
                }), TavernKeeperName, "Interactable"),
                Want(MonoBehaviourYaml(walk, kg, assets.ScriptFor(typeof(VillagerRoutine)), new[]
                {
                    "  _routine: " + assets.Asset(TavernKeeperRoutinePath).Yaml,
                    $"  _stations: {{fileID: {Id(stations)}}}", $"  _lanes: {{fileID: {Id(lanes)}}}",
                    $"  _renderer: {{fileID: {Id(sr)}}}",
                }), TavernKeeperName, "VillagerRoutine"),
                // The same trail every walking islander leaves, at the ambient rank below the player's.
                Want(MonoBehaviourYaml(grass, kg, assets.ScriptFor(typeof(GrassFootstep)), new[]
                {
                    "  _source: {fileID: 0}", "  _priority: 0", "  _moveSpeedForFull: 1.2", "  _moveSmoothing: 0.12",
                    "  _trailLifetime: 1.2", "  _pointSpacing: 0.25", "  _resetOnDisable: 1",
                }), TavernKeeperName, "GrassFootstep"),
            };

            var desired = new HashSet<long>(wanted.Select(w => w.FileId));
            foreach (Doc doc in scene.Docs.Where(d => owned.Contains(d.FileId) && !desired.Contains(d.FileId)))
                patch.Delete(doc, NameOfExisting(scene, doc));
            foreach (Wanted want in wanted)
            {
                Doc doc = scene.Get(want.FileId);
                if (doc == null) patch.Add(want.Text, want.Name);
                else patch.Edit(doc, want.Text, want.Name);
            }
            if (!children.Contains(kt))
                patch.Edit(rootTr, SetRefList(rootTr.Text, "m_Children", new List<long>(children) { kt }),
                           StPetersInhabitants.RootName + "/Transform (the keeper joins the islanders)");
            return patch.Seal(scene);
        }

        /// <summary>The keeper's Interactable in the scene.</summary>
        public static long TavernKeeperInteractable(SceneYaml scene)
        {
            Doc rootTr = scene.TransformOf(scene.RootNamed(StPetersInhabitants.RootName));
            Doc go = scene.ChildNamed(rootTr, TavernKeeperName);
            return scene.ComponentsOf(go).Single(d => d.IsScript(typeof(Interactable).FullName)).FileId;
        }

        /// <summary>The region's interactor talks to the keeper: appended to its list once, after those already there.</summary>
        public static LayerPatch RegisterTavernKeeper(SceneYaml scene)
        {
            Doc go = scene.RootNamed(KeepersInteractorName);
            Doc interactor = scene.ComponentsOf(go).Single(d => d.IsScript(typeof(WorldInteractor).FullName));
            var patch = new LayerPatch(TavernKeeperRegisterStep, KeepersInteractorName, go.FileId);
            long keeper = TavernKeeperInteractable(scene);
            if (interactor.FieldRefs("_interactables").Contains(keeper)) return patch.Seal(scene);
            var lines = interactor.Text.Split('\n').ToList();
            int head = lines.FindIndex(l => l == "  _interactables:" || l == "  _interactables: []");
            if (head < 0 || lines.Count(l => l.StartsWith("  _interactables:", StringComparison.Ordinal)) != 1)
                throw new Refusal(TavernKeeperRegisterStep + ": the interactor's list is not one plain block.");
            lines[head] = "  _interactables:";
            int end = head + 1;
            while (end < lines.Count && lines[end].StartsWith("  - ", StringComparison.Ordinal)) end++;
            lines.Insert(end, "  - {fileID: " + Id(keeper) + "}");
            patch.Edit(interactor, string.Join("\n", lines), KeepersInteractorName + "/talks to the tavern keeper");
            return patch.Seal(scene);
        }
    }
}
#endif
