#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The restaurant's OPEN sign at night.</b> The sign is a <see cref="LitSignDef"/> record
    /// (<see cref="OpenSignPath"/>): the restaurant's day picture and the kit's glow sheet, cut alike. This step stands
    /// one <see cref="LitSign"/> over the placed restaurant: a root, <see cref="OpenSignRootName"/>, holding one object at
    /// the restaurant's ground point with the component bound to the record. The component draws the glow over the
    /// night's darkness and casts the record's light while the record's schedule says lit; the step writes no runtime.
    ///
    /// <para>The glow shares the day picture's rect and pivot, so standing it on the restaurant's ground point lays every
    /// tube on its drawn place. The step refuses unless the record's day picture is the facing the restaurant row shows
    /// and the scene's restaurant stands on that row. It writes its root whole: a second plan is empty.</para>
    /// </summary>
    public static partial class NineMileCreekWharfLandSide
    {
        public const string OpenSignStep = "22-restaurant-open-sign";
        public const string OpenSignRootName = "NmcRestaurantOpenSign";
        public const string OpenSignPatchFolder = "artifacts/nmc-open-sign";
        public const string OpenSignPath = "Assets/_Project/Data/Regions/NineMileCreek/LitSign_nmc_restaurant_open.asset";
        public const string RestaurantObjectName = "structure.nmc_restaurant";
        const string RestaurantKey = "restaurant";
        // How far the scene's restaurant may stand from its row and still be "on" it: under half an art pixel.
        const float OnRowToleranceMetres = 0.5f / 32f;

        /// <summary>The OPEN sign's record.</summary>
        public static LitSignDef OpenSign() => AssetDatabase.LoadAssetAtPath<LitSignDef>(OpenSignPath)
            ?? throw new Refusal(OpenSignStep + ": no lit sign record at " + OpenSignPath + ".");

        /// <summary>Where the sign stands: the restaurant row's ground point. Refuses unless the record's day picture is
        /// the frame that row shows.</summary>
        public static Vector2 OpenSignAt()
        {
            KeyScenePiece row = KeyScene().Pieces.SingleOrDefault(p => p.Kit == "nmcSetPieces" && p.Piece == RestaurantKey)
                ?? throw new Refusal(OpenSignStep + ": the wharf key scene has no restaurant row.");
            Sprite shown = Definition(RestaurantKey).SpriteFor(SetPieceDef.FrameForRigDir(row.Dir));
            LitSignDef sign = OpenSign();
            if (sign.DaySprite == null || sign.DaySprite != shown)
                throw new Refusal(OpenSignStep + ": the sign's day picture is " + (sign.DaySprite != null ? sign.DaySprite.name : "none") +
                                  ", but the restaurant row shows " + (shown != null ? shown.name : "nothing") + ".");
            if (!LitSignSidecar.GlowMatchesDay(sign.DaySprite, sign.GlowSprite))
                throw new Refusal(OpenSignStep + ": the glow picture is not cut like the day picture.");
            return row.At;
        }

        /// <summary>The scene's restaurant object, by name, and where it stands in the world (its transform chain).</summary>
        public static Vector2 RestaurantInScene(SceneYaml scene)
        {
            Doc[] named = scene.Docs.Where(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == RestaurantObjectName).ToArray();
            if (named.Length != 1) throw new Refusal(OpenSignStep + ": " + named.Length + " objects named " + RestaurantObjectName + ".");
            Vector3 at = Vector3.zero;
            for (Doc tr = scene.TransformOf(named[0]); tr != null;)
            {
                Vector3 scale = ParseVec3(tr.Field("m_LocalScale"));
                if ((scale - Vector3.one).sqrMagnitude > 1e-8f) throw new Refusal(OpenSignStep + ": the restaurant's chain is scaled.");
                at += ParseVec3(tr.Field("m_LocalPosition"));
                long father = tr.FieldRef("m_Father");
                tr = father == 0 ? null : scene.Require(father, RestaurantObjectName + " parent");
            }
            return at;
        }

        public static LayerPatch PlaceOpenSign(SceneYaml scene)
        {
            Vector2 at = OpenSignAt();
            Vector2 standing = RestaurantInScene(scene);
            if ((standing - at).magnitude > OnRowToleranceMetres)
                throw new Refusal(OpenSignStep + ": the scene's restaurant stands at " + standing + ", not on its row at " + at + ".");

            const string name = OpenSignRootName;
            Doc current = ExistingRoot(scene, name);
            var ids = new IdAllocator(scene, current == null ? new HashSet<long>() : scene.SubtreeOf(current.FileId));
            long Alloc(string key) => ids.Next("nmc-open-sign/" + name + "/" + key);
            long go = Alloc("go"), tr = Alloc("tr"), sg = Alloc("sign/go"), st = Alloc("sign/tr"), sc = Alloc("sign/lit");
            ScriptRef litScript = Script("Assets/_Project/Code/Art/LitSign.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.LitSign");
            var wanted = new List<(string name, string text)>
            {
                (name + "/go", GameObjectYaml(go, name, new[] { tr })),
                (name + "/tr", TransformYaml(tr, go, Vector2.zero, new[] { st }, 0)),
                ("sign/go", GameObjectYaml(sg, OpenSign().Id, new[] { st, sc })),
                ("sign/tr", TransformYaml(st, sg, at, Array.Empty<long>(), tr)),
                ("sign/lit", MonoBehaviourYaml(sc, sg, litScript, new[] { "  _def: " + Asset(OpenSignPath).Yaml })),
            };
            return WriteRoot(scene, name, go, wanted, OpenSignStep);
        }

        public static List<LayerPatch> PlanOpenSign(string sceneText, out string after)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            LayerPatch patch = PlaceOpenSign(scene);
            after = patch.Apply(scene).Render();
            return new List<LayerPatch> { patch };
        }

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Restaurant OPEN sign (dry run)")]
        public static void OpenSignDryRun() => RunOpenSign(apply: false);

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply restaurant OPEN sign")]
        public static void OpenSignApply() => RunOpenSign(apply: true);

        /// <summary>The batch entry for the dry run: writes the plan and its summary, touches no scene.</summary>
        public static void OpenSignDryRunCli()
        {
            try { RunOpenSign(apply: false); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        /// <summary>The batch entry: applies the step, then plans it again on what it wrote, which must be empty.</summary>
        public static void OpenSignApplyCli()
        {
            try
            {
                RunOpenSign(apply: true);
                List<LayerPatch> again = PlanOpenSign(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath), out _);
                if (again.Any(p => !p.IsEmpty)) throw new Refusal(OpenSignStep + ": a second plan is not empty.");
                Debug.Log("[" + OpenSignStep + "] APPLIED; a second plan is empty.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static List<LayerPatch> RunOpenSign(bool apply)
        {
            string path = NineMileCreekLayerRefresh.ScenePath;
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == path)
                        throw new Refusal("NineMileCreek is open. Close it before applying text patches.");
            string before = File.ReadAllText(path);
            List<LayerPatch> patches = PlanOpenSign(before, out string after);
            Directory.CreateDirectory(OpenSignPatchFolder);
            var utf8 = new UTF8Encoding(false);
            foreach (LayerPatch p in patches)
                File.WriteAllText(Path.Combine(OpenSignPatchFolder, NineMileCreekGroundSteps.PatchFileName(p)), p.ToYaml(), utf8);
            File.WriteAllText(Path.Combine(OpenSignPatchFolder, OpenSignStep + ".summary.txt"), string.Join("\n", patches.Select(p => p.Summary())) + "\n", utf8);
            if (apply && after != before) File.WriteAllText(path, after, utf8);
            Debug.Log("[" + OpenSignStep + "] " + (apply ? "Applied" : "Dry run") + ":\n" + string.Join("\n", patches.Select(p => p.Summary())));
            return patches;
        }
    }
}
#endif
