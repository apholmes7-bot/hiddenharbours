using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Vehicles;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    public static partial class StPetersLayerRefresh
    {
        private static readonly string[] SetbackRoots = { "IslandWoods", "IslandUnderstorey" };

        /// <summary>Sets what the dirt loop's setbacks name beside the track: the same object with the same picture, its position alone.
        /// To be run again after the woods are planted afresh. A rock on the track is moved in the rocks' own placement instead.</summary>
        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Dirt Loop Trees")]
        public static void ApplyDirtLoopTrees()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).path == ScenePath) throw new Refusal("Close St Peters first");
            var loop = AssetDatabase.LoadAssetAtPath<DirtLoopDef>(DirtTrackPaint.LoopPath);
            string before = File.ReadAllText(ScenePath);
            string next = DirtLoopTrees(SceneYaml.Parse(before), loop.Setbacks).Render();
            if (DirtLoopTrees(SceneYaml.Parse(next), loop.Setbacks).Render() != next) throw new Refusal("The dirt loop's trees moved on the second run");
            if (File.ReadAllText(ScenePath) != before) throw new Refusal("St Peters changed during the patch");
            if (next != before) File.WriteAllText(ScenePath, next, new UTF8Encoding(false));
            Debug.Log("Dirt loop trees changed=" + (next != before));
        }

        public static SceneYaml DirtLoopTrees(SceneYaml scene, DirtLoopDef.Setback[] setbacks)
        {
            int found = 0;
            foreach (string name in SetbackRoots)
            {
                var root = scene.RootNamed(name);
                var under = scene.SubtreeOf(root.FileId);
                var patch = new LayerPatch("DirtLoopTrees", name, root.FileId);
                foreach (DirtLoopDef.Setback one in setbacks)
                {
                    var stands = scene.Docs.Where(d => !d.Stripped && d.ClassId == TransformClass && under.Contains(d.FileId)
                        && scene.Get(d.FieldRef("m_GameObject"))?.Field("m_Name") == one.Name).SingleOrDefault(d =>
                        {
                            Vector2 at = ParseVec3(d.Field("m_LocalPosition"));
                            return Vector2.Distance(at, one.From) < .002f || Vector2.Distance(at, one.To) < .002f;
                        });
                    if (stands == null) continue;
                    found++;
                    patch.Edit(stands, SetField(stands.Text, "m_LocalPosition", Vec3Yaml(one.To.x, one.To.y, 0)), "Clear the dirt loop");
                }
                scene = patch.Seal(scene).Apply(scene);
            }
            if (found != setbacks.Length) throw new Refusal("Found " + found + " of the dirt loop's " + setbacks.Length + " setbacks");
            return scene;
        }
    }
}
