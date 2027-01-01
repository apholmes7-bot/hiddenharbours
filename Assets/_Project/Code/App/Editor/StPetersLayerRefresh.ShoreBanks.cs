#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The banks, steps, ledges and lips of the shore</b> (named step <see cref="ShoreBanksStep"/>). One object,
    /// <see cref="ShoreBanksRootName"/>, carrying a <see cref="ShoreBanksSurface"/> that points at the island's list. The
    /// surface makes everything else when it wakes, so the scene gains three documents and never a bank.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string ShoreBanksStep = "ShoreBanks";
        public const string ShoreBanksRootName = "StPetersShoreBanks";
        public const string ShoreBanksPath = "Assets/_Project/Data/Terrain/StPetersRocks/ShoreBanks_StPeters.asset";

        public static LayerPatch ShoreBanks(SceneYaml scene, ScriptRef script, ObjRef banks)
        {
            const string rootName = ShoreBanksRootName;
            var root = scene.Docs.Any(d => d.ClassId == GameObjectClass && d.Field("m_Name") == rootName)
                ? scene.RootNamed(rootName) : null;
            var owned = root == null ? new HashSet<long>() : scene.SubtreeOf(root.FileId);
            var ids = new IdAllocator(scene, owned);
            long Next(string kind) => ids.Next(rootName + "/" + kind);
            long go = Next("GameObject"), tr = Next("Transform"), host = Next("ShoreBanksSurface");
            if (root != null && root.FileId != go) throw new Refusal($"{ShoreBanksStep}: the root has unexpected ids.");
            var wanted = new List<Wanted>
            {
                Want(GameObjectYaml(go, rootName, new[] { tr, host }), rootName, "GameObject"),
                Want(TransformYaml(tr, go, Vector2.zero, new List<long>(), 0), rootName, "Transform"),
                Want(MonoBehaviourYaml(host, go, script, new[] { "  _banks: " + banks.Yaml }), rootName, "ShoreBanksSurface"),
            };
            var patch = new LayerPatch(ShoreBanksStep, rootName, go);
            var desired = new HashSet<long>(wanted.Select(w => w.FileId));
            foreach (var doc in scene.Docs.Where(d => owned.Contains(d.FileId) && !desired.Contains(d.FileId)))
                patch.Delete(doc, NameOfExisting(scene, doc));
            foreach (var want in wanted)
            {
                var doc = scene.Get(want.FileId);
                if (doc == null) patch.Add(want.Text, want.Name);
                else patch.Edit(doc, want.Text, want.Name);
            }
            if (root == null)
            {
                var list = SceneRootsOf(scene);
                patch.Edit(list, WithRootListed(list.Text, tr), rootName + " joins SceneRoots");
            }
            return patch.Seal(scene);
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Shore Banks Patch (dry run)")]
        static void WriteShoreBanksMenu() { try { RunShoreBanks(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyShoreBanksBatch() => RunShoreBanks(apply: true);

        public static LayerPatch PlanShoreBanks(string sceneText)
        {
            var def = AssetDatabase.LoadAssetAtPath<ShoreBanksDef>(ShoreBanksPath)
                ?? throw new Refusal($"{ShoreBanksStep}: {ShoreBanksPath} is not an imported list.");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(def, out string guid, out long local))
                throw new Refusal($"{ShoreBanksStep}: the list has no guid.");
            return ShoreBanks(SceneYaml.Parse(sceneText), new EditorVillageLightAssets().ScriptFor(typeof(ShoreBanksSurface)),
                              new ObjRef(local, guid, 2));
        }

        public static LayerPatch RunShoreBanks(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");
            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = PlanShoreBanks(text);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string after = patch.ApplyTo(text);
            if (!PlanShoreBanks(after).IsEmpty) throw new Refusal($"{ShoreBanksStep}: a second run would change the scene again.");
            if (apply && after != text) File.WriteAllText(ScenePath, after, utf8);
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}");
            return patch;
        }
    }
}
#endif