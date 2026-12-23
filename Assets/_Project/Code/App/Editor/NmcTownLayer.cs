#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using K = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;
using W = HiddenHarbours.App.Editor.NineMileCreekWharfLandSide;

namespace HiddenHarbours.App.Editor
{
    /// <summary>Reconcile the town rig with the owners of the existing shells and deck.</summary>
    public static class NmcTownLayer
    {
        public const string Step = "nmc-town-pass-1";
        public const string Root = "NmcTownFurniture";
        public const string Art = "Assets/_Project/Art/Sprites/NmcTown/";
        const string Rig = "docs/art/rigs/nine-mile-creek-1/";
#pragma warning disable CS0649
        [Serializable] public class Lamp { public float[] atM; public bool flicker; public float reachM, strength; public string colour; }
        [Serializable] public class Picture
        {
            public string name;
            public float[] pivotPx;
            public Lamp[] lamps;
        }
        [Serializable] class Catalogue { public Picture[] pictures; }
        [Serializable] public class Piece
        {
            public string id, role, season, picture, building;
            public float[] at, foot;
            public float hookZ;
            public bool flat, blocks;
            public int dir;
            public string[] replaces;
            public Vector2 At => new Vector2(at[0], at[1]);
            public Vector2 Size => dir % 4 == 2 ? new Vector2(foot[1], foot[0]) : new Vector2(foot[0], foot[1]);
        }
        [Serializable] public class Move { public string id; public float[] to; }
        [Serializable] public class DeckMarks { public float wall, lip, lane; }
        [Serializable] public class Plan { public DeckMarks deckMarks; public Lamp spanLamp, postLamp; public float paradeScale, paradeReach; public float fittingWidth, frontPoolLimit, postPoolLimit; public Piece[] pieces; public Move[] moved; public string[] removed; public float windowMin, windowMax, lampScale, brazierFlicker; public int darkEvery; }
#pragma warning restore CS0649
        public static Plan Street => Read<Plan>("plan/nmcMainStreet.plan");
        public static Plan Wharf => Read<Plan>("plan/nmcWharf.plan");
        static T Read<T>(string file) => JsonUtility.FromJson<T>(File.ReadAllText(Rig + file + ".json"));
        static Dictionary<string, Picture> Pictures => Read<Catalogue>("manifest").pictures.ToDictionary(p => p.name);
        public static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png")
            ?? throw new Refusal(Step + ": missing " + name);

        public static Vector2[] Sockets(string name)
        {
            Picture p = Pictures[name];
            return p.lamps.Select(l => new Vector2(p.pivotPx[0] + 32 * l.atM[0],
                p.pivotPx[1] - 32 * (l.atM[1] * IsoGround.GroundDepthScale + l.atM[2] * IsoGround.HeightScale))).ToArray();
        }

        internal static void Dress(K.ScenePlan plan)
        {
            var pictures = Pictures;
            foreach (var p in Street.pieces.Where(p => p.role == "square" && p.replaces != null &&
                         p.replaces.Length > 0 && (p.season == "bare" || p.season == "summer")))
                plan.Placed.Single(x => x.row.Id == p.id.Substring(0, p.id.LastIndexOf('.'))).art.Sprite = Load(p.picture);
            foreach (var p in Street.pieces.Where(p => p.role == "building"))
            {
                if (NineMileCreekMainStreet.OwnedByOtherSteps.Contains(p.id)) continue;
                var art = plan.Placed.Single(x => x.row.Id == p.id).art;
                art.Sprite = Load(p.picture);
                art.Glow = Load(p.picture + "_night");
                art.GlowPath = AssetDatabase.GetAssetPath(art.Glow);
                art.Lights.Clear();
                foreach (Lamp l in pictures[p.picture].lamps)
                    art.Lights.Add(new K.PieceLight
                    {
                        Offset = new Vector2(l.atM[0], l.atM[1] * IsoGround.GroundDepthScale),
                        Height = l.atM[2], Colour = l.colour, ReachMetres = l.reachM,
                        Intensity = l.strength, When = "dusk", From = p.picture
                    });
            }
        }

