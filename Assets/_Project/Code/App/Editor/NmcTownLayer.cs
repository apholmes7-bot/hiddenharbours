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
        [Serializable] public class Lamp { public float[] atM; public float reachM, strength; public string colour; }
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
        [Serializable] public class Plan { public Piece[] pieces; public Move[] moved; public string[] removed; }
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

        public static IEnumerable<Piece> Furniture()
        {
            foreach (var p in Read<Plan>("plan/town-extras").pieces) yield return p;
            foreach (var p in Wharf.pieces)
            {
                if (p.role != "traps" && p.role != "corner" && p.role != "deck" && p.role != "watch") continue;
                if (p.picture.StartsWith("Sprites/Wharf/Decor/", StringComparison.Ordinal))
                    p.picture = "nm_clean_" + Path.GetFileName(p.picture);
                yield return p;
            }
            foreach (var p in Street.pieces)
            {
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
            var fields = new List<string> { "  _mounts:" };
            void Existing(string name, string period)
            {
                var target = scene.Docs.Single(d => d.ClassId == 1 && !d.Stripped && d.Field("m_Name") == name);
                fields.Add("  - Target: {fileID: " + target.FileId + "}");
                fields.Add("    Season: " + period);
            }
            Existing("structure.nmc_bandstand", "summer");
            Existing("structure.nmc_square_fountain", "bare");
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
                int order = p.flat ? SortingBands.DecorFloor : YSortSprite.OrderFor(p.At.y - p.Size.y / 2,
                    SortingBands.DecorBase, SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
                docs.Add((p.id, W.GameObjectYaml(go, p.id, components)));
                docs.Add((p.id + "/tr", W.TransformYaml(t, go, p.At + Vector2.up * (p.hookZ * IsoGround.HeightScale), Array.Empty<long>(), tr)));
                if (p.picture != null) docs.Add((p.id + "/sprite", W.SpriteRendererYaml(r, go, material, W.SpriteAsset(Load(p.picture)), order)));
                if (p.season != "always")
                {
                    fields.Add("  - Target: {fileID: " + go + "}");
                    fields.Add("    Season: " + p.season);
                }
            }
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
