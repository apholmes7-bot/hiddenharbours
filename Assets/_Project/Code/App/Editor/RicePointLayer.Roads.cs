using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    public static partial class RicePointLayer
    {
        public const string RoadsRoot = "RicePointRoads";
        const string EndBerthPath = "Assets/_Project/Data/Resources/PlayerBerths/RicePointEnd.asset";
        const string BuoySize = "s18";
        /// <summary>From the middle of a hull lying at the roads to the buoy: clear of the widest trawler's side.</summary>
        const float BuoyOffHerSideMetres = 8.5f;

        /// <summary>The roads of a berth and the side of her the mark floats on.</summary>
        public static Vector2 RoadsMarkAt(PlayerBerth berth)
        {
            float heading = berth.Heading * Mathf.Deg2Rad;
            return berth.Roads - new Vector2(Mathf.Cos(heading), -Mathf.Sin(heading)) * BuoyOffHerSideMetres;
        }

        [MenuItem("Hidden Harbours/Rice Point/Place the roads' mooring buoy")]
        public static void ApplyRoads()
        {
            var plan = RicePointBuilder.LoadPlan();
            var scene = EditorSceneManager.OpenScene(plan.ScenePath);
            PlaceRoads(scene.GetRootGameObjects().Single(o => o.name == "LandRegion").transform, plan);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(plan.ScenePath);
            Debug.Log("RPT: the roads are marked");
        }

        // Where a hull too big for the wharf is laid there floats a mooring buoy, so the place can be found again.
        static void PlaceRoads(Transform land, LandScenePlanDef plan)
        {
            if (land.Find(RoadsRoot)) return;   // placed: keep her scene IDs
            var berth = AssetDatabase.LoadAssetAtPath<PlayerBerth>(EndBerthPath);
            Vector2 at = RoadsMarkAt(berth);
            float low = plan.Region.TideMeanLevel - plan.Region.TideAmplitude;
            var marks = new NavMarkPlanResult {
                Marks = new List<PlannedNavMark> { new PlannedNavMark {
                    OwnerId = "roads.rice_point", Id = "roads.rice_point.mooring", MarkType = "Mooring", SizeId = BuoySize,
                    At = at, SpringLowDepthMetres = low - plan.Ground.Field.ElevationAt(at) } } };
            if (NavMarkPlacer.Place(RoadsRoot, NineMileCreekNavMarks.DefFolder, NineMileCreekNavMarks.PrefabPath, marks,
                    nameof(RicePointLayer), low) != 1) throw new InvalidDataException("Rice Point's roads have no mark.");
            GameObject.Find(RoadsRoot).transform.SetParent(land, true);
        }
    }
}