        // Walk-in shops remove their walls when entered. Mount the trim on the
        // shell itself so it goes away with the wall, including the emissive pass.
        public static IEnumerable<Piece> ShopTrim() => Street.pieces.Where(p =>
            p.role == "dressing" && p.season != "closed hours" &&
            NmcMainStreetShops.All.Any(shop => p.id.StartsWith(shop.RecordId + ".", StringComparison.Ordinal)));

        public static IEnumerable<Piece> Furniture()
        {
            foreach (var p in Street.pieces.Concat(Wharf.pieces))
                if (p.role == "bank" || p.role == "ground") yield return p;
            var settings = Read<Plan>("plan/town-extras");
            foreach (var p in settings.pieces) yield return p;
            foreach (var p in Wharf.pieces)
            {
                if (p.role != "evening" && p.role != "traps" && p.role != "corner" && p.role != "deck" && p.role != "watch") continue;
                // Project the marks onto the slab above the exposed wall, keeping the traffic lane fixed.
                var deck = settings.deckMarks;
                if (p.role == "deck" && p.at[1] >= deck.wall && p.at[1] < deck.lane)
                    p.at[1] = Mathf.Lerp(deck.lip, deck.lane, Mathf.InverseLerp(deck.wall, deck.lane, p.at[1]));
                foreach (var move in settings.moved)
                    if (move.id == p.id) p.at = move.to;
                if (p.picture.StartsWith("Sprites/Wharf/Decor/", StringComparison.Ordinal))
                    p.picture = "nm_clean_" + Path.GetFileName(p.picture);
                yield return p;
            }
            var trim = ShopTrim().Select(p => p.id).ToHashSet();
            foreach (var p in Street.pieces)
            {
                // FestiveLights owns the garlands on the working lamp posts.
                if (p.picture == "nm_PostGarland" || trim.Contains(p.id)) continue;
                // The east block was replaced by a working wholesaler with a different door.
                if (p.role == "dressing" && p.building != "east_block" && p.season != "closed hours") yield return p;
                if (p.role == "square" && p.season != "winter" && p.season != "parade" && p.season != "shoulder"
                    && p.replaces?.Length > 0) continue;
                if (p.role == "thing" || p.role == "wall" || p.role == "kerb" || p.role == "square") yield return p;
            }
        }

