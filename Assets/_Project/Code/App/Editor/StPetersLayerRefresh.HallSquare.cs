using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using HiddenHarbours.Tools.RigBaking;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.HallSquarePlan;

namespace HiddenHarbours.App.Editor
{
    public static partial class StPetersLayerRefresh
    {
        public const string SquareRoot = "StPetersHallSquare";

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Hall Square")]
        public static void ApplyHallSquare()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).path == ScenePath) throw new Refusal("Close St Peters first");
            Exterior(StPetersIslandYardBuilder.FuelShedPrefab,"Village_fuelShed_worn_d4");
            Exterior("Assets/_Project/Prefabs/Decor/TavernStreet/TavernStreet_basil_house.prefab","Village_basilGambrel_d4");
            string before = File.ReadAllText(ScenePath);
            var plan = new HallSquarePlan();
            string next = HallSquare(SceneYaml.Parse(before), plan).Render();
            if (HallSquare(SceneYaml.Parse(next), plan).Render() != next)
                throw new Refusal("Hall Square changed on the second run");
            if (File.ReadAllText(ScenePath) != before) throw new Refusal("St Peters changed during the patch");
            if (next != before) File.WriteAllText(ScenePath, next, new UTF8Encoding(false));
            HallSquarePaint.Refresh();
            StPetersPlantClearancePatch.Refresh();
            Debug.Log("Hall Square changed=" + (next != before));
        }

        static Vector2 Flue(HallSquareSheets.Sheet sheet)
        {
            float[] point = sheet.anchors.smoke[0].metres;
            float east = point[0], north = point[1];
            if (sheet.facing == 2) (east,north) = (-north,east);
            return new Vector2(east,north*IsoGround.GroundDepthScale+point[2]*IsoGround.HeightScale);
        }

        static void Exterior(string path,string key)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var sr = root.GetComponent<SpriteRenderer>();
                if (!sr) throw new Refusal("Missing exterior: " + path);
                var binder = root.GetComponent<SpriteLightBinder>();
                var sprite = HallSquarePlan.Load(key);
                var sheet = HallSquareSheets.Read().Single(s => s.name == key);
                bool changed = false;
                if (sheet.anchors?.smoke?.Length > 0)
                {
                    var smoke = root.GetComponent<ChimneySmoke>();
                    if (!smoke) { smoke = root.AddComponent<ChimneySmoke>(); changed = true; }
                    var props = new SerializedObject(smoke);
                    props.FindProperty("_chimneyOffset").vector2Value = Flue(sheet);
                    changed |= props.ApplyModifiedPropertiesWithoutUndo();
                }
                if (!changed && sr.sprite == sprite && binder != null && binder.HasEmitSheet) return;
                sr.sprite = sprite;
                sr.sharedMaterial = VillageBuildingCatalog.LoadLitMaterial();
                if (!binder) binder = root.AddComponent<SpriteLightBinder>();
                Texture2D Map(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>(
                    HallSquareSheets.Root + key + "_" + suffix + ".png");
                binder.SetSheets(Map("mask"),Map("normal"),emitSheet:Map("emit"));
                PrefabUtility.SaveAsPrefabAsset(root,path,out bool ok);
                if (!ok) throw new Refusal("Cannot save " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static SceneYaml HallSquare(SceneYaml scene, HallSquarePlan plan)
        {
            var dory = scene.RootNamed("Dory");
            var berth = new LayerPatch("LaunchBerth", "Dory", dory.FileId);
            DockMove(scene, berth, dory, LaunchMark());
            scene = berth.Seal(scene).Apply(scene);
            foreach (var patch in MoveVillageBuildings(scene, ReadVillageMoves(true), true))
                scene = patch.Apply(scene);
            scene = VillageYardBoundaries(scene, ReadVillageYards(), new EditorVillageBoundaryAssets()).Apply(scene);
            scene = HomesteadYardBoundaries(scene, ReadHomesteadYards(), new EditorVillageBoundaryAssets()).Apply(scene);
            var data = StPetersVillageYards.Read<VillagePlanDef>("village_plan.st_peters");
            scene = VillageLights(scene, data.LightIds.Select(StPetersVillageYards.Read<LightPostDef>).ToArray(),
                new EditorVillageLightAssets()).Apply(scene);
            // The proposed second site is the keeper's entrance. Retain the existing bell
            // at the end of the plank walk and replace its picture on the same stand.
            var bell = scene.Docs.Single(d => !d.Stripped && d.ClassId == GameObjectClass &&
                d.Field("m_Name") == "structure.stp_ne_fog_bell");
            var picture = scene.ComponentsOf(bell).Single(d => d.ClassId == SpriteRendererClass);
            var sprite = EditorShoreRockSprites.RefOf(HallSquarePlan.Load("Village_fogBell_worn_d4"));
            var bellPatch = new LayerPatch("BellExterior","structure.stp_ne_fog_bell",bell.FileId);
            bellPatch.Edit(picture,SetField(SetField(picture.Text,"m_Sprite",sprite.Sprite.Yaml),
                "m_Size",Vec2Yaml(sprite.Size)),"worn bell");
            scene = bellPatch.Seal(scene).Apply(scene);
            foreach (var patch in VillageDressing(scene, StPetersVillageDressing.ReadPlan(), new EditorVillageDressingAssets()))
                scene = patch.Apply(scene);
            scene = CellarSpruce(scene);
            scene = StandSquare(scene, plan).Apply(scene);
            scene = VillageInhabitants(scene, new Dictionary<string, Vector2> {
                ["RoseMacIsaac"] = HallSquarePlan.At(HallSquarePlan.Stations.Single(station =>
                    station.Get("id").Text == "saltbox_dooryard"))
            }).Apply(scene);
            scene = SquareRoutes(scene).Apply(scene);
            return PlanFamiliesVillagers(scene, new EditorTavernKeeperAssets()).Apply(scene);
        }

        // This is a planted IslandWoods tree, outside the square's generated subtree.
        // Accept only the surveyed site and the fitted site so a later woods pass is visible.
        static SceneYaml CellarSpruce(SceneYaml scene)
        {
            var row = KeySceneImport.Json.Parse(File.ReadAllText(HallSquareSheets.Source +
                "ground-fit.json"), "Tree setbacks").Items.Single(t => t.Get("id").Text == "cellar_spruce");
            var old = Point(row.Get("from"));
            var at = HallSquarePlan.At(row);
            var woods = scene.TransformOf(scene.RootNamed("IslandWoods"));
            var tree = woods.FieldRefs("m_Children").Select(scene.Get)
                .Where(t => !t.Stripped && scene.Get(t.FieldRef("m_GameObject")).Field("m_Name") == row.Get("name").Text)
                .Single(t => {
                    Vector2 p = ParseVec3(t.Field("m_LocalPosition"));
                    return Vector2.Distance(p,old) < .001f || Vector2.Distance(p,at) < .001f;
                });
            var patch = new LayerPatch("CellarSpruce","IslandWoods",woods.FieldRef("m_GameObject"));
            patch.Edit(tree,SetField(tree.Text,"m_LocalPosition",Vec3Yaml(at.x,at.y,0)), "Clear the cellar door");
            return patch.Seal(scene).Apply(scene);
        }

        static LayerPatch StandSquare(SceneYaml scene, HallSquarePlan plan)
        {
            var root = scene.Docs.SingleOrDefault(d => !d.Stripped && d.ClassId == GameObjectClass && d.Field("m_Name") == SquareRoot);
            var old = root == null ? new HashSet<long>() : scene.SubtreeOf(root.FileId);
            var ids = new IdAllocator(scene,old);
            long Next(string name,string type) => ids.Next(SquareRoot + "/" + name + "/" + type);
            long parent = Next("", "GameObject"), transform = Next("", "Transform");
            if (root != null && parent != root.FileId) throw new Refusal("Unrecognised Hall Square root");
            var patch = new LayerPatch("HallSquare", SquareRoot, parent);
            var wanted = new List<Wanted>();
            var children = new List<long>();
            // The hall stays a direct child for its door and shelter queries. The surrounding
            // scenery moves together as one prefab, with the same plan keys and local positions.
            var grounds = new List<long>();
            long groundsGo = Next("Grounds","GameObject"), groundsTr = Next("Grounds","Transform");
            var assets = new EditorVillageDressingAssets();
            var scripts = new EditorVillageLightAssets();
            var shadow = scripts.ScriptFor(typeof(SpriteShadow));

            ObjRef Asset(UnityEngine.Object value)
            {
                if (value == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long id))
                    throw new Refusal("Missing Hall Square texture or material");
                return new ObjRef(id,guid,value is Material ? 2 : 3);
            }
            var lit = Asset(VillageBuildingCatalog.LoadLitMaterial());
            var lightBinder = scripts.ScriptFor(typeof(SpriteLightBinder));

            var seasonal = scripts.ScriptFor(typeof(VillageSeasonSprite));
            AcadianTreeCatalog.Placement tree = default;
            float treeScale = 1;
            void Stand(string key, Vector2 at, Sprite sprite, float sortY, params Vector4[] blocks)
            {
                if (!sprite) throw new Refusal("Missing " + key);
                long go = Next(key,"GameObject"), tr = Next(key,"Transform"), sr = Next(key,"SpriteRenderer"),
                    sort = Next(key,"YSortSprite");
                var parts = new List<long>{tr,sr,sort};
                bool hall = key == "island_hall";
                (hall ? children : grounds).Add(tr);
                int order = YSortSprite.OrderFor(sortY,SortingBands.DecorBase,SortingBands.OrdersPerMetre,
                    SortingBands.DecorFloor,SortingBands.DecorCeiling);
                string placement = TransformYaml(tr,go,at,new List<long>(),hall ? transform : groundsTr);
                var material = assets.Material;
                if (tree.IsValid)
                {
                    placement = SetField(placement,"m_LocalScale",Vec3Yaml(treeScale,treeScale,1));
                    material = Asset(AcadianTreeCatalog.LoadMaterial());
                    var maps = AcadianTreeCatalog.LoadWindMaps(tree);
                    var (mask, normal) = AcadianTreeCatalog.LoadLightSheets(tree);
                    var data = new[] {
                        "  _trunkAnchor: " + F(tree.Entry.trunkAnchor),
                        "  _lightMask: " + Asset(mask).Yaml, "  _lightNormal: " + Asset(normal).Yaml,
                        "  _windMaps:", "    Wind: " + Asset(maps.Wind).Yaml, "    Phase: " + Asset(maps.Phase).Yaml,
                        "    Snow: " + Asset(maps.Snow).Yaml, "    Palette: " + Asset(maps.Palette).Yaml,
                        "    BendPx: " + F(maps.BendPx), "    LimbPx: " + F(maps.LimbPx),
                        "    Bob: " + F(maps.Bob), "    Flutter: " + F(maps.Flutter),
                        "    ShimmerCalm: " + F(maps.ShimmerCalm), "    Conifer: " + (maps.Conifer ? "1" : "0"),
                        "    PaletteRow: " + Int(maps.PaletteRow), "    CellW: " + Int(maps.CellW),
                        "    CellH: " + Int(maps.CellH), "    SheetW: " + Int(maps.SheetW), "    SheetH: " + Int(maps.SheetH)
                    };
                    long state = Next(key,"TreeTrunkAnchor"), reflection = Next(key,"ReflectiveObject");
                    parts.Add(state);
                    parts.Add(reflection);
                    wanted.Add(Want(MonoBehaviourYaml(state,go,scripts.ScriptFor(typeof(TreeTrunkAnchor)),
                        data),key,"TreeTrunkAnchor"));
                    wanted.Add(Want(MonoBehaviourYaml(reflection,go,scripts.ScriptFor(typeof(ReflectiveObject)),
                        Array.Empty<string>()),key,"ReflectiveObject"));
                }
                wanted.Add(Want(placement,key,"Transform"));
                if (plan.Sheets.TryGetValue(sprite.name, out var info) && info.building)
                {
                    material = lit;
                    if (info.anchors?.smoke?.Length > 0)
                    {
                        long plume = Next(key,"ChimneySmoke");
                        parts.Add(plume);
                        var flue = Flue(info);
                        wanted.Add(Want(MonoBehaviourYaml(plume,go,scripts.ScriptFor(typeof(ChimneySmoke)),
                            new[] { "  _chimneyOffset: " + Vec2Yaml(flue), "  _sortingOrder: 1", "  _tickHz: 20" }),
                            key,"ChimneySmoke"));
                    }
                    long binder = Next(key,"SpriteLightBinder");
                    parts.Add(binder);
                    string Map(string kind) => Asset(AssetDatabase.LoadAssetAtPath<Texture2D>(
                        HallSquareSheets.Root + info.name + "_" + kind + ".png")).Yaml;
                    wanted.Add(Want(MonoBehaviourYaml(binder,go,lightBinder,new[] {
                        "  _lightSheet: " + Map("mask"), "  _normalSheet: " + Map("normal"),
                        "  _rimGateSheet: {fileID: 0}", "  _rimGateChannel: 0", "  _emitSheet: " + Map("emit")
                    }),key,"SpriteLightBinder"));
                }
                wanted.Add(Want(SpriteRendererYaml(sr,go,material,EditorShoreRockSprites.RefOf(sprite),order),key,"SpriteRenderer"));
                wanted.Add(Want(MonoBehaviourYaml(sort,go,assets.Sorter,new[] {
                    "  _dynamic: 0", "  _baseOrder: " + F(SortingBands.DecorBase),
                    "  _orderPerUnit: " + F(SortingBands.OrdersPerMetre),
                    "  _minOrder: " + Int(SortingBands.DecorFloor), "  _maxOrder: " + Int(SortingBands.DecorCeiling),
                    "  _pivotYOffset: " + F(sortY-at.y)
                }), key, "YSortSprite"));
                bool crop = sprite.name is "Yard_potato_grown_d4" or "Yard_carrot_grown_d4" or "Yard_cabbage_ready_d4";
                if (crop || key == "hearth" || key == "long_table" || sprite.name.Contains("_summer_d4"))
                {
                    long cycle = Next(key,"VillageSeasonSprite");
                    parts.Add(cycle);
                    var fields = new List<string>{"  _season:"};
                    foreach (string season in new[] {"spring","summer","fall","winter"})
                        fields.Add("  - " + Asset(HallSquarePlan.Load(crop && season == "winter" ? "Yard_garden_bare_d4" : sprite.name.Replace("_summer_", "_" + season + "_"))).Yaml);
                    string evening = key == "hearth" ? "Yard_hearthRing_burning_d4" : key == "long_table" ? "Yard_longTable_set_d4" : null;
                    fields.Add("  _evening: " + (evening == null ? "{fileID: 0}" : Asset(HallSquarePlan.Load(evening)).Yaml));
                    fields.Add("  _summerFire: " + (key == "hearth" ? "1" : "0"));
                    fields.Add("  _supperHour: 18");
                    wanted.Add(Want(MonoBehaviourYaml(cycle,go,seasonal,fields.ToArray()),key,"VillageSeasonSprite"));
                }
                if (blocks.Length > 0)
                {
                    long shade = Next(key,"SpriteShadow");
                    parts.Add(shade);
                    wanted.Add(Want(MonoBehaviourYaml(shade,go,shadow,new[] {
                        "  _sortingOffset: -1", "  _pixelSnap: 1", "  _pixelsPerUnit: 32", "  _castsGroundContact: 0",
                        "  _castsTrunkFoot: " + (tree.IsValid ? "1" : "0"),
                        "  _footOffset: 0", "  _fallbackHour: 10", "  _refreshHz: 10", "  _profile: {fileID: 0}"
                    }),key,"SpriteShadow"));
                    foreach (var block in blocks)
                    {
                        long wall = Next(key,"wall" + parts.Count);
                        parts.Add(wall);
                        wanted.Add(Want(PolygonColliderYaml(wall,go,new[]{ VillageGeometry.Rectangle(block) }),key,"PolygonCollider2D"));
                    }
                }
                wanted.Add(Want(GameObjectYaml(go,key,parts.ToArray()),key,"GameObject"));
            }

            foreach (var row in plan.Rows("buildings").Where(r => r.Has("isNew") && !r.Has("replaces") && r.Get("id").Text != "fog_bell" || r.Get("id").Text == "ice_house"))
            {
                string key = row.Get("id").Text;
                var p = HallSquarePlan.At(row);
                float[] bounds = row.Get("footprint").Items.Select(n => n.Float("footprint")).ToArray();
                var hull = new Vector4(bounds[0]-p.x,bounds[1]-p.y,bounds[2]-p.x,bounds[3]-p.y);
                var blocks = new List<Vector4>();
                if (row.Has("wing"))
                {
                    var wing = row.Get("wing");
                    var offset = Point(wing.Get("offMetres"));
                    var half = Point(wing.Get("sizeMetres"))/2;
                    hull.y = -hull.w;
                    blocks.Add(new Vector4(offset.x-half.x,(offset.y-half.y)*IsoGround.GroundDepthScale,
                        offset.x+half.x,(offset.y+half.y)*IsoGround.GroundDepthScale));
                }
                blocks.Add(hull);
                Stand(key,p,HallSquarePlan.SpriteFor(row),row.Get("sortY").Float("sort"),blocks.ToArray());
            }

            foreach (var row in plan.Rows("things").Where(t => t.Get("group").Text != "light"))
            {
                string key = row.Get("id").Text;
                var p = HallSquarePlan.At(row);
                var blocks = new List<Vector4>();
                if (HallSquarePlan.Key(row) is string sheet && !key.StartsWith("gate_") && !key.StartsWith("horseshoe"))
                {
                    var spec = plan.Sheets[sheet];
                    if (spec.footprintMetres?.e?.Length == 2 && spec.footprintMetres.n?.Length == 2) blocks.Add(spec.footprintMetres.Bounds(spec.facing));
                }
                Stand(key,p,HallSquarePlan.SpriteFor(row),row.Get("sortY")?.Float("sort") ?? p.y,blocks.ToArray());
            }
            foreach (var row in plan.Rows("addons"))
            {
                string key = row.Get("id").Text;
                var spec = plan.Sheets[HallSquarePlan.Key(row)];
                var p = HallSquarePlan.At(row);
                var bounds = spec.footprintMetres.Bounds(spec.facing);
                if (key.EndsWith("stormPorch"))
                {
                    var left = bounds; left.z = -.46f;
                    var right = bounds; right.x = .46f;
                    Stand(key,p,HallSquarePlan.SpriteFor(row),p.y,left,right);
                }
                else Stand(key,p,HallSquarePlan.SpriteFor(row),p.y,bounds);
            }
            const string prefix = "Village_dress_";
            foreach (string sheet in plan.Sheets.Keys.Where(s => s.StartsWith(prefix)))
            {
                var p = HallSquarePlan.At(plan.Row("buildings",sheet.Substring(prefix.Length)));
                Stand(sheet,p,HallSquarePlan.Load(sheet),p.y-1f/SortingBands.OrdersPerMetre);
            }
            var wallLine = Line(plan.Rows("walls").Single().Get("pts"));
            var ropeLine = Line(plan.Rows("ropes").Single().Get("pts"));
            void Edge(string id, Vector2 a, Vector2 b, string[] variants)
            {
                Vector2 d = b-a;
                bool vertical = d.x == 0;
                int count = Mathf.Max(1,Mathf.RoundToInt(VillageGeometry.Distance(a,b)/2));
                for (int i=0; i<count; i++)
                {
                    string cell = variants[i%variants.Length];
                    var p = a+d*((i+.5f)/count);
                    Stand(id+i,p,HallSquarePlan.Load(cell),p.y,plan.Sheets[cell].footprintMetres.Bounds(vertical ? 2 : 4));
                }
            }
            Edge("south",wallLine[0],wallLine[1],new[]{"Yard_lowWall_run1_d4","Yard_lowWall_run2_d4","Yard_lowWall_run3_d4","Yard_lowWall_run4_d4"});
            Edge("east",wallLine[1],wallLine[2],new[]{"Yard_lowWall_run1_d2"});
            Edge("rope",ropeLine[0],ropeLine[1],new[]{"Yard_ropeEdge_d2"});
            var kit = YardKit.Load();
            var panel = kit.Find("postRail");
            int facing = YardCatalog.FacingFor(kit,YardCatalog.BearingOf(Vector2.up));
            var fence = YardCatalog.LoadFacing(YardCatalog.Find(kit,panel.key),facing);
            int section = 0;
            foreach (var run in plan.Row("fences","fence_green").Get("runs").Items)
            {
                var line = Line(run);
                float length = Vector2.Distance(line[0],line[1]);
                int count = Mathf.CeilToInt(length/panel.footprintWidthMetres);
                float half = length/count/2, depth = YardPlan.FenceThicknessMetres/2;
                for (int i=0;i<count;i++)
                {
                    var p = Vector2.Lerp(line[0],line[1],(i+.5f)/count);
                    Stand("green_rail_" + section++,p,fence,p.y,new Vector4(-half,-depth,half,depth));
                }
            }

            // Match the island woods' material and seasonal maps. Use pass six species sizes for poles.
            var fit = KeySceneImport.Json.Parse(File.ReadAllText(HallSquareSheets.Source +
                "ground-fit.json"), "Tree setbacks").Items.ToDictionary(row => row.Get("id").Text);
            var grove = AcadianTreeCatalog.Scan();
            // Yard habits belong to the next tree pass and their sites stay reserved.
            foreach (var row in plan.Rows("trees").Where(r => !r.Has("habit")))
            {
                var def = AssetDatabase.LoadAssetAtPath<TreeSpeciesDef>(
                    TreeKit6Catalog.DefsFolder + "/" + row.Get("species").Text + ".asset");
                tree = grove.Single(x => x.Species == def.SpeciesKey && x.Season == "summer" && x.Entry.stage == "mature");
                var mature = def.Stage("mature");
                treeScale = def.Stage(row.Get("stage").Text).Size / mature.Size;
                float radius = mature.TrunkRadiusM;
                var p = HallSquarePlan.At(fit.TryGetValue(row.Get("id").Text, out var site) ? site : row);
                Stand(row.Get("id").Text,p,AcadianTreeCatalog.LoadVariant(tree,row.Get("variant").Int("variant")),p.y,
                    new Vector4(-radius,-radius,radius,radius));
            }
            const string path = "Assets/_Project/Prefabs/Decor/IslandYard/StPetersHallGrounds.prefab";
            var prefabDocs = new List<string> {
                GameObjectYaml(groundsGo,"Grounds",new[]{groundsTr}),
                TransformYaml(groundsTr,groundsGo,Vector2.zero,grounds,0)
            };
            prefabDocs.AddRange(wanted.Where(w => w.Owner != "island_hall").Select(w => w.Text));
            wanted.RemoveAll(w => w.Owner != "island_hall");
            string yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" + string.Join("\n",prefabDocs) + "\n";
            if (!File.Exists(path) || File.ReadAllText(path).Replace("\r\n","\n") != yaml)
            {
                File.WriteAllText(path,yaml,new UTF8Encoding(false));
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            var prefab = PrefabRef.Read(path);
            long instance = Next("Grounds","PrefabInstance"), stripped = Next("Grounds","PrefabTransform");
            children.Add(stripped);
            wanted.Add(Want(PrefabInstanceYaml(instance,transform,prefab,"Grounds",Vector2.zero),"Grounds","PrefabInstance"));
            wanted.Add(Want(StrippedTransformYaml(stripped,instance,prefab),"Grounds","PrefabTransform"));
            long clearance = Next("", "WakeClearance");
            wanted.Add(Want(MonoBehaviourYaml(clearance,parent,scripts.ScriptFor(typeof(WakeClearance)),Array.Empty<string>()),SquareRoot,"WakeClearance"));
            wanted.Insert(0,Want(GameObjectYaml(parent,SquareRoot,new[]{transform,clearance}),SquareRoot,"GameObject"));
            wanted.Insert(1,Want(TransformYaml(transform,parent,Vector2.zero,children,0),SquareRoot,"Transform"));
            foreach (var item in wanted)
            {
                var doc = scene.Get(item.FileId);
                if (doc == null) patch.Add(item.Text,item.Name);
                else if (old.Remove(item.FileId)) patch.Edit(doc,item.Text,item.Name);
                else throw new Refusal("Unexpected id for " + item.Name);
            }
            foreach (long gone in old) patch.Delete(scene.Get(gone),"old Hall Square piece");
            if (root == null)
            {
                var list = SceneRootsOf(scene);
                patch.Edit(list,WithRootListed(list.Text,transform),SquareRoot);
            }
            return patch.Seal(scene);
        }
    }
}