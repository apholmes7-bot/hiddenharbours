using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using K = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;
using W = HiddenHarbours.App.Editor.NineMileCreekWharfLandSide;

namespace HiddenHarbours.App.Editor
{
    public static partial class NmcOutskirtsLayer
    {
        public const string Step = "nmc-outskirts-1";
        const string Root = "NmcOutskirts";

        internal static string StationPicture(string piece) => piece switch
        {
            "canopy" => "creekCanopy_day",
            "store" => "creekStore_day",
            "pylon" => "creekPylon_day",
            "propane" => "propaneCage",
            "air" => "airCorner",
            "iceBox" => "iceAndJugs",
            "firewood" => "firewood",
            _ => null
        };

        internal static List<Vector2[]> StationWalls(string name)
        {
            if (name == null || name.EndsWith("_day", StringComparison.Ordinal)) return null;
            return FeetOf(Plan["groups"][name]).Select(Corners).ToList();
        }

        static Vector2[] Corners(Rect r) => new[] { r.min, new Vector2(r.xMax,r.yMin), r.max, new Vector2(r.xMin,r.yMax) };
        static Vector2 At(JToken row) => new Vector2((float)row[1], (float)row[2]);

        public static string Build(string text)
        {
            var scene = SceneYaml.Parse(text);
            var shop = scene.RootNamed("GeneralStore");
            var counter = scene.Docs.Single(d => d.ClassId == 212 && !d.Stripped && d.FieldRef("m_GameObject") == shop.FileId);
            var patch = new LayerPatch(Step, "GeneralStore", shop.FileId);
            patch.Edit(counter, counter.Text.Replace(counter.Field("m_Sprite"), W.SpriteAsset(Load("rodCounter")).Sprite.Yaml), "Rod counter");
            scene = patch.Seal(scene).Apply(scene);
            scene = W.PlaceForecourt(scene).Apply(scene);
            scene = NineMileCreekFuelStopLitSigns.Place(scene, NineMileCreekFuelStopLitSigns.PlanSigns(scene)).Apply(scene);
            var camp = K.PlanScenes(K.ScenesById(new[] { "keyscene.nmc_campground" })).Single();
            scene = K.PlaceScene(scene, camp).Apply(scene);
            scene = NmcTownLayer.Place(scene).Apply(scene);
            return Place(scene).Apply(scene).Render();
        }

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply outskirts")]
        public static void Apply()
        {
            NmcCommunityHallArt.DressPlantAndHall();
            NmcBuildingArt.DressShops();
            string path = NineMileCreekLayerRefresh.ScenePath;
            string before = File.ReadAllText(path);
            string result = Build(before);
            if (result != Build(result)) throw new Refusal(Step + " changed on a second plan");
            if (result != before) File.WriteAllText(path, result, new UTF8Encoding(false));
            Debug.Log(Step + " second plan empty");
        }

        internal static float BoardRange => (float)JObject.Parse(File.ReadAllText(Rig + "game.json"))["boardRange"];

        // Cutaways and lamps built by the original shop writers still follow their opening hours.
        internal static void Dress(SpriteRenderer shell, string name)
        {
            var b = Plan["buildings"][name];
            var f = ReadFace(b, JObject.Parse(File.ReadAllText(Rig + "game.json")));
            f.Surface = shell;
            f.Glass = f.Sign = null;
            // The wholesalers have one storefront light per painted fitting already.
            if (name == "boatGear" || name == "fishingGear") f.Lamps = Array.Empty<NmcOutskirtsView.Fitting>();
            var view = shell.GetComponent<NmcOutskirtsView>();
            if (!view) view = shell.gameObject.AddComponent<NmcOutskirtsView>();
            view.Faces = new[] { f };
            view.Winter = view.Bare = Array.Empty<GameObject>();
        }

