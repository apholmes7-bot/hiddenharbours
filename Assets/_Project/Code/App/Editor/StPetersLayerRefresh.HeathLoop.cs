using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    public static partial class StPetersLayerRefresh
    {
        public const string HeathLoopStep = "HeathLoop", HeathLoopRootName = "StPetersHeathLoop";
        public const string HeathSignPath = "Assets/_Project/Data/Racing/LitSign_heath_loop.asset";
        private const string HeathSignNpcPath = "Assets/_Project/Data/NPCs/HeathLoopSign.asset";

        /// <summary>The loop's sign with its lantern: it puts the loop up, and it is what the player reads there.</summary>
        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Heath Loop")]
        public static void ApplyHeathLoop()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).path == ScenePath) throw new Refusal("Close St Peters first");
            string before = File.ReadAllText(ScenePath);
            string next = HeathLoop(SceneYaml.Parse(before)).Render();
            if (HeathLoop(SceneYaml.Parse(next)).Render() != next) throw new Refusal("The heath loop changed on the second run");
            if (File.ReadAllText(ScenePath) != before) throw new Refusal("St Peters changed during the patch");
            if (next != before) File.WriteAllText(ScenePath, next, new UTF8Encoding(false));
            Debug.Log("Heath loop changed=" + (next != before));
        }

        public static SceneYaml HeathLoop(SceneYaml scene)
        {
            const string name = HeathLoopRootName;
            var loop = AssetDatabase.LoadAssetAtPath<DirtLoopDef>(DirtTrackPaint.LoopPath) ?? throw new Refusal("No loop at " + DirtTrackPaint.LoopPath);
            var sign = AssetDatabase.LoadAssetAtPath<NpcDef>(HeathSignNpcPath) ?? throw new Refusal("No sign at " + HeathSignNpcPath);
            var drawn = AssetDatabase.LoadAssetAtPath<LitSignDef>(HeathSignPath) ?? throw new Refusal("No lit sign at " + HeathSignPath);
            Doc root = scene.Docs.Any(d => d.ClassId == GameObjectClass && d.Field("m_Name") == name) ? scene.RootNamed(name) : null;
            var ids = new IdAllocator(scene, root == null ? new HashSet<long>() : scene.SubtreeOf(root.FileId));
            long go = ids.Next(name + "/GameObject"), tr = ids.Next(name + "/Transform");
            long ground = ids.Next(name + "/DirtLoopGround"), read = ids.Next(name + "/Interactable");
            long picture = ids.Next(name + "/SpriteRenderer"), solid = ids.Next(name + "/PolygonCollider2D"), lantern = ids.Next(name + "/LitSign");
            int order = Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - loop.SignPlace.y * SortingBands.OrdersPerMetre), SortingBands.DecorFloor, SortingBands.DecorCeiling);
            Vector2 half = loop.SignSolid * 0.5f;
            if (root != null && root.FileId != go) throw new Refusal(HeathLoopStep + ": the root has unexpected ids.");
            var scripts = new EditorVillageLightAssets();
            var wanted = new List<Wanted>
            {
                Want(GameObjectYaml(go, name, new[] { tr, picture, solid, lantern, ground, read }), name, "GameObject"),
                Want(TransformYaml(tr, go, loop.SignPlace, new List<long>(), 0), name, "Transform"),
                Want(SpriteRendererYaml(picture, go, new ObjRef(2100000, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(loop.StakeMaterial)), 2), FenderSprite(drawn.DaySprite), order), name, "SpriteRenderer"),
                Want(PolygonColliderYaml(solid, go, new List<Vector2[]> { new[] { -half, new Vector2(half.x, -half.y), half, new Vector2(-half.x, half.y) } }), name, "PolygonCollider2D"),
                Want(MonoBehaviourYaml(lantern, go, scripts.ScriptFor(typeof(LitSign)), new List<string> { "  _def: " + AssetYaml(drawn) }), name, "LitSign"),
                Want(MonoBehaviourYaml(ground, go, scripts.ScriptFor(typeof(DirtLoopGround)),
                    new List<string> { "  _loop: " + AssetYaml(loop) }), name, "DirtLoopGround"),
                Want(MonoBehaviourYaml(read, go, scripts.ScriptFor(typeof(Interactable)), new List<string>
                {
                    "  _npc: " + AssetYaml(sign), "  _bubbleAnchor: {fileID: 0}", "  _kind: 1", "  _speaker: ", "  _conversationId: ", "  _completionFlag: ",
                }), name, "Interactable"),
            };
            var patch = new LayerPatch(HeathLoopStep, name, go);
            foreach (Wanted want in wanted)
            {
                Doc there = scene.Get(want.FileId);
                if (there == null) patch.Add(want.Text, want.Name);
                else patch.Edit(there, want.Text, want.Name);
            }
            if (root == null)
            {
                Doc list = SceneRootsOf(scene);
                patch.Edit(list, WithRootListed(list.Text, tr), name + " joins SceneRoots");
            }
            scene = patch.Seal(scene).Apply(scene);

            Doc talksGo = scene.RootNamed(KeepersInteractorName);
            Doc talks = scene.ComponentsOf(talksGo).Single(d => d.IsScript(typeof(WorldInteractor).FullName));
            if (talks.FieldRefs("_interactables").Contains(read)) return scene;
            var lines = talks.Text.Split('\n').ToList();
            int end = lines.FindIndex(x => x == "  _interactables:") + 1;
            if (end == 0) throw new Refusal(HeathLoopStep + ": the interactor's list is not one plain block.");
            while (end < lines.Count && lines[end].StartsWith("  - ", StringComparison.Ordinal)) end++;
            lines.Insert(end, "  - {fileID: " + Id(read) + "}");
            var join = new LayerPatch(HeathLoopStep + "Sign", KeepersInteractorName, talksGo.FileId);
            join.Edit(talks, string.Join("\n", lines), KeepersInteractorName + "/reads the sign");
            return join.Seal(scene).Apply(scene);
        }

        private static string AssetYaml(UnityEngine.Object asset)
            => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long local)
                ? new ObjRef(local, guid, 2).Yaml : throw new Refusal(asset.name + " has no guid.");
    }
}
