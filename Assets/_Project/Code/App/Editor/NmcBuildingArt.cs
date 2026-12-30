#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.NmcBuildingShells;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>NINE MILE CREEK'S WHOLESALERS AND HOUSES FOR SALE, DRESSED IN THEIR ART.</b> The two wholesalers' and the
    /// three for-sale houses' walk-in shells (<see cref="NmcBuildingShells"/>, <see cref="NmcSaleHouses"/>) wear the
    /// baked pictures of <c>docs/art/rigs/nmc-wholesale-homes-kit</c>: the exterior on the shell (Y-sorted at its
    /// front wall's foot, casting the lamps' shadows), the furnished cutaway as the room, and in the shops the
    /// counters, shelves and bulk goods stood on the layout's own solid blocks. The greybox quads stay in the
    /// prefab with their colliders and are only switched off, so the walls the player meets are still the layout's.
    ///
    /// <para><b>Signs and lamps.</b> Each wholesaler's name board and its gooseneck lamps are painted on its face
    /// (the art's lettering). Its <see cref="StoreFrontDef"/> (one asset per store, made here) adds what changes
    /// with the hour: one light at each gooseneck from dusk, and the lit night picture over the face, the board and
    /// lamps only once it shuts and its windows lit as well while it is still open after dark. Its hours are the
    /// counter hours of its keeper's day (<c>Data/Routines</c>), so the windows go dark when the keeper goes home.</para>
    ///
    /// <para><b>Houses.</b> Vacant: no lit windows and no porch light (the art's lived-in night picture waits for
    /// an owner), and a FOR SALE sign on a post in front of each.</para>
    ///
    /// <para>Every number is read from the art's own sidecar (<c>NineMileCreek/*.json</c>: the sort foot, the lamp
    /// points) or from the sprites (their pivots); re-running changes nothing that is already right. The one entry
    /// point (<see cref="BuildDressAndPlace"/>) builds any missing shell prefab, dresses all five, writes the two
    /// fronts and applies the town's one buildings patch.</para>
    /// </summary>
    public static class NmcBuildingArt
    {
        public const string ArtFolder = "Assets/_Project/Art/Sprites/Buildings/NineMileCreek";
        public const string FixtureArtFolder = "Assets/_Project/Art/Sprites/Buildings/Shops/Fixtures";
        public const string GoodsArtFolder = "Assets/_Project/Art/Sprites/Buildings/Shops/ShelfGoods";
        public const string FrontFolder = "Assets/_Project/Data/Resources/" + StoreFrontDef.ResourcesFolder;
        /// <summary>The village props' lit sprite material, the one the St Peters front draws with.</summary>
        public const string VillagePropsMaterialGuid = "a97c105638bdf8b4a8650670310a4cd3";

        /// <summary>The name a dressed piece of shop art takes under the furniture root: this before its block's name.</summary>
        public const string ArtPrefix = "Art_";
        /// <summary>The FOR SALE sign's child of the prefab's outside root.</summary>
        public const string ForSaleSignName = "ForSaleSign", OutsideName = "Outside";
        public const string ForSaleSignSprite = "NmcProp_ForSaleSign";
        /// <summary>The sign's post, metres on the ground (the art's footprint), what blocks walking at its foot.</summary>
        public const float ForSalePostMetres = 0.3f;

        /// <summary>One building's dressing.</summary>
        public sealed class ArtDressing
        {
            public Shell Shell;
            /// <summary>The art's base name: <c>&lt;Art&gt;.json</c> and <c>&lt;Art&gt;_exterior.png</c> in <see cref="ArtFolder"/>.</summary>
            public string Art;
            /// <summary>Where the art's pivot (the main body's plan centre) stands from the shell's centre, plan metres.</summary>
            public Vector2 ArtFromCentreMetres;
            /// <summary>The shop art stood on a layout block: the block's name and the sprite's asset path.</summary>
            public (string block, string sprite)[] Pieces = Array.Empty<(string, string)>();
            /// <summary>The store front's id and its keeper's day, for a shop; empty for a house.</summary>
            public string FrontId = "", FrontAsset = "", RoutineId = "", CounterStationId = "";
            /// <summary>For a house: the FOR SALE sign's post, plan metres from the shell's centre.</summary>
            public Vector2? ForSaleAtMetres;

            public bool IsShop => FrontId.Length > 0;
            public string Outskirts;
            public string Exterior => IsShop ? NmcOutskirtsLayer.Art + Outskirts + "_day.png" : $"{ArtFolder}/{Art}_exterior.png";
            public string Cutaway => $"{ArtFolder}/{Art}_cutaway.png";
            public string Night => IsShop ? NmcOutskirtsLayer.Art + Outskirts + "_night.png" : $"{ArtFolder}/{Art}_night.png";
            public string NightLamps => $"{ArtFolder}/{Art}_nightLamps.png";
            public string Sidecar => $"{ArtFolder}/{Art}.json";
        }

        static string Fixture(string name) => $"{FixtureArtFolder}/{name}.png";
        static string Goods(string name) => $"{GoodsArtFolder}/{name}.png";

        public static readonly ArtDressing BoatGear = new ArtDressing
        {
            Shell = BoatGearWholesaler, Outskirts = "boatGear", Art = "NmcBoatGearWholesaler",
            Pieces = new[]
            {
                ("TradeCounter", Fixture("NmcShop_TradeCounterBoatGear")),
                ("ElectronicsCase", Fixture("NmcShop_DemoCaseLoranSounder")),
                ("AntennaReels", Fixture("NmcShop_AntennaCableReels")),
                ("WallShelfWest", Goods("NmcShelf_Electronics")),
                ("ShelfGondola", Goods("NmcShelf_Electronics")),
            },
            FrontId = "storefront.nmc_boat_gear_wholesaler", FrontAsset = "NmcBoatGearWholesalerStoreFront",
            RoutineId = "routine.lionel_cormier", CounterStationId = "station.nine_mile_creek.boat_gear_counter",
        };

        public static readonly ArtDressing FishingGear = new ArtDressing
        {
            Shell = FishingGearWholesaler, Outskirts = "fishingGear", Art = "NmcFishingGearWholesaler",
            Pieces = new[]
            {
                ("TradeCounter", Fixture("NmcShop_TradeCounterFishingGear")),
                ("WallShelfEast", Goods("NmcShelf_Twine")),
                ("TackleGondola", Goods("NmcShelf_Twine")),
                ("PotStack", Goods("NmcShop_PotStack")),
                ("NetBales", Goods("NmcShop_NetBales")),
                ("RopeCoils", Goods("NmcShop_RopeCoils")),
                ("FloatBins", Goods("NmcShop_FloatBins")),
                ("OilskinRack", Goods("NmcShop_OilskinRack")),
            },
            FrontId = "storefront.nmc_fishing_gear_wholesaler", FrontAsset = "NmcFishingGearWholesalerStoreFront",
            RoutineId = "routine.bernadette_pitre", CounterStationId = "station.nine_mile_creek.fishing_gear_counter",
        };

        public static readonly ArtDressing Saltbox = new ArtDressing
        {
            Shell = NmcSaleHouses.Saltbox, Art = "NmcHouse_ShoreLaneSaltbox",
            // in front of the deck, beside the deck steps
            ForSaleAtMetres = new Vector2(-2.6f, -8.6f),
        };

        public static readonly ArtDressing CentreGable = new ArtDressing
        {
            Shell = NmcSaleHouses.CentreGable, Art = "NmcHouse_CentreGable",
            ArtFromCentreMetres = new Vector2(-NmcSaleHouses.CentreGablePlanOffset, 0f),
            ForSaleAtMetres = new Vector2(2.2f, -5.0f),
        };

        public static readonly ArtDressing Bungalow = new ArtDressing
        {
            Shell = NmcSaleHouses.Bungalow, Art = "NmcHouse_HipBungalow",
            ForSaleAtMetres = new Vector2(2.4f, -5.3f),
        };

        public static readonly ArtDressing[] All = { BoatGear, FishingGear, Saltbox, CentreGable, Bungalow };

        // ---- reading the art -------------------------------------------------------------------------

        public static Sprite LoadSprite(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault()
            ?? throw new Refusal($"no sprite at {path}; the art kit is not imported.");

        /// <summary>A plan-metre point (east, north) as a world offset (the ground drawn squashed by sin 40).</summary>
        public static Vector2 WorldOf(Vector2 planMetres) => new Vector2(planMetres.x, planMetres.y * IsoGround.GroundDepthScale);

        /// <summary>The art pivot's world offset from the building's ground point.</summary>
        public static Vector2 ArtOffset(ArtDressing d) => WorldOf(d.ArtFromCentreMetres);

        /// <summary>The sidecar's sort foot: the front wall's foot below the art's plan centre, world units.</summary>
        public static float SortFoot(ArtDressing d)
        {
            Match m = Regex.Match(File.ReadAllText(d.Sidecar), "\"sortPivotYOffsetUnits\"\\s*:\\s*(-?[0-9.]+)");
            if (!m.Success) throw new Refusal($"{d.Sidecar} names no sortPivotYOffsetUnits.");
            return float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        /// <summary>The sidecar's plan centre on the exterior, pixels from its top-left (<c>exterior.pivotPx</c>).</summary>
        public static Vector2 PlanCentrePx(ArtDressing d)
        {
            string text = File.ReadAllText(d.Sidecar);
            int from = text.IndexOf("\"exterior\"", StringComparison.Ordinal);
            Match m = from < 0 ? Match.Empty : Regex.Match(text.Substring(from),
                "\"pivotPx\"\\s*:\\s*\\[\\s*(-?[0-9.]+)\\s*,\\s*(-?[0-9.]+)\\s*\\]");
            if (!m.Success) throw new Refusal($"{d.Sidecar} names no exterior pivotPx.");
            return new Vector2(float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                               float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Where the exterior's transform stands from the building's ground point: wherever its import pivot is,
        /// the art's plan centre lands on <see cref="ArtOffset"/>. The houses' exteriors are pivoted at their front
        /// wall's foot (as the village's buildings are), so the sun shadow the runtime gives them grows from the foot
        /// back over the roof, not out over the yard; the wholesalers keep their plan-centre pivot.
        /// </summary>
        public static Vector2 ExteriorAt(ArtDressing d)
        {
            Sprite ext = LoadSprite(d.Exterior);
            Vector2 c = PlanCentrePx(d);
            return ArtOffset(d) - PivotToPlanCentre(d);
        }

        /// <summary>The front wall's foot below the exterior's own pivot, world units (0 for a house pivoted there).</summary>
        public static float SortFootFromPivot(ArtDressing d) => SortFoot(d) + PivotToPlanCentre(d).y;

        /// <summary>From the exterior's import pivot to its plan centre, world units; exactly zero for an exterior
        /// pivoted at its plan centre (the wholesalers), so their prefabs and fronts carry no float dust.</summary>
        static Vector2 PivotToPlanCentre(ArtDressing d)
        {
            Sprite ext = LoadSprite(d.Exterior);
            Vector2 c = PlanCentrePx(d);
            Vector2 o = PixelOffset(ext, c.x, c.y);
            return o.sqrMagnitude < 1e-8f ? Vector2.zero : o;
        }

        /// <summary>The exterior's lamps, each its id and its world offset from the art's pivot.</summary>
        public static List<(string id, Vector2 offset)> Lamps(ArtDressing d)
        {
            if (d.IsShop) return NmcOutskirtsLayer.ShopLamps(d.Outskirts);
            string text = File.ReadAllText(d.Sidecar);
            int from = text.IndexOf("\"exterior\"", StringComparison.Ordinal);
            int to = text.IndexOf("\"night", from + 1, StringComparison.Ordinal);
            if (to < 0) to = text.IndexOf("\"cutaway\"", from + 1, StringComparison.Ordinal);
            if (from < 0 || to < 0) throw new Refusal($"{d.Sidecar} has no exterior entry.");
            Sprite ext = LoadSprite(d.Exterior);
            var lamps = new List<(string, Vector2)>();
            foreach (Match m in Regex.Matches(text.Substring(from, to - from),
                         "\"id\"\\s*:\\s*\"(lamp\\.[a-z0-9_]+)\"\\s*,\\s*\"atPx\"\\s*:\\s*\\[\\s*(-?[0-9.]+)\\s*,\\s*(-?[0-9.]+)\\s*\\]"))
                lamps.Add((m.Groups[1].Value, PixelOffset(ext,
                    float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                    float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture))));
            return lamps;
        }

        /// <summary>A point given in pixels from the sprite's top-left as a world offset from its pivot.</summary>
        public static Vector2 PixelOffset(Sprite s, float xPx, float yFromTopPx) =>
            new Vector2(xPx - s.pivot.x, (s.rect.height - yFromTopPx) - s.pivot.y) / s.pixelsPerUnit;

        /// <summary>The store's hours: from the keeper's arrival at the counter to the next entry of their day.</summary>
        public static (float opens, float closes) Hours(ArtDressing d)
        {
            RoutineDef r = AssetDatabase.FindAssets("t:" + nameof(RoutineDef))
                .Select(g => AssetDatabase.LoadAssetAtPath<RoutineDef>(AssetDatabase.GUIDToAssetPath(g)))
                .SingleOrDefault(x => x != null && x.Id == d.RoutineId) ?? throw new Refusal($"no routine {d.RoutineId}.");
            int at = Array.FindIndex(r.Entries, e => e.StationId == d.CounterStationId);
            if (at < 0 || at + 1 >= r.Entries.Length) throw new Refusal($"{d.RoutineId} has no counter shift ending at another entry.");
            return (r.Entries[at].StartHour, r.Entries[at + 1].StartHour);
        }

        // ---- running it ------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/Nine Mile Creek Buildings/Dress the Wholesalers and Houses in their Art")]
        public static void DressMenu() => DressAll();

        /// <summary>The one re-runnable step, for <c>-executeMethod</c> (with <c>-quit</c>): build any missing
        /// shell, dress the five, write the two fronts, then apply the buildings patch to the region scene.</summary>
        public static void BuildDressAndPlace()
        {
            BuildPrefabs();
            DressAll();
            NmcBuildingShells.Run(true);
        }

        public static void DressAll()
        {
            foreach (ArtDressing d in All) DressPrefab(d);
            foreach (ArtDressing d in All.Where(x => x.IsShop)) WriteFront(d);
            AssetDatabase.SaveAssets();
        }

        internal static void DressShops()
        {
            foreach (var d in All.Where(x => x.IsShop))
            {
                DressPrefab(d);
                WriteFront(d);
            }
            AssetDatabase.SaveAssets();
        }

        static void DressPrefab(ArtDressing d)
        {
            Shell s = d.Shell;
            GameObject root = PrefabUtility.LoadPrefabContents(s.PrefabPath);
            try
            {
                InteriorFootprint fp = FootprintAt(s, Vector2.zero);
                Vector2 art = ArtOffset(d);

                // the exterior on the shell, sorted at the front wall's foot
                Transform shell = root.transform.Find("Shell") ?? throw new Refusal($"{s.PrefabPath} has no Shell.");
                Picture(shell, LoadSprite(d.Exterior), ExteriorAt(d));
                if (d.IsShop) NmcOutskirtsLayer.Dress(shell.GetComponent<SpriteRenderer>(), d.Outskirts);
                Need<YSortSprite>(shell.gameObject).SortPivotYOffset = SortFootFromPivot(d);
                // No baked sprite shadow: the sun casters installer gives a house its shadow at runtime, from the
                // exterior's pivot. Pivoted at its plan centre, that shadow laid a dark slab out in front of the face
                // and over the lot (plates 12-03), so the houses' exteriors are pivoted at the front wall's foot.
                var cast = shell.GetComponent<SpriteShadow>();
                if (cast != null) Object.DestroyImmediate(cast, true);

                // the furnished cutaway as the room (its sorting order kept: under the occupant)
                Transform room = root.transform.Find(BuildingInteriorStander.RoomChildName)
                                 ?? throw new Refusal($"{s.PrefabPath} has no room.");
                Picture(room, LoadSprite(d.Cutaway), art);

                // the greybox floor zones, blocks and doorstep off (their colliders, on other objects, stay)
                Transform props = root.transform.Find(BuildingInteriorStander.PropsChildName)
                                  ?? throw new Refusal($"{s.PrefabPath} has no props.");
                var blocks = new HashSet<string>(Layout(s).Select(b => b.Name));
                foreach (Transform c in props)
                    if (c.name.StartsWith("Zone_", StringComparison.Ordinal) || blocks.Contains(c.name))
                        foreach (SpriteRenderer r in c.GetComponents<SpriteRenderer>()) SwitchOffGreybox(r, d);
                Transform step = root.transform.Find("DoorStep");
                if (step != null) foreach (SpriteRenderer r in step.GetComponents<SpriteRenderer>()) SwitchOffGreybox(r, d);

                // the shop's goods stood on their blocks, each sorted at its front foot
                foreach ((string blockName, string sprite) in d.Pieces)
                {
                    Block b = Layout(s).SingleOrDefault(x => x.Name == blockName);
                    if (b.Name == null) throw new Refusal($"{s.Name} has no block {blockName}.");
                    Transform t = props.Find(ArtPrefix + blockName) ?? NewChild(props, ArtPrefix + blockName);
                    Vector2 at = fp.ModelToWorld(b.Model.center) - (Vector2)props.localPosition;
                    Picture(t, LoadSprite(sprite), at);
                    Need<YSortSprite>(t.gameObject).SortPivotYOffset = -b.Model.height * 0.5f * IsoGround.GroundDepthScale;
                }

                // the FOR SALE sign on its post in front of a house
                if (d.ForSaleAtMetres is Vector2 sign)
                {
                    Transform outside = root.transform.Find(OutsideName) ?? NewChild(root.transform, OutsideName);
                    Transform t = outside.Find(ForSaleSignName) ?? NewChild(outside, ForSaleSignName);
                    Picture(t, LoadSprite($"{ArtFolder}/{ForSaleSignSprite}.png"), WorldOf(sign) - (Vector2)outside.localPosition);
                    Need<YSortSprite>(t.gameObject).SortPivotYOffset = 0f;
                    var post = Need<BoxCollider2D>(t.gameObject);
                    post.size = new Vector2(ForSalePostMetres, ForSalePostMetres * IsoGround.GroundDepthScale);
                    post.offset = Vector2.zero;
                }

                // the yard: fence or hedge, beds, and the walk to the lane
                HouseYardDef yard = NmcSaleHouseYards.For(s.Name);
                if (yard != null)
                {
                    Transform outside = root.transform.Find(OutsideName) ?? NewChild(root.transform, OutsideName);
                    Debug.Log("[NmcBuildingArt] " + NmcSaleHouseYards.Dress(outside, yard));
                }

                PrefabUtility.SaveAsPrefabAsset(root, s.PrefabPath);
                Debug.Log($"[NmcBuildingArt] Dressed {s.PrefabPath} in {d.Art}: {d.Pieces.Length} pieces" +
                          (d.ForSaleAtMetres.HasValue ? ", a FOR SALE sign." : "."));
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>A greybox quad stops drawing once its building wears its art. A house for sale also lets go of
        /// the shared placeholder square, so it adds nothing to the shrinking placeholder census
        /// (<c>docs/art/placeholder-square-census.md</c>); its walls are colliders on other objects and stay. The
        /// wholesalers' quads are older census debt and keep their reference until that census retires them.</summary>
        static void SwitchOffGreybox(SpriteRenderer r, ArtDressing d)
        {
            r.enabled = false;
            if (!d.IsShop) r.sprite = null;
        }

        static void Picture(Transform t, Sprite sprite, Vector2 at)
        {
            t.localPosition = new Vector3(at.x, at.y, 0f);
            t.localScale = Vector3.one;
            t.localRotation = Quaternion.identity;
            SpriteRenderer r = Need<SpriteRenderer>(t.gameObject);
            r.sprite = sprite;
            r.color = Color.white;
            r.enabled = true;
        }

        static T Need<T>(GameObject go) where T : Component
        {
            // never ?? on a Unity object: a missing component comes back as a fake null that ?? lets through
            T have = go.GetComponent<T>();
            return have != null ? have : go.AddComponent<T>();
        }

        static Transform NewChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>The store's front: the night picture over its face, and a light at each gooseneck.</summary>
        static void WriteFront(ArtDressing d)
        {
            Directory.CreateDirectory(FrontFolder);
            string path = $"{FrontFolder}/{d.FrontAsset}.asset";
            var def = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(path);
            bool made = def == null;
            if (made) def = ScriptableObject.CreateInstance<StoreFrontDef>();
            (float opens, float closes) = Hours(d);
            def.Id = d.FrontId;
            def.ShopId = "";
            def.BuildingName = d.Shell.Name;
            def.OpensHour = opens;
            def.ClosesHour = closes;
            def.Material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(VillagePropsMaterialGuid));
            Vector2 art = ExteriorAt(d);
            var pieces = new List<StoreFrontPiece>
            {
                new StoreFrontPiece
                {
                    Id = "front.night", Offset = art, HideWhileInside = true,
                    NightSprite = LoadSprite(d.Night),
                },
            };
            foreach ((string id, Vector2 offset) in Lamps(d))
                pieces.Add(new StoreFrontPiece
                {
                    Id = "front." + id.Replace("lamp.", "lamp_"), Offset = art + offset,
                    HideWhileInside = true, Glows = true, GlowRangeMetres = NmcOutskirtsLayer.BoardRange,
                });
            def.Pieces = pieces;
            if (made) AssetDatabase.CreateAsset(def, path);
            else EditorUtility.SetDirty(def);
            Debug.Log($"[NmcBuildingArt] {(made ? "Made" : "Updated")} {path}: open {opens}-{closes}, {pieces.Count - 1} lamps.");
        }
    }
}
#endif