        static NmcOutskirtsView.Face ReadFace(JToken b, JObject settings)
        {
            var o = b["overlays"] ?? b;
            Sprite Cut(string name) => o[name] == null ? null : Load(NameOf(o[name]));
            var lamps = new List<NmcOutskirtsView.Fitting>();
            foreach (var l in b["lamps"] ?? new JArray())
            {
                var look = settings[(string)l["type"]];
                lamps.Add(new NmcOutskirtsView.Fitting {
                    Id = (string)l["id"], Lens = Pair(l["atM"]), Height = (float)l["heightM"],
                    Width = (float)look["width"], Strength = (float)look["strength"], Reach = (float)look["reach"],
                    Colour = (string)look["colour"], Limit = (float)look["limit"]
                });
            }
            return new NmcOutskirtsView.Face {
                Snow = Cut("snow"), Trim = Cut("fest"), Glass = Cut("night"), Sign = Cut("sign"),
                Bulbs = b["stringLights"] is JArray lines && lines.Count > 0
                    ? Load(NameOf(b["day"]).Replace("_day", "_bulbs")) : null,
                Chains = Cut("festNight"), Lamps = lamps.ToArray()
            };
        }

        static LayerPatch Place(SceneYaml scene)
        {
            var data = Plan;
            var settings = JObject.Parse(File.ReadAllText(Rig + "game.json"));
            var old = W.ExistingRoot(scene, Root);
            var ids = new IdAllocator(scene, old == null ? new HashSet<long>() : scene.SubtreeOf(old.FileId));
            long Id(string key) => ids.Next(Step + "/" + key);
            long root = Id("root"), tr = Id("tr"), view = Id("view");
            var docs = new List<(string,string)>();
            var children = new List<long>();
            var winter = new List<long>();
            var bare = new List<long>();
            var material = new EditorKeySceneAssets().SpriteMaterial;
            var fields = new List<string> { "  Faces:" };
            string Ref(long item) => "{fileID: " + item + "}";
            string SpriteRef(Sprite s) => W.SpriteAsset(s).Sprite.Yaml;
            long Renderer(string name)
            {
                var go = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == name);
                return scene.Docs.Single(d => d.ClassId == 212 && !d.Stripped && d.FieldRef("m_GameObject") == go.FileId).FileId;
            }

            void Face(long renderer, NmcOutskirtsView.Face f)
            {
                fields.Add("  - Surface: " + Ref(renderer));
                void Add(string name, Sprite s) { if (s) fields.Add("    " + name + ": " + SpriteRef(s)); }
                Add("Snow", f.Snow);
                Add("Trim", f.Trim);
                Add("Glass", f.Glass);
                Add("Sign", f.Sign);
                Add("Chains", f.Chains);
                Add("Bulbs", f.Bulbs);
                Add("Roof", f.Roof);
                Add("Closed", f.Closed);
                Add("ClosedSnow", f.ClosedSnow);
                if (f.Water != null)
                {
                    fields.Add("    RippleSeconds: " + F(f.RippleSeconds));
                    fields.Add("    Water:");
                    foreach (var s in f.Water) fields.Add("    - " + SpriteRef(s));
                }
                if (f.Lamps == null || f.Lamps.Length == 0) return;
                fields.Add("    Lamps:");
                foreach (var l in f.Lamps)
                {
                    fields.Add("    - Id: " + l.Id);
                    fields.Add("      Colour: '" + l.Colour + "'");
                    fields.Add("      Lens: " + W.Vec2Yaml(l.Lens));
                    fields.Add("      Height: " + F(l.Height));
                    fields.Add("      Width: " + F(l.Width));
                    fields.Add("      Reach: " + F(l.Reach));
                    fields.Add("      Strength: " + F(l.Strength));
                    fields.Add("      Limit: " + F(l.Limit));
                }
            }

            void Put(string key, Sprite sprite, Vector2 pos, int order, Rect? foot, bool snow, bool wash = false)
            {
                long go = Id(key), t = Id(key + "/tr"), r = Id(key + "/sprite");
                children.Add(t);
                var comps = new List<long> { t, r };
                if (foot.HasValue)
                {
                    long wall = Id(key + "/wall");
                    comps.Add(wall);
                    docs.Add((key + "/wall", W.PolygonColliderYaml(wall, go, new[] { Corners(foot.Value) })));
                }
                docs.Add((key, W.GameObjectYaml(go, key, comps)));
                docs.Add((key + "/tr", W.TransformYaml(t, go, pos, Array.Empty<long>(), tr)));
                docs.Add((key + "/sprite", W.SpriteRendererYaml(r, go, material, W.SpriteAsset(sprite), order)));
                if (snow) winter.Add(go);
                if (wash) bare.Add(go);
                if (data["groups"][sprite.name] is JObject g && !wash) Face(r, ReadFace(g, settings));
            }