        public static LayerPatch Place(SceneYaml scene)
        {
            Doc old = W.ExistingRoot(scene, Root);
            var ids = new IdAllocator(scene, old == null ? new HashSet<long>() : scene.SubtreeOf(old.FileId));
            long Id(string key) => ids.Next(Step + "/" + key);
            long root = Id("root"), tr = Id("tr"), seasons = Id("seasons");
            var docs = new List<(string, string)>();
            var children = new List<long>();
            var settings = Read<Plan>("plan/town-extras");
            var posts = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped &&
                d.Field("m_Name") == "NmcKeyScene_nmc_main_street_lamps");
            var fields = new List<string>
            {
                "  _streetPosts: {fileID: " + posts.FileId + "}",
                "  _postPoolLimit: " + F(settings.postPoolLimit),
                "  _frontPoolLimit: " + F(settings.frontPoolLimit),
                "  _fittingWidth: " + F(settings.fittingWidth),
                "  _windowRange: " + W.Vec2Yaml(new Vector2(settings.windowMin, settings.windowMax)),
                "  _darkEvery: " + settings.darkEvery,
                "  _fronts:"
            };
            foreach (var p in Street.pieces.Where(p => p.role == "building" && !NineMileCreekMainStreet.OwnedByOtherSteps.Contains(p.id)))
            {
                var host = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == p.id);
                fields.Add("  - {fileID: " + host.FileId + "}");
            }
            fields.Add("  _shopTrim:");
            foreach (var p in ShopTrim())
            {
                var shop = NmcMainStreetShops.All.Single(s => p.id.StartsWith(s.RecordId + ".", StringComparison.Ordinal));
                string guid = AssetDatabase.AssetPathToGUID(shop.Shell.PrefabPath);
                var instance = scene.Docs.Single(d => d.ClassId == 4 && d.Stripped &&
                    ObjRef.Parse(d.Field("m_CorrespondingSourceObject")).Guid == guid);
                fields.Add("  - Shop: {fileID: " + instance.FileId + "}");
                fields.Add("    Id: " + p.id);
                fields.Add("    Season: " + p.season);
                fields.Add("    Trim: " + W.SpriteAsset(Load(p.picture)).Sprite.Yaml);
                if (File.Exists(Art + p.picture + "_night.png"))
                    fields.Add("    Glass: " + W.SpriteAsset(Load(p.picture + "_night")).Sprite.Yaml);
            }
            fields.Add("  _mounts:");
            void Existing(string name, string period)
            {
                var target = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == name);
                fields.Add("  - Target: {fileID: " + target.FileId + "}");
                fields.Add("    Season: " + period);
            }
            Existing("structure.nmc_bandstand", "summer");
            Existing("structure.nmc_square_fountain", "bare");
            Existing("structure.nmc_restaurant_terrace", "bare");
            var fixtures = new List<string> { "  _fixtures:" };
            var pictures = Pictures;
            var caps = Read<Catalogue>("manifest").pictures.Where(p => p.name.StartsWith("nm_snowcap_"))
                .ToDictionary(p => p.name.Replace("nm_snowcap_", "nm_"));
            var material = new EditorKeySceneAssets().SpriteMaterial;
            foreach (var p in Furniture())
            {
                long go = Id(p.id), t = Id(p.id + "/tr"), r = Id(p.id + "/sprite");
                children.Add(t);
                var components = new List<long> { t };
                if (p.picture != null) components.Add(r);
                if (p.blocks)
                {
                    long wall = Id(p.id + "/wall");
                    components.Add(wall);
                    Vector2 h = p.Size * .5f;
                    var poly = new[] { -h, new Vector2(h.x,-h.y), h, new Vector2(-h.x,h.y) };
                    docs.Add((p.id + "/wall", W.PolygonColliderYaml(wall, go, new[] { poly })));
                }
                // The rig already projects hook height into the picture, including the span pivots.
                int order = p.flat ? SortingBands.DecorFloor : YSortSprite.OrderFor(p.At.y - p.Size.y / 2,
                    SortingBands.DecorBase, SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
                if (p.role == "dressing") order++;
                if (p.hookZ > 0) order = SortingBands.AboveDecor;
                docs.Add((p.id, W.GameObjectYaml(go, p.id, components)));
                docs.Add((p.id + "/tr", W.TransformYaml(t, go, p.At, Array.Empty<long>(), tr)));
                if (p.picture != null) docs.Add((p.id + "/sprite", W.SpriteRendererYaml(r, go, material, W.SpriteAsset(Load(p.picture)), order)));
                if (p.picture != null && pictures.TryGetValue(p.picture, out Picture picture))
                {
                    if (File.Exists(Art + p.picture + "_night.png"))
                    {
                        long ng = Id(p.id + "/lit"), nt = Id(p.id + "/lit/tr"), nr = Id(p.id + "/lit/sprite");
                        long control = Id(p.id + "/lit/glass");
                        children.Add(nt);
                        docs.Add((p.id + "/lit", W.GameObjectYaml(ng, p.id + ".lit", new[] { nt, nr, control })));
                        docs.Add((p.id + "/lit/tr", W.TransformYaml(nt, ng, p.At, Array.Empty<long>(), tr)));
                        docs.Add((p.id + "/lit/sprite", W.SpriteRendererYaml(nr, ng, material, W.SpriteAsset(Load(p.picture + "_night")), SceneLight.MaxSortingOrder)));
                        docs.Add((p.id + "/lit/glass", W.MonoBehaviourYaml(control, ng,
                            W.Script("Assets/_Project/Code/Art/NightGlass.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.NightGlass"),
                            new[] { "  _glass: {fileID: " + nr + "}" })));
                        fields.Add("  - Target: {fileID: " + ng + "}");
                        fields.Add("    Season: " + p.season);
                    }
                    bool parade = p.season == "parade";
                    var lamps = picture.lamps ?? Array.Empty<Lamp>();
                    if (parade && p.picture == "nm_clean_lanternPost") lamps = new[] { settings.postLamp };
                    if (parade && p.picture.StartsWith("nm_Bulbs", StringComparison.Ordinal)) lamps = new[] { settings.spanLamp };
                    foreach (var lamp in lamps)
                    {
                        string Number(float value) => value.ToString("G9", System.Globalization.CultureInfo.InvariantCulture);
                        fixtures.Add("  - Host: {fileID: " + t + "}");
                        fixtures.Add("    Offset: " + W.Vec2Yaml(new Vector2(lamp.atM[0], lamp.atM[1] * IsoGround.GroundDepthScale)));
                        fixtures.Add("    Height: " + Number(lamp.atM[2]));
                        fixtures.Add("    Range: " + Number(lamp.reachM * (parade ? settings.paradeReach : 1)));
                        fixtures.Add("    Strength: " + Number(lamp.strength * (parade ? settings.paradeScale : settings.lampScale)));
                        fixtures.Add("    Flicker: " + Number(lamp.flicker ? settings.brazierFlicker : 0));
                        fixtures.Add("    Colour: '" + lamp.colour + "'");
                    }
                }
                if (p.picture != null && caps.TryGetValue(p.picture, out var cap))
                {
                    long cg = Id(p.id + "/cap"), ct = Id(p.id + "/cap/tr"), cr = Id(p.id + "/cap/sprite");
                    children.Add(ct);
                    docs.Add((p.id + "/cap", W.GameObjectYaml(cg, p.id + ".snow", new[] { ct, cr })));
                    docs.Add((p.id + "/cap/tr", W.TransformYaml(ct, cg, p.At, Array.Empty<long>(), tr)));
                    docs.Add((p.id + "/cap/sprite", W.SpriteRendererYaml(cr, cg, material, W.SpriteAsset(Load(cap.name)), order + 1)));
                    fields.Add("  - Target: {fileID: " + cg + "}");
                    fields.Add("    Season: " + (p.season == "parade" ? "parade" : "winter"));
                }
                if (p.season != "always")
                {
                    fields.Add("  - Target: {fileID: " + go + "}");
                    fields.Add("    Season: " + p.season);
                }
            }
            fields.AddRange(fixtures);
            docs.Insert(0, (Root, W.GameObjectYaml(root, Root, new[] { tr, seasons })));
            docs.Insert(1, (Root + "/tr", W.TransformYaml(tr, root, Vector2.zero, children, 0)));
            docs.Insert(2, (Root + "/seasons", W.MonoBehaviourYaml(seasons, root,
                W.Script("Assets/_Project/Code/Art/NmcTownSeason.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.NmcTownSeason"), fields)));
            return W.WriteRoot(scene, Root, root, docs, Step);
        }

        public static string Build(string text)
        {
            var scene = SceneYaml.Parse(text);
            scene = K.PlaceScene(scene, NineMileCreekMainStreet.PlanStreet(), NineMileCreekMainStreet.Step).Apply(scene);
            scene = W.PlaceWaterSide(scene, true).Apply(scene);
            scene = W.PlaceRows(scene).Apply(scene);
            var glass = NineMileCreekWharfWarmGlass.PlanGlass(scene);
            scene = NineMileCreekWharfWarmGlass.Place(scene, glass).Apply(scene);
            return Place(scene).Apply(scene).Render();
        }

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply town pass 1")]
        public static void Apply()
        {
            NmcMainStreetShops.Plan(true);
            AssetDatabase.SaveAssets();
            string path = NineMileCreekLayerRefresh.ScenePath;
            string before = File.ReadAllText(path);
            string result = Build(before);
            if (result != Build(result)) throw new Refusal(Step + " changed on a second plan");
            if (result != before) File.WriteAllText(path, result, new UTF8Encoding(false));
            Debug.Log(Step + " second plan empty");
        }
    }
}
#endif
