#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Boats;
using HiddenHarbours.Fishing;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The island's own working boats.</b> One small root, <see cref="IslandBoatsRootName"/>, and under it one
    /// <see cref="MooredBoat"/> per island pot day (today: Monique Landry's lobster boat). Each is three documents:
    /// a GameObject, its Transform at the day's berth, and the MooredBoat naming her owner and her heading. The hull,
    /// the skipper on deck and her whole working day are made at runtime from the data (<see cref="NpcPotDayDef"/>,
    /// <c>App/NpcPotBoats</c>), so the scene never holds a hull mesh or a pot.
    ///
    /// <para><b>Where she lies is the day's own number.</b> Where she rests (her swing mooring, or her berth when
    /// she has none) is read off her <see cref="NpcPotDayDef"/> (<see cref="MoniqueDayPath"/>), the same numbers her day starts and ends at, so the
    /// scene and the day cannot disagree. Nothing outside the root is touched except the scene's root list, once.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string IslandBoatsStep = "IslandBoats";
        public const string IslandBoatsRootName = "StPetersIslandBoats";
        public const string MoniqueDayPath = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";
        public const string MoniqueOwnerPath = "Assets/_Project/Data/Boats/Skippers/StPetersLandryMonique.asset";

        /// <summary>One moored boat the step stands: whose, where and which way she lies.</summary>
        public readonly struct IslandMooring
        {
            public readonly string OwnerId;
            public readonly ObjRef Owner;
            public readonly Vector2 Berth;
            public readonly float HeadingDegrees;

            public IslandMooring(string ownerId, ObjRef owner, Vector2 berth, float headingDegrees)
            {
                OwnerId = ownerId; Owner = owner; Berth = berth; HeadingDegrees = headingDegrees;
            }

            /// <summary>The object's name: the creek fleet's own convention, <c>Moored_owner.*</c>.</summary>
            public string Name => "Moored_" + OwnerId;
        }

        /// <summary>The patch that stands the island's moored boats under <see cref="IslandBoatsRootName"/>.</summary>
        public static LayerPatch IslandBoats(SceneYaml scene, ScriptRef mooredScript, IReadOnlyList<IslandMooring> moorings)
        {
            const string rootName = IslandBoatsRootName;
            if (moorings.Select(m => m.OwnerId).Distinct(StringComparer.Ordinal).Count() != moorings.Count)
                throw new Refusal($"{IslandBoatsStep}: two moorings for one owner.");
            foreach (IslandMooring m in moorings)
                if (float.IsNaN(m.Berth.x) || float.IsNaN(m.Berth.y) || float.IsInfinity(m.Berth.x) || float.IsInfinity(m.Berth.y))
                    throw new Refusal($"{IslandBoatsStep}: {m.OwnerId}'s berth is not finite.");

            var root = scene.Docs.Any(d => d.ClassId == GameObjectClass && d.Field("m_Name") == rootName)
                ? scene.RootNamed(rootName) : null;
            var owned = root == null ? new HashSet<long>() : scene.SubtreeOf(root.FileId);
            var ids = new IdAllocator(scene, owned);
            long Next(string name, string kind) => ids.Next(rootName + "/" + name + "/" + kind);
            long rootGo = Next("", "GameObject"), rootTr = Next("", "Transform");
            if (root != null && root.FileId != rootGo) throw new Refusal($"{IslandBoatsStep}: the root has unexpected ids.");

            var childTransforms = new List<long>();
            var wanted = new List<Wanted>();
            foreach (IslandMooring m in moorings)
            {
                long go = Next(m.OwnerId, "GameObject"), tr = Next(m.OwnerId, "Transform"), boat = Next(m.OwnerId, "MooredBoat");
                childTransforms.Add(tr);
                wanted.Add(Want(GameObjectYaml(go, m.Name, new[] { tr, boat }), m.Name, "GameObject"));
                wanted.Add(Want(TransformYaml(tr, go, m.Berth, new List<long>(), rootTr), m.Name, "Transform"));
                wanted.Add(Want(MonoBehaviourYaml(boat, go, mooredScript, new[]
                {
                    "  _owner: " + m.Owner.Yaml,
                    "  _headingDegrees: " + F(m.HeadingDegrees),
                }), m.Name, "MooredBoat"));
            }
            wanted.Insert(0, Want(GameObjectYaml(rootGo, rootName, new[] { rootTr }), rootName, "GameObject"));
            wanted.Insert(1, Want(TransformYaml(rootTr, rootGo, Vector2.zero, childTransforms, 0), rootName, "Transform"));

            var patch = new LayerPatch(IslandBoatsStep, rootName, rootGo);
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
                patch.Edit(list, WithRootListed(list.Text, rootTr), rootName + " joins SceneRoots");
            }
            foreach (IslandMooring m in moorings)
                patch.Note(m.Name, "moored at " + Vec2Yaml(m.Berth) + ", heading " + F(m.HeadingDegrees));
            return patch.Seal(scene);
        }

        /// <summary>The island's moorings, read off the data: each island pot day's berth and her owner asset.</summary>
        public static List<IslandMooring> IslandMooringsFromData()
        {
            var day = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(MoniqueDayPath)
                ?? throw new Refusal($"{IslandBoatsStep}: {MoniqueDayPath} is not an imported pot day.");
            var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(MoniqueOwnerPath)
                ?? throw new Refusal($"{IslandBoatsStep}: {MoniqueOwnerPath} is not an imported boat owner.");
            if (owner.Id != day.OwnerId)
                throw new Refusal($"{IslandBoatsStep}: {day.Id} is worked by '{day.OwnerId}', not '{owner.Id}'.");
            if (day.RegionSceneName != "StPeters")
                throw new Refusal($"{IslandBoatsStep}: {day.Id} works from '{day.RegionSceneName}', not St Peters.");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(owner, out string guid, out long local))
                throw new Refusal($"{IslandBoatsStep}: the owner has no guid.");
            return new List<IslandMooring>
            {
                // Where she rests: her swing mooring when she lies to one, else her berth (the day's own numbers).
                new IslandMooring(owner.Id, new ObjRef(local, guid, 2), NpcPotDay.RestPosition(day), NpcPotDay.RestHeadingDegrees(day)),
            };
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Island Boats Patch (dry run)")]
        static void WriteIslandBoatsMenu() { try { RunIslandBoats(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        /// <summary>The dry run for <c>-executeMethod</c>: writes the patch file, never the scene.</summary>
        public static void WriteIslandBoatsBatch() => RunIslandBoats(apply: false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyIslandBoatsBatch() => RunIslandBoats(apply: true);

        public static LayerPatch RunIslandBoats(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            ScriptRef script = new EditorVillageLightAssets().ScriptFor(typeof(MooredBoat));
            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = IslandBoats(SceneYaml.Parse(text), script, IslandMooringsFromData());
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string after = patch.ApplyTo(text);
            if (apply && after != text) File.WriteAllText(ScenePath, after, utf8);
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}");
            return patch;
        }
    }
}
#endif