            foreach (var pair in ((JObject)settings["station"]).Properties())
            {
                var b = data["buildings"][pair.Name] ?? data["groups"][pair.Name];
                var face = ReadFace(b, settings);
                Face(Renderer("station.nmc_" + (string)pair.Value), face);
            }

            Face(Renderer("structure.nmc_fish_market"), new NmcOutskirtsView.Face { Roof = Load("fishMarketBoard") });
            var pool = ReadFace(data["buildings"]["campPool"], settings);
            pool.Closed = Load("campPoolClosed_day");
            pool.ClosedSnow = Load("campPoolClosed_snow");
            pool.Water = Enumerable.Range(0, 4).Select(i => Load("campPool_light" + i)).ToArray();
            pool.RippleSeconds = (float)settings["waterStep"];
            Face(Renderer("structure.nmc_camp_pool"), pool);
            foreach (var item in ((JObject)data["camperRoofs"]).Properties())
                Face(Renderer((string)item.Value["row"]), new NmcOutskirtsView.Face { Roof = Load(NameOf(item.Value)) });

            foreach (var site in ((JObject)settings["sites"]).Properties())
            {
                var plan = data["plans"][site.Name];
                if (settings["fit"][site.Name] is JObject revised)
                    foreach (var list in revised.Properties())
                    {
                        if (list.Name == "heaps")
                            plan["winter"] = new JArray(plan["winter"].Where(r => !(bool)data["ground"][(string)r[0]]["blocks"]).Concat(list.Value));
                        else plan[list.Name] = list.Value;
                    }
                var origin = Pair(site.Value);
                var skip = new HashSet<string>((plan["skipWherePaved"] ?? new JArray()).Values<string>());
                int index = 0;
                int Order(float y) => YSortSprite.OrderFor(y, SortingBands.DecorBase,
                    SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
                foreach (var row in plan["ground"].Concat(plan["winter"]).Where(x => !skip.Contains((string)x[0]))
                    .OrderBy(x => (int)data["ground"][(string)x[0]]["lay"]))
                {
                    string name = (string)row[0];
                    var tile = data["ground"][name];
                    Vector2 pos = origin + At(row);
                    int lay = (int)tile["lay"];
                    bool stands = (bool)tile["blocks"];
                    string key = (stands ? "Heap." : "GroundPatch.") + site.Name + "." + name + "." + index++;
                    Rect? foot = null;
                    if (stands)
                    {
                        var size = Pair(tile["footprintMetres"]);
                        size.y *= IsoGround.GroundDepthScale;
                        foot = new Rect(new Vector2(-size.x / 2,0), size);
                    }
                    Put(key, Load(name), pos, stands ? Order(pos.y) : SortingBands.DecorFloor + index, foot, lay == 3);
                }
                if (site.Name == "station") continue;
                foreach (var row in plan["things"])
                {
                    string name = (string)row[0];
                    Vector2 pos = origin + At(row);
                    Put("Group." + site.Name + "." + name + "." + index++, Load(name), pos, Order(pos.y),
                        FeetOf(data["groups"][name]).Single(), false, name == "campWash");
                }
            }

            void Mounts(string name, List<long> list)
            {
                fields.Add("  " + name + ":" + (list.Count == 0 ? " []" : ""));
                foreach (long id in list) fields.Add("  - " + Ref(id));
            }
            Mounts("Winter", winter);
            Mounts("Bare", bare);
            docs.Insert(0, (Root, W.GameObjectYaml(root, Root, new[] { tr, view })));
            docs.Insert(1, (Root + "/tr", W.TransformYaml(tr, root, Vector2.zero, children, 0)));
            docs.Insert(2, (Root + "/view", W.MonoBehaviourYaml(view, root,
                W.Script("Assets/_Project/Code/Art/NmcOutskirtsView.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.NmcOutskirtsView"), fields)));
            return W.WriteRoot(scene, Root, root, docs, Step);
        }
    }
}
