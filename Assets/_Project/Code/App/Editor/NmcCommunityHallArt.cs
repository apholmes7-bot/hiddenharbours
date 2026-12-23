using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.NmcBuildingShells;

namespace HiddenHarbours.App.Editor
{
    public static class NmcCommunityHallArt
    {
        const string Gym = "Assets/_Project/Art/Sprites/NineMileCreek/Gym";
        public const string FrontPath = NmcBuildingArt.FrontFolder + "/NmcCommunityHallFront.asset";
        const string Exterior = "communityHall_day";

        // Rig directions in the committed eight-facing sheet. The long machines run east-west.
        public static readonly (string block, string key, int direction)[] Equipment =
        {
            ("GymBench", "gymBench", 4),
            ("gym_equipment.squat_rack", "gymSquatRack", 4),
            ("gym_equipment.bench_press", "gymBenchPress", 6),
            ("gym_equipment.treadmill", "gymTreadmill", 6),
            ("gym_equipment.rowing_machine", "gymRowingMachine", 6),
            ("gym_equipment.pull_up_bar", "gymPullUpBar", 4),
            ("gym_equipment.grip_trainer", "gymGripTrainer", 4),
            ("gym_equipment.skipping_rope", "gymSkippingRope", 4),
        };

        public static void DressPlantAndHall()
        {
            NmcFishPlantArt.Dress();
            Dress();
        }

        [MenuItem("Hidden Harbours/World/Nine Mile Creek Buildings/Dress the Community Hall")]
        public static void Dress()
        {
            var s = CommunityHall;
            SyncFixtures(s);
            GameObject root = PrefabUtility.LoadPrefabContents(s.PrefabPath);
            try
            {
                var fp = FootprintAt(s, Vector2.zero);
                var shell = root.transform.Find("Shell");
                Picture(shell, NmcOutskirtsLayer.Load(Exterior), Vector2.zero);
                NmcOutskirtsLayer.Dress(shell.GetComponent<SpriteRenderer>(), "communityHall");
                shell.GetComponent<YSortSprite>().SortPivotYOffset = -s.WidthMetres * .5f * IsoGround.GroundDepthScale;
                var room = root.transform.Find(BuildingInteriorStander.RoomChildName);
                Picture(room, NmcFishPlantArt.LoadSprite("NmcCommunityHall_cutaway"), Vector2.zero);
                room.GetComponent<SpriteRenderer>().sortingOrder = InteriorCatalog.RoomSortingOrder;
                NmcFishPlantArt.ClearMarkers(root, s);
                var props = root.transform.Find(BuildingInteriorStander.PropsChildName);
                var layout = Layout(s);
                foreach (var (block, key, direction) in Equipment)
                {
                    var b = layout.Single(x => x.Name == block);
                    string sheet = "SetPiece_" + key;
                    var sprite = AssetDatabase.LoadAllAssetsAtPath($"{Gym}/{sheet}.png").OfType<Sprite>()
                        .Single(x => x.name == sheet + "_" + SetPieceDef.FrameForRigDir(direction));
                    var t = props.Find(key);
                    if (!t)
                    {
                        t = new GameObject(key).transform;
                        t.SetParent(props, false);
                        t.gameObject.AddComponent<SpriteRenderer>();
                        t.gameObject.AddComponent<YSortSprite>();
                    }
                    Picture(t, sprite, fp.ModelToWorld(b.Model.center) - (Vector2)props.localPosition);
                    t.GetComponent<YSortSprite>().SortPivotYOffset = -b.Model.width * .5f * IsoGround.GroundDepthScale;
                }
                PrefabUtility.SaveAsPrefabAsset(root, s.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var def = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            bool create = !def;
            if (create) def = ScriptableObject.CreateInstance<StoreFrontDef>();
            def.Id = "storefront.nmc_community_hall";
            def.ShopId = "";
            def.BuildingName = s.Name;
            def.Material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(NmcBuildingArt.VillagePropsMaterialGuid));
            // Door lens, incandescent, from NmcCommunityHall_exterior_lamps.json.
            var lens = NmcBuildingArt.PixelOffset(NmcOutskirtsLayer.Load(Exterior), 54.2f, 300.9f);
            def.Pieces = new System.Collections.Generic.List<StoreFrontPiece>
            {
                new StoreFrontPiece { Id = "front.glass", HideWhileInside = true, NightSprite = NmcOutskirtsLayer.Load("communityHall_night") },
                new StoreFrontPiece { Id = "front.hall_door", HideWhileInside = true, Glows = true,
                    GlowColor = new Color32(255, 189, 110, 255), Offset = lens },
            };
            if (create) AssetDatabase.CreateAsset(def, FrontPath);
            else EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
        }

        static void Picture(Transform t, Sprite sprite, Vector2 at)
        {
            t.localPosition = at;
            t.localScale = Vector3.one;
            var sr = t.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
        }
    }
}
